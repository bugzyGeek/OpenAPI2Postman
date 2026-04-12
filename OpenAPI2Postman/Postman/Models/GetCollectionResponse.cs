using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class GetCollectionResponse
{
    [JsonPropertyName("collection")]
    public FullCollection? Collection { get; set; }
}

internal class FullCollection
{
    [JsonPropertyName("info")]
    public CollectionInfoDetails? Info { get; set; }

    [JsonPropertyName("item")]
    public List<object>? Item { get; set; }

    [JsonPropertyName("variable")]
    public List<object>? Variable { get; set; }
}

internal class CollectionInfoDetails
{
    [JsonPropertyName("_postman_id")]
    public string? PostmanId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("schema")]
    public string? Schema { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}
