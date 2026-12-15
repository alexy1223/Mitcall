using Dalamud.Configuration;

namespace MitCall.Plugin;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 4;
    public string SelectedUltimate { get; set; } = "FRU";
    public bool IsVisible { get; set; } = true;
    public bool ShowOnlyInFru { get; set; } = true;
    public bool ShowHistory { get; set; } = true;
    public int LeadDisplaySeconds { get; set; } = 12;
    public string PartySlot { get; set; } = "Auto";
    public string CoTankJob { get; set; } = "WAR";
    public float OverlayPositionX { get; set; } = 40f;
    public float OverlayPositionY { get; set; } = 40f;
    public bool LockOverlayPosition { get; set; }

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
