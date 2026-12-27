#nullable disable
using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;
using MegaCrit.Sts2.Core.Combat;

namespace AdvisorLink;

public static partial class Bridge
{
    // Only use the C# snapshot/search engine from SpireAutopilot 0.5.42 Android.
    // Do not start Entry, SolverController, the deployment loop or network services.
    sealed class CombatKernel
    {
        readonly Assembly engine;
        readonly MethodInfo capture, solve, stamp;
        readonly object thresholds, display, policy, damage;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Type Kind(string name) => engine.GetType("CombatSolver." + name, true);
        MethodInfo Method(string type, string name) =>
            Kind(type).GetMethod(name, Static) ?? throw new MissingMethodException(type, name);
        object Create(string name, params object[] args) => Activator.CreateInstance(Kind(name), args);
        object Mode(string type, string value) => Enum.Parse(Kind(type), value);
        static void Set(object obj, string name, object value) => obj.GetType().GetProperty(name).SetValue(obj, value);

        public CombatKernel()
        {
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name is
                "SpireAutopilot" or "SpireAutopilot.CombatSolver" or "CombatSolver"))
                throw new InvalidOperationException("Disable the standalone solver and SpireAutopilot before using this setting.");
            var owner = typeof(Bridge).Assembly;
            using var stream = owner.GetManifestResourceStream("AdvisorLink.CombatSolver.dll")
                ?? throw new FileNotFoundException("Missing bundled CombatSolver.");
            engine = AssemblyLoadContext.GetLoadContext(owner).LoadFromStream(stream);
            // The embedded game-state importer selects the local hero throughout,
            // except for this one card-upgrade budget which assumes a solo roster.
            h.Patch(Method("MadScienceGrowth", "CaptureRemainingCapacity"),
                transpiler: new HarmonyMethod(Own(nameof(LocalGrowthOwner))));
            capture = Method("CombatRootSnapshot", "Capture");
            solve = Method("HotSearch.HotSearchCoordinator", "Solve");
            stamp = Method("LiveCombatStamp", "Capture");
            thresholds = Activator.CreateInstance(Kind("PotionHpThresholds"));
            // Advisor supplies its own localized text. No solver UI, Godot nodes or
            // language catalogs should be read while the worker materializes actions.
            display = Method("SolverDisplayNames", "CreateEmptyForTest").Invoke(null, null);
            damage = Create("BattleDamageSnapshot", 0, 0, 0, Array.Empty<string>(), 0);
            const int ms = 1200;
            var profile = Create("SolverSearchProfile", 48, 8000, 48, 12, 16, ms);
            var potionMode = Mode("SolverPotionPolicy", "Smart");
            var potions = Create("PotionStrategySnapshot", potionMode, Array.CreateInstance(Kind("PotionSlotDirective"), 0));
            Action<string> discard = _ => { };
            var diagnostics = Create("SearchDiagnosticsSink", discard, discard);
            var hp = Mode("BossHpStrategy", "MinimizeHpLoss");
            policy = Create("SearchPolicySnapshot", profile, potionMode, potions, false, false,
                true, false, 1, ms, false, null, hp, hp, 0, diagnostics);
            Set(policy, "AdaptiveEscalationEnabled", false);
            Set(policy, "EnableAnytimePortfolio", false);
            Set(policy, "TranspositionEntryLimit", 32768);
            Set(policy, "MaxCombatSolveSeconds", ms / 1000d);
        }

        public object Capture(CombatState state) => capture.Invoke(null, new object[] {state, false, thresholds, null});
        public bool Unchanged(object root, CombatState state) =>
            Equals(CombatPlanValue(root, "LiveStamp"), stamp.Invoke(null, new object[] {state}));
        public object Search(object root, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var result = solve.Invoke(null, new object[] {root, display, damage, policy, token, null, null});
            token.ThrowIfCancellationRequested();
            return result;
        }
    }
    static IEnumerable<CodeInstruction> LocalGrowthOwner(IEnumerable<CodeInstruction> instructions)
    {
        int hits = 0;
        foreach (var ins in instructions)
        {
            if (ins.opcode == OpCodes.Call && ins.operand is MethodInfo m &&
                m.DeclaringType == typeof(Enumerable) && m.Name == nameof(Enumerable.Single) &&
                m.ReturnType == typeof(Player) && m.GetParameters().Length == 1)
            {
                ins.operand = Own(nameof(GrowthOwner));
                hits++;
            }
            yield return ins;
        }
        if (hits != 1) throw new InvalidProgramException("Unexpected CombatSolver growth calculation");
    }

    static Player GrowthOwner(IEnumerable<Player> players)
    {
        var roster = players as IReadOnlyList<Player> ?? players.ToArray();
        int seat = FindSeat(roster);
        return seat >= 0 ? roster[seat] : throw new InvalidOperationException("Unknown local combat seat");
    }

    static readonly Lazy<CombatKernel> combatKernel = new(() => new CombatKernel());
    static object CaptureSearch(CombatState state) => combatKernel.Value.Capture(state);
    static object SolveCombat(object snapshot, CancellationToken cancellation) =>
        combatKernel.Value.Search(snapshot, cancellation);
}
