using System;
using System.Collections.Generic;
using IdleFactory.Run.Application;
using IdleFactory.Run.Content;
using IdleFactory.Run.Domain;
using IdleFactory.Run.Simulation;
using IdleFactory.Unity.Content;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>The two factory states of the slice (owner brief section 6).</summary>
    public enum X3FactoryPreset
    {
        Small = 0,
        Dense = 1,
    }

    /// <summary>One slot as the view needs it each frame, read from Core without allocation.</summary>
    public struct X3SlotState
    {
        public SlotStatus Status;
        public int TypeIndex;           // RunSession.MachineTypeId order, -1 when no machine
        public int Level;
        public MachineStateView View;   // valid when occupied
        public int UnlocksAtLevel;      // for a locked slot
    }

    /// <summary>
    /// F007-X3.1 slice (SPIKE ONLY): the slice's whole economy is the real <c>IdleFactory.Core</c> run, built from the shipped gameplay content exactly as
    /// <c>CoreGameFoundationBootstrap.InitializeRunRuntime</c> builds it (RunState, PermanentState, RunSession, RunCommands). The presets are reached by Core
    /// commands only (UpgradeFactory, UpgradeStorage, Build, Upgrade, Advance), never by writing state: a first pass with ample cash measures what the script costs,
    /// and the live run starts with exactly that cost plus a small play budget, so after the script the player holds the budget and nothing else.
    /// Gameplay rules are untouched: the slice adds no rule, it only issues the same commands as the game.
    /// </summary>
    public sealed class X3SliceGame
    {
        public const long StartUtcMs = 1_798_000_000_000L;
        public const string Miner = "machine.miner", Smelter = "machine.smelter", Press = "machine.press", Assembler = "machine.assembler";

        private readonly byte[] contentBytes;
        private RunCatalog catalog;
        private RunSession session;
        private RunCommands commands;
        private int nextId;
        private MachineStateView[] views = new MachineStateView[16];
        private int viewCount;
        private X3SlotState[] slots = new X3SlotState[16];
        private string[] typeIds = Array.Empty<string>();
        private string[] resourceIds = Array.Empty<string>();
        private long lastStructure = -1;
        private RunModifiers modifiers;

        public X3FactoryPreset Preset { get; private set; }
        public long PrestigeCount { get; private set; }
        public RunSession Session => session;
        public RunCommands Commands => commands;
        public RunCatalog Catalog => catalog;
        public int MaxSlots { get; private set; }
        public X3SlotState[] Slots => slots;
        public long SetupCost { get; private set; }
        public long PlayBudget { get; private set; }

        /// <summary>Raised after a machine changed level through a purchase: (slot, old level, new level).</summary>
        public event Action<int, int, int> Upgraded;

        /// <summary>Raised after a machine was built: (slot, machine type index).</summary>
        public event Action<int, int> Built;

        /// <summary>Raised after the hall level changed: new level.</summary>
        public event Action<int> Expanded;

        public X3SliceGame(byte[] gameplayContent)
        {
            contentBytes = gameplayContent ?? throw new ArgumentNullException(nameof(gameplayContent));
        }

        public static RunCatalog LoadCatalog(byte[] bytes)
        {
            var loaded = GameplayContentDispatcher.Load(bytes);
            if (!loaded.IsSuccess || loaded.RunCatalog == null)
            {
                throw new InvalidOperationException("gameplay content did not load: " + (loaded.Diagnostics.Count > 0 ? loaded.Diagnostics[0].Code : "unknown"));
            }

            return loaded.RunCatalog;
        }

        public string TypeId(int typeIndex) => typeIndex >= 0 && typeIndex < typeIds.Length ? typeIds[typeIndex] : null;

        public int TypeIndexOf(string machineId) => Array.IndexOf(typeIds, machineId);

        public int TypeCount => typeIds.Length;

        // ------------------------------------------------------------------ presets

        /// <summary>Builds the preset from scratch with the given prestige history (the era axis). Deterministic.</summary>
        public void Start(X3FactoryPreset preset, long prestigeCount)
        {
            if (catalog == null)
            {
                catalog = LoadCatalog(contentBytes);
                MaxSlots = catalog.FactoryLevels[catalog.FactoryLevels.Count - 1].SlotCount;
                if (slots.Length < MaxSlots)
                {
                    slots = new X3SlotState[MaxSlots];
                }
            }

            Preset = preset;
            PrestigeCount = Math.Max(0, prestigeCount);
            const long probeCash = 4_000_000_000_000L;
            var budget = preset == X3FactoryPreset.Small ? 160L : 9_000L;
            Open(probeCash);
            Script(preset);
            var spent = probeCash - session.ReadCash();
            Open(spent + budget);
            Script(preset);
            if (preset == X3FactoryPreset.Dense)
            {
                // after the cost probe: sale income must not hide setup cost
                foreach (var id in resourceIds)
                {
                    if (session.State.IsUnlocked(id) && session.State.Inventory.Units(id) > 0)
                    {
                        Must(commands.SellAll(id));
                    }
                }
            }

            SetupCost = spent;
            PlayBudget = session.ReadCash();
            lastStructure = -1;
            Refresh();
        }

        private void Open(long cash)
        {
            nextId = 1;
            var permanent = new PermanentState(catalog, 0, PrestigeCount);
            var start = NextRunStart.Compute(catalog, permanent);
            var state = new RunState(catalog, Id(900_000), 1, null, cash, 0, start.StorageLevel, 1, catalog.RunStart.InitialUnlocks);
            if (new RunSimulator(catalog).Advance(state, permanent, 0, StartUtcMs, null) != RunAdvanceResult.Ok)
            {
                throw new InvalidOperationException("the run could not start from the content");
            }

            session = new RunSession(catalog, state, permanent, StartUtcMs);
            modifiers = new RunModifiers(catalog);
            commands = new RunCommands(session, () => Id(nextId++), () => Id(800_000));
            typeIds = new string[session.MachineTypeCount];
            for (var i = 0; i < typeIds.Length; i++)
            {
                typeIds[i] = session.MachineTypeId(i);
            }

            var res = new List<string>(catalog.Resources.Keys);
            res.Sort(StringComparer.Ordinal);
            resourceIds = res.ToArray();
        }

        private static Guid Id(int n)
        {
            var b = new byte[16];
            BitConverter.GetBytes(n).CopyTo(b, 0);
            b[15] = 0x3a;
            return new Guid(b);
        }

        private void Script(X3FactoryPreset preset)
        {
            if (preset == X3FactoryPreset.Small)
            {
                // hall level 1 (4 slots): two miners, one smelter (it unlocks once ore was produced), one free slot
                Must(commands.Build(0, Miner));
                AdvanceSeconds(3);
                Must(commands.Build(1, Smelter));
                Must(commands.Build(2, Miner));
                Levels(0, 4);
                AdvanceSeconds(25);
                return;
            }

            // hall level 5 (12 slots), the largest store, every family and every build stage, one free slot
            for (var i = 0; i < 4; i++)
            {
                Must(commands.UpgradeFactory());
            }

            while (session.State.StorageLevel < catalog.StorageLevels.Count)
            {
                Must(commands.UpgradeStorage());
            }
            Must(commands.Build(0, Miner));
            AdvanceSeconds(2);
            var plan = new (int slot, string id, int level)[]
            {
                (0, Miner, 60), (1, Smelter, 30), (2, Miner, 12), (3, Press, 100), (4, Smelter, 5), (5, Press, 26),
                (6, Assembler, 10), (7, Miner, 1), (8, Smelter, 50), (9, Assembler, 2), (10, Press, 1),
            };
            foreach (var (slot, id, level) in plan)
            {
                if (slot != 0)
                {
                    Must(commands.Build(slot, id));
                }

                Levels(slot, level);
            }

            // a running factory: settle briefly, then sell the stock (the store would otherwise fill within minutes and stop most machines;
            // storage full stays reachable in play, and the small preset shows it sooner)
            AdvanceSeconds(20);
        }

        private void Levels(int slot, int level)
        {
            var guid = InstanceAt(slot);
            while (LevelAt(slot) < level)
            {
                Must(commands.Upgrade(guid));
            }
        }

        private static void Must<T>(RunCommandResult<T> r)
        {
            if (!r.IsSuccess)
            {
                throw new InvalidOperationException("slice setup command rejected: " + r.ReasonCode);
            }
        }

        private void AdvanceSeconds(double seconds)
        {
            var r = session.Advance((long)(seconds * 1000.0) * RunSession.TicksPerMs);
            if (!r.IsSuccess)
            {
                throw new InvalidOperationException("advance rejected: " + r.ReasonCode);
            }
        }

        // ------------------------------------------------------------------ live

        /// <summary>Advances the run by real seconds (the slice clock); returns false when Core rejects it.</summary>
        public bool Tick(float seconds)
        {
            if (session == null || seconds <= 0f)
            {
                return true;
            }

            var ok = session.Advance((long)(seconds * 1000.0 * RunSession.TicksPerMs)).IsSuccess;
            Refresh();
            return ok;
        }

        /// <summary>Re-reads every slot from Core (allocation-free after warm-up).</summary>
        public void Refresh()
        {
            var state = session.State;
            if (views.Length < state.Machines.Count)
            {
                views = new MachineStateView[state.Machines.Count * 2];
            }

            viewCount = session.CopyMachineStates(views);
            var slotCount = state.SlotCount;
            for (var s = 0; s < MaxSlots; s++)
            {
                slots[s].Status = s < slotCount ? SlotStatus.Empty : SlotStatus.Locked;
                slots[s].TypeIndex = -1;
                slots[s].Level = 0;
                slots[s].UnlocksAtLevel = s < slotCount ? 0 : UnlockLevelOf(s);
            }

            for (var i = 0; i < viewCount; i++)
            {
                var v = views[i];
                if (v.SlotIndex < 0 || v.SlotIndex >= MaxSlots)
                {
                    continue;
                }

                slots[v.SlotIndex].Status = SlotStatus.Occupied;
                slots[v.SlotIndex].TypeIndex = v.MachineTypeIndex;
                slots[v.SlotIndex].Level = v.Level;
                slots[v.SlotIndex].View = v;
            }

            lastStructure = session.StructureRevision;
        }

        private int UnlockLevelOf(int slot)
        {
            for (var i = 0; i < catalog.FactoryLevels.Count; i++)
            {
                if (slot < catalog.FactoryLevels[i].SlotCount)
                {
                    return i + 1;
                }
            }

            return catalog.FactoryLevels.Count + 1;
        }

        public int FactoryLevel => session.State.FactoryLevel;

        public int FactoryLevelCount => catalog.FactoryLevels.Count;

        public long Cash => session.ReadCash();

        public long StockTotal => session.State.Inventory.Total;

        public long StockCapacity => session.State.Inventory.Capacity;

        public Guid InstanceAt(int slot)
        {
            foreach (var m in session.State.Machines)
            {
                if (m.SlotIndex == slot)
                {
                    return m.InstanceId;
                }
            }

            return Guid.Empty;
        }

        public int LevelAt(int slot)
        {
            foreach (var m in session.State.Machines)
            {
                if (m.SlotIndex == slot)
                {
                    return m.Level;
                }
            }

            return 0;
        }

        public MachineSnapshot MachineSnapshotAt(int slot)
        {
            var f = RunSnapshots.Factory(session);
            var s = f.Slots[slot];
            return s.MachineIndex >= 0 ? f.Machines[s.MachineIndex] : null;
        }

        public RunFactorySnapshot FactorySnapshot() => RunSnapshots.Factory(session);

        /// <summary>
        /// Buys up to <paramref name="levels"/> levels of the slot's machine, one Core <c>Upgrade</c> per level (the game's own command; ×10/×25/Max are that many
        /// taps). Stops at the first rejection (cash, max level). Returns the levels bought; <paramref name="paid"/> is the cash spent and <paramref name="reason"/>
        /// the stopping reason (null when all were bought).
        /// </summary>
        public int BuyLevels(int slot, int levels, out long paid, out string reason)
        {
            paid = 0;
            reason = null;
            var guid = InstanceAt(slot);
            if (guid == Guid.Empty)
            {
                reason = RunReasons.CommandInvalid;
                return 0;
            }

            var before = LevelAt(slot);
            var bought = 0;
            while (bought < levels)
            {
                var r = commands.Upgrade(guid);
                if (!r.IsSuccess)
                {
                    reason = r.ReasonCode;
                    break;
                }

                paid += r.Value.CostPaid;
                bought++;
            }

            Refresh();
            if (bought > 0)
            {
                Upgraded?.Invoke(slot, before, before + bought);
            }

            return bought;
        }

        /// <summary>
        /// The cash the next <paramref name="levels"/> levels cost (no state change) and how many levels that is: Core's own price per level (the content cost table
        /// through <see cref="RunModifiers.TryUpgradeCost"/>, so research and industry cost effects apply exactly as in the Upgrade command, X3-09). For Max it counts
        /// the levels the current cash covers.
        /// </summary>
        public long PreviewCost(int slot, int levels, out int count)
        {
            count = 0;
            MachineInstance machine = null;
            foreach (var m in session.State.Machines)
            {
                if (m.SlotIndex == slot)
                {
                    machine = m;
                }
            }

            if (machine == null)
            {
                return 0;
            }

            var def = catalog.Machines[machine.MachineId];
            var cash = session.ReadCash();
            long total = 0;
            for (var level = machine.Level; count < levels && level < def.MaxLevel; level++)
            {
                if (!modifiers.TryUpgradeCost(session.State, session.Permanent, def.CostTable[level], def.Id, out var cost))
                {
                    break;
                }

                if (levels == int.MaxValue && total + cost > cash)
                {
                    break;
                }

                total += cost;
                count++;
            }

            return total;
        }

        public bool Build(int slot, int typeIndex, out string reason)
        {
            reason = null;
            var r = commands.Build(slot, TypeId(typeIndex));
            if (!r.IsSuccess)
            {
                reason = r.ReasonCode;
                return false;
            }

            Refresh();
            Built?.Invoke(slot, typeIndex);
            return true;
        }

        public bool Expand(out string reason)
        {
            reason = null;
            var r = commands.UpgradeFactory();
            if (!r.IsSuccess)
            {
                reason = r.ReasonCode;
                return false;
            }

            Refresh();
            Expanded?.Invoke(FactoryLevel);
            return true;
        }

        public bool SetActive(int slot, bool active)
        {
            var guid = InstanceAt(slot);
            var ok = guid != Guid.Empty && commands.SetActive(guid, active).IsSuccess;
            Refresh();
            return ok;
        }

        /// <summary>Sells all unlocked stock through Core; returns the cash received.</summary>
        public long SellAll()
        {
            var before = session.ReadCash();
            foreach (var id in resourceIds)
            {
                if (session.State.IsUnlocked(id) && session.State.Inventory.Units(id) > 0)
                {
                    commands.SellAll(id);
                }
            }

            Refresh();
            return session.ReadCash() - before;
        }

        public bool AutoSellAll(bool enabled)
        {
            var any = false;
            foreach (var id in resourceIds)
            {
                if (session.State.IsUnlocked(id))
                {
                    any |= commands.SetAutoSell(id, enabled).IsSuccess;
                }
            }

            Refresh();
            return any;
        }

        public bool AutoSellOn
        {
            get
            {
                foreach (var id in resourceIds)
                {
                    if (session.State.IsUnlocked(id) && session.State.IsAutoSell(id))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool StructureChangedSince(long revision) => session.StructureRevision != revision;

        public long StructureRevision => session.StructureRevision;
    }
}
