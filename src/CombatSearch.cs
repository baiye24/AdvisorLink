#nullable disable
using System;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using SpireAdvisor;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Ui;
using SpireHost.Driver;

namespace AdvisorLink;

public static partial class Bridge
{
    // Keep the original neural result (including probabilities and masked rows)
    // intact. Only put a verified, available action first for the existing UI.
    static JsonObject RankCombat(JsonObject reply, int row)
    {
        if (row < 0 || reply?["ok"]?.GetValue<bool>() != true ||
            reply["actions"] is not JsonArray actions) return reply;
        int at = -1;
        for (int i = 0; i < actions.Count; ++i)
        {
            if (actions[i]?["row"]?.GetValue<int>() != row) continue;
            if (at >= 0 || actions[i]["banned"]?.GetValue<bool>() == true) return reply;
            at = i;
        }
        if (at < 0) return reply;
        var ranked = (JsonObject)reply.DeepClone();
        if (at > 0)
        {
            var copy = (JsonArray)ranked["actions"];
            var first = copy[at];
            copy.RemoveAt(at);
            copy.Insert(0, first);
        }
        // These fields belong to the pre-search random sample, not to the selected plan.
        ranked.Remove("sample_temperature");
        ranked.Remove("sample_probability");
        ranked.Remove("sample_count");
        ranked.Remove("sample_original_row");
        ranked["advisorlink_combat"] = true;
        return ranked;
    }

    static void ResetCombatSearch()
    {
        DropCombatJob();
        RescanCombat(Entry.Loop);
    }

    static void RescanCombat(AdvisorLoop loop)
    {
        if (loop == null) return;
        var state = Traverse.Create(loop);
        // Busy scans clear AskDecision but leave the last displayed decision cached.
        if (state.Field("_shownKind").GetValue<DecisionKind>() != DecisionKind.Combat) return;
        state.Field("_lastHash").SetValue(0UL);
        state.Field("_shownSerial").SetValue(-1L);
        state.Field("_reply").SetValue(null);
        state.Field("_rawReply").SetValue(null);
        state.Field("_askedReply").SetValue(null);
        state.Field("_lastMarked").SetValue(-1L);
        loop.RequestImmediateScan();
    }

    sealed class CombatJob
    {
        public readonly AdvisorLoop Loop;
        public readonly long Serial;
        public readonly ulong Hash;
        public readonly CombatState State;
        public readonly int Seat;
        public readonly object Snapshot;
        public readonly CancellationTokenSource Stop = new();
        public readonly Stopwatch Clock = Stopwatch.StartNew();
        public readonly Task<object> Work;
        public CombatJob(AdvisorLoop loop, long serial, CombatState state, int seat)
        {
            Loop = loop;
            Serial = serial;
            Hash = loop.DecisionHash;
            State = state;
            Seat = seat;
            Snapshot = CaptureSearch(state);
            var token = Stop.Token;
            Stop.CancelAfter(2500);
            Work = Task.Run(() => SearchOne(Snapshot, token), token);
        }
        public bool Matches(AdvisorLoop loop, long serial) =>
            Loop == loop && Serial == serial && Hash != 0 && Hash == loop.DecisionHash &&
            loop.AskDecision is { Kind: DecisionKind.Combat, Context: CombatContext c } d &&
            ReferenceEquals(c.State, State) && d.ActingSeat == Seat;
    }

    // Parallelize with ONNX, never with another CombatSolver search. Only the
    // main thread captures a state and resolves the returned action.
    static readonly SemaphoreSlim combatSlot = new(1, 1);
    static async Task<object> SearchOne(object snapshot, CancellationToken token)
    {
        await combatSlot.WaitAsync(token).ConfigureAwait(false);
        try { return SolveCombat(snapshot, token); }
        finally { combatSlot.Release(); }
    }
    static CombatJob combatJob;
    static void DropCombatJob()
    {
        var job = combatJob;
        if (job == null) return;
        combatJob = null;
        job.Stop.Cancel();
        job.Stop.Dispose();
        _ = job.Work.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
    }

    static void InstallCombatSearch()
    {
        Hook(typeof(AdvisorLoop), "Step", post: nameof(AfterCombatScan));
        Hook(typeof(AdvisorLoop), "PollReply", pre: nameof(WaitForSearch));
        Hook(typeof(AdvisorLoop), "ApplyPreferences", nameof(PreviousSolverPick), nameof(ApplyCombatResult));
        Hook(typeof(AdvisorLoop), "Dispose", pre: nameof(DropCombatJob));
        Hook(typeof(AdvisorLoop), "ResetRunState", pre: nameof(DropCombatJob));
        Hook(typeof(Hud), "SetContext", pre: nameof(ShowCombatSource));
    }

