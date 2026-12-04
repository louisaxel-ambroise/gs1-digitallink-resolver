using DigitalLinkToolkit.Translation.Model.EPCs;
using DigitalLinkToolkit.Translation.Model.Tables;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation;

public sealed class TdtEngineBuilder
{
    private readonly List<Scheme> _schemes = [];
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

    private static List<CompiledScheme> Compile(List<Scheme> schemes)
    {
        return [.. schemes.Select(scheme =>
        {
            var compiledScheme = new CompiledScheme
            {
                Levels = [],
                Name = scheme.Name,
                OptionKey = scheme.OptionKey,
                TagLength = scheme.TagLength
            };

            foreach(var level in scheme.Levels)
            {
                var compiledLevel = new CompiledLevel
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
                    var compiledOption = new CompiledOption
                    {
                        AISequence = [.. option.AISequence],
                        EncodedAIs = [.. option.EncodedAIs.Select(encodedAI => new CompiledEncodedAI
                        {
                            AI = encodedAI.AI,
                            Name = encodedAI.Name
                        })],
                        Fields = [.. option.Fields.Select(field => new CompiledField
                        {
                            CharacterSet = RegexStore.GetRegex(field.CharacterSet),
                            Name = field.Name,
                            Seq = field.Seq,
                            BitLength = field.BitLength,
                            Encoding = field.Encoding,
                            BitPadDir = field.BitPadDir,
                            PadChar = field.PadChar,
                            PadDir = field.PadDir
                        })],
                        Grammar = option.Grammar,
                        Level = compiledLevel,
                        OptionKey = option.OptionKey,
                        Pattern = RegexStore.GetRegex(option.Pattern)
                    };

                    compiledLevel.Options.Add(compiledOption);
                }

                compiledScheme.Levels.Add(compiledLevel);
            }

            return compiledScheme;
        })];
    }

    private static CompiledRule MapRule(Rule rule)
    {
        return new CompiledRule
        {
            CharacterSet = RegexStore.GetRegex(rule.CharacterSet),
            DecimalMaximum = rule.DecimalMaximum,
            DecimalMinimum = rule.DecimalMinimum,
            Function = rule.Function,
            InputFormat = rule.InputFormat,
            Length = rule.Length,
            NewFieldName = rule.NewFieldName,
            PadChar = rule.PadChar,
            PadDir = rule.PadDir,
            Seq = rule.Seq,
            BitPadDir = rule.BitPadDir
        };
    }
}

internal sealed class RegexStore
{
    private static readonly Dictionary<string, Regex> _regexCache = [];

    public static Regex GetRegex(string pattern)
    {
        if (!_regexCache.TryGetValue(pattern, out var regex))
        {
            regex = new Regex(pattern);
            _regexCache[pattern] = regex;
        }

        return regex;
    }
}