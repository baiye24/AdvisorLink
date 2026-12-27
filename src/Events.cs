#nullable disable
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Game;
using SpireAdvisor.Ui;
using SpireHost.Driver;

namespace AdvisorLink;

public static partial class Bridge
{
    static bool predictEvents, eventWarning;
    static string eventConfigPath;
    static string combatConfigPath;
    static bool CombatSearchEnabled { get; set; }
    static PropertyInfo requestFrame;
    readonly record struct EventInput(byte[] Original, FrameSource Frames, Decision Decision,
                                      int Episode, int Step, int AutoSteps);
    [ThreadStatic] static EventInput eventInput;

    static void InstallEvents()
    {
        // The worker and its request record are internal in SpireAdvisorONNX 0.4.2.
        var worker = typeof(AdvisorLoop).Assembly.GetType("SpireAdvisor.Advisor.InferenceWorker", true);
        var request = AccessTools.Method(worker, "Post").GetParameters()[0].ParameterType;
        requestFrame = AccessTools.Property(request, "Frame");
        if (requestFrame?.PropertyType != typeof(byte[]) || !requestFrame.CanWrite)
            throw new MissingMemberException(request.FullName, "Frame");
        Hook(typeof(FrameSource), "Encode", post: nameof(RememberEvent));
        Hook(worker, "Post", pre: nameof(ForecastEvent));
        Hook(typeof(SettingsPanel), "AddPreferenceSettings", pre: nameof(AddEventPreference));
        Hook(typeof(SettingsPanel), "ResetDefaults", pre: nameof(ResetEventPreference));
    }

