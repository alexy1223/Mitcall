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
    private const string FruDutyName = "Futures Rewritten (Ultimate)";
    private readonly Dictionary<ulong, uint> casting = [];
    private readonly Queue<MitCall> history = [];
    private FruPlan? plan;
    private MainWindow? mainWindow;
    private ConfigWindow? configWindow;
    private bool isFru;
    private bool wasInCombat;
    private MitCall? previewCall;
    private DateTime previewExpiresAt;

    public Configuration Configuration { get; }
    public WindowSystem WindowSystem { get; } = new("MitCall");
    public string? PlanLoadError { get; private set; }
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
        var dataPath = Path.Combine(PluginInterface.AssemblyLocation.Directory?.FullName ?? string.Empty, "fru-fmbg-source.json");
        try
        {
            plan = FruPlan.Load(dataPath);
        }
        catch (Exception ex)
        {
            PlanLoadError = ex.Message;
            Log.Error(ex, "Could not load the FRU mitigation plan.");
        }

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
        plan?.Reset();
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
            var dutyMatches = dutyId != 0 && dutySheet.TryGetRow(dutyId, out var duty) &&
                              duty.Name.ToString().Contains(FruDutyName, StringComparison.OrdinalIgnoreCase);

            var territoryMatches = false;
            var territorySheet = DataManager.GetExcelSheet<TerritoryType>(Dalamud.Game.ClientLanguage.English);
            if (territorySheet.TryGetRow(ClientState.TerritoryType, out var territory))
                territoryMatches = territory.PlaceName.Value.Name.ToString().Contains("Future Rewritten", StringComparison.OrdinalIgnoreCase);

            var nowFru = dutyMatches || territoryMatches;
            if (nowFru != isFru)
            {
                isFru = nowFru;
                ResetRun();
                Log.Information("FRU duty detection: {Detected}", isFru);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to inspect the current duty; the FRU overlay remains inactive until the next zone change.");
            isFru = false;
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
        if (!isFru || plan == null) return;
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
            Log.Information("FRU call {Phase} / {Mechanic}: {Advice}", call.Phase, call.Mechanic, string.Join("; ", call.Advice));
        }
    }

    public bool IsFru => isFru;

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


