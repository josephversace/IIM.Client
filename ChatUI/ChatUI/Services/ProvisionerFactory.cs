using System;
using System.Collections.Generic;
using System.Text;
using ChatUI.Shared.Services;

namespace ChatUI.Services
{

	public static class ProvisionerFactory
	{
		public static IProvisioner Create()
		{
			if (OperatingSystem.IsBrowser())
				return new StubProvisioner();

			if (OperatingSystem.IsWindows())
				return new WindowsProvisioner();

			if (OperatingSystem.IsMacOS())
				return new MacProvisioner();

			// You can add a future LinuxProvisioner here later
			throw new PlatformNotSupportedException("Unsupported platform");
		}
	}


}
