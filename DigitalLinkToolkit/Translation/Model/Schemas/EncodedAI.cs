using System.Text.Json.Serialization;

namespace DigitalLinkToolkit.Translation.Model.Schemas;

public sealed record EncodedAI
{
    [JsonPropertyName("seq")]
    public required int Seq { get; set; }
    [JsonPropertyName("name")]
    public required string Name { get; set; }
    [JsonPropertyName("ai")]
    public required string AI { get; set; }  
}
