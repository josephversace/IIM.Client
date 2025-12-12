using System.Security.Cryptography;
using System.Text.Json;
using System.IO;
using IIM.Shared.Models;

namespace ChatUI.Shared.Services;

public class SecretsService
{
	private readonly string _path;

	public SecretsService()
	{
		var installRoot = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
			".iim");
		_path = Path.Combine(installRoot, "keys", "secrets.json");
		Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
	}

	public SecretsModel LoadOrCreate()
	{
		if (File.Exists(_path))
		{
			var json = File.ReadAllText(_path);
			return JsonSerializer.Deserialize<SecretsModel>(json)!;
		}

		var secrets = Generate();
		Save(secrets);
		return secrets;
	}

	public void Save(SecretsModel secrets)
	{
		var json = JsonSerializer.Serialize(secrets, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		File.WriteAllText(_path, json);
	}

	public  SecretsModel Generate()
	{
		return new SecretsModel
		{
			SetupToken = Guid.NewGuid().ToString("N"),
			JwtKey = GenerateSecureString(64),
			DbPassword = "wl4foMrGIgFeVknIggMWQcN5DwU2sVlP",    //Todo GenerateSecureString(32),
			Neo4jPassword = GenerateSecureString(32),
			Seaweed = new SeaweedSecrets
			{
				S3AccessKey = $"ak-{GenerateSecureString(12).ToLowerInvariant()}",
				S3SecretKey = GenerateSecureString(40),
				JwtSigningKey = GenerateSecureString(32),
				JwtSigningReadKey = GenerateSecureString(32),
				EncryptionKey = GenerateSecureString(32)
			}
		}; //
	}

	private  string GenerateSecureString(int length)
	{
		const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
		using var rng = RandomNumberGenerator.Create();
		var bytes = new byte[length];
		rng.GetBytes(bytes);
		return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
	}
}