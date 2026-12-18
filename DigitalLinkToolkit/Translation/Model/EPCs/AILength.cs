namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record AILength
{
    public required string Prefix { get; set; }
    public required int Length { get; set; }
    public required int AdditionalBitsToRead { get; set; }
}