    static void AddEventPreference(SettingsPanel __instance, Control __0, bool __1,
                                   string ____configPath, float ____scale)
    {
        if (eventConfigPath == null)
        {
            eventConfigPath = Path.Combine(Path.GetDirectoryName(____configPath), "AdvisorLink.events.json");
            try
            {
                predictEvents = File.Exists(eventConfigPath) && File.ReadAllText(eventConfigPath).Trim() == "true";
            }
            catch (Exception ex)
            {
                Log.Warn("[AdvisorLink] Event prediction defaulted to off: " + ex.Message);
            }
        }
        var label = __1 ? "先古与问号事件预测" : "Predict Ancient and ? events";
        Func<bool> getter = () => predictEvents;
        Action<bool> setter = enabled => SetEventPreference(__instance, enabled);
        var button = (Button)AccessTools.Method(typeof(SettingsPanel), "AddTogglePill")
            .Invoke(__instance, new object[] { __0, label, getter, setter, true });
        button.CustomMinimumSize = new Vector2(0, Math.Max(40f, 44f * ____scale));
        button.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(15f * ____scale)));
        button.TooltipText = __1 ? "让模型参考可预测的事件结果，仅影响本人建议。"
                                : "Include predictable event outcomes in your own recommendations.";
        AddCombatPreference(__instance, __0, __1, ____configPath, ____scale);
    }

    static void ResetEventPreference(SettingsPanel __instance)
    {
        if (predictEvents) SetEventPreference(__instance, false);
        if (CombatSearchEnabled) SetCombatPreference(__instance, false);
    }

    static void AddCombatPreference(SettingsPanel panel, Control parent, bool zh, string configPath, float scale)
    {
        if (combatConfigPath == null)
        {
            combatConfigPath = Path.Combine(Path.GetDirectoryName(configPath), "AdvisorLink.combat.json");
            try
            {
                CombatSearchEnabled = File.Exists(combatConfigPath) && File.ReadAllText(combatConfigPath).Trim() == "true";
            }
            catch (Exception ex)
            {
                Log.Warn("[AdvisorLink] CombatSolver defaulted to off: " + ex.Message);
            }
        }
        string label = zh ? "战斗求解（CombatSolver）" : "Combat search (CombatSolver)";
        Func<bool> getter = () => CombatSearchEnabled;
        Action<bool> setter = enabled => SetCombatPreference(panel, enabled);
        var button = (Button)AccessTools.Method(typeof(SettingsPanel), "AddTogglePill")
            .Invoke(panel, new object[] { parent, label, getter, setter, true });
        button.CustomMinimumSize = new Vector2(0, Math.Max(40f, 44f * scale));
        button.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(15f * scale)));
        string hint = zh ? "未找到合法方案时，沿用 ONNX 建议。"
                         : "If no legal plan is found, ONNX advice is used.";
        var note = (Label)AccessTools.Method(typeof(SettingsPanel), "MakeLabel")
            .Invoke(panel, new object[] { parent, hint, 12, Hud.Muted, false });
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    static void SetCombatPreference(SettingsPanel panel, bool enabled)
    {
        bool saved = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(combatConfigPath));
            string temp = combatConfigPath + ".tmp";
            File.WriteAllText(temp, enabled ? "true" : "false");
            File.Move(temp, combatConfigPath, true);
            saved = true;
        }
        catch (Exception ex)
        {
            Log.Warn("[AdvisorLink] CombatSolver setting could not be saved: " + ex.Message);
        }

        CombatSearchEnabled = enabled;
        ResetCombatSearch();
        string text = saved
            ? (Labels.Chinese ? "战斗求解设置已保存" : "CombatSolver setting saved")
            : (Labels.Chinese ? "保存失败，本次运行仍生效" : "Could not save. Applied for this session.");
        AccessTools.Method(typeof(SettingsPanel), "ShowToast")
            .Invoke(panel, new object[] { text, saved ? Hud.Good : Hud.Bad, 2200d });
    }

    static void SetEventPreference(SettingsPanel panel, bool enabled)
    {
        bool saved = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(eventConfigPath));
            string temp = eventConfigPath + ".tmp";
            File.WriteAllText(temp, enabled ? "true" : "false");
            File.Move(temp, eventConfigPath, true);
            saved = true;
        }
        catch (Exception ex)
        {
            Log.Warn("[AdvisorLink] Event setting could not be saved: " + ex.Message);
        }

        predictEvents = enabled;
        eventInput = default;
        var loop = Entry.Loop;
        if (loop != null && Traverse.Create(loop).Field("_shownKind").GetValue<DecisionKind>() == DecisionKind.Event)
        {
            // Force a new reply, keeping _askedHash and _askedStep for the same open choice.
            var state = Traverse.Create(loop);
            state.Field("_lastHash").SetValue(0UL);
            state.Field("_shownSerial").SetValue(-1L);
            state.Field("_reply").SetValue(null);
            state.Field("_rawReply").SetValue(null);
            state.Field("_askedReply").SetValue(null);
            state.Field("_lastMarked").SetValue(-1L);
            loop.RequestImmediateScan();
            panel.Changed?.Invoke();
        }
        string text = saved
            ? (Labels.Chinese ? "事件预测设置已保存" : "Event setting saved")
            : (Labels.Chinese ? "保存失败，本次运行仍生效" : "Could not save. Applied for this session.");
        AccessTools.Method(typeof(SettingsPanel), "ShowToast")
            .Invoke(panel, new object[] { text, saved ? Hud.Good : Hud.Bad, 2200d });
    }

    // Keep the original observation for hashing, matching and history. The loop
    // may encode twice for a repeated choice, so capture the exact frame sent.
    static void RememberEvent(FrameSource __instance, Decision __0, int __1, int __2, int __3, byte[] __result)
    {
        eventInput = predictEvents && __0?.Kind == DecisionKind.Event && __0.Context is EventContext { Finished: false }
            ? new EventInput(__result, __instance, __0, __1, __2, __3) : default;
    }

    static EventContext CopyPage(EventContext page)
    {
        var copy = new EventContext
        {
            Event = page.Event, EventId = page.EventId, PageKey = page.PageKey,
            IsShared = page.IsShared, IsAncient = page.IsAncient, Finished = page.Finished
        };
        copy.SeatVotes.AddRange(page.SeatVotes);
        copy.PageVars.AddRange(page.PageVars);
        foreach (var src in page.Options)
        {
            var dst = copy.NextOption();
            dst.Index = src.Index;
            dst.Option = src.Option;
            dst.TextKey = src.TextKey;
            dst.IsLocked = src.IsLocked;
            dst.IsProceed = src.IsProceed;
            dst.WasChosen = src.WasChosen;
            dst.WillKillPlayer = src.WillKillPlayer;
            dst.Legal = src.Legal;
            dst.Synthesized = src.Synthesized;
            dst.Relic = src.Relic;
            dst.Vars.AddRange(src.Vars);
            dst.Models.AddRange(src.Models);
            dst.Cards.AddRange(src.Cards);
        }
        return copy;
    }

    static void ForecastEvent(object __0)
    {
        var input = eventInput;
        eventInput = default;
        var d = input.Decision;
        if (!predictEvents || d == null || !ReferenceEquals(Entry.Loop?.AskDecision, d) ||
            d.Kind != DecisionKind.Event || d.Context is not EventContext { Finished: false } page ||
            d.Actions.Count < 2) return;
        try
        {
            var player = page.Event?.Owner;
            var run = d.Episode?.Run;
            if (!ReferenceEquals(input.Original, requestFrame.GetValue(__0)) ||
                player == null || !LocalContext.IsMe(player) || !TryLocate(run, out int seat) ||
                d.ActingSeat != seat || !ReferenceEquals(run.Players[seat], player)) return;
            if (Coop() && page.IsShared && RunManager.Instance.EventSynchronizer.GetPlayerVote(player).HasValue)
                return;

            var forecast = CopyPage(page);
            using (PreviewCloneGuard.Enter(d)) EventForecast.Attach(forecast);
            static int Count(EventContext context) =>
                context.Options.Sum(o => o.Cards.Count + o.Models.Count + o.Vars.Count);
            int added = Count(forecast) - Count(page);
            if (added <= 0) return;

            // Re-encode only a detached decision with the same action order.
            var preview = new Decision(d.Kind, d.Source, d.ActingSeat, d.SubKind, forecast)
            {
                Episode = d.Episode, Sequence = d.Sequence, Nested = d.Nested,
                SeatMask = d.SeatMask, VerbMask = d.VerbMask
            };
            preview.Actions.AddRange(d.Actions);
            var frame = input.Frames.Encode(preview, input.Episode, input.Step, input.AutoSteps);
            requestFrame.SetValue(__0, frame);
            Log.Info($"[AdvisorLink] Event {page.EventId}: {added} forecast references, local seat {seat}");
        }
        catch (Exception ex)
        {
            if (eventWarning) return;
            eventWarning = true;
            Log.Warn("[AdvisorLink] Retained original event advice: " + ex.GetBaseException().Message);
        }
        finally
        {
            eventInput = default;
        }
    }
}
