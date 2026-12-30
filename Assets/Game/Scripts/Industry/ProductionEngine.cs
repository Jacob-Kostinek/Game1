using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>The numbers one settlement uses. Captured ONCE at the start of a settlement, so a research completion or skill level reached half-way never applies retroactively.</summary>
    public sealed class ProductionContext
    {
        public double miningStat = 1d, manufacturingStat = 1d, researchStat = 1d, labBonus;
        public int mineSpeed, mineYield, mineEff, mineGlobal, manSpeed, manEff;
        public static ProductionContext Capture()
        {
            var c = new ProductionContext();
            StatEngine s = ProgressionRuntime.Stats;
            c.miningStat = Math.Max(0d, s.Get(StatId.MiningProduction)); c.manufacturingStat = Math.Max(0d, s.Get(StatId.ManufacturingSpeed)); c.researchStat = Math.Max(0d, s.Get(StatId.ResearchSpeed));
            MiningState m = IndustryRuntime.Mining; ManufacturingState f = IndustryRuntime.Manufacturing;
            c.mineSpeed = m.Rank("mine_speed"); c.mineYield = m.Rank("mine_yield"); c.mineEff = m.Rank("mine_efficiency"); c.mineGlobal = m.Rank("mine_global");
            c.manSpeed = f.Rank("man_speed"); c.manEff = f.Rank("man_efficiency");
            c.labBonus = IndustryRuntime.Research.Upgrade("lab_speed") * FacilityCatalog.LabUpgrades[0].perRank;
            return c;
        }
        public double ManufacturingSaving { get { return Math.Min(0.25d, manEff * 0.01d); } }
        public double ResearchSpeed { get { return researchStat * (1d + labBonus); } }
    }

    /// <summary>What happened during one settlement (online tick or offline). Totals only, so a 14-day settlement does not allocate per event.</summary>
    public sealed class ProductionReport
    {
        public double seconds;
        public readonly Dictionary<string, double> produced = new Dictionary<string, double>();
        public readonly Dictionary<string, double> consumed = new Dictionary<string, double>();
        public readonly Dictionary<string, double> mined = new Dictionary<string, double>();
        public readonly List<string> researchCompleted = new List<string>();
        public readonly Dictionary<string, double> shortageSeconds = new Dictionary<string, double>();     // material id -> machine-seconds blocked
        public double researchSecondsProcessed; public double cycles;
        public readonly Dictionary<string, double> skillXp = new Dictionary<string, double>();
        public void Produce(string id, double n) { produced.TryGetValue(id, out double v); produced[id] = v + n; }
        public void Consume(string id, double n) { consumed.TryGetValue(id, out double v); consumed[id] = v + n; }
        public void Xp(string skill, double n) { skillXp.TryGetValue(skill, out double v); skillXp[skill] = v + n; }
        public bool Any { get { return produced.Count > 0 || consumed.Count > 0 || mined.Count > 0 || researchCompleted.Count > 0 || researchSecondsProcessed > 0d; } }
    }

    /// <summary>Smoothed online rates for the pages (per second). Offline settlement does not touch it.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustryRates
    {
        private static Dictionary<string, double> prodStore, consStore;
        public static Dictionary<string, double> Produced { get { return prodStore ?? (prodStore = new Dictionary<string, double>()); } }
        public static Dictionary<string, double> Consumed { get { return consStore ?? (consStore = new Dictionary<string, double>()); } }
        public static void Update(ProductionReport r, double dt)
        {
            if (dt <= 0d) return;
            const double alpha = 0.08;      // ~12 s time constant at 1 s ticks
            Blend(Produced, r.produced, r.mined, dt, alpha); Blend(Consumed, r.consumed, null, dt, alpha);
        }
        private static void Blend(Dictionary<string, double> into, Dictionary<string, double> a, Dictionary<string, double> b, double dt, double alpha)
        {
            var keys = new List<string>(into.Keys);
            foreach (string k in a.Keys) if (!into.ContainsKey(k)) keys.Add(k);
            if (b != null) foreach (string k in b.Keys) if (!into.ContainsKey(k) && !keys.Contains(k)) keys.Add(k);
            foreach (string k in keys)
            {
                double now = 0d; if (a.TryGetValue(k, out double x)) now += x / dt; if (b != null && b.TryGetValue(k, out double y) && !a.ContainsKey(k)) now += y / dt;
                into.TryGetValue(k, out double cur); double v = cur + (now - cur) * alpha;
                if (v < 1e-6 && now <= 0d) into.Remove(k); else into[k] = v;
            }
        }
        public static double Net(string id) { Produced.TryGetValue(id, out double p); Consumed.TryGetValue(id, out double c); return p - c; }
        public static void Clear() { Produced.Clear(); Consumed.Clear(); }
    }

    /// <summary>
    /// The unified production engine. ONE function (Advance) moves every production system forward by a number of seconds: mining output, machine cycles with real inputs, research stations
    /// and the skill XP they earn. Online it runs every second; offline it runs in larger chunks. Both use the same code, so they cannot drift apart.
    /// Chunk model: inside a chunk machines are processed in priority order and each machine does whole cycles in bulk; outputs of an earlier machine are usable by later ones in the same chunk,
    /// outputs of a later machine only from the next chunk. That is the only approximation (a chain latency of up to one chunk per stage). Inputs are never created: consumption is checked
    /// against the real stock (minus reserves), so a shortage upstream really stops everything downstream.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ProductionEngine
    {
        public const double OnlineChunk = 1d, OfflineChunk = 60d;

        // ---------------------------------------------------------------------------------- rates (pure; used by pages, tests and the simulator)

        public static double MiningRate(MiningOp op, ProductionContext c)
        {
            DepositDef d = FacilityCatalog.Deposit(op.depositId); if (d == null) return 0d;
            double r = FacilityCatalog.Drill(op.drillTier).rate * d.rateFactor;
            r *= (1d + c.mineSpeed * 0.08) * (1d + c.mineYield * 0.06) * (1d + c.mineEff * 0.015) * (1d + c.mineGlobal * 0.04) * c.miningStat;
            return r;
        }

        public static double MachineCycleSeconds(Machine m, RecipeDef r, ProductionContext c)
        {
            double speed = FacilityCatalog.MachineTierSpeed[Mathf.Clamp(m.tier, 1, 3) - 1] * (1d + c.manSpeed * 0.07) * Math.Max(0.01d, c.manufacturingStat);
            return Math.Max(0.05d, r.seconds / speed);
        }

        /// <summary>Whole units taken for n cycles of an input with deterministic carry. take(n) = floor(n * exact + carry), so the average saving is exact and never exceeds the cap.</summary>
        public static long Take(long amount, double saving, double carry, long n, out double newCarry)
        {
            double exact = amount * (1d - saving) * n + carry; long take = (long)Math.Floor(exact + 1e-9);
            newCarry = Math.Max(0d, exact - take); return take;
        }

        private static long MaxCycles(Machine m, RecipeDef r, double saving, long limit)
        {
            long best = limit;
            for (int i = 0; i < r.inputs.Length; i++)
            {
                long avail = Math.Max(0L, IndustryRuntime.Materials.Get(r.inputs[i].id) - (IndustryRuntime.Manufacturing.reserves.TryGetValue(r.inputs[i].id, out long res) ? res : 0L));
                double exact = r.inputs[i].amount * (1d - saving); if (exact <= 0d) continue;
                double carry = m.carry != null && i < m.carry.Length ? m.carry[i] : 0d;
                long n = (long)Math.Floor((avail + 1d - carry - 1e-9) / exact);       // upper bound, corrected below
                n = Math.Max(0L, Math.Min(n, best));
                while (n > 0L && Take(r.inputs[i].amount, saving, carry, n, out _) > avail) n--;
                best = Math.Min(best, n);
            }
            return best;
        }

        private static void EnsureCarry(Machine m, RecipeDef r) { if (m.carry == null || m.carry.Length != r.inputs.Length) m.carry = new double[r.inputs.Length]; }

        private static void Consume(Machine m, RecipeDef r, double saving, long n, ProductionReport rep)
        {
            EnsureCarry(m, r);
            for (int i = 0; i < r.inputs.Length; i++)
            {
                long take = Take(r.inputs[i].amount, saving, m.carry[i], n, out double nc); m.carry[i] = nc;
                if (take > 0L) { IndustryRuntime.Materials.TrySpend(new[] { new Cost(r.inputs[i].id, take) }, 1L, false); rep.Consume(r.inputs[i].id, take); }
            }
        }

        private static void Output(RecipeDef r, long cycles, ProductionReport rep)
        {
            for (int i = 0; i < r.outputs.Length; i++) { double amt = r.outputs[i].amount * (double)cycles; IndustryRuntime.Materials.Add(r.outputs[i].id, amt, MaterialSource.Manufacturing, false); rep.Produce(r.outputs[i].id, amt); }
        }

        public static bool MachineTypeAvailable(string type)
        {
            MachineTypeDef d = FacilityCatalog.MachineType(type); if (d == null) return false;
            return IndustryRuntime.AllMet(d.requirements, out _);
        }

        // ---------------------------------------------------------------------------------- advance

        public static void Advance(double dt, ProductionContext ctx, ProductionReport rep, bool applySkillXp = true)
        {
            if (!(dt > 0d) || double.IsNaN(dt) || double.IsInfinity(dt)) return;
            rep.seconds += dt;
            AdvanceMining(dt, ctx, rep);
            AdvanceMachines(dt, ctx, rep);
            AdvanceResearch(dt, ctx, rep);
        }

        private static void AdvanceMining(double dt, ProductionContext c, ProductionReport rep)
        {
            MiningState ms = IndustryRuntime.Mining; if (!ms.unlocked) return;
            int slots = IndustryRuntime.MiningSlots;
            for (int i = 0; i < ms.ops.Count && i < slots; i++)
            {
                MiningOp op = ms.ops[i]; DepositDef d = FacilityCatalog.Deposit(op.depositId); if (d == null) continue;
                if (!IndustryRuntime.AllMet(d.requirements, out _)) continue;                // a deposit that is no longer accessible simply idles
                double units = MiningRate(op, c) * dt; if (units <= 0d) continue;
                IndustryRuntime.Materials.Add(d.materialId, units, MaterialSource.Mining, false);
                op.lifetimeUnits += units; rep.Produce(d.materialId, units); rep.mined.TryGetValue(d.materialId, out double mv); rep.mined[d.materialId] = mv + units;
                rep.Xp("mining", units * 0.5d);
            }
        }

        private static readonly List<Machine> order = new List<Machine>();

        private static void AdvanceMachines(double dt, ProductionContext c, ProductionReport rep)
        {
            ManufacturingState fs = IndustryRuntime.Manufacturing; if (!fs.unlocked) { return; }
            order.Clear(); int slots = IndustryRuntime.MachineSlots;
            for (int i = 0; i < fs.machines.Count && i < slots; i++) order.Add(fs.machines[i]);
            order.Sort((a, b) => a.priority != b.priority ? a.priority.CompareTo(b.priority) : string.CompareOrdinal(a.id, b.id));
            double saving = c.ManufacturingSaving;
            for (int mi = 0; mi < order.Count; mi++)
            {
                Machine m = order[mi];
                if (!m.enabled) { m.status = MachineStatus.Disabled; continue; }
                if (string.IsNullOrEmpty(m.recipeId) || !RecipeCatalog.TryGet(m.recipeId, out RecipeDef r) || r.machineType != m.type) { m.status = MachineStatus.RecipeNotSelected; continue; }
                if (!MachineTypeAvailable(m.type) || !IndustryRuntime.AllMet(r.requirements, out _)) { m.status = MachineStatus.WaitingForUnlock; continue; }
                double T = MachineCycleSeconds(m, r, c); double left = dt; bool worked = false; long cycles = 0L;
                for (int guard = 0; guard < 4 && left > 1e-9; guard++)
                {
                    if (m.active)
                    {
                        double remaining = T - m.progress;
                        if (left + 1e-9 >= remaining) { left -= remaining; m.active = false; m.progress = 0d; Output(r, 1L, rep); cycles++; worked = true; continue; }
                        m.progress += left; left = 0d; worked = true; break;
                    }
                    long byTime = (long)Math.Floor((left + 1e-9) / T);
                    long can = MaxCycles(m, r, saving, Math.Max(1L, byTime));
                    if (can < 1L) { break; }                      // cannot start: missing inputs
                    if (byTime >= 1L)
                    {
                        long n = Math.Min(can, byTime);
                        Consume(m, r, saving, n, rep); Output(r, n, rep); cycles += n; left -= n * T; worked = true;
                        continue;
                    }
                    else { Consume(m, r, saving, 1L, rep); m.active = true; m.progress = left; left = 0d; worked = true; break; }       // start a partial cycle
                }
                m.lifetimeCycles += cycles; rep.cycles += cycles;
                if (cycles > 0L && r.outputs.Length > 0) { MaterialDef od = MaterialCatalog.Get(r.outputs[0].id); rep.Xp("manufacturing", cycles * (1d + (od != null ? od.tier : 1) * 0.5d)); }
                if (left > 1e-6 && !m.active)
                {
                    m.status = MachineStatus.MissingInputs;
                    for (int i = 0; i < r.inputs.Length; i++)
                    {
                        long av = Math.Max(0L, IndustryRuntime.Materials.Get(r.inputs[i].id) - (fs.reserves.TryGetValue(r.inputs[i].id, out long res) ? res : 0L));
                        if (av < r.inputs[i].amount) { rep.shortageSeconds.TryGetValue(r.inputs[i].id, out double sv); rep.shortageSeconds[r.inputs[i].id] = sv + left; break; }
                    }
                }
                else m.status = worked ? MachineStatus.Producing : MachineStatus.Idle;
            }
        }

        // ---------------------------------------------------------------------------------- research

        public static bool TryStartNext(ResearchState rs, ProductionReport rep, out ActiveResearch started)
        {
            started = null;
            if (!rs.unlocked || rs.active.Count >= IndustryRuntime.ResearchStations) return false;
            for (int i = 0; i < rs.queue.Count; i++)
            {
                ResearchNode n = ResearchCatalog.Get(rs.queue[i]);
                if (n == null || !n.available) { rs.queue.RemoveAt(i); i--; continue; }
                int rank = rs.Rank(n.id) + CountActive(rs, n.id) + 1;
                if (rank > n.maxRank) { rs.queue.RemoveAt(i); i--; continue; }
                if (!PrereqsMet(n, rs) || !IndustryRuntime.AllMet(n.requirements, out _)) continue;
                var costs = new List<Cost>(); ResearchCatalog.CostFor(n, rank, costs, out double money);
                if (!IndustryContext.Pay(money, costs)) continue;                    // waits for resources; later affordable items may start first (deterministic: queue order)
                var a = new ActiveResearch { nodeId = n.id, rank = rank, elapsed = 0d, duration = ResearchCatalog.DurationFor(n, rank), paidMoney = money };
                a.paid.AddRange(costs); rs.active.Add(a); rs.queue.RemoveAt(i); started = a;
                return true;
            }
            return false;
        }

        public static int CountActive(ResearchState rs, string id) { int n = 0; for (int i = 0; i < rs.active.Count; i++) if (rs.active[i].nodeId == id) n++; return n; }

        public static bool PrereqsMet(ResearchNode n, ResearchState rs)
        {
            for (int i = 0; i < n.prereqs.Count; i++) if (rs.Rank(n.prereqs[i].id) < n.prereqs[i].rank) return false;
            return true;
        }

        private static void AdvanceResearch(double dt, ProductionContext c, ProductionReport rep)
        {
            ResearchState rs = IndustryRuntime.Research; if (!rs.unlocked) return;
            double speed = Math.Max(0.01d, c.ResearchSpeed);
            var snapshot = new List<ActiveResearch>(rs.active);
            for (int i = 0; i < snapshot.Count; i++) RunSlot(snapshot[i], dt, speed, rs, rep);
            while (rs.active.Count < IndustryRuntime.ResearchStations && TryStartNext(rs, rep, out ActiveResearch a)) RunSlot(a, dt, speed, rs, rep);
        }

        private static void RunSlot(ActiveResearch a, double wall, double speed, ResearchState rs, ProductionReport rep)
        {
            double budget = wall;
            for (int guard = 0; guard < 64 && a != null && budget > 1e-9; guard++)
            {
                double remaining = a.duration - a.elapsed, canDo = budget * speed;
                if (canDo + 1e-9 >= remaining)
                {
                    double wallUsed = remaining / speed; budget -= wallUsed; rep.researchSecondsProcessed += remaining; rep.Xp("research", remaining * 0.08d);
                    Complete(a, rs, rep); a = null;
                    if (TryStartNext(rs, rep, out ActiveResearch next)) a = next;
                }
                else { a.elapsed += canDo; rep.researchSecondsProcessed += canDo; rep.Xp("research", canDo * 0.08d); budget = 0d; }
            }
        }

        private static void Complete(ActiveResearch a, ResearchState rs, ProductionReport rep)
        {
            rs.active.Remove(a);
            rs.ranks[a.nodeId] = Math.Max(rs.Rank(a.nodeId), a.rank);                // completed research is never lost
            rep.researchCompleted.Add(a.nodeId + ":" + a.rank);
            IndustryRuntime.AddCount("research_completed", 1);
        }

        /// <summary>Called after a settlement: applies the side effects that must not happen inside the loop (stat refresh, blueprints, toasts, skill XP).</summary>
        public static void Finish(ProductionReport rep, bool announce)
        {
            if (rep.researchCompleted.Count > 0)
            {
                IndustryRuntime.AddCount("research_seconds", rep.researchSecondsProcessed);
                ProgressionRuntime.NotifyBonusesChanged();
                IndustryRuntime.RefreshBlueprints(announce);
                if (announce) foreach (string s in rep.researchCompleted) { ResearchNode n = ResearchCatalog.Get(s.Substring(0, s.IndexOf(':'))); if (n != null) { IndustryRuntime.RaiseToast("Research complete: " + n.name); IndustryRuntime.RaiseMilestone("research", n.name); } }
            }
            else if (rep.researchSecondsProcessed > 0d) IndustryRuntime.AddCount("research_seconds", rep.researchSecondsProcessed);
            foreach (var kv in rep.mined) IndustryRuntime.AddCount("mined_units", kv.Value);
            if (rep.cycles > 0d) IndustryRuntime.AddCount("machine_cycles", rep.cycles);
            foreach (var kv in rep.skillXp) if (kv.Value > 0d) ProgressionRuntime.GrantSkillXp(kv.Key, kv.Value, 0d);
            IndustryRuntime.Materials.RaiseChanged();
            IndustryRuntime.RaiseChanged();
        }

        // ---------------------------------------------------------------------------------- offline

        public sealed class OfflineReport
        {
            public bool processed; public double awaySeconds, eligibleSeconds, capSeconds; public bool capReached;
            public ProductionReport production = new ProductionReport();
            public Dictionary<string, int> levelsBefore = new Dictionary<string, int>(); public Dictionary<string, int> levelsAfter = new Dictionary<string, int>();
            public bool ShowPanel { get { return processed && awaySeconds >= 10d && production.Any; } }
        }

        /// <summary>Settles the time since the last settlement: up to the offline cap, in chunks, with the settings captured at the start (no retroactive bonuses). Safe with a missing, future or absurd timestamp.</summary>
        public static OfflineReport SettleOffline(long nowUnix, double chunk = OfflineChunk)
        {
            var rep = new OfflineReport(); long last = IndustryRuntime.LastSettledUnix; IndustryRuntime.LastSettledUnix = nowUnix;     // set first: a crash or reload can never pay twice
            if (last <= 0L || nowUnix <= last) return rep;
            double away = (double)nowUnix - last; double cap = IndustryRuntime.OfflineCapSeconds;
            rep.processed = true; rep.awaySeconds = away; rep.capSeconds = cap; rep.eligibleSeconds = Math.Min(away, cap); rep.capReached = away > cap;
            foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) rep.levelsBefore[d.Id] = ProgressionRuntime.Skills.Level(d);
            ProductionContext ctx = ProductionContext.Capture();
            double remaining = rep.eligibleSeconds; chunk = Math.Max(1d, chunk);
            while (remaining > 1e-9) { double step = Math.Min(chunk, remaining); Advance(step, ctx, rep.production); remaining -= step; }
            Finish(rep.production, false);
            foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) rep.levelsAfter[d.Id] = ProgressionRuntime.Skills.Level(d);
            IndustryRuntime.AddCount("offline_seconds_settled", rep.eligibleSeconds);
            return rep;
        }
    }
}
