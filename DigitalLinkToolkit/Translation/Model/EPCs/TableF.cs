namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed class TableF(List<AIRow> ais)
{
    public AIRow Find(string ai) => ais.Single(row => row.AI == ai);
}
