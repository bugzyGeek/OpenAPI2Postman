using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class RenameCollectionRequest
{
    [JsonPropertyName("collection")]
    public CollectionInfo? Collection { get; set; }
}

internal class CollectionInfo
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}
