using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace MitCall.Plugin.Windows;

internal sealed class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private bool positionNeedsSave;

    public MainWindow(Plugin plugin) : base("MitCall##MitCallMain", ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar)
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(330, 180),
            MaximumSize = new Vector2(700, 700),
        };
    }

    public void Dispose() { }

    public override void PreDraw()
    {
        if (plugin.Configuration.LockOverlayPosition)
        {
            Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs;
            var viewport = ImGui.GetMainViewport();
            var position = viewport.WorkPos + new Vector2(plugin.Configuration.OverlayPositionX, plugin.Configuration.OverlayPositionY);
            ImGui.SetNextWindowPos(position, ImGuiCond.Always);
        }
        else
            Flags &= ~(ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs);
    }

    public override void Draw()
    {
        try
        {
            DrawOverlay();
        }
        finally
        {
            SaveUnlockedPosition();
        }
    }

    private void DrawOverlay()
    {
        var preview = plugin.PreviewCall;
        if (plugin.Configuration.ShowOnlyInFru && !plugin.IsSelectedUltimate && preview == null)
        {
            ImGui.Text($"Enter {plugin.SelectedUltimateName} to activate MitCall.");
            ImGui.TextDisabled("/mitcall cfg — open settings; /mitcall reset — reset the current pull.");
            return;
        }

        ImGui.TextColored(new Vector4(0.55f, 0.85f, 1f, 1f), $"MITCALL  /  {plugin.Configuration.SelectedUltimate}");
        ImGui.Separator();
        ImGui.Text($"Duty: {(plugin.IsSelectedUltimate ? "detected" : "not detected")}    Job: {plugin.CurrentJob}    Party slot: {plugin.CurrentPartySlot}");

        if (preview != null)
            ImGui.TextColored(new Vector4(0.55f, 0.85f, 1f, 1f), "PREVIEW MODE — sample call (15 seconds)");

        if (plugin.PlanLoadError != null && preview == null)
        {
            ImGui.TextColored(new Vector4(1f, 0.35f, 0.25f, 1f), "Failed to load the mitigation plan:");
            ImGui.TextWrapped(plugin.PlanLoadError);
            return;
        }

        var call = preview ?? plugin.CurrentCall;
        if (call == null)
        {
            ImGui.Spacing();
            ImGui.TextDisabled($"Waiting for a {plugin.Configuration.SelectedUltimate} mechanic cast…");
            ImGui.TextWrapped("When the boss begins a cast listed in the selected plan, the mitigation assigned to your job and party slot will appear here.");
        }
        else
        {
            var age = (DateTime.Now - call.SeenAt).TotalSeconds;
            var alpha = age <= plugin.Configuration.LeadDisplaySeconds;
            ImGui.Spacing();
            ImGui.TextColored(alpha ? new Vector4(1f, 0.78f, 0.22f, 1f) : new Vector4(0.8f, 0.8f, 0.8f, 1f), $"{call.Phase}  •  {call.Mechanic}");
            if (call.PlanTime != null) ImGui.SameLine();
            if (call.PlanTime != null) ImGui.TextDisabled($"plan {call.PlanTime}");
            foreach (var advice in call.Advice)
                ImGui.TextWrapped("→ " + advice);
            if (alpha)
                ImGui.TextColored(new Vector4(1f, 0.36f, 0.28f, 1f), "USE MITIGATION NOW");
        }

        if (plugin.Configuration.ShowHistory)
        {
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.TextDisabled("Recent calls");
            foreach (var item in plugin.History.Reverse().Take(5))
                ImGui.TextDisabled($"{item.Phase} · {item.Mechanic} — {string.Join(", ", item.Advice)}");
        }
    }

    private void SaveUnlockedPosition()
    {
        if (plugin.Configuration.LockOverlayPosition) return;

        var viewport = ImGui.GetMainViewport();
        var windowPosition = ImGui.GetWindowPos();
        var windowSize = ImGui.GetWindowSize();
        var relativePosition = windowPosition - viewport.WorkPos;
        var maxX = Math.Max(0f, viewport.WorkSize.X - windowSize.X);
        var maxY = Math.Max(0f, viewport.WorkSize.Y - windowSize.Y);
        var clampedPosition = new Vector2(Math.Clamp(relativePosition.X, 0f, maxX), Math.Clamp(relativePosition.Y, 0f, maxY));

        if (Vector2.DistanceSquared(relativePosition, clampedPosition) > 1f)
            ImGui.SetWindowPos(viewport.WorkPos + clampedPosition);

        if (Math.Abs(plugin.Configuration.OverlayPositionX - clampedPosition.X) > 0.5f ||
            Math.Abs(plugin.Configuration.OverlayPositionY - clampedPosition.Y) > 0.5f)
        {
            plugin.Configuration.OverlayPositionX = clampedPosition.X;
            plugin.Configuration.OverlayPositionY = clampedPosition.Y;
            positionNeedsSave = true;
        }

        if (!positionNeedsSave || ImGui.IsMouseDown(ImGuiMouseButton.Left)) return;
        plugin.SaveConfiguration();
        positionNeedsSave = false;
    }
}


