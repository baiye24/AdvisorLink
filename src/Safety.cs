#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Game;
using SpireAdvisor.Ui;
using SpireHost.Driver;

namespace AdvisorLink;

public static partial class Bridge
{
    static void InstallSafety()
    {
        // Tick also clicks dialogs, advances conversations and opens shops without Assist.
        Hook(typeof(AutoPlay), nameof(AutoPlay.Tick), nameof(AllowAutoTick));
        h.Patch(AccessTools.Method(typeof(Assist), nameof(Assist.Apply)),
            prefix: new HarmonyMethod(typeof(Bridge), nameof(BeginAssist)),
            finalizer: new HarmonyMethod(typeof(Bridge), nameof(EndAssist)));
        Hook(typeof(Assist), nameof(Assist.Frames), post: nameof(GuardAssistWait));
        Hook(typeof(AsyncActivityTracker), nameof(AsyncActivityTracker.WaitPendingShopRelicFlashesAsync),
            post: nameof(GuardAssistWait));
        Hook(typeof(Assist), nameof(Assist.TryDismissFtueModal), nameof(AllowControls));
        Hook(typeof(Assist), nameof(Assist.DismissStuckHoverTips), nameof(AllowControls));

        // Keep polling key edges, including custom key bindings and controller sticks.
        Hook(typeof(AdvisorLoop), "Keys", nameof(SyncControlMode));
        Hook(typeof(AdvisorLoop), "ToggleAutoPlay", nameof(AllowControls));
        Hook(typeof(AdvisorLoop), "AssistFromTouch", nameof(AllowControls));
        Hook(typeof(AdvisorLoop), "TryAssistTop", nameof(AllowControls));
        Hook(typeof(AdvisorLoop), nameof(AdvisorLoop.AssistTop), nameof(AllowTopAssist));
        Hook(typeof(TouchBar), "ApplyTexts", post: nameof(SyncTouchControls));
        Hook(typeof(SettingsPanel), "AddTogglePill", nameof(GuardControlSetting), nameof(BindControlSetting));
    }

    sealed class ControlMode
    {
        internal static readonly ConditionalWeakTable<AutoPlay, ControlMode> Modes = new();
        internal static readonly AsyncLocal<RunState?> AssistRun = new();
        internal bool Multiplayer;
        internal bool WasEnabled;
    }

    static bool AllowControls() => !Coop();

    static bool AllowAutoTick(AutoPlay __instance)
    {
        if (!Coop()) return true;
        __instance.ResetPending();
        return false;
    }

    static bool AllowTopAssist(AdvisorLoop __instance) =>
        !Coop() && __instance.AskDecision is { } decision && CanAssist(decision);

    static bool BeginAssist(Decision __0, out RunState? __state)
    {
        __state = ControlMode.AssistRun.Value;
        if (Coop() || Assist.Running || !CanAssist(__0)) return false;
        // The scanner reuses Decision, so capture the run itself before the first await.
        ControlMode.AssistRun.Value = __0.Episode.Run;
        return true;
    }

    static void EndAssist(RunState? __state) => ControlMode.AssistRun.Value = __state;

    static void GuardAssistWait(ref Task __result)
    {
        // Apply starts a fire-and-forget async chain. Only that chain inherits the run.
        if (ControlMode.AssistRun.Value is { } run)
            __result = ResumeInSameRun(__result, run);
    }

    static async Task ResumeInSameRun(Task wait, RunState run)
    {
        await wait;
        // Assist.Run catches cancellation and clears its Running flag in finally.
        if (Coop() || run.Players.Count != 1 || !ReferenceEquals(run, RunManager.Instance?.DebugOnlyGetState()))
            throw new OperationCanceledException("Advisor assist stopped after a run change.");
    }

    static void SyncControlMode(AdvisorLoop __instance, AutoPlay ____autoPlay,
        TouchBar? ____touchBar, SettingsPanel ____settings)
    {
        var mode = ControlMode.Modes.GetValue(____autoPlay, static _ => new ControlMode());
        bool multiplayer = Coop();
        if (mode.Multiplayer == multiplayer) return;
        mode.Multiplayer = multiplayer;
        if (multiplayer) mode.WasEnabled = ____autoPlay.Enabled;
        ____autoPlay.Enabled = !multiplayer && mode.WasEnabled;
        ____autoPlay.ResetPending();
        // These are live controls only. Never persist the multiplayer lock in solo settings.
        if (____touchBar != null)
        {
            ____touchBar.SetAutoPlayEnabled(____autoPlay.Enabled);
            // SetAutoPlayEnabled skips refreshing when the old and new values are both off.
            AccessTools.Method(typeof(TouchBar), "ApplyTexts").Invoke(____touchBar, null);
        }
        if (____settings.Visible) ____settings.RefreshFromConfig();
        AccessTools.Method(typeof(AdvisorLoop), "UpdateHeaderModel").Invoke(__instance, null);
    }

    static void SyncTouchControls(Button ____assistBtn, Button ____autoBtn)
    {
        ____autoBtn.Disabled = Coop();
        if (!____autoBtn.Disabled) return; // ApplyTexts already restored the solo assist state.
        ____assistBtn.Disabled = true;
        ____assistBtn.Text = Labels.Chinese ? "联机只读" : "Advice only";
        ____assistBtn.TooltipText = ____autoBtn.TooltipText = Labels.Chinese
            ? "联机仅显示本地建议，请自行操作"
            : "Multiplayer shows local advice only. Play actions yourself.";
    }

    static void GuardControlSetting(string __1, ref Action<bool> __3, out bool __state)
    {
        // v0.4.2 builds both auto-play switches and the assist switch through this helper.
        __state = __1.StartsWith("自动爬塔 (", StringComparison.Ordinal)
            || __1.StartsWith("单步辅助 (", StringComparison.Ordinal)
            || __1.StartsWith("Auto-play (", StringComparison.Ordinal)
            || __1.StartsWith("Assist (", StringComparison.Ordinal);
        if (!__state) return;
        var change = __3;
        __3 = enabled => { if (!Coop()) change(enabled); };
    }

    static void BindControlSetting(string __1, Button __result, bool __state, List<Action> ____refreshers)
    {
        if (!__state) return;
        // Added after the original updater so reopening or rebuilding the panel is safe.
        ____refreshers.Add(() =>
        {
            __result.Disabled = Coop();
            if (__result.Disabled)
                __result.Text = __1 + (Labels.Chinese ? "  联机禁用" : "  Solo only");
        });
    }
}
