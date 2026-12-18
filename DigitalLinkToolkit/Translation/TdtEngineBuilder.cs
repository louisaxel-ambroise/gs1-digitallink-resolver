using DigitalLinkToolkit.Translation.Model.EPCs;
using DigitalLinkToolkit.Translation.Model.Schemas;
using DigitalLinkToolkit.Translation.Model.Tables;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation;

public sealed partial class TdtEngineBuilder
{
    private readonly RegexStore _regexStore = new();
    private readonly List<Model.Schemas.Scheme> _schemes = [];
    private readonly List<Table> _tables = [];

    public TdtEngineBuilder AddDefinitionFile(string definitionFilePath) => AddDefinitionFile(File.OpenRead(definitionFilePath));

    private TdtEngineBuilder AddDefinitionFile(FileStream fileStream)
    {
        var deserialized = JsonSerializer.Deserialize<DefinitionFile>(fileStream) ?? throw new InvalidOperationException("Invalid definition file");

        if (deserialized?.TagDataTranslation?.Scheme is not null)
        {
            _schemes.Add(deserialized.TagDataTranslation.Scheme);
        }

        return this;
    }

    public TdtEngineBuilder AddTableFile(string tableFilePath) => AddTableFile(File.OpenRead(tableFilePath));

    private TdtEngineBuilder AddTableFile(FileStream fileStream)
    {
        var deserialized = JsonSerializer.Deserialize<Table>(fileStream) ?? throw new InvalidOperationException("Invalid definition file");
        _tables.Add(deserialized);

        return this;
    }

    public TdTEngine BuildEngine() => new(Compile(_schemes), GetTableF(), GetTableK());

    private TableK GetTableK()
    {
        return new TableK(_tables.SingleOrDefault(t => t.TableId == "K")?.Rows.Select(row => new AILength
        {
            Prefix = row.GetString("a"),
            Length = row.GetNumber("b"),
            AdditionalBitsToRead = row.GetNumber("c")
        }).ToList() ?? throw new InvalidOperationException("Table K not found"));
    }

    private TableF GetTableF()
    {
        var definition = _tables.SingleOrDefault(t => t.TableId == "F") ?? throw new InvalidOperationException("Table F not found");
        var ais = new List<AIRow>();

        foreach(var row in definition.Rows)
        {
            var components = new List<RowComponent>
            {
                new() {
                    Format = row.GetString("b"),
                    SpecSection = row.GetString("c"),
                    FixedLengthChars = row.GetNumber("d"),
                    FixedLengthBits = row.GetNumber("e"),
                    EncodingIndicatorBits = row.GetNumber("f"),
                    LengthIndicatorBits = row.GetNumber("g"),
                    MaxCharacters = row.GetNumber("h")
                }
            };

            if(!string.IsNullOrEmpty(row.GetString("i")))
            {
                components.Add(new ()
                {
                    Format = row.GetString("i"),
                    SpecSection = row.GetString("j"),
                    FixedLengthChars = row.GetNumber("k"),
                    FixedLengthBits = row.GetNumber("l"),
                    EncodingIndicatorBits = row.GetNumber("m"),
                    LengthIndicatorBits = row.GetNumber("n"),
                    MaxCharacters = row.GetNumber("o")
                });
            }

            ais.Add(new AIRow
            {
                AI = row.GetString("a"),
                Components = components
            });
        }

        return new TableF(ais);
    }

    private List<Model.EPCs.Scheme> Compile(List<Model.Schemas.Scheme> schemes)
    {
        return [.. schemes.Select(scheme =>
        {
            var compiledScheme = new Model.EPCs.Scheme
            {
                Levels = [],
                Name = scheme.Name,
                OptionKey = scheme.OptionKey,
                TagLength = scheme.TagLength
            };

            foreach(var level in scheme.Levels)
            {
                var compiledLevel = new Model.EPCs.Level
                {
                    DigitalLinkToolkitKeyQualifiers = level.DigitalLinkToolkitKeyQualifiers,
                    PrefixMatch = level.PrefixMatch,
                    Scheme = compiledScheme,
                    Type = level.Type,
                    ExtractRules = [.. level.Rules.Where(rule => rule.Type == RuleType.Extract).OrderBy(rule => rule.Seq).Select(MapRule)],
                    FormatRules = [.. level.Rules.Where(rule => rule.Type == RuleType.Format).OrderBy(rule => rule.Seq).Select(MapRule)],
                    Options = [],
                    RequiredFormattingParameters = level.RequiredFormattingParameters?.Split(',').ToList() ?? [],
                    RequiredParsingParameters = level.RequiredParsingParameters?.Split(',').ToList() ?? []
                };

                foreach(var option in level.Options)
                {
                    var compiledOption = new Model.EPCs.Option
                    {
                        AISequence = [.. option.AISequence],
                        EncodedAIs = [.. option.EncodedAIs.Select(encodedAI => new Model.EPCs.EncodedAI
                        {
                            AI = encodedAI.AI,
                            Name = encodedAI.Name
                        })],
                        Fields = [.. option.Fields.Select(field => new Model.EPCs.Field
                        {
                            CharacterSet = _regexStore.GetRegex(field.CharacterSet),
                            Name = field.Name,
                            Seq = field.Seq,
                            BitLength = field.BitLength,
                            Encoding = field.Encoding,
                            BitPadDir = field.BitPadDir,
                            PadChar = field.PadChar ?? '0',
                            PadDir = field.PadDir
                        })],
                        Grammar = option.Grammar,
                        Level = compiledLevel,
                        OptionKey = option.OptionKey,
                        Pattern = _regexStore.GetRegex(option.Pattern)
                    };

                    compiledLevel.Options.Add(compiledOption);
                }

                compiledScheme.Levels.Add(compiledLevel);
            }

            return compiledScheme;
        })];
    }

    private Model.EPCs.Rule MapRule(Model.Schemas.Rule rule)
    {
        return new Model.EPCs.Rule
        {
            CharacterSet = _regexStore.GetRegex(rule.CharacterSet),
            DecimalMaximum = rule.DecimalMaximum,
            DecimalMinimum = rule.DecimalMinimum,
            Function = MapFunction(rule.Function),
            InputFormat = rule.InputFormat,
            Length = rule.Length,
            NewFieldName = rule.NewFieldName,
            PadChar = rule.PadChar,
            PadDir = rule.PadDir,
            Seq = rule.Seq,
            BitPadDir = rule.BitPadDir
        };
    }

    private static Function MapFunction(string function)
    {
        var match = FunctionRegex.Match(function);
        var functionName = match.Groups["function"];
        var functionArgs = match.Groups["params"];

        return new Function
        {
            Name = functionName.Value,
            Arguments = functionArgs.Value.Split(',')
        };
    }

    [GeneratedRegex("^(?<function>[a-zA-Z0-9]+)\\((?<params>[a-zA-Z0-9,]+)\\)$")]
    private static partial Regex FunctionRegex { get; }

    internal sealed class RegexStore
    {
        private readonly Dictionary<string, Regex> _regexCache = [];

        public Regex GetRegex(string pattern)
        {
            if (!_regexCache.TryGetValue(pattern, out var regex))
            {
                regex = new Regex(pattern, RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.NonBacktracking);
                _regexCache[pattern] = regex;
            }

            return regex;
        }
    }
}