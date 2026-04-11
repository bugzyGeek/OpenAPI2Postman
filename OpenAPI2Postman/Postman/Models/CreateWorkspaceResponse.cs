using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class CreateWorkspaceResponse
{
    [JsonPropertyName("workspace")]
    public CreatedWorkspace? Workspace { get; set; }
}

internal class CreatedWorkspace
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
