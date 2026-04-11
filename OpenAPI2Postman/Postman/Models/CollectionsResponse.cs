using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class CollectionsResponse
{
    [JsonPropertyName("collections")]
    public List<Collection>? Collections { get; set; }
}
