using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record Rule
{
    public required int Seq { get; set; }
    public required string NewFieldName { get; set; }
    public required Function Function { get; set; }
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
