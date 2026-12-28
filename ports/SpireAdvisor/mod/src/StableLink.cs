using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Players;
using SpireAdvisor.Advisor;

namespace SpireAdvisor;

// The matched Windows port can call these directly, without relying on IL instruction offsets.
// With no bridge loaded, keep the upstream solo-only behavior.
public static class StableLink
{
    public static Func<IReadOnlyList<Player>, int>? LocatePlayer { get; set; }
    public static Func<AdvisorLoop, bool>? SuppressScan { get; set; }
    internal static int Seat { get; private set; }

    internal static bool TrySelect(IReadOnlyList<Player> players)
    {
        int seat = LocatePlayer?.Invoke(players) ?? (players.Count == 1 ? 0 : -1);
        Seat = seat < 0 ? 0 : seat;
        return seat >= 0 && seat < players.Count;
    }
}
