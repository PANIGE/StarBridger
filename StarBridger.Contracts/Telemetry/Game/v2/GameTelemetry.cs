using Newtonsoft.Json;
using StarBridger.Contracts.Telemetry.Game.Versionning;

namespace StarBridger.Contracts.Telemetry.Game.v2;

public sealed record GameTelemetry : ContractV2, IGameTelemetry
{
  [JsonProperty("state")]
  public GameState State { get; init; }

  [JsonProperty("menu_open")]
  public bool MenuOpen { get; init; }

  [JsonProperty("game_mode")]
  public string GameMode { get; init; } = string.Empty;

  [JsonProperty("debug")]
  public GameDebugTelemetry? Debug { get; init; }
}

public sealed record GameDebugTelemetry : ContractV2, IGameTelemetry
{
  [JsonProperty("fps")]
  public float Fps { get; init; }

  [JsonProperty("frame_time_ms")]
  public float FrameTimeMs { get; init; }

  [JsonProperty("main_thread_ms")]
  public float MainThreadMs { get; init; }

  [JsonProperty("render_thread_ms")]
  public float RenderThreadMs { get; init; }

  [JsonProperty("gpu_ms")]
  public float? GpuMs { get; init; }

  [JsonProperty("vram")]
  public VideoMemoryTelemetry? Vram { get; init; }

  [JsonProperty("network")]
  public NetworkStatsTelemetry? Network { get; init; }

  [JsonProperty("server")]
  public ServerPerformanceTelemetry? Server { get; init; }

  [JsonProperty("universe_time_unix_ms")]
  public long UniverseTimeUnixMs { get; init; }

  [JsonProperty("shard_id")]
  public string? ShardId { get; init; }

  [JsonProperty("shard_name")]
  public string? ShardName { get; init; }
}

public sealed record VideoMemoryTelemetry : ContractV2, IGameTelemetry
{
  [JsonProperty("used_mb")]
  public uint UsedMb { get; init; }

  [JsonProperty("budget_mb")]
  public uint BudgetMb { get; init; }
}

public sealed record NetworkStatsTelemetry : ContractV2, IGameTelemetry
{
  [JsonProperty("ping_ms")]
  public float PingMs { get; init; }

  [JsonProperty("packet_loss_percent")]
  public float PacketLossPercent { get; init; }

  [JsonProperty("bits_per_second_in")]
  public uint BitsPerSecondIn { get; init; }

  [JsonProperty("bits_per_second_out")]
  public uint BitsPerSecondOut { get; init; }
}

public sealed record ServerPerformanceTelemetry : ContractV2, IGameTelemetry
{
  [JsonProperty("fps")]
  public float Fps { get; init; }

  [JsonProperty("min_frame_time_ms")]
  public float MinFrameTimeMs { get; init; }

  [JsonProperty("max_frame_time_ms")]
  public float MaxFrameTimeMs { get; init; }

  [JsonProperty("hitch_count")]
  public uint HitchCount { get; init; }
}
