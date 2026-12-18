// Optional side story. Only these two scalars ride the normal host snapshot.
// No reference to lift, keycard, ending, save preferences, or main quest clock.
namespace LastShutter
{
    internal sealed partial class CoopSessionState
    {
        // 0 in its can, 1 threaded / power cut, 2 motor on, 3 final still in gate, 4 archived.
        public int film17Phase;
        public float film17Seconds;
        internal const float Film17Length = 12f;
        internal const int Film17Pickup = 80, Film17Run = 81, Film17Cut = 82, Film17File = 83;

        internal bool Screening17Valid()
        {
            if (film17Phase < 0 || film17Phase > 4 ||
                !(film17Seconds >= 0f && film17Seconds <= Film17Length)) return false;
            if (film17Phase == 0) return film17Seconds == 0f;
            return film17Phase >= 3 ? film17Seconds == Film17Length : film17Seconds < Film17Length;
        }

        // Discrete commands, not a toggle: two players hitting RUN/CUT together never undo each other.
        internal bool Film17Use(int target, bool shiftPower)
        {
            switch (target)
            {
                case Film17Pickup: if (film17Phase != 0) return false; film17Phase = 1; return true;
                case Film17Run: if (!shiftPower || film17Phase != 1) return false; film17Phase = 2; return true;
                case Film17Cut: if (film17Phase != 2) return false; film17Phase = 1; return true;
                case Film17File: if (film17Phase != 3) return false; film17Phase = 4; return true;
                default: return false;
            }
        }

        // Host/solo only. Returning true only on the final frame avoids a forced snapshot every tick.
        internal bool Film17Advance(float dt)
        {
            if (film17Phase != 2 || !(dt > 0f) || float.IsInfinity(dt)) return false;
            film17Seconds += dt;
            if (film17Seconds < Film17Length - .00005f) return false;
            film17Seconds = Film17Length;
            film17Phase = 3;
            return true;
        }
    }
}
