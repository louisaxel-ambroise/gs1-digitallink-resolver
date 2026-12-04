using DigitalLinkToolkit.Compression.Functions;
using DigitalLinkToolkit.Translation.Functions;
using DigitalLinkToolkit.Translation.Model.EPCs;
using System.Data;
using System.Text;
using System.Text.Json;
using OptionProcessor = (DigitalLinkToolkit.Translation.Model.EPCs.CompiledOption Option, string PreProcessedInput);

namespace DigitalLinkToolkit.Translation;

public sealed class TdTEngine(List<CompiledScheme> schemes, TableF tableF, TableK tableK)
{
    private readonly GrammarFormatter _formatter = new(tableF);

    public bool TryGetCodeLength(string code, out int length)
    {
        length = tableK.Find(code).Length;

        return length > 0;
    }

    public string Decompress(string path, string host)
    {
        var decompressed = new StringBuilder();

        if (path.StartsWith("eh"))
        {
            foreach (var c in path[2..])
            {
                decompressed.Append(Convert.ToString(Convert.ToInt32(c.ToString(), 16), 2).PadLeft(4, '0'));
            }
        }
        else if (path.StartsWith("ex"))
        {
            foreach (var c in path[2..])
            {
                decompressed.Append(Alphabets.GetBinary(c));
            }
        }
        else
        {
            throw new InvalidOperationException("Only 'ex' and 'eh' compressed formats are supported for decompression.");
        }

        return Translate(decompressed.ToString(), string.Concat("uriStem=", host), LevelType.Gs1_Digital_Link);
    }

    public string Compress(string value)
    {
        try
        {
            var host = value[..value.IndexOf('/', 8)];
            var binaryRepresentation = Translate(value, "dataToggle=1;filter=1", LevelType.Binary);
            var expectedLength = (int)Math.Ceiling((double)binaryRepresentation.Length / 6) * 6;
            binaryRepresentation = binaryRepresentation.PadRight(expectedLength, '0');

            var result = new StringBuilder().Append(host).Append("/ex");

            for (var i = 0; i < binaryRepresentation.Length; i += 6)
            {
                result.Append(Alphabets.GetChar(binaryRepresentation.AsSpan(i, 6)));
            }

            return result.ToString();
        }
        catch
        {
            return value;
        }
    }

    public string Translate(string input, string parameterList, string outputFormat)
    {
        return Translate(input, parameterList, Enum.Parse<LevelType>(outputFormat, true));
    }

    public string Translate(string input, string parameterList, LevelType outputFormat)
    {
        var parameters = ParseParameterList(parameterList); // 1. Setup
        var candidates = FindCandidateSchemes(input, parameters); // 2. Determine the EPC scheme and input format level.  
        var inputOption = FindInputOption(input, candidates, parameters); // 3. Determine the option that matches the input value
        var outputOption = FindOutputOption(inputOption, outputFormat); // 6. Find the corresponding option in the output format 

        ExtractFieldValues(parameters, inputOption); // 4. Parse the input value to extract values for each field within the option 
        inputOption.Option.Level.ExtractRules.ForEach(rule => ApplyRule(parameters, rule)); // 5. Perform any rules of type EXTRACT within the input format option in order to calculate additional derived fields
        outputOption.Level.FormatRules.ForEach(rule => ApplyRule(parameters, rule)); // 7. Perform any rules of type FORMAT within the output format in order to calculate additional derived fields

        return _formatter.Format(outputOption, parameters); // 8. Use the grammar string and substitutions from the associative array to build the output value
    }


    private static CompiledOption FindOutputOption(OptionProcessor inputOption, LevelType outputFormat)
    {
        var level = inputOption.Option.Level.Scheme.Levels.Single(l => l.Type == outputFormat);

        return level.Options.Single(o => o.OptionKey == inputOption.Option.OptionKey);
    }

    private static void ApplyRule(Dictionary<string, string> parameters, CompiledRule rule)
    {
        var result = FunctionUtils.Execute(rule.Function, parameters);

        if (rule.Length.HasValue)
        {
            if (result.Length < rule.Length.Value && rule.PadChar is not null)
            {
                result = rule.PadDir == Direction.Left
                    ? result.PadLeft(rule.Length.Value, rule.PadChar.ElementAt(0))
                    : result.PadRight(rule.Length.Value, rule.PadChar.ElementAt(0));
            }
            if (result.Length > rule.Length.Value)
            {
                throw new Exception($"Invalid length for field {rule.NewFieldName}. Expected length of {rule.Length.Value}");
            }
            if (!string.IsNullOrEmpty(rule.DecimalMinimum) && !ValidationRule.MinValue(rule.DecimalMinimum, result))
            {
                throw new Exception($"Invalid value. Expected minimum of {rule.DecimalMinimum}");
            }
            if (!string.IsNullOrEmpty(rule.DecimalMaximum) && !ValidationRule.MaxValue(rule.DecimalMaximum, result))
            {
                throw new Exception($"Invalid value. Expected maximum of {rule.DecimalMaximum}");
            }
            if (!rule.CharacterSet.IsMatch(result))
            {
                throw new Exception($"Invalid value. Expected matching character set of {rule.CharacterSet}");
            }
        }

        parameters[rule.NewFieldName] = result;
    }

