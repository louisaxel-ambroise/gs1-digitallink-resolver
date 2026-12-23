namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record Function
{
    public required string Name { get; set; }
    public required string[] Arguments { get; set; }
}
