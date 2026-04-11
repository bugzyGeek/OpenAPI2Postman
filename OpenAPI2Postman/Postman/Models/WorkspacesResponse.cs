using System.Text.Json.Serialization;

namespace OpenAPI2Postman.Postman.Models;

internal class WorkspacesResponse
{
    [JsonPropertyName("workspaces")]
    public List<Workspace>? Workspaces { get; set; }

    [JsonPropertyName("meta")]
    public Meta? Meta { get; set; }
}
