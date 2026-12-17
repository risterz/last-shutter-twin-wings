using UnityEngine;

namespace LastShutter
{
    // A retry transfers one earned pass between consecutive instances of the
    // same scene. No inventory snapshot, Unity object or profile save survives.
    public sealed class DispatchCheckpoint
    {
        // Clear of the lectern and escalator, looking at both the powered
        // reader and the feed diagram. Travel settles the capsule on L2.
        public static Vector3 Spawn => new Vector3(-3.78f, 4.03f, 34.20f);
        public const float Yaw = 0f;

        // Only the director of the current load may issue the next ticket.
        // The active token has no references back to that director or scene.
        static DispatchCheckpoint active;
        // A Dispatch practice retry keeps this run's assignment, not its inventory.
        internal int NightSeed { get; set; } = -1;
        int scene;
        bool bound, earned, queued;

        // The project permits entering Play without a domain reload. An editor
        // stop between queuing and Awake must not start the next Play in practice.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => active = null;

        public bool Available => active == this && earned && !queued;

        // Once per new SliceDemo.Awake, before any title or intro. Even a
        // wrong-scene load discards the old request rather than carrying it on.
        public bool Consume(int buildIndex)
        {
            if (bound) return false;
            bound = true;
            scene = buildIndex;
            earned = active != null && active.queued && active.scene == scene && scene >= 0;
            NightSeed = earned ? active.NightSeed : -1;
            if (active != null) active.Clear();
            active = this;
            return earned;
        }

        // Called only from the successful, stage- and reach-checked pass pickup.
        public void Earn()
        {
            if (active == this && scene >= 0 && !queued) earned = true;
        }

        public bool TryQueue(bool caught)
        {
            if (!caught || !Available) return false;
            queued = true;
            return true;
        }

        // A full restart, explicit exit or failed load cancels a pending retry.
        // Do not clear in OnDestroy: the next Awake still needs the request.
        public void Clear()
        {
            NightSeed = -1;
            queued = earned = false;
        }
    }
}