    static readonly System.Reflection.MethodInfo pollCombat = AccessTools.Method(typeof(AdvisorLoop), "PollReply");
    static bool pollingCombat;
    static bool WaitForSearch(AdvisorLoop __instance, long ____serial)
    {
        var job = combatJob;
        if (pollingCombat || job == null || !job.Matches(__instance, ____serial)) return true;
        // Do not expose a transient neural pick to Assist/AutoPlay. Consume the
        // reply only after the scanner has just rechecked the live decision.
        if (job.Work.IsCompleted || job.Clock.ElapsedMilliseconds >= 2500)
            __instance.RequestImmediateScan();
        return false;
    }

    static void AfterCombatScan(AdvisorLoop __instance, long ____serial, long ____shownSerial)
    {
        var loop = __instance;
        try
        {
            var d = loop.AskDecision;
            if (!CombatSearchEnabled || ____shownSerial == ____serial || loop.DecisionHash == 0 ||
                d is not { Kind: DecisionKind.Combat, Context: CombatContext c, Sealed: true } ||
                d.Actions.Count < 2 || c.State == null || !TryLocate(d.Episode?.Run, out var seat) ||
                seat != d.ActingSeat || !ReferenceEquals(LocalContext.GetMe(c.State), d.Episode.Run.Players[seat]))
            {
                DropCombatJob();
                return;
            }
            if (combatJob == null || !combatJob.Matches(loop, ____serial))
            {
                DropCombatJob();
                combatJob = new CombatJob(loop, ____serial, c.State, seat);
                return;
            }
            if (!combatJob.Work.IsCompleted && combatJob.Clock.ElapsedMilliseconds < 2500) return;
            try
            {
                pollingCombat = true;
                pollCombat.Invoke(loop, null);
            }
            finally { pollingCombat = false; }
            // ONNX may still be loading. In that case keep the completed job
            // for the next scan, without blocking either worker or the UI.
            if (loop.AskReply != null || combatJob?.Clock.ElapsedMilliseconds >= 2500) DropCombatJob();
        }
        catch (Exception ex)
        {
            DropCombatJob();
            CombatWarning(ex);
        }
    }

    static void PreviousSolverPick(JsonObject ____reply, out bool __state) =>
        __state = !pollingCombat && CombatSearchEnabled && ____reply?["advisorlink_combat"] != null;

    static void ApplyCombatResult(AdvisorLoop __instance, long ____serial,
        ref JsonObject ____reply, ref JsonObject ____askedReply, bool __state)
    {
        // Reapplying combat preferences from Settings re-ranks the unmodified
        // network response. Request a fresh decision instead of losing the solver.
        if (__state)
        {
            RescanCombat(__instance);
            return;
        }
        var job = combatJob;
        if (!CombatSearchEnabled || job == null || !pollingCombat ||
            !job.Matches(__instance, ____serial) || !job.Work.IsCompleted) return;
        try
        {
            var result = job.Work.GetAwaiter().GetResult();
            if (result == null || CombatPlanValue(result, "OnlyDeathRoutesFound") is true ||
                !combatKernel.Value.Unchanged(job.Snapshot, job.State)) return;
            var row = MatchCombat(__instance.AskDecision, result);
            var ranked = RankCombat(____reply, row);
            if (ReferenceEquals(ranked, ____reply)) return;
            ____reply = ____askedReply = ranked;
            Console.WriteLine($"[AdvisorLinkMobileONNX] CombatSolver #{job.Serial} seat={job.Seat} row={row} turns={CombatPlanValue(result, "SearchedTurns")} ms={job.Clock.ElapsedMilliseconds}");
        }
        catch (Exception ex) { CombatWarning(ex); }
    }

    static string lastCombatWarning;
    static void CombatWarning(Exception ex)
    {
        ex = ex.GetBaseException();
        if (ex is OperationCanceledException || lastCombatWarning == ex.Message) return;
        lastCombatWarning = ex.Message;
        Console.WriteLine($"[AdvisorLinkMobileONNX] CombatSolver fallback to ONNX: {ex.GetType().Name}: {ex.Message}");
    }

    static void ShowCombatSource(ref string __0)
    {
        if (string.IsNullOrEmpty(__0) || !CombatSearchEnabled ||
            Entry.Loop?.AskDecision?.Kind != DecisionKind.Combat) return;
        var reply = Entry.Loop.AskReply;
        if (reply == null) return;
        if (reply["advisorlink_combat"] != null)
            __0 = Labels.Chinese ? "战斗 · 求解首选 · 百分比为 ONNX 权重" : "Solver pick · % from ONNX";
        else
            __0 = "ONNX · " + __0;
    }
}
