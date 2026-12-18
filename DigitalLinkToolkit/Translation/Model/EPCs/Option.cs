using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record Option
{
    public required Level Level { get; set; }
    public required string OptionKey { get; set; }
    public required Regex Pattern { get; set; }
    public required string Grammar { get; set; }
    public List<string> AISequence { get; set; } = [];
    public List<EncodedAI> EncodedAIs { get; set; } = [];
    public List<Field> Fields { get; set; } = [];
}
