using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenAPI2Postman;

internal class SwaggerCache
{
    private static readonly JsonSerializerOptions s_jsonOptions = new() { WriteIndented = true };

    [JsonPropertyName("swaggerJson")]
    public string SwaggerJson { get; set; } = string.Empty;

    [JsonPropertyName("swaggerHash")]
    public string SwaggerHash { get; set; } = string.Empty;

    [JsonPropertyName("workspaceId")]
    public string? WorkspaceId { get; set; }

    [JsonPropertyName("collectionId")]
    public string? CollectionId { get; set; }

    [JsonPropertyName("collectionName")]
    public string? CollectionName { get; set; }

    public static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(bytes);
    }

    public static SwaggerCache? Load(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        try
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<SwaggerCache>(json);
        }
        catch
        {
            return null;
        }
    }

    public void Save(string filePath)
    {
        var json = JsonSerializer.Serialize(this, s_jsonOptions);
        File.WriteAllText(filePath, json);
    }
}
