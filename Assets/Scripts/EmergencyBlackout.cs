using System;

namespace LastShutter
{
    // Per-run timeline only. The director supplies the same capped gameplay
    // delta as the objectives. Neither Unity wall time nor this object can
    // tick a pause, map/journal, cutscene, title or result screen.
    internal sealed class EmergencyBlackout
    {
        internal const float FadeInSeconds = .55f;
        internal const float HoldSeconds = 20f;
        internal const float FadeOutSeconds = 1.25f;
        internal const float TotalSeconds = FadeInSeconds + HoldSeconds + FadeOutSeconds;

        bool consumed;
        double elapsed, recoverAt = -1d;
        float recoverLevel;

        internal bool Active { get; private set; }
        internal float Darkness { get; private set; }
        internal float Elapsed => (float)elapsed;

        // Queue once at the real cartridge pickup. Visual time starts only
        // after the existing reveal film returns to normal play.
        internal void Trigger()
        {
            if (consumed) return;
            consumed = Active = true;
        }

        // Only tell the visual layer to write its lights during transitions.
        // During the hold, neither this layer nor the light adapter does scene work.
        internal bool Tick(float dt)
        {
            if (!Active || !(dt > 0f) || float.IsInfinity(dt)) return false;
            elapsed = Math.Min(TotalSeconds, elapsed + dt);
            float time = Elapsed;
            if (time >= TotalSeconds) return End();
            float next;
            if (recoverAt >= 0d)
            {
                float age = (float)(elapsed - recoverAt);
                if (age >= FadeOutSeconds) return End();
                next = recoverLevel * (1f - Smooth(age / FadeOutSeconds));
            }
            else
                next = time < FadeInSeconds ? Smooth(time / FadeInSeconds) :
                    time <= FadeInSeconds + HoldSeconds ? 1f :
                    1f - Smooth((time - FadeInSeconds - HoldSeconds) / FadeOutSeconds);
            if (next == Darkness) return false;
            Darkness = next;
            return true;
        }

        // If the player already restored the real feeds, let the fixtures
        // recover from their current brightness. There is no lighting gate
        // on the power interaction and an ongoing fade is never restarted.
        internal void RestoreSoon()
        {
            if (!Active || recoverAt >= 0d || Elapsed >= FadeInSeconds + HoldSeconds) return;
            if (Darkness == 0f) { End(); return; }
            recoverAt = elapsed;
            recoverLevel = Darkness;
        }

        internal bool End()
        {
            consumed = true;
            Active = false;
            bool changed = Darkness != 0f;
            Darkness = 0f;
            return changed;
        }

        static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }
    }
}

