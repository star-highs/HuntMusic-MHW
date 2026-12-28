using System;
using System.Threading;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Entities;

// Folded into the local SPL copy at build time. Never stack native enter/leave hooks with AutoReady.
// Quest event callbacks can come from other threads. Only update the
// map/actor candidate on the update thread. A newer event invalidates it.
internal static class QuestArrival
{
    static int enabled, ticket, pending, watching;
    // Use a distinct serial even when BetterINQ restarts the same quest on the same map.
    static int active, leaving, ending, questId;
    static uint candidate;
    static long next, stableSince;
    static int ready;
    internal static void Enable()
    {
        AppContext.SetSwitch("HuntMusic.AutoReadyArrival", true);
        Interlocked.Exchange(ref enabled, 1);
    }
    internal static bool Enabled() => enabled != 0;

    // Abandon/Return can arrive on a worker. Defer dispatch until update,
    // or drain before the next accept/depart if no update occurs in between.
    internal static void RequestLeave()
    {
        Cancel();
        int id = Interlocked.CompareExchange(ref active, 0, 0);
        if (id != 0) Interlocked.Exchange(ref leaving, id);
    }

    // Completion/failure starts the result countdown, not an immediate exit.
    internal static void Results()
    {
        Cancel();
        Interlocked.Exchange(ref ending, Interlocked.CompareExchange(ref active, 0, 0));
    }

    static void Flush(int id)
    {
        int previous = questId;
        if (id == 0 || Interlocked.CompareExchange(ref active, 0, id) != id) return;
        Interlocked.CompareExchange(ref leaving, 0, id);
        Interlocked.CompareExchange(ref ending, 0, id);
        Interlocked.CompareExchange(ref pending, 0, id);
        Log.Info("[HM-AR3] delivering OnQuestLeave");
        NotifyLeave(previous);
    }

    internal static void BeforeAccept()
    {
        Cancel();
        int id = Interlocked.CompareExchange(ref active, 0, 0);
        if (id != 0 && (leaving == id || ending == id)) Flush(id);
    }

    internal static void Begin()
    {
        if (enabled == 0) return;
        BeforeAccept();
        int id = Interlocked.Increment(ref ticket);
        if (id == 0) id = Interlocked.Increment(ref ticket);
        questId = Quest.CurrentQuestId;
        Interlocked.Exchange(ref active, id);
        Interlocked.Exchange(ref pending, id);
    }
    internal static void Cancel() { Interlocked.Exchange(ref pending, 0); }

    // SPL's Stage enum groups villages in 3xx, rooms and training in 5xx.
    // Ignore null/loading maps, character creation and the debug room.
    static bool Hunt(uint stage) =>
        (stage >= 101 && stage < 200) || (stage >= 201 && stage < 300) ||
        (stage >= 400 && stage < 500 && stage != 407 && stage != 408);

    static bool Stable(int id, uint stage, long now)
    {
        if (watching != id || candidate != stage || now < stableSince || now > next + 450)
        {
            watching = id;
            candidate = stage;
            stableSince = now;
            ready = 0;
        }
        next = now + 75;
        return Hunt(stage) && now - stableSince >= 500;
    }

    static bool Confirm(int id, bool present)
    {
        ready = present ? ready + 1 : 0;
        return ready >= 3 && Interlocked.CompareExchange(ref pending, 0, id) == id;
    }

    // Replaced at build time with the managed notification loop extracted
    // from Quest.EnterQuestHook. No game function is called by that loop.
    static void Notify() { throw new NotImplementedException(); }

    static void NotifyLeave(int previous) { throw new NotImplementedException(); }

    internal static void Poll()
    {
        if (enabled == 0) return;
        int running = Interlocked.CompareExchange(ref active, 0, 0);
        if (running == 0) return;
        if (leaving == running || (ending == running &&
            ((Quest.SingletonInstance is not null && Quest.CurrentQuestId != questId) ||
             (Area.SingletonInstance is not null && !Hunt((uint)Area.CurrentStage)))))
        {
            Flush(running);
            return;
        }
        int id = Interlocked.CompareExchange(ref pending, 0, 0);
        if (id == 0) return;
        long now = Environment.TickCount64;
        if (id == watching && now < next && now >= stableSince) return;
        if (Area.SingletonInstance is null || Quest.SingletonInstance is null)
        {
            Stable(id, 0, now);
            return;
        }
        if (!Stable(id, (uint)Area.CurrentStage, now)) return;
        if (!Confirm(id, Player.SingletonInstance is not null && Player.MainPlayer is not null)) return;
        Log.Info("[HM-AR3] map and hunter ready, delivering OnQuestEnter");
        Notify();
    }
}
