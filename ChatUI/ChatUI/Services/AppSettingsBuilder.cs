using System.Text.Json;
using System.Text.Json.Serialization;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;

namespace ChatUI.Services;

public class AppSettingsBuilder : IAppSettingsBuilder
{
	public string Build(InstallContext ctx)
	{
		var tier = ctx.FoundryTierId.ToLowerInvariant();

		var obj = new
		{
			Deployment = new
			{
				Tier = tier,
				Mode = "ServerNode",
				CanChangeMode = true,
				RequireAuth = false,
				ApiUrl = "http://localhost:5080",
				AdminEmail = ctx.Identity.Admin.Email,
				IsDevelopment = true
			},

			Setup = new
			{
				Token = ctx.Secrets.SetupToken,
				Completed = false
			},

			Database = new
			{
				Host = "localhost",
				Port = 5432,
				Username = "iim_user",
				Password = ctx.Secrets.DbPassword
			},

			Storage = new
			{
				BasePath = ctx.InstallRoot,
				Levels = ctx.Storage.Levels,
				RoutingRules = ctx.Storage.RoutingRules,
				ExtensionRules = ctx.Storage.ExtensionRules
			},
			GraphRag = new
			{
				Models = new[] { "chat_model", "embedding_model" },

				GraphStores = new
				{
					neo4j = new
					{
						Uri = "bolt://localhost:7687",
						Username = "neo4j",
						Password = ctx.Secrets.Neo4jPassword,
						Database = "neo4j"
					}
				},

				Heuristics = new
				{
					MinimumChunkOverlap = 128,
					EnableSemanticDeduplication = true,
					SemanticDeduplicationThreshold = 0.92,
					MaxTokensPerTextUnit = 1200,
					MaxDocumentTokenBudget = 6000,
					MaxTextUnitsPerRelationship = 6,
					LinkOrphanEntities = true,
					OrphanLinkMinimumOverlap = 0.25,
					OrphanLinkWeight = 0.35,
					EnhanceRelationships = true,
					RelationshipConfidenceFloor = 0.35
				},

				ClusterGraph = new
				{
					Algorithm = "FastLabelPropagation",
					MaxIterations = 40,
					MaxClusterSize = 25,
					UseLargestConnectedComponent = true,
					Seed = 3735928559
				},

				Cache = new
				{
					Type = "Memory"
				},

				ExtractClaims = new
				{
					Enabled = true,
					ModelId = "chat_model"
				}
			},


			Redis = new
			{
				ConnectionString = "localhost:6379",
				InstanceName = "iim:"
			},

			SeaweedFS = new
			{
				MasterUrl = "http://localhost:9333",
				FilerUrl = "http://localhost:8888",
				S3Url = "http://localhost:8333",
				AccessKey = ctx.Secrets.Seaweed.S3AccessKey,
				SecretKey = ctx.Secrets.Seaweed.S3SecretKey,
				Buckets = new
				{
					Primary = "primary",
					Quarantine = "quarantine",
					Derived = "derived"
				}
			},

			Qdrant = new
			{
				Host = "localhost",
				GrpcPort = 6334,
				HttpPort = 6333,
				ApiKey = "",
				DefaultCollection = "documents",
				VectorSize = 384,
				TimeoutSeconds = 30,
				UseTls = false
			},
			Neo4j = new
			{
				Url = "bolt://localhost:7687",
				HttpUrl = "http://localhost:7474",
				Username = "neo4j",
				Password = ctx.Secrets.Neo4jPassword,   // Installer-generated
				Database = "neo4j",
				TimeoutSeconds = 30
			},

			Docling = new
			{
				BaseUrl = "http://localhost:5001",
				TimeoutSeconds = 120,
				MaxFileSizeMb = 100
			},

			Hangfire = new
			{
				WorkerCount = tier == "small" ? 8 : tier == "mini" ? 4 : 2,
				Queues = new[] { "critical", "enrichment", "routing", "background" },
				RetryAttempts = 3,
				DashboardUrl = "/hangfire"
			},

			DataRouter = new
			{
				EnableDeduplication = true,
				EnableQuarantine = true,
				DefaultQuarantineDays = 30,
				HashAlgorithms = new[] { "SHA256", "BLAKE3" },
				PerceptualHashing = new
				{
					Enabled = true,
					Algorithm = "PDQ",
					SimilarityThreshold = 0.9
				}
			},

			ManagedFiles = new
			{
				EnableEncryption = false,
				MaxFileSizeMb = 10240,
				ChainOfCustodyRequired = true,
				IntegrityCheckInterval = 21600
			},

			Inference = new
			{
				MaxConcurrentInferences = tier == "small" ? 5 : tier == "mini" ? 3 : 1,
				DefaultTimeoutSeconds = 60,
				ModelCachePath = Path.Combine(ctx.InstallRoot, "models"),  // Fixed
				EnableGpuAcceleration = true,
				DefaultProvider = "CPU"
			},

			Audit = new
			{
				LogPath = Path.Combine(ctx.InstallRoot, "logs", "audit"),  // Fixed
				EnableDetailedLogging = true,
				RetentionDays = 365,
				LogLevel = "Information"
			},

			ModelTemplates = new
			{
				FoundryEndpoint = "http://127.0.0.1:63953/v1",
				ActiveTemplateId = tier,
				Templates = GetModelTemplates(ctx.InstallRoot)
			},

			Jwt = new
			{
				Key = ctx.Secrets.JwtKey,
				Issuer = "IIM.Api",
				Audience = "IIM.Clients"
			},

	

			Logging = new
			{
				LogLevel = new
				{
					Default = "Information",
					Microsoft = "Warning",
					MicrosoftAspNetCore = "Warning",
					IIM = "Debug"
				}
			}
		};

		return JsonSerializer.Serialize(obj, new JsonSerializerOptions
		{
			WriteIndented = true,
			PropertyNamingPolicy = null,
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
		});
	}

