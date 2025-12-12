using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace ChatUI.Extensions
{
	
	public static class DirectoryExtensions
	{
		/// <summary>
		/// Recursively copies a directory and all its contents to a new location.
		/// </summary>
		/// <param name="sourceDir">The path of the source directory.</param>
		/// <param name="destinationDir">The path of the destination directory.</param>
		/// <param name="overwriteFiles">True to overwrite existing files; otherwise, false.</param>
		public static void CopyDirectoryRecursive(
			string sourceDir,
			string destinationDir,
			bool overwriteFiles)
		{
			var sourceInfo = new DirectoryInfo(sourceDir);
			var destinationInfo = new DirectoryInfo(destinationDir);

			// Ensure the source directory exists
			if (!sourceInfo.Exists)
			{
				throw new DirectoryNotFoundException(
					$"Source directory not found: {sourceDir}");
			}

			// Create the destination directory if it doesn't exist
			destinationInfo.Create();

			// Copy all files
			foreach (FileInfo file in sourceInfo.GetFiles())
			{
				string destFilePath = Path.Combine(destinationDir, file.Name);
				file.CopyTo(destFilePath, overwriteFiles);
			}

			// Copy all subdirectories recursively
			foreach (DirectoryInfo subDir in sourceInfo.GetDirectories())
			{
				string destSubDirPath = Path.Combine(destinationDir, subDir.Name);
				// Recursively call the function for the subdirectory
				CopyDirectoryRecursive(subDir.FullName, destSubDirPath, overwriteFiles);
			}
		}
	}
}
