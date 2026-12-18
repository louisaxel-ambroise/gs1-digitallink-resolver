namespace DigitalLinkToolkit.Translation.Model.EPCs;

public sealed record TableF(List<AIRow> AIs)
{
    public AIRow Find(string ai) => AIs.Single(row => row.AI == ai);
}
