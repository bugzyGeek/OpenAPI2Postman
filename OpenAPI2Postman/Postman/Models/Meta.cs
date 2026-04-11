using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class Meta
{
    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; set; }
}
