using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class ImportOpenApiResponse
{
    [JsonPropertyName("collections")]
    public List<ImportedCollection>? Collections { get; set; }
}

internal class ImportedCollection
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("uid")]
    public string? Uid { get; set; }
}
