namespace IndustrialFarmBuildings.Core;

/// <summary>Keeps the player's own settings separate from a joined host's synced settings.</summary>
public sealed class ConfigState
{
    private ModConfig? host;

    public ModConfig Own { get; private set; } = new();

    public ModConfig Effective => host ?? Own;

    public void SetOwn(ModConfig config) => Own = ConfigRules.Normalize(config);

    public void JoinHost(ModConfig config) => host = ConfigRules.Normalize(config);

    public void LeaveHost() => host = null;
}
