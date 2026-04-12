namespace OpenAPI2Postman;

internal static class PostmanConstants
{
    internal const string PostmanApiBaseUrl = "https://api.getpostman.com";
    internal const string TransformerApiBaseUrl = "https://api.postman.com";
    internal const string CacheFileName = "swagger-cache.json";

    internal static string CacheFileNameById(string? workspaceId) => $"{workspaceId?.Replace("-","") ?? string.Empty}{CacheFileName}";
}
