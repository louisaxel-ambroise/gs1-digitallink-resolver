using System.Text.Json.Serialization;

namespace DigitalLinkToolkit.Translation.Model.Schemas;

public sealed record DefinitionFile
{
    [JsonPropertyName("tdt:epcTagDataTranslation")]
    public EpcTagDataTranslation? TagDataTranslation { get; set; }
}
