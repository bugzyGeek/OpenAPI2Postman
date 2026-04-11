using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class ImportOpenApiRequest
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "json";

    [JsonPropertyName("input")]
    public object? Input { get; set; }
}
