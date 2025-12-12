using IIM.Shared.Models;

namespace ChatUI.Shared.Services
{
    public interface IFoundryModelPreloader
    {
        Task PreloadModels(string tier);
    }

    public class StubFoundryModelPreloader : IFoundryModelPreloader
    {
        public Task PreloadModels(string tier)
        {
            return Task.CompletedTask;
            // No-op implementation for environments where preloading is not applicable.
        }
	}
}