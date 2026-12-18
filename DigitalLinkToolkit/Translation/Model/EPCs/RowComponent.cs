namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record RowComponent
{
    public required string Format { get; set; }
    public required string SpecSection { get; set; }
    public int FixedLengthChars { get; set; }
    public int FixedLengthBits { get; set; }
    public int EncodingIndicatorBits { get; set; }
    public int LengthIndicatorBits { get; set; }
    public int MaxCharacters { get; set; }
}