using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class CreateCollectionRequest
{
    [JsonPropertyName("collection")]
    public object? Collection { get; set; }
}
