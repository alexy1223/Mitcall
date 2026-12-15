using System.IO;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using MitCall.Plugin.Windows;
using GameAction = Lumina.Excel.Sheets.Action;

namespace MitCall.Plugin;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private const string Command = "/mitcall";
    private readonly Dictionary<ulong, uint> casting = [];
    private readonly Queue<MitCall> history = [];
    private FruPlan? fruPlan;
    private FruPlan? teaPlan;
    private FruPlan? uwuPlan;
    private FruPlan? ucobPlan;
    private MainWindow? mainWindow;
    private ConfigWindow? configWindow;
    private bool isSelectedUltimate;
    private bool wasInCombat;
    private MitCall? previewCall;
    private DateTime previewExpiresAt;

    public Configuration Configuration { get; }
    public WindowSystem WindowSystem { get; } = new("MitCall");
    public string? PlanLoadError { get; private set; }
    public string SelectedUltimateName => Configuration.SelectedUltimate switch
    {
        "TEA" => "The Epic of Alexander (Ultimate)",
        "UWU" => "The Weapon's Refrain (Ultimate)",
        "UCOB" => "The Unending Coil of Bahamut (Ultimate)",
        _ => "Futures Rewritten (Ultimate)",
    };
    public MitCall? CurrentCall { get; private set; }
    public MitCall? PreviewCall => previewCall != null && DateTime.Now < previewExpiresAt ? previewCall : null;
    public IReadOnlyCollection<MitCall> History => history;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (Configuration.Version < 3)
        {
            Configuration.Version = 3;
            Configuration.OverlayPositionX = 40f;
            Configuration.OverlayPositionY = 40f;
            Configuration.LockOverlayPosition = false;
            Configuration.Save();
        }
        if (Configuration.Version < 4)
        {
            Configuration.Version = 4;
            Configuration.SelectedUltimate = "FRU";
            Configuration.Save();
        }
        if (Configuration.Version < 5)
        {
            Configuration.Version = 5;
            Configuration.Save();
        }
        if (Configuration.SelectedUltimate is not ("FRU" or "TEA" or "UWU" or "UCOB")) Configuration.SelectedUltimate = "FRU";
        var dataDirectory = PluginInterface.AssemblyLocation.Directory?.FullName ?? string.Empty;
        try
        {
            fruPlan = FruPlan.Load(Path.Combine(dataDirectory, "fru-fmbg-source.json"), "FRU");
        }
        catch (Exception ex)
        {
            PlanLoadError = ex.Message;
            Log.Error(ex, "Could not load the FRU mitigation plan.");
        }
        try
        {
            teaPlan = FruPlan.Load(Path.Combine(dataDirectory, "tea-mit-heal-source.json"), "TEA");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not load the TEA mitigation plan.");
            if (Configuration.SelectedUltimate == "TEA") PlanLoadError = ex.Message;
        }
        try
        {
            uwuPlan = FruPlan.Load(Path.Combine(dataDirectory, "uwu-mit-source.json"), "UWU");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not load the UWU mitigation plan.");
            if (Configuration.SelectedUltimate == "UWU") PlanLoadError = ex.Message;
        }
        try
        {
            ucobPlan = FruPlan.Load(Path.Combine(dataDirectory, "ucob-mit-source.json"), "UCOB");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not load the UCoB mitigation plan.");
            if (Configuration.SelectedUltimate == "UCOB") PlanLoadError = ex.Message;
        }
        PlanLoadError = Configuration.SelectedUltimate == "TEA"
            ? (teaPlan == null ? PlanLoadError ?? "The TEA plan could not be loaded." : null)
            : Configuration.SelectedUltimate == "UWU"
                ? (uwuPlan == null ? PlanLoadError ?? "The UWU plan could not be loaded." : null)
                : Configuration.SelectedUltimate == "UCOB"
                    ? (ucobPlan == null ? PlanLoadError ?? "The UCoB plan could not be loaded." : null)
                    : (fruPlan == null ? PlanLoadError ?? "The FRU plan could not be loaded." : null);

        mainWindow = new MainWindow(this);
        configWindow = new ConfigWindow(this);
        WindowSystem.AddWindow(mainWindow);
        WindowSystem.AddWindow(configWindow);
        mainWindow.IsOpen = Configuration.IsVisible;

        CommandManager.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open MitCall. Subcommands: cfg, reset, test, help.",
        });
        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        ClientState.TerritoryChanged += OnTerritoryChanged;
        Condition.ConditionChange += OnConditionChange;
        Framework.Update += OnFrameworkUpdate;
        RefreshDutyState();
    }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        Condition.ConditionChange -= OnConditionChange;
        ClientState.TerritoryChanged -= OnTerritoryChanged;
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        CommandManager.RemoveHandler(Command);
        WindowSystem.RemoveAllWindows();
        mainWindow?.Dispose();
        configWindow?.Dispose();
    }

    public string CurrentJob
    {
        get
        {
            if (!PlayerState.IsLoaded || !PlayerState.ClassJob.IsValid) return "—";
            return PlayerState.ClassJob.Value.Abbreviation.ToString();
        }
    }

    public string CurrentPartySlot => ResolvePartySlot(CurrentJob, Configuration.PartySlot);

    public void SaveConfiguration() => Configuration.Save();
    public void ToggleMainUi()
    {
        mainWindow?.Toggle();
        if (mainWindow != null)
        {
            Configuration.IsVisible = mainWindow.IsOpen;
            Configuration.Save();
        }
    }

    public void SetMainVisible(bool visible)
    {
        if (mainWindow != null) mainWindow.IsOpen = visible;
        Configuration.IsVisible = visible;
        Configuration.Save();
    }

    public void SetOverlayPositionLocked(bool locked)
    {
        Configuration.LockOverlayPosition = locked;
        Configuration.Save();
    }

    public void SetSelectedUltimate(string selected)
    {
        if (selected is not ("FRU" or "TEA" or "UWU" or "UCOB") || Configuration.SelectedUltimate == selected) return;
        Configuration.SelectedUltimate = selected;
        ResetRun();
        PlanLoadError = selected switch
        {
            "TEA" => teaPlan == null ? "The TEA plan could not be loaded." : null,
            "UWU" => uwuPlan == null ? "The UWU plan could not be loaded." : null,
            "UCOB" => ucobPlan == null ? "The UCoB plan could not be loaded." : null,
            _ => fruPlan == null ? "The FRU plan could not be loaded." : null,
        };
        Configuration.Save();
        RefreshDutyState();
    }

    public void StartPreview()
    {
        previewCall = new MitCall(
            "Preview",
            "Sample boss mechanic",
            "Preview",
            null,
            [$"Example mitigation call for {CurrentJob} in {CurrentPartySlot}.", "This is a preview; it was not triggered by an encounter cast."],
            DateTime.Now);
        previewExpiresAt = DateTime.Now.AddSeconds(15);
        SetMainVisible(true);
    }

    public void ToggleConfigUi() => configWindow?.Toggle();

    public void ResetRun()
    {
        fruPlan?.Reset();
        teaPlan?.Reset();
        uwuPlan?.Reset();
        ucobPlan?.Reset();
        casting.Clear();
        history.Clear();
        CurrentCall = null;
        Log.Information("FRU call sequence reset.");
    }

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "cfg":
            case "config":
                ToggleConfigUi();
                break;
            case "reset":
                ResetRun();
                break;
            case "test":
            case "preview":
                StartPreview();
                break;
            case "help":
                Log.Information("/mitcall toggles the overlay; /mitcall cfg opens settings; /mitcall test previews a sample call; /mitcall reset clears the current pull.");
                break;
            default:
                ToggleMainUi();
                break;
        }
    }

    private void OnTerritoryChanged(uint _) => RefreshDutyState();

    private void RefreshDutyState()
    {
        try
        {
            var dutyId = DutyState.ContentFinderCondition.RowId;
            var dutySheet = DataManager.GetExcelSheet<ContentFinderCondition>(Dalamud.Game.ClientLanguage.English);
            var selectedText = Configuration.SelectedUltimate switch
            {
                "TEA" => "Epic of Alexander",
                "UWU" => "Refrain",
                "UCOB" => "Unending Coil of Bahamut",
                _ => "Futures Rewritten",
            };
            var dutyMatches = dutyId != 0 && dutySheet.TryGetRow(dutyId, out var duty) &&
                              duty.Name.ToString().Contains(selectedText, StringComparison.OrdinalIgnoreCase);
            var territorySheet = DataManager.GetExcelSheet<TerritoryType>(Dalamud.Game.ClientLanguage.English);
            var territoryNeedle = Configuration.SelectedUltimate switch
            {
                "TEA" => "Alexander",
                "UWU" => "Ultima Weapon",
                "UCOB" => "Coil of Bahamut",
                _ => "Future Rewritten",
            };
            var territoryMatches = territorySheet.TryGetRow(ClientState.TerritoryType, out var territory) &&
                                   territory.PlaceName.Value.Name.ToString().Contains(territoryNeedle, StringComparison.OrdinalIgnoreCase);
            var nowSelected = dutyMatches || territoryMatches;
            if (nowSelected != isSelectedUltimate)
            {
                isSelectedUltimate = nowSelected;
                ResetRun();
                Log.Information("{Ultimate} duty detection: {Detected}", Configuration.SelectedUltimate, isSelectedUltimate);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to inspect the current duty; the selected Ultimate overlay remains inactive until the next zone change.");
            isSelectedUltimate = false;
        }
    }

    private void OnConditionChange(ConditionFlag flag, bool value)
    {
        if (flag != ConditionFlag.InCombat) return;
        if (value)
        {
            wasInCombat = true;
            ResetRun();
        }
        else if (wasInCombat)
        {
            wasInCombat = false;
            casting.Clear();
        }
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var plan = ActivePlan;
        if (!isSelectedUltimate || plan == null) return;
        foreach (var obj in ObjectTable)
        {
            if (obj is not IBattleChara battleChara || obj.ObjectKind != ObjectKind.BattleNpc)
                continue;

            if (!battleChara.IsCasting || battleChara.CastActionId == 0)
            {
                casting.Remove(obj.GameObjectId);
                continue;
            }

            if (casting.TryGetValue(obj.GameObjectId, out var previousAction) && previousAction == battleChara.CastActionId)
                continue;

            casting[obj.GameObjectId] = battleChara.CastActionId;
            var actions = DataManager.GetExcelSheet<GameAction>(Dalamud.Game.ClientLanguage.English);
            if (!actions.TryGetRow(battleChara.CastActionId, out var action)) continue;
            var castName = action.Name.ToString();
            var call = plan.Match(castName, CurrentJob, CurrentPartySlot, Configuration.CoTankJob, Configuration.LeadDisplaySeconds);
            if (call == null) continue;

            CurrentCall = call;
            history.Enqueue(call);
            while (history.Count > 6) history.Dequeue();
            Log.Information("{Ultimate} call {Phase} / {Mechanic}: {Advice}", Configuration.SelectedUltimate, call.Phase, call.Mechanic, string.Join("; ", call.Advice));
        }
    }

    private FruPlan? ActivePlan => Configuration.SelectedUltimate switch
    {
        "TEA" => teaPlan,
        "UWU" => uwuPlan,
        "UCOB" => ucobPlan,
        _ => fruPlan,
    };
    public bool IsSelectedUltimate => isSelectedUltimate;

    public static string ResolvePartySlot(string job, string configured)
    {
        if (configured != "Auto") return configured;
        return job.ToUpperInvariant() switch
        {
            "WAR" or "PLD" or "DRK" or "GNB" => "Tank 1",
            "SCH" => "Scholar",
            "SGE" => "Sage",
            "WHM" => "White Mage",
            "AST" => "Astro",
            "BRD" or "MCH" or "DNC" => "Phys Range",
            "BLM" or "SMN" or "RDM" or "PCT" => "Caster",
            _ => "Melee 1",
        };
    }
}


