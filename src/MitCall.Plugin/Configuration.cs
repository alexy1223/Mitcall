using Dalamud.Configuration;

namespace MitCall.Plugin;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 2;
    public bool IsVisible { get; set; } = true;
    public bool ShowOnlyInFru { get; set; } = true;
    public bool ShowHistory { get; set; } = true;
    public int LeadDisplaySeconds { get; set; } = 12;
    public string PartySlot { get; set; } = "Auto";
    public string CoTankJob { get; set; } = "WAR";
    public string OverlayAnchor { get; set; } = "Top Right";
    public bool LockOverlayPosition { get; set; } = true;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
