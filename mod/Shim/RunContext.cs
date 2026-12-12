using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace SpireHost.Driver;

// The members of the host's RunContext / EpisodeCounters that the observation encoder reads, implemented for the real client.

/// <summary>Public win history (obs O3, GLOBAL 44-48): the host counts CombatManager.CombatWon; see SpireAdvisor.Game.WinHistory.</summary>
public sealed class EpisodeCounters
{
    public long CombatsWon;
    public int ElitesWon;
    public int BossesWon;
    public int LastWonRoomType = -1;
    public int LastWonTotalFloor = -1;
}

public sealed class RunContext
{
    public RunContext(RunState run, EpisodeCounters counters)
    {
        Run = run;
        Counters = counters;
    }

    public RunState Run { get; }

    public RunManager RunManager => RunManager.Instance;

    public EpisodeCounters Counters { get; }

    public static bool IsCoop => RunManager.Instance?.NetService?.Type is NetGameType.Host or NetGameType.Client;

    /// <summary>Returns the local player's seat, or -1 while a co-op run is still attaching.</summary>
    public static int FindLocalSeat(RunState run)
    {
        if (run.Players.Count == 1 && !IsCoop)
        {
            return 0;
        }
        return LocalContext.NetId is ulong netId ? run.GetPlayerSlotIndex(netId) : -1;
    }

    public static Player? FindLocalPlayer(RunState run)
    {
        int seat = FindLocalSeat(run);
        return seat >= 0 ? run.Players[seat] : null;
    }

    /// <summary>Public draw-pile position knowledge maintained by read-only Harmony hooks (DrawKnowledgeTracker).</summary>
    public DrawPileKnowledge DrawKnowledge { get; } = new DrawPileKnowledge();

    public bool IntentPerformed(Creature enemy) => SpireAdvisor.Game.IntentTracker.IntentPerformed(enemy);

    /// <summary>The potion popup's queued state as seen by the client.</summary>
    public bool IsPotionQueued(PotionModel potion) => potion.IsQueued;

    public DecisionKind SeatScreen(int seat) =>
        RunManager.InputSynchronizer.GetScreenType(Run.Players[seat].NetId) switch
        {
            NetScreenType.Map => DecisionKind.Map,
            NetScreenType.CardSelection => DecisionKind.CardSelect,
            NetScreenType.Rewards => DecisionKind.Reward,
            NetScreenType.SharedRelicPicking => DecisionKind.Treasure,
            NetScreenType.Room => Run.CurrentRoom switch
            {
                CombatRoom => DecisionKind.Combat,
                EventRoom => DecisionKind.Event,
                MerchantRoom => DecisionKind.Shop,
                RestSiteRoom => DecisionKind.Rest,
                TreasureRoom => DecisionKind.Treasure,
                _ => DecisionKind.None,
            },
            _ => DecisionKind.None,
        };

    public int SeatStatusBits(int seat)
    {
        Player player = Run.Players[seat];
        SeatStatus status = SeatScreen(seat) == DecisionKind.Map ? SeatStatus.Proceeded : SeatStatus.None;
        if (RunManager.MapSelectionSynchronizer.GetVote(player) != null)
        {
            status |= SeatStatus.VotedMap;
        }
        return (int)status;
    }
}
