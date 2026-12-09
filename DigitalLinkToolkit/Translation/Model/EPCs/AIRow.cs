namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record AIRow
{
    public required string AI { get; set; }
    public required List<RowComponent> Components { get; set; }
}
