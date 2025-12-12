using System;
using IIM.Shared.Models;
using IIM.Shared.Models.Core;

namespace ChatUI.Shared.Mappers
{
	public static class ArtifactMapper
	{
		public static CanvasArtifact FromWorkspace(WorkspaceArtifact a)
		{
			return new CanvasArtifact
			{
				Id = a.Id.ToString(),
				Type = a.Type,
				Title = a.Title,
				Summary = a.Summary,
				Content = a.Content,
				CreatedUtc = a.CreatedUtc,
				Tags = a.Tags?.ToList() ?? new()
			};
		}

		public static CanvasArtifact FromFile(VirtualFile f)
		{
			// We only rely on properties we know exist: Id and FileName.
			// If you later add SizeBytes/ContentType/etc to VirtualFile,
			// we can easily enrich this mapping.
			var title = string.IsNullOrWhiteSpace(f.FileName)
				? "File"
				: f.FileName;

			return new CanvasArtifact
			{
				Id = f.Id.ToString(),
				Type = ArtifactType.File,
				Title = title,
				Summary = "Virtual file",
				CreatedUtc = DateTime.UtcNow,
				FileName = f.FileName
			};
		}
	}
}
