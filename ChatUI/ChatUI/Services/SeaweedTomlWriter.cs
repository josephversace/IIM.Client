using System.IO;
using System.Text;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;

namespace ChatUI.Services;

public class SeaweedTomlWriter : ISeaweedTomlWriter
{
	public void WriteAll(InstallContext ctx)
	{
		var baseDir = Path.Combine(ctx.InstallRoot, "seaweed");
		Directory.CreateDirectory(baseDir);

		WriteMasterToml(Path.Combine(baseDir, "master.toml"));
		WriteSecurityToml(Path.Combine(baseDir, "security.global.toml"), ctx);
		WriteCredentialToml(Path.Combine(baseDir, "credential.toml"), ctx);
		WriteFilerToml(Path.Combine(baseDir, "filer.toml"));

		var volumeDir = Path.Combine(baseDir, "volumes");
		Directory.CreateDirectory(volumeDir);

		WriteVolumeTierTomls(volumeDir, ctx);
	}

	// -----------------------------------------------------------------------
	// MASTER
	// -----------------------------------------------------------------------
	private void WriteMasterToml(string path)
	{
		var sb = new StringBuilder();

		sb.AppendLine("[master]");
		sb.AppendLine("port = 9333");
		sb.AppendLine("default_replication = \"000\"");
		sb.AppendLine("volume_growth_count = 1");
		sb.AppendLine("garbage_threshold = 0.3");
		sb.AppendLine();

		sb.AppendLine("[master.maintenance]");
		sb.AppendLine("scripts = \"\"\"");
		sb.AppendLine("lock");
		sb.AppendLine("ec.encode -fullPercent=95 -quietFor=1h");
		sb.AppendLine("ec.rebuild -apply");
		sb.AppendLine("volume.deleteEmpty -quietFor=24h -apply");
		sb.AppendLine("volume.balance -apply");
		sb.AppendLine("unlock");
		sb.AppendLine("\"\"\"");
		sb.AppendLine("sleep_minutes = 17");
		sb.AppendLine();

		sb.AppendLine("[master.sequencer]");
		sb.AppendLine("type = \"raft\"");
		sb.AppendLine("sequencer_snowflake_id = 0");
		sb.AppendLine();

		File.WriteAllText(path, sb.ToString());
	}

	// -----------------------------------------------------------------------
	// SECURITY
	// -----------------------------------------------------------------------
	private void WriteSecurityToml(string path, InstallContext ctx)
	{
		SecretsModel s = ctx.Secrets;
		var sb = new StringBuilder();

		sb.AppendLine("[security.jwt.signing]");
		sb.AppendLine($"key = \"{s.Seaweed.JwtSigningKey}\"");
		sb.AppendLine("expires_after_seconds = 10");
		sb.AppendLine();

		sb.AppendLine("[security.jwt.signing.read]");
		sb.AppendLine($"key = \"{s.Seaweed.JwtSigningReadKey}\"");
		sb.AppendLine("expires_after_seconds = 10");
		sb.AppendLine();

		sb.AppendLine("[filer.expose_directory_metadata]");
		sb.AppendLine("enabled = true");
		sb.AppendLine();

		File.WriteAllText(path, sb.ToString());
	}

	// -----------------------------------------------------------------------
	// CREDENTIALS
	// -----------------------------------------------------------------------
	private void WriteCredentialToml(string path, InstallContext ctx)
	{
		SecretsModel s = ctx.Secrets;
		var sb = new StringBuilder();

		sb.AppendLine("[credential]");
		sb.AppendLine();

		sb.AppendLine("[credential.filer_etc]");
		sb.AppendLine("enabled = true");
		sb.AppendLine();

		sb.AppendLine("[credential.postgres]");
		sb.AppendLine("enabled = false");
		sb.AppendLine();

		sb.AppendLine("[credential.memory]");
		sb.AppendLine("enabled = false");
		sb.AppendLine();

		sb.AppendLine("[credential.s3]");
		sb.AppendLine($"access_key = \"{s.Seaweed.S3AccessKey}\"");
		sb.AppendLine($"secret_key = \"{s.Seaweed.S3SecretKey}\"");
		sb.AppendLine();

		File.WriteAllText(path, sb.ToString());
	}

	// -----------------------------------------------------------------------
	// FILER
	// -----------------------------------------------------------------------
	private void WriteFilerToml(string path)
	{
		var sb = new StringBuilder();

		sb.AppendLine("[filer]");
		sb.AppendLine("port = 8888");
		sb.AppendLine();

		sb.AppendLine("[filer.options]");
		sb.AppendLine("recursive_delete = false");
		sb.AppendLine();

		sb.AppendLine("[leveldb2]");
		sb.AppendLine("enabled = true");
		sb.AppendLine("dir = \"./filerldb2\"");
		sb.AppendLine();

		File.WriteAllText(path, sb.ToString());
	}

	// -----------------------------------------------------------------------
	// VOLUME TIERS
	// -----------------------------------------------------------------------
	private void WriteVolumeTierTomls(string volumeRoot, InstallContext ctx)
	{
		SecretsModel s = ctx.Secrets;

		foreach (var level in ctx.Storage.Levels)
		{
			var safe = level.Name.ToLowerInvariant();
			var file = Path.Combine(volumeRoot, $"{safe}.toml");

			var sb = new StringBuilder();

			sb.AppendLine("[weedfs]");
			sb.AppendLine("dataCenter = \"dc1\"");
			sb.AppendLine($"rack = \"{safe}\"");
			sb.AppendLine();

			sb.AppendLine("[volume]");
			sb.AppendLine("max = 0");
			sb.AppendLine("volume_growth_count = 1");
			sb.AppendLine($"replication = \"{ToSeaweedReplication(level.Replication)}\"");
			sb.AppendLine();

			sb.AppendLine("[volume.heartbeat]");
			sb.AppendLine("interval = \"5s\"");
			sb.AppendLine();

			sb.AppendLine("[encryption]");
			sb.AppendLine($"enabled = {level.Encrypted.ToString().ToLowerInvariant()}");
			sb.AppendLine("cipher = \"aes-256-gcm\"");
			sb.AppendLine($"key = \"{s.Seaweed.EncryptionKey}\"");
			sb.AppendLine();

			File.WriteAllText(file, sb.ToString());
		}
	}

	private string ToSeaweedReplication(int count)
	{
		return count switch
		{
			1 => "000",
			2 => "010",
			3 => "100",
			_ => "000"
		};
	}
}
