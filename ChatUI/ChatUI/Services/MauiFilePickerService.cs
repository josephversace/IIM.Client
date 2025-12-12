using System;
using System.Collections.Generic;
using System.Text;
using IIM.Shared.Interfaces;
using CommunityToolkit.Maui.Storage;


namespace ChatUI.Services
{

	public class MauiFilePickerService : IFilePickerService
	{
		public async Task<string?> PickFileAsync()
		{
			var result = await FilePicker.PickAsync();
			return result?.FullPath;
		}

		public async Task<string?> PickFolderAsync()
		{
			try
			{
				string userFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
				var result = await FolderPicker.PickAsync(userFolderPath);

				if (result == null)
				{
					return "";
				}
				if (string.IsNullOrEmpty(result?.Folder.Path.ToString()))
					return "";

				return result?.Folder.Path.ToString();
			}
			catch (Exception)
			{
				// Fallback for platforms that require a starting path
			}

			return "";
		}
	}

}
