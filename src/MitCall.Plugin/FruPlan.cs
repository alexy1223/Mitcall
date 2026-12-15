using System.Text.Json;
using System.Text.RegularExpressions;

namespace MitCall.Plugin;

internal sealed record PlannedMechanic(string Phase, string Name, string? PlanTime, Dictionary<string, string> Assignments);
public sealed record MitCall(string Phase, string Mechanic, string CastName, string? PlanTime, IReadOnlyList<string> Advice, DateTime SeenAt);

internal sealed class FruPlan
{
    private static readonly string[] FruPhaseTabs = ["Fatebreaker", "Shiva", "Gaia", "Light and Dark", "Pandora"];
    private static readonly string[] TeaPhaseTabs = ["Living Liquid", "Brute Justice / Cruise Chaser", "Alexander Prime", "Perfect Alexander"];
    private static readonly string[] UwuPhaseTabs = ["Garuda", "Ifrit", "Titan", "Magitek Bits", "The Ultima Weapon"];
    private static readonly string[] UcobPhaseTabs = ["Twintania", "Nael deus Darnus", "Bahamut Prime", "Adds", "Golden"];
    private static readonly Dictionary<string, string> CastAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cyclonic Break"] = "Cyclonic Break",
        ["Utopian Sky"] = "Utopian Sky",
        ["Burnished Glory"] = "Burnished Glory",
        ["Fall of Faith"] = "Fall of Faith",
        ["Powder Mark Trail"] = "Powder Mark Trail",
        ["Burn Mark"] = "Burn Mark",
        ["Diamond Dust"] = "Diamond Dust",
        ["Quadruple Slap"] = "Quadruple Slap",
        ["Sinbound Holy"] = "Sinbound Holy",
        ["Hallowed Ray"] = "Hallowed Ray",
        ["Mirror Image"] = "Mirror Mirror",
        ["Mirror, Mirror"] = "Mirror Mirror",
        ["Banish III"] = "Banish III",
        ["Light Rampant"] = "Light Rampant",
        ["House of Light"] = "House of Light",
        ["Absolute Zero"] = "Absolute Zero",
        ["Ultimate Relativity"] = "Ultimate Relativity",
        ["Shell Crusher"] = "Shell Crusher",
        ["Shockwave Pulsar"] = "Shockwave Pulsar",
        ["Dark Water"] = "Dark Water",
        ["Dark Eruption"] = "Dark Eruption",
        ["Memory's End"] = "Memory's End",
        ["Black Halo"] = "Black Halo",
        ["Darkest Dance"] = "Darkest Dance",
        ["Darklit Dragonsong"] = "Darklit Dragonsong",
        ["Somber Dance"] = "Somber Dance",
        ["The Path of Light"] = "The Path of Light",
        ["Path of Light"] = "The Path of Light",
        ["Akh Morn"] = "Akh Morn",
        ["Akh Morn Afah"] = "Akh Morn Afah",
        ["Morn Afah"] = "Morn Afah",
        ["Crystallize Time"] = "Crystallize Time",
        ["Hallowed Wing"] = "Hallowed Wing",
        ["Fulgent Blade"] = "Fulgent Blade",
        ["Refulgent Blade"] = "Fulgent Blade",
        ["Wings Dark and Light"] = "Wings Dark and Light",
        ["Polarizing Strikes"] = "Polarizing Strikes",
        ["Dark Water III"] = "Dark Water",
        ["Pandora's Box"] = "Pandora's Box",
    };

    private static readonly Dictionary<string, string> PhaseForAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cyclonic Break"] = "Fatebreaker", ["Utopian Sky"] = "Fatebreaker", ["Burnished Glory"] = "Fatebreaker", ["Fall of Faith"] = "Fatebreaker", ["Powder Mark Trail"] = "Fatebreaker", ["Burn Mark"] = "Fatebreaker",
        ["Diamond Dust"] = "Shiva", ["Quadruple Slap"] = "Shiva", ["Sinbound Holy"] = "Shiva", ["Hallowed Ray"] = "Shiva", ["Mirror Image"] = "Shiva", ["Mirror, Mirror"] = "Shiva", ["Banish III"] = "Shiva", ["Light Rampant"] = "Shiva", ["House of Light"] = "Shiva", ["Absolute Zero"] = "Shiva",
        ["Ultimate Relativity"] = "Gaia", ["Shell Crusher"] = "Gaia", ["Shockwave Pulsar"] = "Gaia", ["Dark Water"] = "Gaia", ["Dark Water III"] = "Gaia", ["Dark Eruption"] = "Gaia", ["Memory's End"] = "Gaia", ["Black Halo"] = "Gaia", ["Darkest Dance"] = "Gaia",
        ["Darklit Dragonsong"] = "Light and Dark", ["Somber Dance"] = "Light and Dark", ["The Path of Light"] = "Light and Dark", ["Path of Light"] = "Light and Dark", ["Crystallize Time"] = "Light and Dark", ["Hallowed Wing"] = "Light and Dark", ["Morn Afah"] = "Light and Dark", ["Akh Morn Afah"] = "Light and Dark",
        ["Akh Morn"] = "Pandora", ["Fulgent Blade"] = "Pandora", ["Refulgent Blade"] = "Pandora", ["Wings Dark and Light"] = "Pandora", ["Polarizing Strikes"] = "Pandora", ["Pandora's Box"] = "Pandora",
    };

    private static readonly Dictionary<string, string> TeaCastAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Fluid Swing"] = "Fluid Swing", ["Fluid Strike"] = "Fluid Swing", ["Cascade"] = "Cascade", ["Doll Feed"] = "Doll Feeds",
        ["Protean Wave"] = "Protean", ["Drainage"] = "Splashes + Drainage", ["Limit Cut"] = "Limit Cut",
        ["J Kick"] = "JKick", ["J-Kick"] = "JKick", ["Whirlwind"] = "Whirlwind", ["Photon"] = "Photon",
        ["Water"] = "Water", ["Mines"] = "Mines", ["Flarethrower"] = "Flarethrower", ["Flamethrower"] = "Flarethrower", ["Gavel"] = "Gavel",
        ["Double Rocket Punch"] = "Double Rocket Punch", ["Temporal Stasis"] = "Timestop", ["Timestop"] = "Timestop",
        ["Chastening Heat"] = "Chastening Heat", ["Inception"] = "Inception", ["Super Jump"] = "Super Jump",
        ["Wormhole"] = "Wormhole", ["Mega Holy"] = "Mega Holy", ["J Wave"] = "Jwaves", ["J-Wave"] = "Jwaves",
        ["J Waves"] = "Jwaves", ["Ordained Motion"] = "Ordained", ["Ordained Capital Punishment"] = "Ordained Capital Punishment",
        ["Optical Sight"] = "Optical Sight", ["Fate Calibration Beta"] = "Fate Calibration Beta",
        ["Irresistible Grace"] = "Irresistable Grace", ["Irresistable Grace"] = "Irresistable Grace",
    };

    private static readonly Dictionary<string, string> TeaPhaseForAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Fluid Swing"] = "Living Liquid", ["Cascade"] = "Living Liquid", ["Doll Feed"] = "Living Liquid",
        ["Protean Wave"] = "Living Liquid", ["Drainage"] = "Living Liquid", ["Limit Cut"] = "Living Liquid",
        ["Fluid Strike"] = "Living Liquid", ["J Kick"] = "Brute Justice / Cruise Chaser", ["J-Kick"] = "Brute Justice / Cruise Chaser",
        ["Whirlwind"] = "Brute Justice / Cruise Chaser", ["Photon"] = "Brute Justice / Cruise Chaser",
        ["Water"] = "Brute Justice / Cruise Chaser", ["Mines"] = "Brute Justice / Cruise Chaser",
        ["Flarethrower"] = "Brute Justice / Cruise Chaser", ["Flamethrower"] = "Brute Justice / Cruise Chaser", ["Gavel"] = "Brute Justice / Cruise Chaser",
        ["Double Rocket Punch"] = "Brute Justice / Cruise Chaser", ["Temporal Stasis"] = "Alexander Prime",
        ["Timestop"] = "Alexander Prime", ["Chastening Heat"] = "Alexander Prime", ["Inception"] = "Alexander Prime",
        ["Super Jump"] = "Alexander Prime", ["Wormhole"] = "Alexander Prime", ["Mega Holy"] = "Alexander Prime",
        ["J Wave"] = "Alexander Prime", ["J-Wave"] = "Alexander Prime", ["J Waves"] = "Alexander Prime",
        ["Ordained Motion"] = "Perfect Alexander", ["Ordained Capital Punishment"] = "Perfect Alexander",
        ["Optical Sight"] = "Perfect Alexander", ["Fate Calibration Beta"] = "Perfect Alexander",
        ["Irresistible Grace"] = "Perfect Alexander", ["Irresistable Grace"] = "Perfect Alexander",
    };

    private static readonly Dictionary<string, string> UwuCastAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mistral Song"] = "Mistral Song", ["Downburst"] = "Downburst", ["Spiny Plume"] = "Downburst & Spiny",
        ["Mistral Shriek"] = "Mistral Shriek", ["Friction"] = "Friction", ["Aerial Blast"] = "Aerial Blast",
        ["Sister Block"] = "Sister Block", ["Sister Tethers"] = "Sister Teathers", ["Sister Teathers"] = "Sister Teathers",
        ["Hellfire"] = "Hellfire", ["Vulcan Burst"] = "Vulcan burst", ["Infernal Nails"] = "Infernal Nails",
        ["Searing Wind"] = "Searing Wind", ["Nail Detonation"] = "Nail Detonation", ["Flaming Crush"] = "Flaming Crush",
        ["Geocrush"] = "Geocrush", ["Earthen Fury"] = "Earthen Fury", ["Tumult"] = "Tumult",
        ["Rock Buster"] = "Rock Slide & Mountain Buster", ["Mountain Buster"] = "Rock Slide & Mountain Buster",
        ["Rock Slide"] = "Rock Slide & Mountain Buster", ["Freefire"] = "Freefire", ["Ultima"] = "Ultima",
        ["Tank Purge"] = "Tank Purge", ["Viscous Aetheroplasm"] = "Viscous Aetheroplasm",
        ["Wicked Wheel"] = "Wicked Wheel", ["Wicked Tornado"] = "Wicked Tornado", ["Mesohigh"] = "Mesohigh",
        ["Aetheric Boom"] = "Aetheric Boom", ["Predation"] = "Predation", ["Annihilation"] = "Annihilation",
        ["Suppression"] = "Suppression", ["Primal Roulette"] = "Primal Roulette",
    };

    private static readonly Dictionary<string, string> UwuPhaseForAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mistral Song"] = "Garuda", ["Downburst"] = "Garuda", ["Spiny Plume"] = "Garuda",
        ["Mistral Shriek"] = "Garuda", ["Friction"] = "Garuda", ["Aerial Blast"] = "Garuda",
        ["Sister Block"] = "Garuda", ["Sister Tethers"] = "Garuda", ["Sister Teathers"] = "Garuda",
        ["Hellfire"] = "Ifrit", ["Vulcan Burst"] = "Ifrit", ["Infernal Nails"] = "Ifrit",
        ["Searing Wind"] = "Ifrit", ["Nail Detonation"] = "Ifrit", ["Flaming Crush"] = "Ifrit",
        ["Geocrush"] = "Titan", ["Earthen Fury"] = "Titan", ["Tumult"] = "Titan",
        ["Rock Buster"] = "Titan", ["Mountain Buster"] = "Titan", ["Rock Slide"] = "Titan",
        ["Freefire"] = "Magitek Bits", ["Ultima"] = "Magitek Bits",
        ["Tank Purge"] = "The Ultima Weapon", ["Viscous Aetheroplasm"] = "The Ultima Weapon",
        ["Wicked Wheel"] = "The Ultima Weapon", ["Wicked Tornado"] = "The Ultima Weapon", ["Mesohigh"] = "The Ultima Weapon",
        ["Aetheric Boom"] = "The Ultima Weapon", ["Predation"] = "The Ultima Weapon", ["Annihilation"] = "The Ultima Weapon",
        ["Suppression"] = "The Ultima Weapon", ["Primal Roulette"] = "The Ultima Weapon",
    };

    private static readonly Dictionary<string, string> UcobCastAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Plummet"] = "Plummet", ["Death Sentence"] = "Death Sentence", ["Fireball"] = "Fireball",
        ["Generate"] = "Generate", ["Dalamud Dive"] = "Dalamud Dive", ["Bahamut's Claw"] = "Bahamut's Claw",
        ["Ravensbeak"] = "Ravensbeak", ["Raven's Beak"] = "Ravensbeak", ["Gigaflare"] = "Gigaflare",
        ["Flare Breath"] = "Flare Breath", ["Flatten"] = "Flatten", ["Quickmarch"] = "Quickmarch",
        ["Blackfire"] = "Blackfire", ["Fellruin"] = "Fellruin", ["Heavensfall"] = "Heavensfall",
        ["Tenstrike"] = "Tenstrike", ["Octet"] = "Octet", ["Megaflare"] = "Megaflare",
        ["Akh Morn"] = "Akh Morn", ["Morn Afah"] = "Morn Afah",
    };

    private static readonly Dictionary<string, string> UcobPhaseForAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Plummet"] = "Twintania", ["Death Sentence"] = "Twintania", ["Fireball"] = "Twintania", ["Generate"] = "Twintania",
        ["Dalamud Dive"] = "Nael deus Darnus", ["Bahamut's Claw"] = "Nael deus Darnus", ["Ravensbeak"] = "Nael deus Darnus", ["Raven's Beak"] = "Nael deus Darnus",
        ["Gigaflare"] = "Bahamut Prime", ["Flare Breath"] = "Bahamut Prime", ["Flatten"] = "Bahamut Prime",
        ["Quickmarch"] = "Bahamut Prime", ["Blackfire"] = "Bahamut Prime", ["Fellruin"] = "Bahamut Prime",
        ["Heavensfall"] = "Bahamut Prime", ["Tenstrike"] = "Bahamut Prime", ["Octet"] = "Bahamut Prime",
        ["Megaflare"] = "Adds", ["Akh Morn"] = "Golden", ["Morn Afah"] = "Golden",
    };

    private readonly List<PlannedMechanic> mechanics;
    private readonly Dictionary<string, List<PlannedMechanic>> tankPlans;
    private readonly Dictionary<string, List<PlannedMechanic>> healerPlans;
    private readonly Dictionary<string, string> castAliases;
    private readonly Dictionary<string, string> phaseForAlias;
    private readonly IReadOnlyList<string> phaseOrder;
    private readonly bool ucobTankPairRestriction;
    private readonly Dictionary<string, int> occurrence = new(StringComparer.OrdinalIgnoreCase);
    private string? activePhase;

    private FruPlan(List<PlannedMechanic> mechanics, Dictionary<string, List<PlannedMechanic>> tankPlans, Dictionary<string, List<PlannedMechanic>> healerPlans, Dictionary<string, string> castAliases, Dictionary<string, string> phaseForAlias, IReadOnlyList<string> phaseOrder, bool ucobTankPairRestriction)
    {
        this.mechanics = mechanics;
        this.tankPlans = tankPlans;
        this.healerPlans = healerPlans;
        this.castAliases = castAliases;
        this.phaseForAlias = phaseForAlias;
        this.phaseOrder = phaseOrder;
        this.ucobTankPairRestriction = ucobTankPairRestriction;
    }

    public static FruPlan Load(string path, string ultimate = "FRU")
    {
        var (phaseTabs, aliases, phases) = ultimate switch
        {
            "TEA" => (TeaPhaseTabs, TeaCastAliases, TeaPhaseForAlias),
            "UWU" => (UwuPhaseTabs, UwuCastAliases, UwuPhaseForAlias),
            "UCOB" => (UcobPhaseTabs, UcobCastAliases, UcobPhaseForAlias),
            _ => (FruPhaseTabs, CastAliases, PhaseForAlias),
        };
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var all = new List<PlannedMechanic>();
        var tanks = new Dictionary<string, List<PlannedMechanic>>(StringComparer.OrdinalIgnoreCase);
        var healers = new Dictionary<string, List<PlannedMechanic>>(StringComparer.OrdinalIgnoreCase);
        foreach (var sheet in doc.RootElement.GetProperty("sheets").EnumerateArray())
        {
            var sheetName = sheet.GetProperty("name").GetString() ?? string.Empty;
            if (phaseTabs.Contains(sheetName, StringComparer.OrdinalIgnoreCase))
                all.AddRange(ReadPhaseSheet(sheet));
            else if (IsTankSheet(sheetName))
                tanks[sheetName] = ReadCompSheet(sheet);
            else if (IsHealerSheet(sheetName))
                healers[sheetName] = ReadHealerSheet(sheet);
        }
        return new FruPlan(all, tanks, healers, aliases, phases, phaseTabs, ultimate == "UCOB");
    }

    public MitCall? Match(string castName, string job, string partySlot, string coTankJob, int leadDisplaySeconds)
    {
        if (!castAliases.TryGetValue(castName.Trim(), out var alias) || !phaseForAlias.TryGetValue(castName.Trim(), out var phase))
            return null;

        // Repeated casts such as J-Kick and Whirlwind occur in multiple TEA phases.
        // Keep matching the current phase when that phase has a corresponding row.
        if (activePhase != null)
        {
            if (mechanics.Any(m => m.Phase == activePhase && MatchesName(m.Name, alias)))
                phase = activePhase;
            else
            {
                var activeIndex = IndexOfPhase(activePhase);
                var mappedIndex = IndexOfPhase(phase);
                if (activeIndex >= 0 && mappedIndex >= 0 && mappedIndex < activeIndex)
                {
                    var nextPhase = phaseOrder.Skip(activeIndex + 1)
                        .FirstOrDefault(candidate => mechanics.Any(m => m.Phase == candidate && MatchesName(m.Name, alias)));
                    if (nextPhase == null) return null;
                    phase = nextPhase;
                }
            }
        }

        // Akh Morn appears in both P4 and P5. Keep it in P4 if that phase is already active;
        // the first Fulgent Blade explicitly switches the current phase to Pandora.
        if (alias == "Akh Morn" && string.Equals(activePhase, "Light and Dark", StringComparison.OrdinalIgnoreCase))
            phase = "Light and Dark";

        if (!string.Equals(activePhase, phase, StringComparison.OrdinalIgnoreCase))
        {
            activePhase = phase;
            occurrence.Clear();
        }

        var key = phase + "|" + alias;
        var candidates = mechanics.Where(m => m.Phase == phase && MatchesName(m.Name, alias)).ToList();
        if (candidates.Count == 0 && IsTank(job) && (partySlot is "Tank 1" or "Tank 2"))
        {
            var composition = TankPlanKey(job, coTankJob);
            var targetRole = partySlot == "Tank 1" ? "Main Tank" : "Off Tank";
            if (composition != null && tankPlans.TryGetValue(composition, out var tankSheet))
            {
                var tankMechanic = tankSheet.FirstOrDefault(m => MatchesName(m.Name, alias) && m.Assignments.ContainsKey(job + " " + targetRole));
                if (tankMechanic != null) candidates.Add(tankMechanic);
            }
        }
        if (candidates.Count == 0) return null;

        var index = occurrence.TryGetValue(key, out var seen) ? seen : 0;
        var selected = candidates[Math.Min(index, candidates.Count - 1)];
        occurrence[key] = index + 1;

        var advice = new List<string>();
        var canUseUcobTankExample = !ucobTankPairRestriction ||
            partySlot == "Tank 1" && job.Equals("WAR", StringComparison.OrdinalIgnoreCase) && coTankJob.Equals("GNB", StringComparison.OrdinalIgnoreCase) ||
            partySlot == "Tank 2" && job.Equals("GNB", StringComparison.OrdinalIgnoreCase) && coTankJob.Equals("WAR", StringComparison.OrdinalIgnoreCase);
        if (canUseUcobTankExample && selected.Assignments.TryGetValue(partySlot, out var roleAdvice) && !string.IsNullOrWhiteSpace(roleAdvice))
            advice.Add(ExpandPartyMit(roleAdvice, job));
        else if (ucobTankPairRestriction && IsTank(job) && (partySlot is "Tank 1" or "Tank 2"))
            advice.Add("The source tank plan is a WAR MT / GNB OT example; adapt tank cooldowns for your composition.");

        if (IsTank(job) && (partySlot is "Tank 1" or "Tank 2"))
        {
            var comp = TankPlanKey(job, coTankJob);
            if (comp != null && tankPlans.TryGetValue(comp, out var tankSheet))
            {
                var target = partySlot == "Tank 1" ? "Main Tank" : "Off Tank";
                var personal = tankSheet.FirstOrDefault(m => MatchesName(m.Name, alias) && m.Assignments.TryGetValue(job + " " + target, out _));
                if (personal != null && personal.Assignments.TryGetValue(job + " " + target, out var tankAdvice) && !string.IsNullOrWhiteSpace(tankAdvice))
                    advice.Add("Tank plan: " + tankAdvice);
            }
        }

        var healerSheet = HealerSheetName(job);
        if (healerSheet != null && healerPlans.TryGetValue(healerSheet, out var healerSheetPlan))
        {
            var healerAdvice = healerSheetPlan.FirstOrDefault(m => MatchesName(m.Name, alias));
            if (healerAdvice?.Assignments.TryGetValue("Healer", out var text) == true && !string.IsNullOrWhiteSpace(text))
                advice.Add("Heal plan: " + text);
        }

        if (advice.Count == 0)
            advice.Add("No assignment for this party slot in the sheet.");

        return new MitCall(phase, selected.Name, castName, selected.PlanTime, advice, DateTime.Now);
    }

    public void Reset() { occurrence.Clear(); activePhase = null; }

    private static IEnumerable<PlannedMechanic> ReadPhaseSheet(JsonElement sheet)
    {
        var phase = sheet.GetProperty("name").GetString() ?? string.Empty;
        PlannedMechanic? last = null;
        var output = new List<PlannedMechanic>();
        foreach (var row in sheet.GetProperty("rows").EnumerateArray())
        {
            var cells = row.GetProperty("cells");
            var name = CellText(cells, "B");
            var time = CellNumber(cells, "A");
            if (time.HasValue && last != null)
            {
                var seconds = (int)Math.Round(time.Value * 1440);
                last = last with { PlanTime = $"{seconds / 60}:{seconds % 60:00}" };
                output[^1] = last;
            }

            if (name.StartsWith("P", StringComparison.OrdinalIgnoreCase) && name.Contains(':'))
                continue;
            if (string.IsNullOrWhiteSpace(name) || name.Equals("Notes", StringComparison.OrdinalIgnoreCase) || name.Equals(" ", StringComparison.Ordinal) || name == "^")
                continue;

            var assignments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var col in new[] { "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M" })
            {
                var role = CellText(cells, col);
                if (string.IsNullOrWhiteSpace(role)) continue;
                var slot = col switch
                {
                    "C" => "Tank 1", "D" => "Tank 2", "E" => "Scholar", "F" => "Sage", "G" => "White Mage", "H" => "Astro",
                    "I" => "Melee 1", "J" => "Melee 2", "K" => "Phys Range", "L" => "Caster", _ => "Extras",
                };
                assignments[slot] = role;
            }
            if (assignments.Count == 0) continue;
            last = new PlannedMechanic(phase, name, null, assignments);
            output.Add(last);
        }
        return output;
    }

    private static List<PlannedMechanic> ReadCompSheet(JsonElement sheet)
    {
        var rows = sheet.GetProperty("rows").EnumerateArray().ToArray();
        string? mtJob = null, otJob = null;
        foreach (var row in rows)
        {
            var cells = row.GetProperty("cells");
            foreach (var prop in cells.EnumerateObject())
            {
                var txt = CellText(cells, prop.Name);
                if (txt.EndsWith("(Main Tank)", StringComparison.OrdinalIgnoreCase)) mtJob = JobAbbreviation(txt);
                if (txt.EndsWith("(Off Tank)", StringComparison.OrdinalIgnoreCase)) otJob = JobAbbreviation(txt);
            }
            if (mtJob != null && otJob != null) break;
        }
        if (mtJob == null || otJob == null) return [];

        var headerCols = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var cells = row.GetProperty("cells");
            foreach (var prop in cells.EnumerateObject())
            {
                var txt = CellText(cells, prop.Name);
                if (txt.EndsWith("(Main Tank)", StringComparison.OrdinalIgnoreCase) || txt.EndsWith("(Off Tank)", StringComparison.OrdinalIgnoreCase))
                {
                    var job = JobAbbreviation(txt);
                    var role = txt.Contains("Main Tank", StringComparison.OrdinalIgnoreCase) ? "Main Tank" : "Off Tank";
                    headerCols[job + " " + role] = prop.Name;
                }
            }
        }
        var output = new List<PlannedMechanic>();
        foreach (var row in rows)
        {
            var cells = row.GetProperty("cells");
            var eventName = CellText(cells, "B");
            if (string.IsNullOrWhiteSpace(eventName) || eventName.Equals("Notes", StringComparison.OrdinalIgnoreCase) || eventName.StartsWith("P", StringComparison.OrdinalIgnoreCase) && eventName.Contains(':')) continue;
            var assignments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (slot, col) in headerCols)
            {
                var text = CellText(cells, col);
                if (!string.IsNullOrWhiteSpace(text)) assignments[slot] = text;
            }
            if (assignments.Count > 0) output.Add(new PlannedMechanic(string.Empty, eventName, null, assignments));
        }
        return output;
    }

    private static List<PlannedMechanic> ReadHealerSheet(JsonElement sheet)
    {
        var output = new List<PlannedMechanic>();
        foreach (var row in sheet.GetProperty("rows").EnumerateArray())
        {
            var cells = row.GetProperty("cells");
            var name = CellText(cells, "B");
            var text = CellText(cells, "C");
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(text) || name.Equals("Notes", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Phase ", StringComparison.OrdinalIgnoreCase)) continue;
            output.Add(new PlannedMechanic(sheet.GetProperty("name").GetString() ?? string.Empty, name, null, new Dictionary<string, string> { ["Healer"] = text }));
        }
        return output;
    }

    private static string CellText(JsonElement cells, string key)
    {
        if (!cells.TryGetProperty(key, out var cell) || !cell.TryGetProperty("text", out var text)) return string.Empty;
        return text.GetString() ?? string.Empty;
    }

    private static double? CellNumber(JsonElement cells, string key)
    {
        if (cells.TryGetProperty(key, out var cell) && cell.TryGetProperty("number", out var value) && value.TryGetDouble(out var number)) return number;
        return null;
    }

    private static bool IsTankSheet(string name) => new[] { "WARGNB", "WARPLD", "WARDRK", "GNBDRK", "GNBPLD", "PLDDRK" }.Contains(name, StringComparer.OrdinalIgnoreCase);
    private static bool IsHealerSheet(string name) => new[] { "Scholar", "Sage", "White Mage", "Astrologian" }.Contains(name, StringComparer.OrdinalIgnoreCase);
    private static bool IsTank(string job) => new[] { "WAR", "PLD", "DRK", "GNB" }.Contains(job, StringComparer.OrdinalIgnoreCase);

    private static string? HealerSheetName(string job) => job.ToUpperInvariant() switch { "SCH" => "Scholar", "SGE" => "Sage", "WHM" => "White Mage", "AST" => "Astrologian", _ => null };

    private static string? TankPlanKey(string job, string coTank)
    {
        if (!IsTank(job) || !IsTank(coTank) || job.Equals(coTank, StringComparison.OrdinalIgnoreCase)) return null;
        var pair = string.Join("/", new[] { job.ToUpperInvariant(), coTank.ToUpperInvariant() }.OrderBy(x => x, StringComparer.Ordinal));
        return pair switch
        {
            "GNB/WAR" => "WARGNB",
            "PLD/WAR" => "WARPLD",
            "DRK/WAR" => "WARDRK",
            "DRK/GNB" => "GNBDRK",
            "GNB/PLD" => "GNBPLD",
            "DRK/PLD" => "PLDDRK",
            _ => null,
        };
    }

    private static string JobAbbreviation(string value)
    {
        var job = value.Split(' ')[0].ToUpperInvariant();
        return job switch { "WARRIOR" => "WAR", "PALADIN" => "PLD", "DARK" => "DRK", "GUNBREAKER" => "GNB", _ => job };
    }

    private static bool MatchesName(string eventName, string alias)
    {
        var normalizedEvent = Normalize(eventName);
        var normalizedAlias = Normalize(alias);
        return normalizedEvent.Contains(normalizedAlias, StringComparison.OrdinalIgnoreCase) || normalizedAlias.Contains(normalizedEvent, StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string value)
    {
        var withoutParen = Regex.Replace(value, @"\([^)]*\)", string.Empty);
        return Regex.Replace(withoutParen, @"[^a-zA-Z]", string.Empty).ToLowerInvariant();
    }

    private int IndexOfPhase(string phase) => Array.FindIndex(phaseOrder.ToArray(), name => string.Equals(name, phase, StringComparison.OrdinalIgnoreCase));

    private static string ExpandPartyMit(string value, string job)
    {
        if (!value.Contains("Party Mit", StringComparison.OrdinalIgnoreCase)) return value;
        var action = job.ToUpperInvariant() switch
        {
            "WAR" => "Shake It Off",
            "PLD" => "Divine Veil",
            "DRK" => "Dark Missionary",
            "GNB" => "Heart of Light",
            "SCH" => "Expedient",
            "SGE" => "Holos",
            "WHM" => "Temperance",
            "AST" => "Collective Unconscious",
            "BRD" => "Troubadour",
            "MCH" => "Tactician",
            "DNC" => "Shield Samba",
            "RDM" => "Magick Barrier",
            "BLM" or "SMN" or "PCT" => "Addle",
            "MNK" or "DRG" or "NIN" or "SAM" or "RPR" or "VPR" => "Feint",
            _ => "party mitigation",
        };
        return Regex.Replace(value, "Party Mit", action, RegexOptions.IgnoreCase);
    }
}

