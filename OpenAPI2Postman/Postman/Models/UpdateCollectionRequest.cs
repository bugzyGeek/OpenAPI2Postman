using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class UpdateCollectionRequest
{
    [JsonPropertyName("collection")]
    public FullCollection? Collection { get; set; }
}
