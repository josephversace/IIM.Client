using System;
using System.Collections.Generic;
using System.Text;
using IIM.Shared.Models;

namespace ChatUI.Shared.Services
{

    public interface IProvisioner
    {
        Task ProvisionAsync(
            InstallContext ctx,
            IProgress<string> progress,
            CancellationToken ct);
    }


    public class StubProvisioner : IProvisioner
    {

        public Task ProvisionAsync(
            InstallContext ctx,
            IProgress<string> progress,
            CancellationToken ct)
        {
            progress.Report("Provisioning is not available in browser environment.");
            return Task.CompletedTask;
        }

    }

}