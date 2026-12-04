using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation.Model.EPCs;

public class Scheme
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }
    [JsonPropertyName("optionKey")]
    public string? OptionKey { get; set; }
    [JsonPropertyName("tagLength")]
    public int? TagLength { get; set; }
    [JsonPropertyName("level")]
    public required IEnumerable<Level> Levels { get; set; }
}

public class CompiledScheme
{
    public required string Name { get; set; }
    public string? OptionKey { get; set; }
    public int? TagLength { get; set; }
    public required List<CompiledLevel> Levels { get; set; }
}

public class CompiledLevel
{
    public required CompiledScheme Scheme { get; set; }
    public required LevelType Type { get; set; }
    public required string PrefixMatch { get; set; }
    public required List<string> RequiredFormattingParameters { get; set; }
    public required List<string> RequiredParsingParameters { get; set; }
    public IEnumerable<string> DigitalLinkToolkitKeyQualifiers { get; set; } = [];
    public List<CompiledOption> Options { get; set; } = [];
    public List<CompiledRule> ExtractRules { get; set; } = [];
    public List<CompiledRule> FormatRules { get; set; } = [];
}
public class CompiledRule
{
    public required int Seq { get; set; }
    public required string NewFieldName { get; set; }
    public required string Function { get; set; }
    public RuleType Type { get; set; }
    public InputFormat InputFormat { get; set; }
    public required Regex CharacterSet { get; set; }
    public int? Length { get; set; }
    public string? PadChar { get; set; }
    public Direction? PadDir { get; set; }
    public Direction? BitPadDir { get; set; }
    public string? DecimalMinimum { get; set; }
    public string? DecimalMaximum { get; set; }
}

public class CompiledOption
{
    public required CompiledLevel Level { get; set; }
    public required string OptionKey { get; set; }
    public required Regex Pattern { get; set; }
    public required string Grammar { get; set; }
    public List<string> AISequence { get; set; } = [];
    public List<CompiledEncodedAI> EncodedAIs { get; set; } = [];
    public List<CompiledField> Fields { get; set; } = [];
}
public class CompiledEncodedAI
{
    public required string Name { get; set; }
    public required string AI { get; set; }
}
public class CompiledField
{
    public int Seq { get; set; }
    public required string Name { get; set; }
    public required Regex CharacterSet { get; set; }
    public int? BitLength { get; set; }
    public string? Compaction { get; set; }
    public string? Compression { get; set; }
    public char? PadChar { get; set; }
    public Direction? PadDir { get; set; }
    public Direction? BitPadDir { get; set; }
    public string? DecimalMinimum { get; set; }
    public string? DecimalMaximum { get; set; }
    public int? Length { get; set; }
    public int? GcpOffset { get; set; }
    public string? ValueIfNull { get; set; }
    public string? Encoding { get; set; }
}

public sealed class TableF(List<AIRow> ais) 
{
    public AIRow Find(string ai) => ais.Single(row => row.AI == ai);
}

public sealed class TableK(List<AILength> ais)
{
    public AILength Find(string ai) => ais.Single(row => row.Prefix == ai);
}

public class AILength
{
    public string Prefix { get; set; }
    public int Length { get; set; }
    public int AdditionalBitsToRead { get; set; }
}

public class AIRow
{
    public required string AI { get; set; }
    public required List<RowComponent> Components { get; set; }
}

public class RowComponent
{
    public required string Format { get; set; }
    public required string SpecSection { get; set; }
    public int FixedLengthChars { get; set; }
    public int FixedLengthBits { get; set; }
    public int EncodingIndicatorBits { get; set; }
    public int LengthIndicatorBits { get; set; }
    public int MaxCharacters { get; set; }
}