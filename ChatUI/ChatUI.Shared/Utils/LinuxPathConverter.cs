using System;
using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;


namespace ChatUI.Shared.Utils
{

	public static class PathConverter
	{
		/// <summary>
		/// Converts a Windows path (e.g. C:\Users\Joe\Data)
		/// to WSL2 format (/mnt/c/Users/Joe/Data).
		/// Only converts when running on Windows.
		/// Returns input unchanged on macOS/Linux.
		/// </summary>
		public static string ToWslPath(string input)
		{
			if (string.IsNullOrWhiteSpace(input))
				return input;

			// Only convert on Windows
			if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
				return input;

			// Already looks like WSL
			if (input.StartsWith("/mnt/", StringComparison.OrdinalIgnoreCase))
				return input;

			// Normalize slashes
			string path = input.Replace("\\", "/");

			// Handle drive letter: C:/Users/... → /mnt/c/Users/...
			if (path.Length >= 2 && path[1] == ':' && char.IsLetter(path[0]))
			{
				string driveLetter = char.ToLower(path[0]).ToString();
				string rest = path.Substring(2);  // skip "C:"
				if (rest.StartsWith("/"))
					rest = rest.Substring(1); // remove leading slash

				return $"/mnt/{driveLetter}/{rest}";
			}

			// UNC path: \\server\share → leave untouched or handle differently
			if (path.StartsWith("//"))
				return path; // or convert with smb mount logic

			return path;
		}
	}
}