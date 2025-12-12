using System;
using System.Collections.Generic;
using System.Text;
using IIM.Shared.Models;

namespace ChatUI.Shared.Services
{

	public interface IPrerequisiteService
	{
	
		Task InstallWsl2Async(SystemCheckResult check, IProgress<string> progress, CancellationToken ct);

		Task InstallContainerRuntimeAsync(SystemCheckResult check, IProgress<string> progress, CancellationToken ct);

		Task InstallFoundryAsync(SystemCheckResult check, IProgress<string> progress, CancellationToken ct);
	}

	


	public class StubPrerequisiteService : IPrerequisiteService
	{
	
     
        public Task InstallWsl2Async(SystemCheckResult check, IProgress<string> progress, CancellationToken ct)
        {
			Console.WriteLine("WSL2 installation not available in browser.");
			return Task.CompletedTask;
		}

        public Task InstallContainerRuntimeAsync(SystemCheckResult check, IProgress<string> progress, CancellationToken ct)
        {
			Console.WriteLine("Container installation not available in browser.");
			return Task.CompletedTask;
		}

        public Task InstallFoundryAsync(SystemCheckResult check, IProgress<string> progress, CancellationToken ct)
        {
			Console.WriteLine("Foundry installation not available in browser.");
			return Task.CompletedTask;
		}
    }
}





