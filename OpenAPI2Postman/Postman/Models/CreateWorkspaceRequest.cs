using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class CreateWorkspaceRequest
{
    [JsonPropertyName("workspace")]
    public WorkspaceData? Workspace { get; set; }
}

internal class WorkspaceData
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "personal";

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("about")]
    public string? About { get; set; }

    [JsonPropertyName("teamId")]
    public string? TeamId { get; set; }
}
