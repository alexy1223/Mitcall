using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace MitCall.Plugin.Windows;

internal sealed class ConfigWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private static readonly string[] Slots = ["Auto", "Tank 1", "Tank 2", "Scholar", "Sage", "White Mage", "Astro", "Melee 1", "Melee 2", "Phys Range", "Caster", "Extras"];
    private static readonly string[] TankJobs = ["WAR", "PLD", "DRK", "GNB"];
    private static readonly string[] OverlayAnchors = ["Top Left", "Top Right", "Bottom Left", "Bottom Right"];

    public ConfigWindow(Plugin plugin) : base("MitCall — Settings##MitCallConfig")
    {
        this.plugin = plugin;
        Size = new System.Numerics.Vector2(400, 390);
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new System.Numerics.Vector2(370, 340), MaximumSize = new System.Numerics.Vector2(550, 600) };
    }

    public void Dispose() { }

    public override void Draw()
    {
        var config = plugin.Configuration;
        var visible = config.IsVisible;
        if (ImGui.Checkbox("Show main overlay", ref visible))
        {
            plugin.SetMainVisible(visible);
        }

        var onlyFru = config.ShowOnlyInFru;
        if (ImGui.Checkbox("Show overlay only in FRU", ref onlyFru))
        {
            config.ShowOnlyInFru = onlyFru;
            config.Save();
        }

        var history = config.ShowHistory;
        if (ImGui.Checkbox("Show recent calls", ref history))
        {
            config.ShowHistory = history;
            config.Save();
        }

        var anchorIndex = Array.IndexOf(OverlayAnchors, config.OverlayAnchor);
        if (anchorIndex < 0) anchorIndex = 1;
        if (ImGui.Combo("Alert position", ref anchorIndex, OverlayAnchors, OverlayAnchors.Length))
            plugin.SetOverlayAnchor(OverlayAnchors[anchorIndex]);

        var locked = config.LockOverlayPosition;
        if (ImGui.Checkbox("Lock alert position", ref locked))
            plugin.SetOverlayPositionLocked(locked);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("When locked, the overlay cannot be dragged. Unlock it to move it manually.");

        var slotIndex = Array.IndexOf(Slots, config.PartySlot);
        if (slotIndex < 0) slotIndex = 0;
        if (ImGui.Combo("Party slot", ref slotIndex, Slots, Slots.Length))
        {
            config.PartySlot = Slots[slotIndex];
            config.Save();
        }

        var coTankIndex = Array.IndexOf(TankJobs, config.CoTankJob);
        if (coTankIndex < 0) coTankIndex = 0;
        if (ImGui.Combo("Co-tank job", ref coTankIndex, TankJobs, TankJobs.Length))
        {
            config.CoTankJob = TankJobs[coTankIndex];
            config.Save();
        }

        var displaySeconds = config.LeadDisplaySeconds;
        if (ImGui.SliderInt("Highlight calls for (s)", ref displaySeconds, 3, 30))
        {
            config.LeadDisplaySeconds = displaySeconds;
            config.Save();
        }

        ImGui.Separator();
        ImGui.TextWrapped("Tank 1 = MT, Tank 2 = OT. Auto selects a sheet column based on your job; for melee jobs it selects Melee 1.");
        ImGui.TextDisabled("The alert overlay snaps to the selected corner when locked.");
        ImGui.TextDisabled("Source: FRU Mit but Good. Calls appear when the boss starts casting.");
    }
}
