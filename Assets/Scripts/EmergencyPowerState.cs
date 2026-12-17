namespace LastShutter
{
    // Part of the host's replicated shift, not a separate quest clock.
    // The four seeded contacts still come from actual CCTV channels; a
    // sent bit means "the spotter deliberately read this one out".
    internal sealed partial class CoopSessionState
    {
        public int panel = -1, reader = -1, bypass = -1, calls;
        public float contactAt;
        internal const float ContactTime = 1.1f;
        internal bool FeedCut => installed && step >= 2 && !Powered;
        internal bool FeedLive => installed && step < 2;
        internal bool ManualReady => FeedCut && bypass >= 0 && clock - contactAt >= ContactTime;
        internal bool SupportReady(int actor) =>
            (uint)actor <= 1 && channels == 15 && down == 0 &&
            Locker(1-actor) < 0 && (FeedLive ? reader == 1-actor : ManualReady && bypass == 1-actor);

        internal bool ValidPower() =>
            (uint)calls <= 15 && (calls & ~channels) == 0 &&
            panel >= -1 && panel <= 1 && reader >= -1 && reader <= 1 && bypass >= -1 && bypass <= 1 &&
            contactAt >= 0 && contactAt <= clock && (bypass != -1 || contactAt == 0) &&
            (installed ? panel >= 0 : panel == -1 && channels == 0 && step == 0) &&
            (step == 0 || channels == 15) &&
            (reader < 0 || FeedLive && reader != panel && FreeSupport(reader)) &&
            (bypass < 0 || FeedCut && bypass != panel && FreeSupport(bypass));

        // Free() also tests for an end state. A loss can occur between the
        // last support sample and the end snapshot, so validate the guard's
        // physical state separately from whether new input is accepted.
        bool FreeSupport(int id) => (uint)id <= 1 && (down & (1 << id)) == 0 && Locker(id) < 0;

        // Sampled on host clock ticks and again immediately before a digit.
        // The host checks pose freshness, reach, station, and controls first.
        // Releasing the spring drops the circuit, never a completed contact.
        internal bool PowerCrew(int atMonitor, int onLever)
        {
            int watch = FeedLive && result == 0 && movie == 0 && FreeSupport(atMonitor) ? atMonitor : -1;
            int grip = FeedCut && result == 0 && movie == 0 && FreeSupport(onLever) ? onLever : -1;
            if (reader == watch && bypass == grip) return false;
            reader = watch;
            if (grip != bypass)
            {
                bypass = grip;
                contactAt = grip < 0 ? 0f : clock;
            }
            if (watch >= 0) panel = 1 - watch;
            else if (grip >= 0) panel = 1 - grip;
            return true;
        }

        internal bool ReadOut(int actor, int channel)
        {
            if (!Free(actor) || Locker(actor) >= 0 || (uint)channel > 3) return false;
            if (!FeedLive && !(ManualReady && actor == bypass && channel == step)) return false;
            int bit = 1 << channel;
            if ((channels & bit) == 0 || (calls & bit) != 0) return false;
            calls |= bit;
            return true;
        }

        internal bool Digit(int actor, int digit, CoopSeed night)
        {
            if ((uint)(digit-1) > 3 || !Available(actor, CoopId.Breaker) ||
                !SupportReady(actor) || movie != 0) return false;
            if (night.Contacts[step] != digit)
            {
                ++strikes;
                Changed(actor, 41); // audible mistake, no other quest state lost
                return true;
            }
            ++step;
            panel = actor;
            if (step == 2 || Powered) PowerCrew(-1, -1);
            if (Powered) flashAt = clock;
            Changed(actor, 40);
            return true;
        }
    }
}
