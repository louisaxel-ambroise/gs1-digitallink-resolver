using System.Text.RegularExpressions;

namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record Field
{
    public int Seq { get; set; }
    public required string Name { get; set; }
    public required Regex CharacterSet { get; set; }
    public int? BitLength { get; set; }
    public string? Compaction { get; set; }
    public string? Compression { get; set; }
    public char PadChar { get; set; }
    public Direction? PadDir { get; set; }
    public Direction? BitPadDir { get; set; }
    public string? DecimalMinimum { get; set; }
    public string? DecimalMaximum { get; set; }
    public int? Length { get; set; }
    public int? GcpOffset { get; set; }
    public string? ValueIfNull { get; set; }
    public string? Encoding { get; set; }
}
