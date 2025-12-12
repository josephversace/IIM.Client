using System;
using System.Threading;
using System.Threading.Tasks;
using ChatUI.Shared.Services;
using IIM.Shared.Models;

namespace ChatUI.Shared.States
{
	public class WorkspaceEventBus
	{
	

		public WorkspaceEventBus()
		{
		
		}

		// ============================================================
		// WORKSPACE CONTEXT (SOURCE OF TRUTH)
		// ============================================================

		public Guid WorkspaceId { get; private set; }
		public Workspace? CurrentWorkspace { get; private set; }

	

		public event Action<string>? ViewModeChanged;

		public void PublishViewMode(string mode)
		{
			ViewModeChanged?.Invoke(mode);
		}



		/// <summary>
		/// Broadcast when workspace changes OR refreshes.
		/// Components must subscribe to update UI.
		/// </summary>
		public event Action? WorkspaceChanged;

		/// <summary>
		/// Select and broadcast a new workspace.
		/// </summary>
		public void SetWorkspace(Workspace ws)
		{
			CurrentWorkspace = ws;
			WorkspaceId = ws.Id;

			WorkspaceChanged?.Invoke();
			_ = PublishWorkspaceOpened(ws);
		}

		/// <summary>
		/// Clear and broadcast workspace closed event.
		/// </summary>
		public void ClearWorkspace()
		{
			CurrentWorkspace = null;
			WorkspaceId = Guid.Empty;

			WorkspaceChanged?.Invoke();
			_ = PublishWorkspaceClosed();
		}

		private void NotifyWorkspaceChanged() => WorkspaceChanged?.Invoke();

		// ============================================================
		// WORKSPACE EVENTS (CRUD + OPEN/CLOSE)
		// ============================================================

		public event Func<Workspace, Task>? WorkspaceCreated;
		public event Func<Workspace, Task>? WorkspaceUpdated;
		public event Func<Guid, Task>? WorkspaceDeleted;

		public event Func<Workspace, Task>? WorkspaceOpened;
		public event Func<Task>? WorkspaceClosed;

		public async Task PublishWorkspaceCreated(Workspace ws)
		{
			if (WorkspaceCreated != null)
				await WorkspaceCreated.Invoke(ws);
		}

		public async Task PublishWorkspaceUpdated(Workspace ws)
		{
			if (WorkspaceUpdated != null)
				await WorkspaceUpdated.Invoke(ws);
		}

		public async Task PublishWorkspaceDeleted(Guid id)
		{
			if (WorkspaceDeleted != null)
				await WorkspaceDeleted.Invoke(id);
		}

		public async Task PublishWorkspaceOpened(Workspace ws)
		{
			if (WorkspaceOpened != null)
				await WorkspaceOpened.Invoke(ws);
		}

		public async Task PublishWorkspaceClosed()
		{
			if (WorkspaceClosed != null)
				await WorkspaceClosed.Invoke();
		}

		// ============================================================
		// ARTIFACT EVENTS
		// ============================================================

		public event Func<WorkspaceArtifact, Task>? ArtifactCreated;
		public event Func<WorkspaceArtifact, Task>? ArtifactUpdated;
		public event Func<Guid, Task>? ArtifactDeleted;

		public async Task PublishArtifactCreated(WorkspaceArtifact artifact)
		{
			if (ArtifactCreated != null)
				await ArtifactCreated.Invoke(artifact);
		}

		public async Task PublishArtifactUpdated(WorkspaceArtifact artifact)
		{
			if (ArtifactUpdated != null)
				await ArtifactUpdated.Invoke(artifact);
		}

		public async Task PublishArtifactDeleted(Guid artifactId)
		{
			if (ArtifactDeleted != null)
				await ArtifactDeleted.Invoke(artifactId);
		}

	
	}
}
