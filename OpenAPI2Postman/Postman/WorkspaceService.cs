using System.Text;
using System.Text.Json;
using OpenAPI2Postman.Postman.Models;

namespace OpenAPI2Postman.Postman;

internal static class WorkspaceService
{
    /// <summary>
    /// Finds a workspace by name with pagination support
    /// </summary>
    /// <param name="name">The workspace name to search for</param>
    /// <param name="apiKey">Postman API key</param>
    /// <param name="cursor">Optional cursor for pagination</param>
    /// <returns>The matching workspace or null if not found</returns>
    internal static async Task<Workspace?> GetWorkspaceByName(string name, string apiKey, string? cursor = null)
    {
        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);

        var url = "/workspaces?limit=100";
        if (!string.IsNullOrEmpty(cursor))
        {
            url += $"&cursor={cursor}";
        }

        var response = await httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to retrieve workspaces: {response.StatusCode} - {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var workspacesResponse = JsonSerializer.Deserialize<WorkspacesResponse>(responseContent);

        if (workspacesResponse?.Workspaces != null)
        {
            // Search for workspace with matching name
            var matchingWorkspace = workspacesResponse.Workspaces
                .FirstOrDefault(w => w.Name == name);

            if (matchingWorkspace != null)
            {
                return matchingWorkspace;
            }
        }

        // Check if there's a next page
        if (!string.IsNullOrEmpty(workspacesResponse?.Meta?.NextCursor))
        {
            // Recursively call with next cursor
            return await GetWorkspaceByName(name, apiKey, workspacesResponse.Meta.NextCursor);
        }

        // Not found
        return null;
    }

    /// <summary>
    /// Creates a new workspace
    /// </summary>
    /// <param name="name">The workspace name</param>
    /// <param name="apiKey">Postman API key</param>
    /// <param name="type">Workspace type (personal or team)</param>
    /// <param name="description">Optional workspace description</param>
    /// <param name="about">Optional workspace summary</param>
    /// <param name="teamId">Optional team ID for team workspaces</param>
    /// <returns>The created workspace response</returns>
    internal static async Task<CreateWorkspaceResponse> CreateWorkspace(
        string name,
        string apiKey,
        string type = "personal",
        string? description = null,
        string? about = null,
        string? teamId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Workspace name cannot be null or empty", nameof(name));

        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);

        var request = new CreateWorkspaceRequest
        {
            Workspace = new WorkspaceData
            {
                Name = name,
                Type = type,
                Description = description,
                About = about,
                TeamId = teamId
            }
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            Encoding.UTF8,
            "application/json"
        );

        var response = await httpClient.PostAsync("/workspaces", content);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to create workspace: {response.StatusCode} - {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var createResponse = JsonSerializer.Deserialize<CreateWorkspaceResponse>(responseContent);

        if (createResponse?.Workspace == null)
        {
            throw new InvalidOperationException("Failed to deserialize create workspace response");
        }

        return createResponse;
    }

    /// <summary>
    /// Gets a workspace by name with duplicate detection and validation
    /// </summary>
    /// <param name="workspaceName">Workspace name (must be unique)</param>
    /// <param name="apiKey">Postman API key</param>
    /// <returns>The unique workspace matching the name</returns>
    /// <exception cref="InvalidOperationException">Thrown when multiple workspaces with the same name exist or no workspace found</exception>
    internal static async Task<Workspace> GetWorkspaceByNameWithValidation(string workspaceName, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(workspaceName))
            throw new ArgumentException("Workspace name cannot be null or empty", nameof(workspaceName));

        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);
        var response = await httpClient.GetAsync("/workspaces");

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to retrieve workspaces: {response.StatusCode} - {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var workspacesResponse = JsonSerializer.Deserialize<WorkspacesResponse>(responseContent);

        if (workspacesResponse?.Workspaces == null)
        {
            throw new InvalidOperationException("Failed to retrieve workspaces list");
        }

        var matchingWorkspaces = workspacesResponse.Workspaces
            .Where(w => w.Name == workspaceName)
            .ToList();

        if (matchingWorkspaces.Count == 0)
        {
            throw new InvalidOperationException(
                $"No workspace found with name '{workspaceName}'. Please create the workspace first or use a workspace ID.");
        }

        if (matchingWorkspaces.Count > 1)
        {
            var workspaceIds = string.Join(", ", matchingWorkspaces.Select(w => w.Id));
            throw new InvalidOperationException(
                $"Multiple workspaces found with name '{workspaceName}' (IDs: {workspaceIds}). " +
                $"Please use a unique workspace name or use the workspace ID method instead.");
        }

        return matchingWorkspaces[0];
    }

    /// <summary>
    /// Validates that a workspace ID exists
    /// </summary>
    /// <param name="workspaceId">Workspace ID to validate</param>
    /// <param name="apiKey">Postman API key</param>
    /// <exception cref="InvalidOperationException">Thrown when the workspace ID is not valid</exception>
    internal static async Task ValidateWorkspaceId(string workspaceId, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(workspaceId))
            throw new ArgumentException("Workspace ID cannot be null or empty", nameof(workspaceId));

        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);
        var response = await httpClient.GetAsync($"/workspaces/{workspaceId}");

        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                throw new InvalidOperationException(
                    $"Workspace with ID '{workspaceId}' not found. Please verify the workspace ID is correct.");
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Failed to validate workspace: {response.StatusCode} - {errorContent}");
        }
    }
}
