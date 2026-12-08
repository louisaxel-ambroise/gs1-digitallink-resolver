using DigitalLinkToolkit.Translation.Functions;
using DigitalLinkToolkit.Translation.Model.EPCs;
using System.Numerics;
using System.Text;

namespace DigitalLinkToolkit.Translation;

internal sealed class GrammarFormatter(TableF tableF)
{
    internal string Format(Option option, Dictionary<string, string> parameters)
    {
        var qualifiers = GetQualifiers(option.Level);

        if (string.IsNullOrEmpty(option.Grammar))
            return string.Empty;

        var grammar = option.Grammar.AsSpan();
        var builder = new StringBuilder(grammar.Length);
        var length = grammar.Length;
        var index = 0;

        while (index < length)
        {
            var c = grammar[index];

            if (c == '\'')
            {
                var close = grammar[(index+1)..].IndexOf('\'');

                if (close < 0)
                    throw new FormatException("Unterminated quoted literal in grammar.");

                if (close > 0)
                {
                    var literal = grammar.Slice(index + 1, close);

                    if (qualifiers.Count > 0 && option.Level.DigitalLinkToolkitKeyQualifiers.Contains(literal.Trim('/').ToString()))
                    {
                        while (qualifiers.Count > 0 && qualifiers.TryDequeue(out var qualifier) && qualifier != literal.Trim('/').ToString())
                        {
                            if (parameters.TryGetValue("aidc+" + qualifier, out var value))
                            {
                                builder.Append('/').Append(qualifier).Append('/').Append(value);
                            }
                        }
                    }

                    builder.Append(literal);
                }

                index += close + 2;
            }
            else if (char.IsWhiteSpace(c))
            {
                index++;
            }
            else
            {
                var nextSpace = grammar[index..].IndexOf(' ');
                if (nextSpace == -1)
                {
                    nextSpace = grammar[index..].Length;
                }

                var key = grammar.Slice(index, nextSpace).ToString();

                FormatValue(builder, option, parameters, key);
                index += nextSpace;
            }
        }

        return builder.ToString();
    }

    private static Queue<string> GetQualifiers(Level level)
    {
        if(level.Type == LevelType.Gs1_Digital_Link)
        {
            return new(level.DigitalLinkToolkitKeyQualifiers);
        }

        return new();
    }

    private void FormatValue(StringBuilder builder, Option option, Dictionary<string, string> parameters, string key)
    {
        var field = option.Fields.SingleOrDefault(f => f.Name == key);

        if (key == "encodedAI" && option.EncodedAIs.Count > 0)
        {
            foreach (var encodedAI in option.EncodedAIs)
            {
                builder.Append(Format(encodedAI, parameters));
            }

            foreach(var aidc in parameters.Where(kv => kv.Key.StartsWith("aidc+")))
            {
                var row = tableF.Find(aidc.Key[5..]);

                if (row is not null)
                {
                    builder.Append(string.Concat(aidc.Key[5..].Select(c => Convert.ToString(c-'0', 2).PadLeft(4, '0'))));
                    builder.Append(TagDataStandardFunctions.Format(row, aidc.Value));
                }
            }
        }
        else if (!parameters.TryGetValue(key, out var value))
        {
            throw new Exception($"No parameter with name {key} was found");
        }
        else
        {
            var formattedValue = field is null
                ? value
                : Format(field, value);
            builder.Append(formattedValue);
        }
    }

    private string Format(EncodedAI encodedAI, Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue(encodedAI.Name, out var value))
        {
            throw new Exception($"No parameter with name {encodedAI.Name} was found");
        }

        var row = tableF.Find(encodedAI.AI);

        return TagDataStandardFunctions.Format(row, value);
    }

    private static string? Format(Field field, string value)
    {
        if(field.Encoding is not null)
        {
            return TagDataStandardFunctions.Format(field.Encoding, value);
        }
        if (field.BitLength is not null)
        {
            string formatted = field.BitLength switch
            {
                < 64 => Convert.ToString(Convert.ToInt64(value), 2),
                >= 64 => BigIntegerToBinaryString(value),
                _ => throw new InvalidOperationException("Value is not a valid number")
            };

            if (formatted.Length < field.BitLength)
            {
                formatted = field.BitPadDir == Direction.Left
                    ? formatted.PadLeft(field.BitLength.Value, field.PadChar)
                    : formatted.PadRight(field.BitLength.Value, field.PadChar);
            }

            return formatted;
        }

        return value;
    }

    static string BigIntegerToBinaryString(string value)
    {
        if(string.IsNullOrEmpty(value) || value.All(v => v == '0'))
            return "0";

        var parsed = BigInteger.Parse(value);
        var srcBytes = parsed.ToByteArray();
        Span<char> dstBytes = stackalloc char[(int)parsed.GetBitLength()];

        int srcLoc = srcBytes.Length - 1;
        int dstLoc = 0;

        if (srcBytes[srcLoc] == 0) srcLoc--;
        int msb = BitOperations.Log2(srcBytes[srcLoc]);
        byte b = srcBytes[srcLoc--];
        for (int j = msb; j >= 0; j--)
        {
            dstBytes[dstLoc++] = (char)('0' + ((b >> j) & 1));
        }

        for (; srcLoc >= 0; srcLoc--)
        {
            byte b2 = srcBytes[srcLoc];
            for (int j = 7; j >= 0; j--)
            {
                dstBytes[dstLoc++] = (char)('0' + ((b2 >> j) & 1));
            }
        }

        return dstBytes.ToString();
    }
}