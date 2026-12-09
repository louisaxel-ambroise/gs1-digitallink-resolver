using DigitalLinkToolkit.Translation.Functions;
using DigitalLinkToolkit.Translation.Model.EPCs;
using System.Data;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation;

public sealed class TdTEngine(List<Scheme> schemes, TableF tableF, TableK tableK)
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

    private static Option FindOutputOption(OptionProcessor inputOption, LevelType outputFormat)
    {
        var level = inputOption.Option.Level.Scheme.Levels.Single(l => l.Type == outputFormat);

        return level.Options.Single(o => o.OptionKey == inputOption.Option.OptionKey);
    }

    private static void ApplyRule(Parameters parameters, Model.EPCs.Rule rule)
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

        parameters.Set(rule.NewFieldName, result);
    }

    private void ExtractFieldValues(Parameters parameters, OptionProcessor option)
    {
        var groups = option.Match.Groups;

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

            parameters.Set(field.Name, value);
        }

        if (option.Option.Level.Type is LevelType.Binary)
        {
            var remaining = option.PreProcessedInput[option.Match.Length..];
            var bitstream = new Bitstream(remaining);

            if (option.Option.EncodedAIs.Count != 0)
            {
                foreach (var encodedAI in option.Option.EncodedAIs)
                {
                    parameters.Set(encodedAI.Name, ParseEncodedAI(encodedAI, bitstream));
                }
            }
            if (parameters.TryGetValue("dataToggle", out var dataToggle) && dataToggle == "1")
            {
                while (TryParseAIDCData(bitstream, out var additionalData))
                {
                    parameters.SetAidc(additionalData.Code, additionalData.Value);
                }
            }
        }
        else if (option.Option.Level.Type is LevelType.Gs1_Digital_Link)
        {
            var data = option.PreProcessedInput.IndexOf('?') > 0 ? option.PreProcessedInput.Split('?', 2).Last() : "";

            foreach (var kv in data.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)))
            {
                parameters.SetAidc(kv[0], kv.Length > 1 ? kv[1] : string.Empty);
            }
        }
        else if (option.Option.Level.Type is LevelType.Gs1_AI_Json)
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(option.PreProcessedInput) ?? [];

            foreach (var kv in data)
            {
                parameters.SetAidc(kv.Key, kv.Value);
            }
        }
    }

    private static bool TryPreProcessInput(InputValue input, Option option, out string result)
    {
        if (option.Level.Type is LevelType.Gs1_Digital_Link)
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
                if (parts.AsSpan()[startIndex..].IndexOf(ai) is var index && index >= 0 && index < parts.Length - startIndex - 1)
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
        else if (option.Level.Type is LevelType.Gs1_AI_Json && option.AISequence.Count > 0)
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

    private string ParseEncodedAI(EncodedAI encodedAI, Bitstream bitStream)
    {
        var aiRow = tableF.Find(encodedAI.AI);

        return TagDataStandardFunctions.Parse(aiRow, bitStream);
    }

    private static string ParseBinaryField(Field field, string value)
    {
        if(field.BitPadDir is not null)
        {
            value = field.BitPadDir is Direction.Left
                ? value.TrimStart(field.PadChar)
                : value.TrimEnd(field.PadChar);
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

    private static Parameters ParseParameterList(string parameterList)
    {
        return new(parameterList);
    }

    private IEnumerable<Level> FindCandidateSchemes(string input, Parameters parameters)
    {
        foreach(var scheme in schemes)
        {
            foreach(var level in scheme.Levels)
            {
                if(input.StartsWith(level.PrefixMatch) && level.RequiredParsingParameters.All(parameters.ContainsKey))
                {
                    yield return level;
                }
            }
        }
    }

    private static OptionProcessor FindInputOption(string input, IEnumerable<Level> levels, Parameters parameters)
    {
        string? optionKey;
        var inputValue = new InputValue(input);

        foreach (var candidate in levels)
        {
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
                if ((optionKey is null || option.OptionKey == optionKey) && TryPreProcessInput(inputValue, option, out var preProcessedInput))
                {
                    var match = option.Pattern.Match(preProcessedInput);

                    if(match.Success)
                    {
                        return new() {Option = option, PreProcessedInput = preProcessedInput, Match = match};
                    }
                }
            }
        }

        throw new Exception("No matching option found");
    }

    private readonly struct OptionProcessor
    {
        public Option Option { get; init; }
        public string PreProcessedInput { get; init; }
        public Match Match { get; init; }
    }

    private sealed class InputValue(string value)
    {
        public string Value => value;
        private Dictionary<string, string>? _json;
        private int? _pathStart;
        private string[]? _parts;

        internal IDictionary<string, string> ParseJson()
        {
            _json ??= JsonSerializer.Deserialize<Dictionary<string, string>>(value) ?? [];

            return _json;
        }

        internal string[] ParseUrl(out int pathStart)
        {
            if (_pathStart is null && _parts is null)
            {
                _pathStart = value.IndexOf('/', 8) - 1; // 8 = LEN(https://)
                var queryStart = value.IndexOf('?', _pathStart ?? -1);

                if (queryStart > 0)
                {
                    _parts = [.. value[((_pathStart ?? -1) + 1)..queryStart].Split('/', StringSplitOptions.RemoveEmptyEntries).Union(value[(queryStart + 1)..].Split('&', '='))];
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
}

public class Parameters(string input)
{
    private readonly Dictionary<string, string> _parameters = [];
    private readonly Dictionary<string, string> _aidc = [];

    public bool ContainsKey(string key)
    {
        if (_parameters.ContainsKey(key)) return true;
        
        var parsed = Parse(key);

        if(!string.IsNullOrEmpty(parsed))
        {
            _parameters[key] = parsed;
            return true;
        }

        return false;
    }

    public bool TryGetValue(string key, out string value)
    {
        if(!_parameters.TryGetValue(key, out var stored))
        {
            stored = Parse(key);
        }

        value = stored ?? string.Empty;

        return !string.IsNullOrEmpty(stored);
    }

    public string Get(string key)
    {
        return _parameters[key];
    }

    public void Set(string key, string result)
    {
        _parameters[key] = result;
    }

    public void SetAidc(string key, string result)
    {
        _aidc[key] = result;
    }

    public IReadOnlyDictionary<string, string> GetAidc()
    {
        return _aidc;
    }

    public bool TryGetAidc(string qualifier, out string? value)
    {
        return _aidc.TryGetValue(qualifier, out value);
    }

    private string? Parse(string key)
    {
        var position = input.AsSpan().IndexOf(key.AsSpan());
        if (position < 0) return null;

        var start = position + key.Length + 1;
        var end = input.IndexOf(';', start);
        if (end < 0)
        {
            end = input.Length;
        }

        var value = input[start..end];

        return value;
    }
}