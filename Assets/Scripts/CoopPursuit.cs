using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    internal struct GuardTarget
    {
        internal Vector3 Feet;
        internal bool Live, Hidden, Sprinting, Stale;
        internal float Speed;
    }

    // A host-only clock. A single 11 s broadcast produces several 1.45 s
    // pulses; its shared end time identifies the activation, not the pulse.
    // Pauses, reconnects and late frames cannot count the same lure twice.
    internal struct ShopperAttention
    {
        internal const float SightCommitment = 1.35f;
        const float ForgetAfter = 65f;
        float hold, broadcastEnd, broadcastAt;
        int repeats;

        internal bool Focused => hold > 0f;
        internal void Observe() => hold = SightCommitment;
        internal void ClearFocus() => hold = 0f;
        internal void Tick(float dt) => hold = Mathf.Max(0f, hold - dt);
        internal bool KeepTrail(bool stair) => Focused || stair;

        internal bool ShouldSwitch(bool visible, bool rivalSeen, bool reachableRival,
            float distance, float rivalDistance, bool protectedTrail)
        {
            if (!rivalSeen) return false;
            if (reachableRival) return !visible || rivalDistance < distance;
            // A distant person crossing an aisle during a blink of cover
            // is not a reason to abandon a chase. Nor is one late pose packet.
            if (!visible) return !protectedTrail;
            return rivalDistance + (protectedTrail ? 2.35f : 1.12f) < distance;
        }

        internal float ListenFor => repeats == 0 ? 11f : repeats == 1 ? 6f : 2.5f;
        internal float RadioMask => repeats == 0 ? 1.65f : repeats == 1 ? .80f : .30f;
        internal float RadioReach => repeats == 0 ? 1f : repeats == 1 ? .67f : .36f;
        internal bool Familiar => repeats > 0;
        internal bool LeaveBay => repeats < 2;

        internal bool Broadcast(float end, float now)
        {
            if (!(end > now)) return false;
            if (end != broadcastEnd)
            {
                repeats = broadcastEnd > 0f && now >= broadcastAt && now - broadcastEnd < ForgetAfter
                    ? Mathf.Min(2, repeats + 1) : 0;
                broadcastEnd = end;
                broadcastAt = now;
            }
            return now < broadcastAt + ListenFor;
        }

        // Classify a lost observation at a comb, not an unseen player's
        // current deck. Looking across the escalator is not boarding it.
        internal static int BoardingLane(Vector3 last, Vector3 velocity, bool upper)
        {
            float toward = upper ? -velocity.z : velocity.z;
            float remaining = upper ? last.z - Escalator.TopZ : Escalator.BottomZ - last.z;
            if (toward < .65f || remaining < 0f || remaining > 1.05f ||
                Mathf.Abs(velocity.x) > 1.35f * toward) return 0;
            float x = last.x + velocity.x * remaining / toward;
            if (Mathf.Abs(Mathf.Abs(x) - Escalator.LaneX) > .83f) return 0;
            return x < 0f ? -1 : 1;
        }
    }

    // Only the host owns observations and collisions. A remote pose is an
    // observation candidate, never permission to grab or to open a locker.
    public sealed partial class GhostPursuit
    {
        readonly GuardTarget[] guards = new GuardTarget[2];
        readonly List<Vector3> lostRoute = new List<Vector3>(12);
        bool coopAI, coopReplica;
        int tension;
        ShopperAttention attention;
        bool inferredEntry;
        float sampleAge;
        int nextWitness = -1;
        Vector3 nextFront, nextCentre;
        internal int TargetGuard { get; private set; }
        internal int PoseCode => daze > 0f ? 8 : (int)mood;
        internal float PoseSpeed => speed;
        internal Vector3 TargetFeet => coopAI ? guards[TargetGuard].Feet : player.transform.position;
        bool TargetHidden => coopAI ? !guards[TargetGuard].Live || guards[TargetGuard].Hidden : player.Hidden;
        bool TargetSprint => coopAI ? guards[TargetGuard].Sprinting : player.IsSprinting;
        bool GuardInBay => (guards[0].Live && guards[0].Feet.y < -3f) ||
                           (guards[1].Live && guards[1].Feet.y < -3f);

        bool ProtectSight => coopAI && evidence == Evidence.Sighting && memory > 0f &&
            attention.KeepTrail(seenFlight != 0 || OnFlight);
        bool PriorityEvidence => witnessed || CanSeePlayer || ProtectSight ||
            (daze <= 0f && (DirectSight(guards[0]) || DirectSight(guards[1])));
        internal float RadioBayWait => attention.ListenFor + 1f;

        internal bool RadioDistracts(float end, float now)
        {
            if (!coopAI || !armed || Paused || !attention.Broadcast(end, now)) return false;
            // The B1 director checks this before moving the Shopper back to G.
            // A broadcast never overrides a witnessed door, visible person or
            // committed stair crossing. A familiar third call won't empty B1.
            return !OnFlight && !PriorityEvidence &&
                   (!InBasement || attention.LeaveBay);
        }

        internal void Pair(bool host, int patrol)
        {
            coopAI = host; coopReplica = !host;
            SetNightPatrol(patrol);
            Paused = !host;
            attention = default;
            nextWitness = -1;
        }

        internal void FeedGuards(GuardTarget a, GuardTarget b, int intensity)
        {
            guards[0] = a;
            guards[1] = b;
            tension = intensity;
        }

        bool StableDeck(Vector3 p) => !OnFlight && FlightOf(p) == 0 &&
            DeckAt(p) == DeckAt(transform.position) && Mathf.Abs(p.y - transform.position.y) < .28f;

        bool DirectSight(GuardTarget g)
        {
            if (!g.Live || g.Hidden) return false;
            Vector3 p = g.Feet, here = transform.position;
            if (StableDeck(p)) return Sees(p);
            if (InBasement || p.y < -3f) return false;
            int lane = FlightOf(p);
            bool linked = lane != 0 ? (OnFlight ? lane == flight : ThroughMouth(lane,p,here,DeckAt(here))) :
                OnFlight && ThroughMouth(flight,here,p,DeckAt(p));
            return linked && Sees(p);
        }

        void ChooseGuard(int id)
        {
            if (id == TargetGuard) return;
            TargetGuard = id;
            tracking = inferredEntry = false;
            trackingVelocity = Vector3.zero;
            sampleAge = visibleRun = 0f;
            attention.ClearFocus();
            previousFootfall = Flat(TargetFeet);
            grid.Invalidate();
        }

        void ReleaseWitness()
        {
            witnessed=false;
            Investigate(approach, SightMemory, Evidence.Sighting);
            grabDelay=.46f;
            doorTime=0f;
        }

        void SelectGuard()
        {
            // The host locker bit, not the age of a transient network pose,
            // controls occupancy. Catch still requires a live, reachable guard.
            if (nextWitness >= 0 && !guards[nextWitness].Hidden) nextWitness = -1;
            if (witnessed && guards[TargetGuard].Hidden) return;
            if (witnessed) ReleaseWitness();
            if (nextWitness >= 0 && guards[nextWitness].Live)
            {
                ChooseGuard(nextWitness);
                nextWitness = -1;
                StartWitness(nextFront, nextCentre);
                return;
            }
            int other = 1-TargetGuard;
            var a = guards[TargetGuard];
            var b = guards[other];
            bool av = DirectSight(a);
            bool bv = DirectSight(b);
            var here = transform.position;
            float distance = Vector3.Distance(a.Feet, here);
            float rival = Vector3.Distance(b.Feet, here);
            bool immediate = bv && !b.Stale && rival <= .96f && (StableDeck(b.Feet)
                ? grid.CanTraverse(here, b.Feet) && ClearContact(here, b.Feet) : RideContact(b.Feet));
            if (attention.ShouldSwitch(av, bv, immediate, distance, rival, ProtectSight) ||
                (!av && !a.Live && b.Live && !ProtectSight)) ChooseGuard(other);
        }

        // The remote guard is sampled less often than the host simulates.
        // Estimate velocity over the actual interval between *changed* samples.
        // A stationary sample or teleport cannot produce a long speculative lead.
        void TrackGuard(Vector3 delta, bool continuous, float dt)
        {
            attention.Observe();
            inferredEntry = false;
            if (!continuous)
            {
                trackingVelocity = Vector3.zero;
                sampleAge=0f;
                return;
            }
            sampleAge += dt;
            if (delta.sqrMagnitude < .000001f)
            {
                if (sampleAge > .14f) trackingVelocity = Vector3.zero;
                return;
            }
            if (sampleAge <= .32f && delta.sqrMagnitude <= 64f * sampleAge * sampleAge)
                trackingVelocity = Vector3.Lerp(trackingVelocity, delta / sampleAge, 1f - Mathf.Exp(-12f * sampleAge));
            else trackingVelocity = Vector3.zero;
            sampleAge=0f;
        }

        void LostGuard(Vector3 here)
        {
            // Called only on the first blind tick. Use the last *observed*
            // heading across the comb, even when the next packet lands beyond
            // the rail. This contains no reference to either guard's live feet.
            if (evidence != Evidence.Sighting || OnFlight) return;
            int deck=DeckAt(here);
            if (seenFlight == 0 && deck != DockDeck && Escalator.Current && DeckAt(lastSeen) == deck)
            {
                int side=ShopperAttention.BoardingLane(lastSeen, trackingVelocity, deck == UpperDeck);
                if (side!=0 && grid.CanTraverse(lastSeen, Mouth(side,deck)))
                {
                    seenFlight=side;
                    inferredEntry=true;
                }
            }
            // A counter or a shop partition can turn a two-metre sight line
            // into a long walk. Budget the legal path once, not every tick.
            Vector3 goal = seenFlight!=0 ? Mouth(seenFlight,deck) : lastSeen;
            if (DeckAt(goal)!=deck || !grid.MapRoute(here,goal,lostRoute)) return;
            float travel=0f;
            for (int j=1;j<lostRoute.Count;++j) travel+=(lostRoute[j]-lostRoute[j-1]).magnitude;
            float budget=travel/3.2f + (seenFlight!=0 ? 4.2f : 1.1f);
            memory=Mathf.Max(memory,Mathf.Min(16f,budget));
        }

        void ListenForGuards(Vector3 here)
        {
            if (witnessed || OnFlight || ProtectSight || listenDelay > 0f || grace > 0f || radioHold > 0f) return;
            int best = -1;
            float score = -1f;
            Vector3 noise = default;
            for (int i=0; i<2; ++i)
            {
                var g = guards[i];
                if (!g.Live || g.Hidden || g.Stale || g.Speed < .5f || g.Speed > 7.6f || !StableDeck(g.Feet)) continue;
                float radius = (g.Sprinting ? 14.2f : 4.15f) * (tension >= 2 ? 1.4f : 1f);
                float strength = 1f - (g.Feet-here).magnitude / radius;
                if (strength < 0f || strength <= score ||
                    !grid.Sound(here, Flat(g.Feet), radius, false, out var cue)) continue;
                score = strength; best = i; noise = cue;
            }
            listenDelay = best < 0 ? .18f : guards[best].Sprinting ? .45f : .75f;
            if (best < 0) return;
            ChooseGuard(best);
            Investigate(noise, SightMemory, Evidence.Footfall);
        }

        internal void GuardHides(int id, Vector3 front, Vector3 centre)
        {
            if (!coopAI || !armed || Paused || daze > 0f || (uint)id >= 2u) return;
            var g=guards[id];
            // Re-entry in the same network tick invalidates the prior sighting.
            if (nextWitness == id) nextWitness=-1;
            if (witnessed && !guards[TargetGuard].Hidden) ReleaseWitness();
            if (!g.Live || g.Hidden || !StableDeck(front) || !StableDeck(g.Feet)) return;
            Vector3 doorDirection = Flat(front) - transform.position;
            if (!DirectSight(g) || !Sees(front) ||
                Vector3.Dot(transform.forward, doorDirection.normalized) < -.08f)
            {
                // Hear the closing clack only via a legal acoustic path. It is
                // NOT a witnessed door, even at point-blank range behind us.
                if (!witnessed && !CanSeePlayer && !ProtectSight && radioHold<=0f &&
                    grid.Sound(transform.position, Flat(g.Feet), 5.75f, false, out var cue))
                    Investigate(cue, SightMemory, Evidence.Footfall);
                return;
            }
            if (witnessed)
            {
                nextWitness=id; nextFront=front; nextCentre=centre;
                return;
            }
            ChooseGuard(id);
            StartWitness(front, centre);
        }

        internal void ReplicaPose(float dt, Vector3 at, float yaw, int pose, int id, float pace)
        {
            if (!coopReplica || !armed) return;
            TargetGuard = Mathf.Clamp(id,0,1);
            float t = (at-transform.position).sqrMagnitude > 9f ? 1f : 1f-Mathf.Exp(-17f*dt);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position,at,t),
                Quaternion.Slerp(transform.rotation,Quaternion.Euler(0f,yaw,0f),t));
            mood = (Mood)Mathf.Clamp(pose,0,7);
            daze = pose == 8 ? 1f : 0f;
            CanSeePlayer = pose == (int)Mood.Chase;
            Pose(dt, Mathf.Clamp(pace,0f,6f));
        }
    }
}
