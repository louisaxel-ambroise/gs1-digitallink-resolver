namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record Scheme
{
    public required string Name { get; set; }
    public string? OptionKey { get; set; }
    public int? TagLength { get; set; }
    public required List<Level> Levels { get; set; }
}