    private void ExtractFieldValues(Dictionary<string, string> parameters, OptionProcessor option)
    {
        var match = option.Option.Pattern.Match(option.PreProcessedInput);
        var groups = match.Groups;

        foreach (var field in option.Option.Fields)
        {
            var value = groups.Values.ElementAt(field.Seq).Value;

            if (!field.CharacterSet.IsMatch(value))
            {
                throw new Exception($"Invalid value. Expected {field.CharacterSet}");
            }
            if (option.Option.Level.Type is LevelType.Binary)
            {
                value = ParseBinaryField(field, value);
            }
            if (!string.IsNullOrEmpty(field.DecimalMinimum) && !ValidationRule.MinValue(field.DecimalMinimum, value))
            {
                throw new Exception($"Invalid value. Expected minimum of {field.DecimalMinimum}");
            }
            if (!string.IsNullOrEmpty(field.DecimalMaximum) && !ValidationRule.MaxValue(field.DecimalMaximum, value))
            {
                throw new Exception($"Invalid value. Expected maximum of {field.DecimalMaximum}");
            }

            parameters.Add(field.Name, value);
        }

        if (option.Option.Level.Type == LevelType.Binary)
        {
            var remaining = option.PreProcessedInput[match.Length..];
            var bitstream = new Bitstream(remaining);

            if (option.Option.EncodedAIs.Count != 0)
            {
                foreach (var encodedAI in option.Option.EncodedAIs)
                {
                    parameters.Add(encodedAI.Name, ParseEncodedAI(encodedAI, bitstream));
                }
            }
            if (parameters.TryGetValue("dataToggle", out var dataToggle) && dataToggle == "1")
            {
                while (TryParseAIDCData(bitstream, out var additionalData))
                {
                    parameters.Add("aidc+" + additionalData.Code, additionalData.Value);
                }
            }
        }
        else if (option.Option.Level.Type == LevelType.Gs1_Digital_Link)
        {
            var data = option.PreProcessedInput.IndexOf('?') > 0 ? option.PreProcessedInput.Split('?', 2).Last() : "";

            foreach (var kv in data.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)))
            {
                parameters.Add("aidc+" + kv[0], kv.Length > 1 ? kv[1] : string.Empty);
            }
        }
        else if (option.Option.Level.Type == LevelType.Gs1_AI_Json)
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(option.PreProcessedInput) ?? [];

            foreach (var kv in data)
            {
                parameters.Add("aidc+" + kv.Key, kv.Value);
            }
        }
    }

    private static bool TryPreProcessInput(InputValue input, CompiledOption option, out string result)
    {
        if (option.Level.Type == LevelType.Gs1_Digital_Link)
        {
            var parts = input.ParseUrl(out var pathStart);
            var path = new StringBuilder(input.Value[..pathStart]);
            var startIndex = parts.IndexOf(option.AISequence[0]);

            if(startIndex < 0 || startIndex > parts.Length - 1)
            {
                result = string.Empty;
                return false;
            }

            foreach (var ai in option.AISequence)
            {
                if (parts[startIndex..].IndexOf(ai) is var index && index >= 0 && index < parts.Length - startIndex - 1)
                {
                    path = path.Append('/').Append(ai).Append('/').Append(parts[startIndex + index + 1]);
                }
                else
                {
                    result = string.Empty;

                    return false;
                }
            }

            var separator = '?';

            foreach(var index in Enumerable.Range(startIndex, (parts.Length - startIndex - 1) / 2))
            {
                if(!option.AISequence.Contains(parts[index * 2]))
                {
                    path = path.Append(separator).Append(parts[index * 2]).Append('=').Append(parts[index * 2 + 1]);
                    separator = '&';
                }
            }

            result = path.ToString();

            return true;
        }
        else if (option.Level.Type == LevelType.Gs1_AI_Json && option.AISequence.Any())
        {
            var json = input.ParseJson();
            var resultJson = new Dictionary<string, string>();

            foreach (var key in option.AISequence)
            {
                if (!json.TryGetValue(key, out var value))
                {
                    result = string.Empty;

                    return false;
                }

                resultJson[key] = value;
            }

            result = JsonSerializer.Serialize(resultJson);

            return true;
        }
        else
        {
            result = input.Value;

            return true;
        }
    }

    private bool TryParseAIDCData(Bitstream bitstream, out (string Code, string Value) result)
    {
        result = ("", "");

        if (bitstream.Remaining >= 8)
        {
            var value = Convert.ToByte(bitstream.Read(8), 2);

            if(value >> 4 <= 9 && (value & 0x0F) <= 9)
            {
                var code = string.Concat((value >> 4).ToString("X1"), (value & 0x0F).ToString("X1"));
                
                if(!TryGetCodeLength(code, out var length))
                {
                    return false;
                }

                for (var i = 2; i < length; i++)
                {
                    if (bitstream.Remaining < 4) return false;

                    var encodedChar = bitstream.Read(4);
                    var remain = Convert.ToByte(encodedChar, 2);

                    code += remain.ToString("X1");
                }

                result.Code += code;

                var aiRow = tableF.Find(code);

                result.Value = TagDataStandardFunctions.Parse(aiRow, bitstream);
                return true;
            }
        }

        return false;
    }

    private string ParseEncodedAI(CompiledEncodedAI encodedAI, Bitstream bitStream)
    {
        var aiRow = tableF.Find(encodedAI.AI);

        return TagDataStandardFunctions.Parse(aiRow, bitStream);
    }

    private static string ParseBinaryField(CompiledField field, string value)
    {
        if(field.BitPadDir is not null)
        {
            value = field.BitPadDir is Direction.Left
                ? value.TrimStart(field.PadChar ?? '0')
                : value.TrimEnd(field.PadChar ?? '0');
        }

        string parsedValue;

        if (field.Encoding is not null)
        {
            parsedValue = TagDataStandardFunctions.Parse(field.Encoding, new(value));
        }
        else
        {
            parsedValue = value.ToBinaryValue();
        }

        if(field.Length is not null && parsedValue.Length < field.Length)
        {
            parsedValue = parsedValue.PadLeft(field.Length.Value, '0');
        }

        return parsedValue;
    }

    private static Dictionary<string, string> ParseParameterList(string parameterList)
    {
        var parameters = parameterList.Split(';', StringSplitOptions.RemoveEmptyEntries);

        return parameters.Select(p => p.Split('=', 2)).ToDictionary(kv => kv[0], kv => kv.Length > 1 ? kv[1] : string.Empty);
    }

    private IEnumerable<CompiledLevel> FindCandidateSchemes(string input, Dictionary<string, string> parameters)
    {
        return schemes.SelectMany(candidate =>
        {
            var levels = candidate.Levels.Where(l => input.StartsWith(l.PrefixMatch) && l.RequiredParsingParameters.All(parameters.ContainsKey));

            return levels;
        });
    }

    private static OptionProcessor FindInputOption(string input, IEnumerable<CompiledLevel> levels, Dictionary<string, string> parameters)
    {
        var inputValue = new InputValue(input);

        foreach(var candidate in levels)
        {
            string? optionKey;

            if (candidate.Scheme.OptionKey is null or "1" or "dateType")
            {
                optionKey = null;
            }
            else if (!parameters.TryGetValue(candidate.Scheme.OptionKey, out optionKey))
            {
                continue;
            }

            foreach (var option in candidate.Options)
            {
                if (MatchesOptionKey(option, optionKey) && TryPreProcessInput(inputValue, option, out var preProcessedInput) && option.Pattern.IsMatch(preProcessedInput))
                {
                    return (option, preProcessedInput);
                }
            }
        }

        throw new Exception("No matching option found");
    }

    private static bool MatchesOptionKey(CompiledOption option, string? optionKey)
    {
        return optionKey is null || option.OptionKey == optionKey;
    }

    private static string[] ParseUrl(string url, out int pathStart)
    {
        pathStart = url.IndexOf('/', 8) - 1; // 8 = LEN(https://)
        var queryStart = url.IndexOf('?', pathStart);
        var parts = default(IEnumerable<string>);

        if(queryStart > 0)
        {
            parts = url[(pathStart+1)..queryStart].Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Union(url[(queryStart+1)..].Split('&').SelectMany(s => s.Split('=')));
        }
        else
        {
            parts = url[(pathStart + 1)..].Split('/', StringSplitOptions.RemoveEmptyEntries);
        }

        return [.. parts];
    }
}

internal sealed class InputValue(string value)
{
    public string Value => value;
    private Dictionary<string, string>? _json;
    private int? _pathStart;
    private string[]? _parts;

    internal IDictionary<string, string> ParseJson()
    {
        _json ??= JsonSerializer.Deserialize<Dictionary<string, string>>(value) ?? [];

        return _json ?? [];
    }

    internal Span<string> ParseUrl(out int pathStart)
    {
        if(_pathStart is null && _parts is null)
        {
            _pathStart = value.IndexOf('/', 8) - 1; // 8 = LEN(https://)
            var queryStart = value.IndexOf('?', _pathStart ?? -1);
            
            if (queryStart > 0)
            {
                _parts = [.. value[((_pathStart ?? -1) + 1)..queryStart].Split('/', StringSplitOptions.RemoveEmptyEntries).Union(value[(queryStart + 1)..].Split('&').SelectMany(s => s.Split('=')))];
            }
            else
            {
                _parts = value[((_pathStart ?? -1) + 1)..].Split('/', StringSplitOptions.RemoveEmptyEntries);
            }
        }

        pathStart = _pathStart ?? -1;
        return _parts ?? [];
    }
}