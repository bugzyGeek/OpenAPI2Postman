using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class RenameCollectionResponse
{
    [JsonPropertyName("collection")]
    public Collection? Collection { get; set; }
}
