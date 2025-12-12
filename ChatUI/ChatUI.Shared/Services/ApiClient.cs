using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using IIM.Shared.Dtos;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;
using IIM.Shared.Models.Core;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using static System.Net.WebRequestMethods;

namespace ChatUI.Shared.Services
{
	/// <summary>
	/// Concrete implementation of the API client for the desktop application.
	/// Handles HTTP communication and JSON serialization/deserialization.
	/// </summary>
	public class ApiClient
	{

		private readonly HttpClient _httpClient;

		public ApiClient(HttpClient httpClient)
		{
			_httpClient = httpClient;
		}

		public async Task<Workspace?> CreateWorkspaceAsync(CreateWorkspaceRequest req, CancellationToken ct = default)
		{
			var response = await _httpClient.PostAsJsonAsync("api/workspaces", req, ct);
			response.EnsureSuccessStatusCode();
			return await response.Content.ReadFromJsonAsync<Workspace>();
		}

		public async Task DeleteWorkspaceAsync(Guid workspaceId, CancellationToken ct = default)
		{
			var response = await _httpClient.DeleteAsync($"api/workspaces/{workspaceId}", ct);
			response.EnsureSuccessStatusCode();
		}


		public async Task<List<Workspace>> GetWorkspacesAsync(CancellationToken ct)
		{
			// Assuming an endpoint like GET /api/workspaces
			//Todo replace this with proper get mechanism
			try
			{
				return await _httpClient.GetFromJsonAsync<List<Workspace>>("api/workspaces");
			}
			catch
			{

			}

			return new List<Workspace>();
		}

		public async Task<Workspace> GetWorkspaceAsync(Guid workspaceId, CancellationToken ct)
		{
			// Assuming an endpoint like GET /api/workspaces/{id}
			return await _httpClient.GetFromJsonAsync<Workspace>($"api/workspaces/{workspaceId}");
		}

		public async Task<List<Workspace>> GetRecentWorkspacesAsync(int count = 10, CancellationToken ct = default)
		{
			return await _httpClient.GetFromJsonAsync<List<Workspace>>(
				$"api/workspaces/recent?count={count}", ct
			) ?? new List<Workspace>();
		}

		public async Task<bool> LinkFileToWorkspaceAsync(Guid workspaceId, Guid fileId, CancellationToken ct = default)
		{
			var resp = await _httpClient.PostAsync(
				$"api/workspaces/{workspaceId}/files/{fileId}",
				JsonContent.Create(new { }),
				ct
			);

			return resp.IsSuccessStatusCode;
		}


		public async Task<List<TimelineEvent>> GetWorkspaceTimelineAsync(Guid workspaceId, CancellationToken ct = default)
		{
			return await _httpClient.GetFromJsonAsync<List<TimelineEvent>>(
				$"api/workspaces/{workspaceId}/timeline", ct
			) ?? new List<TimelineEvent>();
		}


		public async Task<List<Workspace>> SearchWorkspaceAsync(string searchterm, CancellationToken ct)
		{
			// Assuming an endpoint like GET /api/workspaces/{id}
			return await _httpClient.GetFromJsonAsync<List<Workspace>>($"api/workspaces/search/{searchterm}");
		}

		public async Task<bool> UpdateWorkspaceAsync(Guid workspaceId, UpdateWorkspaceRequest request, CancellationToken ct = default)
		{
			var response = await _httpClient.PutAsJsonAsync($"api/workspaces/{workspaceId}", request, ct);
			return response.IsSuccessStatusCode;
		}


		public async Task<List<VirtualFile>> GetFilesAsync(Guid workspaceId, CancellationToken ct)
		{
			// Assuming an endpoint like GET /api/workspaces/{id}/files
			return await _httpClient.GetFromJsonAsync<List<VirtualFile>>($"api/workspaces/{workspaceId}/files");
		}

		//Workspace Artifacts//
		public async Task<List<WorkspaceArtifact>> GetWorkspaceArtifactsAsync(Guid workspaceId)
		{
			return await _httpClient.GetFromJsonAsync<List<WorkspaceArtifact>>(
				$"api/workspaces/{workspaceId}/artifacts")
				?? new();
		}

		public async Task<WorkspaceArtifact?> GetArtifactAsync(Guid workspaceId, Guid artifactId)
		{
			return await _httpClient.GetFromJsonAsync<WorkspaceArtifact>(
				$"api/workspaces/{workspaceId}/artifacts/{artifactId}");
		}

		public async Task<WorkspaceArtifact> CreateArtifactAsync(Guid workspaceId, CreateArtifactDto dto)
		{
			var res = await _httpClient.PostAsJsonAsync(
				$"api/workspaces/{workspaceId}/artifacts", dto);

			res.EnsureSuccessStatusCode();
			return await res.Content.ReadFromJsonAsync<WorkspaceArtifact>();
		}

		public async Task<WorkspaceArtifact> UpdateArtifactAsync(Guid workspaceId, Guid artifactId, UpdateArtifactDto dto)
		{
			var res = await _httpClient.PutAsJsonAsync(
				$"api/workspaces/{workspaceId}/artifacts/{artifactId}", dto);

			res.EnsureSuccessStatusCode();
			return await res.Content.ReadFromJsonAsync<WorkspaceArtifact>();
		}

		public async Task DeleteArtifactAsync(Guid workspaceId, Guid artifactId)
		{
			await _httpClient.DeleteAsync($"api/workspaces/{workspaceId}/artifacts/{artifactId}");
		}




		public async Task<VirtualFile> GetFileAsync(Guid fileId, CancellationToken ct)
		{
			// Assuming an endpoint like GET /api/files/{id}
			return await _httpClient.GetFromJsonAsync<VirtualFile>($"api/files/{fileId}");
		}

		public async Task<InitiateFileUploadResponse> InitiateFileUploadAsync(Guid workspaceId, string fileName, string path, long fileSize, string fileHash, CancellationToken ct)
		{
			var request = new
			{
				WorkspaceId = workspaceId,
				FileName = fileName,
				Path = path,
				FileSize = fileSize,
				FileHash = fileHash,
				CancellationToken = ct
			};

			// Assuming an endpoint like POST /api/files/initiate-upload
			var response = await _httpClient.PostAsJsonAsync("api/files/initiate-upload", request);
			response.EnsureSuccessStatusCode();

			var result = await response.Content.ReadFromJsonAsync<InitiateFileUploadResponse>();
			return result;
		}

		public Task<VirtualFile?> ConfirmFileUploadAsync(string transactionId, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}


		//User search
		public async Task<List<ApplicationUser>> SearchUsersAsync(string query, CancellationToken ct = default)
		{
			if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
				return new List<ApplicationUser>();

			try
			{
				var url = $"api/users/search?query={Uri.EscapeDataString(query)}";
				var result = await _httpClient.GetFromJsonAsync<List<ApplicationUser>>(url, ct);

				return result ?? new List<ApplicationUser>();
			}
			catch
			{
				return new List<ApplicationUser>();
			}
		}




		// A helper DTO for deserializing the response from the initiate upload endpoint.
		public class UploadInitiationResponse
		{
			public string UploadUrl { get; set; }
			public Guid FileId { get; set; }
		}
	}
}
