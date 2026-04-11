using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class CreateCollectionResponse
{
    [JsonPropertyName("collection")]
    public Collection? Collection { get; set; }
}
