namespace IndustrialFarmBuildings.Core;

/// <summary>Network payload used to send the host's config to farmhands.</summary>
public sealed class ConfigSyncMessage
{
    public const int CurrentVersion = 1;

    /// <summary>Protocol version, so older or newer builds ignore messages they do not understand.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>The host's config, or null for a request.</summary>
    public ModConfig? Config { get; set; }
}

public static class ConfigSync
{
    public const string RequestType = "ConfigRequest";
    public const string PushType = "ConfigSync";

    public static ConfigSyncMessage Prepare(ModConfig config) => new()
    {
        Version = ConfigSyncMessage.CurrentVersion,
        Config = ConfigRules.Normalize(config),
    };

    public static ConfigSyncMessage Request() => new()
    {
        Version = ConfigSyncMessage.CurrentVersion,
    };

    public static bool TryRead(ConfigSyncMessage? message, out ModConfig config)
    {
        config = new ModConfig();
        if (message is null || message.Version != ConfigSyncMessage.CurrentVersion || message.Config is null)
            return false;

        config = ConfigRules.Normalize(message.Config);
        return true;
    }
}
