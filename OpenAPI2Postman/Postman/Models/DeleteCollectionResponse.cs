using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class DeleteCollectionResponse
{
    [JsonPropertyName("collection")]
    public DeletedCollection? Collection { get; set; }
}

internal class DeletedCollection
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("uid")]
    public string? Uid { get; set; }
}
