using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace MitCall.Plugin.Windows;

internal sealed class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;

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

    public override void Draw()
    {
        if (plugin.Configuration.ShowOnlyInFru && !plugin.IsFru)
        {
            ImGui.Text("Wejdź do Futures Rewritten (Ultimate), aby aktywować MitCall.");
            ImGui.TextDisabled("/mitcall cfg — ustawienia; /mitcall reset — reset pulla.");
            return;
        }

        ImGui.TextColored(new Vector4(0.55f, 0.85f, 1f, 1f), "MITCALL  /  FRU MIT BUT GOOD");
        ImGui.Separator();
        ImGui.Text($"Duty: {(plugin.IsFru ? "FRU wykryte" : "FRU nie wykryte")}    Job: {plugin.CurrentJob}    Pozycja: {plugin.CurrentPartySlot}");

        if (plugin.PlanLoadError != null)
        {
            ImGui.TextColored(new Vector4(1f, 0.35f, 0.25f, 1f), "Nie udało się wczytać planu:");
            ImGui.TextWrapped(plugin.PlanLoadError);
            return;
        }

        var call = plugin.CurrentCall;
        if (call == null)
        {
            ImGui.Spacing();
            ImGui.TextDisabled("Czekam na cast mechaniki FRU…");
            ImGui.TextWrapped("Gdy boss zacznie cast z planu, poniżej pokaże się mit przypisany do Twojego joba i pozycji.");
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
                ImGui.TextColored(new Vector4(1f, 0.36f, 0.28f, 1f), "MIT TERAZ");
        }

        if (plugin.Configuration.ShowHistory)
        {
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.TextDisabled("Ostatnie call’e");
            foreach (var item in plugin.History.Reverse().Take(5))
                ImGui.TextDisabled($"{item.Phase} · {item.Mechanic} — {string.Join(", ", item.Advice)}");
        }
    }
}