	private static object GetModelTemplates(string installRoot)
	{
		var localModelPath = Path.Combine(installRoot, "models");

		return new
		{
			micro = new
			{
				Id = "micro",
				Name = "CAILE Micro",
				Description = "Ultra-lightweight model bundle for low-power devices.",
				EnabledTools = new[] { "vfs.read", "hash.compute", "docling.parse" },
				Models = new
				{
					Chat = new
					{
						Id = "phi-3-mini-4k",
						DisplayName = "Phi-3 Mini (4K)",
						FoundryModelId = "Phi-3-mini-4k-instruct-generic-gpu:1",
						Temperature = 0.4,
						MaxTokens = 1024
					},
					Reasoning = new
					{
						Id = "phi-4-mini-reasoning",
						DisplayName = "Phi-4 Mini Reasoning",
						FoundryModelId = "Phi-4-mini-reasoning-generic-gpu:3",
						Temperature = 0.2,
						MaxTokens = 2048
					},
					Embedding = new
					{
						Id = "all-minilm-l6-v2",
						DisplayName = "MiniLM-L6 v2",
						Description = "Fast, lightweight embedding model for semantic search.",
						LocalPath = Path.Combine(localModelPath, "embeddings", "minilm-l6"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					},
					Vision = new
					{
						Id = "phi-3.5-vision",
						DisplayName = "Phi-3.5 Vision",
						Description = "Phi Vision model",
						LocalPath = Path.Combine(localModelPath, "vision", "phi-3.5", "cpu_and_mobile", "cpu-int4-rtn-block-32-acc-level-4"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					},
					Audio = new
					{
						Id = "shisper-base",
						DisplayName = "Whisper Base",
						Description = "Model for audio transcription",
						LocalPath = Path.Combine(localModelPath, "audio", "whisper-onnx-models", "whisper-base", "onnx"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					}
				}
			},
			mini = new
			{
				Id = "mini",
				Name = "CAILE Mini",
				Description = "Mid-tier bundle for investigators with moderate GPU capability.",
				EnabledTools = new[] { "vfs.read", "qdrant.search", "docling.parse", "hash.compute" },
				Models = new
				{
					Chat = new
					{
						Id = "qwen2.5-14b-instruct",
						DisplayName = "Qwen 2.5 Instruct",
						FoundryModelId = "qwen2.5-14b-instruct-generic-gpu:4",
						Temperature = 0.7
					},
					Reasoning = new
					{
						Id = "phi-4-mini-reasoning",
						DisplayName = "Phi-4 Mini Reasoning",
						FoundryModelId = "Phi-4-mini-reasoning-generic-gpu:3",
						Temperature = 0.2
					},
					Coding = new
					{
						Id = "qwen2.5-coder-1.5b",
						DisplayName = "Qwen2.5 Coder 1.5B",
						FoundryModelId = "qwen2.5-coder-1.5b-instruct-generic-gpu:4"
					},
					Embedding = new
					{
						Id = "bge-small-en-v1.5",
						DisplayName = "BGE Small English",
						Description = "Optimized for retrieval tasks with better accuracy than MiniLM.",
						LocalPath = Path.Combine(localModelPath, "embeddings", "bge-small"),
						Dimensions = 384,
						MaxTokens = 512,
						Pooling = "cls",
						Normalize = true
					},
					Vision = new
					{
						Id = "phi-3.5-vision",
						DisplayName = "Phi-3.5 Vision",
						Description = "Phi Vision model",
						LocalPath = Path.Combine(localModelPath, "vision", "phi-3.5", "gpu", "gpu-int4-rtn-block-32"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					},
					Audio = new
					{
						Id = "shisper-small",
						DisplayName = "Whisper Small",
						Description = "Model for audio transcription",
						LocalPath = Path.Combine(localModelPath, "audio", "whisper-onnx-models", "whisper-small", "onnx"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					}

				}
			},
			small = new
			{
				Id = "small",
				Name = "CAILE Small",
				Description = "High-performance configuration for advanced workflows.",
				EnabledTools = new[] { "vfs.read", "docling.parse", "qdrant.search", "metadata.extract", "hash.compute" },
				Models = new
				{
					Chat = new
					{
						Id = "phi-4",
						DisplayName = "Phi-4",
						FoundryModelId = "Phi-4-generic-gpu:1",
						Temperature = 0.6,
						MaxTokens = 4096
					},
					Reasoning = new
					{
						Id = "deepseek-r1-14b",
						DisplayName = "DeepSeek R1 14B",
						FoundryModelId = "deepseek-r1-distill-qwen-14b-generic-gpu:3",
						Temperature = 0.2,
						MaxTokens = 8192
					},
					Coding = new
					{
						Id = "qwen2.5-coder-7b",
						DisplayName = "Qwen2.5 Coder 7B",
						FoundryModelId = "qwen2.5-coder-7b-instruct-generic-gpu:4"
					},
					Embedding = new
					{
						Id = "bge-base-en-v1.5",
						DisplayName = "BGE Base English",
						Description = "High-quality embeddings for complex semantic search and retrieval.",
						LocalPath = Path.Combine(localModelPath, "embeddings", "bge-base"),
						Dimensions = 768,
						MaxTokens = 512,
						Pooling = "cls",
						Normalize = true
					},
					Vision = new
					{
						Id = "phi-3.5-vision",
						DisplayName = "Phi-3.5 Vision",
						Description = "Phi Vision model",
						LocalPath = Path.Combine(localModelPath, "vision", "phi-3.5", "gpu" , "gpu-int4-rtn-block-32"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					},
					Audio = new
					{
						Id = "shisper-small",
						DisplayName = "Whisper Small",
						Description = "Model for audio transcription",
						LocalPath = Path.Combine(localModelPath, "audio", "whisper-onnx-models", "whisper-small", "onnx"),
						Dimensions = 384,
						MaxTokens = 256,
						Pooling = "mean",
						Normalize = true
					}
				}
			}
		};
	}
}

	
