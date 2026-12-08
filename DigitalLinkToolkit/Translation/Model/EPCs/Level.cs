namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record Level
{
    public required Scheme Scheme { get; set; }
    public required LevelType Type { get; set; }
    public required string PrefixMatch { get; set; }
    public required List<string> RequiredFormattingParameters { get; set; }
    public required List<string> RequiredParsingParameters { get; set; }
    public IEnumerable<string> DigitalLinkToolkitKeyQualifiers { get; set; } = [];
    public List<Option> Options { get; set; } = [];
    public List<Rule> ExtractRules { get; set; } = [];
    public List<Rule> FormatRules { get; set; } = [];
}
