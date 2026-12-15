using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace MitCall.Plugin.Windows;

internal sealed class ConfigWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private static readonly string[] Slots = ["Auto", "Tank 1", "Tank 2", "Scholar", "Sage", "White Mage", "Astro", "Melee 1", "Melee 2", "Phys Range", "Caster", "Extras"];
    private static readonly string[] TankJobs = ["WAR", "PLD", "DRK", "GNB"];
    private static readonly string[] Ultimates = ["FRU", "TEA", "UWU", "UCOB"];
    private static readonly string[] UltimateLabels = ["FRU — Futures Rewritten", "TEA — The Epic of Alexander", "UWU — The Weapon's Refrain", "UCOB — The Unending Coil of Bahamut"];

    public ConfigWindow(Plugin plugin) : base("MitCall — Settings##MitCallConfig")
    {
        this.plugin = plugin;
        Size = new System.Numerics.Vector2(430, 490);
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new System.Numerics.Vector2(390, 430), MaximumSize = new System.Numerics.Vector2(600, 700) };
    }

    public void Dispose() { }

    public override void Draw()
    {
        var config = plugin.Configuration;
        var ultimateIndex = Array.IndexOf(Ultimates, config.SelectedUltimate);
        if (ultimateIndex < 0) ultimateIndex = 0;
        if (ImGui.Combo("Ultimate mitigation sheet", ref ultimateIndex, UltimateLabels, UltimateLabels.Length))
            plugin.SetSelectedUltimate(Ultimates[ultimateIndex]);

        var visible = config.IsVisible;
        if (ImGui.Checkbox("Show main overlay", ref visible))
        {
            plugin.SetMainVisible(visible);
        }

        var onlyFru = config.ShowOnlyInFru;
        if (ImGui.Checkbox("Show overlay only in selected Ultimate", ref onlyFru))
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

        if (ImGui.Button("Preview alert (15 seconds)"))
            plugin.StartPreview();
        ImGui.SameLine();
        ImGui.TextDisabled("Try the overlay without entering the selected Ultimate.");

        var locked = config.LockOverlayPosition;
        if (ImGui.Checkbox("Lock alert position", ref locked))
            plugin.SetOverlayPositionLocked(locked);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("When locked, only alert text is shown and clicks pass through to the game.");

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
        ImGui.TextWrapped("Unlock the overlay and drag its title bar to any position. Lock it to hide the window frame and background; only text remains and mouse clicks pass through to the game.");
        var source = plugin.Configuration.SelectedUltimate switch
        {
            "TEA" => "Source: TEA Mit+Heal (LPDU/NAUR sheet).",
            "UWU" => "Source: UWU Mit community sheet (Ethel Malaguld).",
            "UCOB" => "Source: UCoB Recommended Mitigation PUG sheet.",
            _ => "Source: FRU Mit but Good.",
        };
        ImGui.TextDisabled(source + " Calls appear when a matched boss cast starts.");
    }
}
