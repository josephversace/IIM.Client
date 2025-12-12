using System;
using System.Collections.Generic;
using System.Text;
using ChatUI.Shared.Services;


namespace ChatUI.Services
{

	public static class PrerequisiteFactory
	{
		public static IPrerequisiteService Create()
		{
			if (OperatingSystem.IsBrowser())
				return new StubPrerequisiteService();

			if (OperatingSystem.IsWindows())
				return new WindowsPrerequisiteService();

			if (OperatingSystem.IsMacOS())
				return new MacPrerequisiteService();

			// You can add a future LinuxProvisioner here later
			throw new PlatformNotSupportedException("Unsupported platform");
		}
	}


}


