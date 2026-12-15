using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace MitCall.Plugin.Windows;

internal sealed class ConfigWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private static readonly string[] Slots = ["Auto", "Tank 1", "Tank 2", "Scholar", "Sage", "White Mage", "Astro", "Melee 1", "Melee 2", "Phys Range", "Caster", "Extras"];
    private static readonly string[] TankJobs = ["WAR", "PLD", "DRK", "GNB"];

    public ConfigWindow(Plugin plugin) : base("MitCall — ustawienia##MitCallConfig")
    {
        this.plugin = plugin;
        Size = new System.Numerics.Vector2(380, 240);
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new System.Numerics.Vector2(350, 220), MaximumSize = new System.Numerics.Vector2(550, 500) };
    }

    public void Dispose() { }

    public override void Draw()
    {
        var config = plugin.Configuration;
        var visible = config.IsVisible;
        if (ImGui.Checkbox("Pokaż główny overlay", ref visible))
        {
            plugin.SetMainVisible(visible);
        }

        var onlyFru = config.ShowOnlyInFru;
        if (ImGui.Checkbox("Pokazuj overlay tylko w FRU", ref onlyFru))
        {
            config.ShowOnlyInFru = onlyFru;
            config.Save();
        }

        var history = config.ShowHistory;
        if (ImGui.Checkbox("Pokaż historię call’i", ref history))
        {
            config.ShowHistory = history;
            config.Save();
        }

        var slotIndex = Array.IndexOf(Slots, config.PartySlot);
        if (slotIndex < 0) slotIndex = 0;
        if (ImGui.Combo("Pozycja w party", ref slotIndex, Slots, Slots.Length))
        {
            config.PartySlot = Slots[slotIndex];
            config.Save();
        }

        var coTankIndex = Array.IndexOf(TankJobs, config.CoTankJob);
        if (coTankIndex < 0) coTankIndex = 0;
        if (ImGui.Combo("Job co-tanka", ref coTankIndex, TankJobs, TankJobs.Length))
        {
            config.CoTankJob = TankJobs[coTankIndex];
            config.Save();
        }

        var displaySeconds = config.LeadDisplaySeconds;
        if (ImGui.SliderInt("Wyróżnij call przez (s)", ref displaySeconds, 3, 30))
        {
            config.LeadDisplaySeconds = displaySeconds;
            config.Save();
        }

        ImGui.Separator();
        ImGui.TextWrapped("Tank 1 = MT, Tank 2 = OT. Pozycja Auto dobiera kolumnę z arkusza na podstawie joba; dla melee wybiera Melee 1.");
        ImGui.TextDisabled("Źródło: FRU Mit but Good. Call pojawia się przy rozpoczęciu castu bossa.");
    }
}
