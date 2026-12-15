using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace MitCall.Plugin.Windows;

internal sealed class MainWindow : Window, IDisposable
{
    private const float AnchorMargin = 20f;
    private readonly Plugin plugin;
    private bool repositionToAnchor;

    public MainWindow(Plugin plugin) : base("MitCall — FRU##MitCallMain", ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar)
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(330, 180),
            MaximumSize = new Vector2(700, 700),
        };
    }

    public void Dispose() { }

    public void RepositionToAnchor() => repositionToAnchor = true;

    public override void PreDraw()
    {
        if (plugin.Configuration.LockOverlayPosition)
            Flags |= ImGuiWindowFlags.NoMove;
        else
            Flags &= ~ImGuiWindowFlags.NoMove;

        if (!plugin.Configuration.LockOverlayPosition && !repositionToAnchor)
            return;

        var viewport = ImGui.GetMainViewport();
        var topLeft = viewport.WorkPos;
        var workSize = viewport.WorkSize;
        var margin = new Vector2(AnchorMargin, AnchorMargin);
        var anchor = plugin.Configuration.OverlayAnchor;
        var position = anchor switch
        {
            "Top Left" => topLeft + margin,
            "Top Right" => topLeft + new Vector2(workSize.X - AnchorMargin, AnchorMargin),
            "Bottom Left" => topLeft + new Vector2(AnchorMargin, workSize.Y - AnchorMargin),
            "Bottom Right" => topLeft + workSize - margin,
            _ => topLeft + new Vector2(workSize.X - AnchorMargin, AnchorMargin),
        };
        var pivot = anchor switch
        {
            "Top Left" => Vector2.Zero,
            "Top Right" => new Vector2(1f, 0f),
            "Bottom Left" => new Vector2(0f, 1f),
            "Bottom Right" => Vector2.One,
            _ => new Vector2(1f, 0f),
        };

        ImGui.SetNextWindowPos(position, ImGuiCond.Always, pivot);
        repositionToAnchor = false;
    }

    public override void Draw()
    {
        if (plugin.Configuration.ShowOnlyInFru && !plugin.IsFru)
        {
            ImGui.Text("Enter Futures Rewritten (Ultimate) to activate MitCall.");
            ImGui.TextDisabled("/mitcall cfg — open settings; /mitcall reset — reset the current pull.");
            return;
        }

        ImGui.TextColored(new Vector4(0.55f, 0.85f, 1f, 1f), "MITCALL  /  FRU MIT BUT GOOD");
        ImGui.Separator();
        ImGui.Text($"Duty: {(plugin.IsFru ? "FRU detected" : "FRU not detected")}    Job: {plugin.CurrentJob}    Party slot: {plugin.CurrentPartySlot}");

        if (plugin.PlanLoadError != null)
        {
            ImGui.TextColored(new Vector4(1f, 0.35f, 0.25f, 1f), "Failed to load the mitigation plan:");
            ImGui.TextWrapped(plugin.PlanLoadError);
            return;
        }

        var call = plugin.CurrentCall;
        if (call == null)
        {
            ImGui.Spacing();
            ImGui.TextDisabled("Waiting for an FRU mechanic cast…");
            ImGui.TextWrapped("When the boss begins a cast listed in the plan, the mitigation assigned to your job and party slot will appear here.");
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
}


