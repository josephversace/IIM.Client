using System.Text;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;
using Microsoft.Maui.Controls;

namespace ChatUI.Services;

public class DockerComposeBuilder : IDockerComposeBuilder
{
	public string Build(InstallContext ctx)
	{
		var sb = new StringBuilder();

		sb.AppendLine("version: '3.9'");
		sb.AppendLine("services:");

		// ======================================================
		// POSTGRES
		// ======================================================
		sb.AppendLine($@"
  postgres:
    image: postgres:16
    environment:
      POSTGRES_USER: iim_user
      POSTGRES_PASSWORD: {ctx.Secrets.DbPassword}
      POSTGRES_DB: postgres
    ports:
      - '5432:5432'
    volumes:
      - pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ['CMD-SHELL', 'pg_isready -U iim_user']
      interval: 5s
      timeout: 5s
      retries: 5
    restart: unless-stopped
");

		// ======================================================
		// QDRANT
		// ======================================================
		sb.AppendLine(@"
  qdrant:
    image: qdrant/qdrant
    ports:
      - '6333:6333'
      - '6334:6334'
    volumes:
      - qdrant_data:/qdrant/storage
    restart: unless-stopped
");
		// ======================================================
		// Neo4j
		// ======================================================
		sb.AppendLine($@"
  neo4j:
    image: neo4j:community
    environment:
      NEO4J_AUTH: neo4j/{ctx.Secrets.Neo4jPassword}
      NEO4J_ACCEPT_LICENSE_AGREEMENT: yes
      NEO4J_dbms_memory_heap_initial__size: 1g
      NEO4J_dbms_memory_heap_max__size: 2g
      NEO4J_dbms_memory_pagecache_size: 1g
      NEO4J_PLUGINS: '[""apoc""]'
      NEO4J_apoc_import_file_enabled: true
      NEO4J_apoc_export_file_enabled: true
    ports:
      - '7474:7474'
      - '7687:7687'
    volumes:
      - neo4j_data:/data
      - neo4j_logs:/logs
      - neo4j_plugins:/plugins
    restart: unless-stopped
");



		// ======================================================
		// DOCLING
		// ======================================================
		sb.AppendLine($@"
  docling:
    build:
      context: {PathCombineYaml(ctx.InstallRoot, "DoclingService")}
      dockerfile: Dockerfile
    image: iim/docling-service:1.0
    depends_on:
      - postgres
      - redis
      - qdrant
      - seaweed-master
      - seaweed-filer
    ports:
      - '5001:8000'
    volumes:
      - docling_scratch:/app/scratch
      - docling_models:/root/.cache
    restart: unless-stopped
");



		// ======================================================
		// REDIS
		// ======================================================
		sb.AppendLine(@"
  redis:
    image: redis:7
    ports:
      - '6379:6379'
    restart: unless-stopped
");

		// ======================================================
		// SEAWEEDFS MASTER
		// ======================================================
		string seaweedConfigBase = PathCombineYaml(ctx.InstallRoot, "seaweed");

		sb.AppendLine($@"
  seaweed-master:
    image: chrislusf/seaweedfs:latest
    command: 'master -ip=seaweed-master -port=9333'
    ports:
      - '9333:9333'
    volumes:
      - '{seaweedConfigBase}/master.toml:/etc/seaweedfs/master.toml'
      - '{seaweedConfigBase}/security.global.toml:/etc/seaweedfs/security.toml'
      - seaweed_master_data:/data
    restart: unless-stopped
");

		// ======================================================
		// SEAWEEDFS FILER
		// ======================================================
		sb.AppendLine($@"
  seaweed-filer:
    image: chrislusf/seaweedfs:latest
    command: 'filer -master=seaweed-master:9333 -ip=seaweed-filer -port=8888'
    ports:
      - '8888:8888'
    depends_on:
      - seaweed-master
    volumes:
      - '{seaweedConfigBase}/filer.toml:/etc/seaweedfs/filer.toml'
      - '{seaweedConfigBase}/security.global.toml:/etc/seaweedfs/security.toml'
      - '{seaweedConfigBase}/credential.toml:/etc/seaweedfs/credential.toml'
      - seaweed_filer_data:/data
    restart: unless-stopped
");

		// ======================================================
		// SEAWEEDFS VOLUME SERVERS
		// ======================================================
		sb.AppendLine("  # --- VOLUME SERVERS PER STORAGE LEVEL ---");

		int idx = 1;
		foreach (var level in ctx.Storage.Levels)
		{
			string safe = level.Name.ToLower().Replace(" ", "-");
			string volToml = PathCombineYaml(ctx.InstallRoot, "seaweed/volumes", $"{safe}.toml");

			sb.AppendLine($@"
  seaweed-volume-{safe}:
    image: chrislusf/seaweedfs:latest
    command: 'volume -mserver=seaweed-master:9333 -port={8080 + idx} -dir=/data/{safe}'
    depends_on:
      - seaweed-master
    volumes:
      - {safe}_vol:/data/{safe}
      - '{volToml}:/etc/seaweedfs/volume.toml'
      - '{seaweedConfigBase}/security.global.toml:/etc/seaweedfs/security.toml'
    ports:
      - '{8080 + idx}:{8080 + idx}'
    restart: unless-stopped
");
			idx++;
		}

		// ======================================================
		// VOLUMES
		// ======================================================
		sb.AppendLine("volumes:");
		sb.AppendLine("  pgdata:");
		sb.AppendLine("  qdrant_data:");
		sb.AppendLine("  neo4j_data:");
		sb.AppendLine("  neo4j_logs:");
		sb.AppendLine("  neo4j_plugins:");
		sb.AppendLine("  seaweed_master_data:");
		sb.AppendLine("  seaweed_filer_data:");
		sb.AppendLine("  docling_scratch:");
		sb.AppendLine("  docling_models:");

		foreach (var level in ctx.Storage.Levels)
		{
			string safe = level.Name.ToLower().Replace(" ", "-");
			sb.AppendLine($"  {safe}_vol:");
		}

		// ======================================================
		// NETWORKS
		// ======================================================


		return sb.ToString();
	}

	

	private static string PathCombineYaml(params string[] parts)
	{
		string p = Path.Combine(parts);

		// Normalize to forward slashes
		p = p.Replace("\\", "/");

		// Convert Windows paths -> Podman WSL2 paths
		if (OperatingSystem.IsWindows() &&
			p.Length > 1 &&
			p[1] == ':' &&
			(p[2] == '/' || p[2] == '\\'))
		{
			char drive = char.ToLower(p[0]); // "C"
			string sub = p.Substring(2);     // "/Users/..."
			return $"/mnt/{drive}{sub}";
		}

		return p;
	}

}