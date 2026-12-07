namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed class TableK(List<AILength> ais)
{
    public AILength Find(string ai) => ais.Single(row => row.Prefix == ai);
}
