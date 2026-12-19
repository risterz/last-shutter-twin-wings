using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    [DisallowMultipleComponent, DefaultExecutionOrder(40)]
    public sealed partial class GhostPursuit : MonoBehaviour
    {
        enum Mood { Waiting, Patrol, Chase, Investigate, Search, Locker, Opening, Caught }
        enum Evidence { None, Alarm, Sighting, Footfall, Radio }
        // Openings, not the hidden player's side of a blind wall, decide
        // which way she turns if the remembered direction runs into a prop.
        static readonly float[] Bearings = { 0f, 35f, -35f, 72f, -72f, 106f, -106f, 145f, -145f };

        // A fixed circuit deliberately independent of the next objective or
        // an unseen player's current position. Both wings have two approaches.
        static readonly Vector3[] GroundCircuit =
        {
            new Vector3(-3.7f, 0f, -7.8f), new Vector3(3.2f, 0f, -8.5f),
            new Vector3(3.3f, 0f, 7.8f), new Vector3(0f, 0f, 16f),
            new Vector3(-12f, 0f, 16f), new Vector3(-27.5f, 0f, 22f),
            new Vector3(-22f, 0f, 29f), new Vector3(-12f, 0f, 34f),
            new Vector3(12f, 0f, 34f), new Vector3(22f, 0f, 29f),
            new Vector3(27.5f, 0f, 22f), new Vector3(12f, 0f, 16f),
            new Vector3(0f, 0f, 16f), new Vector3(-3.5f, 0f, 8.3f)
        };
        static readonly Vector3[] DockCircuit =
        {
            new Vector3(-3f, -6f, 29f), new Vector3(2f, -6f, 27f),
            new Vector3(2f, -6f, 17f), new Vector3(-4f, -6f, 17f)
        };
        static readonly Vector3[] UpperCircuit =
        {
            new Vector3(-5f, 4f, 30.75f), new Vector3(0f, 4f, 32f),
            new Vector3(5f, 4f, 31.4f), new Vector3(2f, 4f, 37.2f),
            new Vector3(1.5f, 4f, 41f), new Vector3(0f, 4f, 35f)
        };
        Vector3[] groundBeat = GroundCircuit, upperBeat = UpperCircuit, dockBeat = DockCircuit;
        Vector3[] PatrolPoints => IsPark18 ? ParkBeat18 : InBasement ? dockBeat :
            DeckAt(transform.position) == UpperDeck ? upperBeat : groundBeat;

        // Both loops meet in the concourse. Insert the extra detours only in
        // a built paired mall, then reverse the wing section and/or whole loop.
        // The solo/night circuit and editor's isolated proof stay unchanged.
        internal void SetNightPatrol(int pattern)
        {
            if (armed || pattern < 1 || pattern > 3)
                throw new InvalidOperationException("Invalid Night Shift assignment.");
            groundBeat = CoopStores.Expanded ? CoopWingLayout.Patrol(GroundCircuit,false) : (Vector3[])GroundCircuit.Clone();
            upperBeat = (Vector3[])UpperCircuit.Clone();
            dockBeat = CoopStores.Expanded ? CoopWingLayout.Patrol(DockCircuit,true) : (Vector3[])DockCircuit.Clone();
            if (pattern != 1) Array.Reverse(groundBeat, 4, groundBeat.Length-6);
            if (pattern != 2) Array.Reverse(groundBeat);
            if (pattern != 2) Array.Reverse(upperBeat);
            if (pattern != 3) Array.Reverse(dockBeat);
            patrolIndex = 0;
            // Only a previously opened upper map could have cached the original
            // cabinet wall. Rebuild lazily after its transform is synchronized.
            upperDirectory = null;
        }
        const float SurgeDuration = 2.1f;
        const float ChaseSpeed = 3.74f, SightMemory = 5.6f, SearchDuration = 4.2f;

        SlicePlayer player;
        GhostRig rig;
        MeshRenderer[] shells = Array.Empty<MeshRenderer>();
        PursuitGrid grid, ground, upperDirectory, dock;
        Vector3 lastGroundPosition;
        Quaternion lastGroundFacing;
        bool firstDescent;
        public bool InBasement => transform.position.y < -3f;
        const int GroundDeck = 0, UpperDeck = 1, DockDeck = -1;
        const float MouthZ = Escalator.BottomZ - .24f, UpperMouthZ = Escalator.TopZ + .46f;
        const float UpperChaseSpeed = 3.43f;
        int flight, seenFlight, connectorFrom, connectorTo, plannedLink, plannedDestination;
        float landingBeat, landingCooldown;
        bool clearingConnector, bayCalled;
        internal bool OnFlight => flight != 0;
        internal bool SeesRider { get; private set; }
        internal bool GroundedWithPlayer => SameFloor;
        bool SameFloor => !OnFlight && player &&
                          DeckAt(TargetFeet) == DeckAt(transform.position) &&
                          Mathf.Abs(TargetFeet.y - transform.position.y) < .28f &&
                          FlightOf(TargetFeet) == 0;
        internal bool CaptureSurface => SameFloor || (player && RideContact(TargetFeet));

        static int DeckAt(Vector3 p) => p.y < -8.5f ? ParkDeck18 : p.y < -3f ? DockDeck : p.y >= 3.6f ? UpperDeck : GroundDeck;
        static float DeckHeight(int deck) => deck == ParkDeck18 ? -11f : deck == UpperDeck ? 4f : deck == DockDeck ? -6f : 0f;
        static Vector3 AtDeck(Vector3 p, int deck) => new Vector3(p.x, DeckHeight(deck), p.z);
        static int FlightOf(Vector3 p) => Escalator.Current && Escalator.InLane(p) ? (p.x < 0f ? -1 : 1) : 0;
        static Vector3 Mouth(int side, int deck) =>
            new Vector3(side * Escalator.LaneX, DeckHeight(deck),
                deck == UpperDeck ? UpperMouthZ : MouthZ);

        // A stable observer can see a rider, or a rider can see a stable
        // observer, only through this lane's open end. The actual eye and
        // shoulder rays then have to clear the real rail, slab and walls.
        static bool ThroughMouth(int side, Vector3 onTrack, Vector3 standing, int deck)
        {
            if (side == 0 || deck < GroundDeck) return false;
            float z = deck == UpperDeck ? Escalator.TopZ : Escalator.BottomZ;
            if (deck == UpperDeck ? standing.z < z - .035f : standing.z > z + .10f)
                return false;
            float dz = standing.z - onTrack.z;
            float t = Mathf.Abs(dz) < .001f ? 0f : Mathf.Clamp01((z - onTrack.z) / dz);
            return Mathf.Abs(Mathf.Lerp(onTrack.x, standing.x, t) - side * Escalator.LaneX) <= .985f;
        }

        // Reaching through a rail or across the slab is not a grab. A rider
        // must be in the exact same track, or reachable from that track's
        // matched flat approach; an off-track target waits for our landing.
        bool RideContact(Vector3 p)
        {
            int side = FlightOf(p);
            var here = transform.position;
            int deck = DeckAt(here);
            float end = deck == UpperDeck ? Escalator.TopZ : Escalator.BottomZ;
            bool atMouth = !OnFlight && Mathf.Abs(here.x - side * Escalator.LaneX) < .58f &&
                           Mathf.Abs(here.y - DeckHeight(deck)) < .12f &&
                           (deck == UpperDeck ? here.z >= end - .12f && here.z <= end + .88f :
                                               here.z >= end - 1.15f && here.z <= end + .12f) &&
                           ThroughMouth(side, p, here, deck);
            // Co-op deliberately defers the first-chase movie to a stable
            // floor. A queued film is not infinite immunity on a moving belt.
            return !firstDescent && (FirstPursuit == null || (coopAI && flight == side)) &&
                   side != 0 && !InBasement &&
                   (flight == side || atMouth) && Mathf.Abs(here.y - p.y) <= .43f &&
                   (p - here).sqrMagnitude <= .96f * .96f && ClearContact(here, p);
        }

        static bool ClearContact(Vector3 from, Vector3 to) =>
            PursuitGrid.CanWalk(from, to) &&
            !Physics.Linecast(from + Vector3.up * .82f, to + Vector3.up * .82f,
                              PursuitGrid.Solids, QueryTriggerInteraction.Ignore);
        Action onCaught;
        Vector3 lastSeen, approach, latch, stand, searchFacing, recoilFacing;
        Vector3 trackingVelocity, previousFootfall, probe;
        Mood mood;
        int patrolIndex;
        float daze, grace, memory, searchTime, doorTime, speed, grabDelay, listenDelay, stuck;
        bool armed, witnessed, tracking, probing;
        Evidence evidence;
        Vector3 searchAnchor, legFacing;
        float listenBeat, radioHold, hand;
        int searchLeg;

        // Never expose a live, unsensed transform. The point is the last
        // actual observation, acoustic corner or known loudspeaker.
        public Vector3 LastKnown => lastSeen;
        public bool Detouring { get; private set; }
        public bool SearchingRadio => armed && evidence == Evidence.Radio &&
                                      (mood == Mood.Investigate || mood == Mood.Search);
        public bool Listening => armed && mood == Mood.Search && daze <= 0f && !probing;
        public bool Sweeping => armed && mood == Mood.Search && daze <= 0f && probing;
        public int SearchLeg => mood == Mood.Search ? searchLeg : 0;

        void ClearTrail()
        {
            evidence = Evidence.None;
            lastSeen = transform.position;
            searchLeg = 0;
            radioHold = listenBeat = 0f;
            Detouring = probing = SeesRider = false;
            seenFlight = flight = plannedLink = 0;
            clearingConnector = bayCalled = false;
            landingBeat = landingCooldown = 0f;
            inferredEntry = false;
            nextWitness = -1;
            sampleAge = 0f;
            attention.ClearFocus();
        }

        // Consumed only after a real sighting and a chase step. Investigations,
        // heard footsteps and witnessed locker checks are not discoveries.
        internal Action FirstPursuit { get; set; }
        float visibleRun, recoveryBeat;

        public Action<float> LockerDoorProgress;
        // Visibility gate for an explicit mobile sighting, not an AI query for HUD updates.
        internal bool Markable21 => isActiveAndEnabled && armed && rig && rig.Ready && shells.Length!=0;
        public bool Paused { get; set; }
        public bool CanSeePlayer { get; private set; }
        public string StateLabel
        {
            get
            {
                if (daze > 0f) return "DAZED";
                switch (mood)
                {
                    case Mood.Patrol: return "PATROL";
                    case Mood.Chase: return "CHASE";
                    case Mood.Investigate: return "LAST SEEN";
                    case Mood.Search: return "SEARCH";
                    case Mood.Locker: return "WITNESSED";
                    case Mood.Opening: return "OPENING LOCKER";
                    case Mood.Caught: return "CAUGHT";
                    default: return "WAITING";
                }
            }
        }

        public void Configure(SlicePlayer player, GhostRig rig, Vector3 lockerApproach, Action onCaught)
        {
            this.player = player;
            this.rig = rig;
            // Keep the actor and its map grid alive during the quiet opening.
            // Only its painted shells and their shadows need to disappear.
            shells = rig ? rig.GetComponentsInChildren<MeshRenderer>(true) : Array.Empty<MeshRenderer>();
            this.onCaught = onCaught;
            approach = Flat(lockerApproach);
            ground = grid = new PursuitGrid();
            transform.position = Flat(transform.position);
            Paused = false;
            SetArmed(false);
        }



        public static bool TryMapRoute(Vector3 start, Vector3 target, List<Vector3> points)
        {
            if (points == null) return false;
            // Resolve on map refresh, not every frame, so a prior floor never survives reload.
            var owner = UnityEngine.Object.FindAnyObjectByType<GhostPursuit>();
            points.Clear();
            if (!owner || owner.grid == null) return false;
            bool park18 = start.y < -8.5f;
            if(park18!=(target.y < -8.5f))return false;
            if(park18){if(owner.parkGrid18==null)owner.RefreshPark18();return owner.parkGrid18.MapRoute(start,target,points);}
            bool upper = start.y >= 3.6f;
            if (upper != (target.y >= 3.6f)) return false;
            bool basement = start.y < -3f;
            if (basement != (target.y < -3f)) return false;
            if (basement) return owner.dock != null && owner.dock.MapRoute(start, target, points);
            if (!upper) return owner.ground.MapRoute(start, target, points);
            if (owner.upperDirectory == null) owner.upperDirectory = new PursuitGrid(true);
            return owner.upperDirectory.MapRoute(start, target, points);
        }

        public void SetArmed(bool value)
        {
            if (value && armed) return;
            armed = value;
            attention = default;
            ClearTrail();
            visibleRun = recoveryBeat = 0f;
            firstDescent = value && !SameFloor;
            foreach (var shell in shells) shell.enabled = value;
            mood = Mood.Waiting;
            CanSeePlayer = witnessed = tracking = probing = false;
            grace = 3.1f;
            daze = speed = memory = searchTime = doorTime = grabDelay = listenDelay = stuck = 0f;
            trackingVelocity = Vector3.zero;
            previousFootfall = player ? Flat(TargetFeet) : Vector3.zero;
            patrolIndex = 0;
            grid?.Invalidate();
        }

        // Restoring the mains gives a short, visible opportunity to pass her.
        // She can still hear a fixed relay without knowing where the player ran.
        public void PowerSurge()
        {
            if (!armed || witnessed || mood == Mood.Caught) return;
            daze = SurgeDuration;
            attention.ClearFocus();
            radioHold = 0f;
            Detouring = false;
            visibleRun = 0f;
            recoilFacing = transform.forward;
            grace = speed = 0f;
            CanSeePlayer = tracking = SeesRider = false;
            trackingVelocity = Vector3.zero;
        }

        Vector3 Flat(Vector3 p) => AtDeck(p, DeckAt(transform.position));

        void SyncGrid()
        {
            if (OnFlight) return;
            int deck = DeckAt(transform.position);
            if (deck == UpperDeck && upperDirectory == null) upperDirectory = new PursuitGrid(true);
            var current = deck == ParkDeck18 ? parkGrid18 : deck == UpperDeck ? upperDirectory : deck == DockDeck ? dock : ground;
            if (current == null || current == grid) return;
            grid = current;
            grid.Invalidate();
            patrolIndex = 0;
        }

        public void RefreshGround()
        {
            ground = new PursuitGrid();
            if (!OnFlight && DeckAt(transform.position) == GroundDeck) grid = ground;
        }

        public void RefreshBasement()
        {
            dock = new PursuitGrid(false, true);
            if (InBasement && !IsPark18) grid = dock;
        }

        // There is just one shopper. She can reach the dock via the service
        // stair only after the ratchet warns her. Restore her previous landing
        // on retreat; never leave a second invisible pursuer at the lift.
        public bool EnterBay(Vector3 landing, Vector3 noise)
        {
            if (!armed || Paused || InBasement || dock == null || !player ||
                (coopAI ? !GuardInBay : TargetFeet.y >= -3f) || landing.y >= -3f) return false;
            if (coopAI && PriorityEvidence)
            {
                bayCalled = false;
                return false;
            }
            // The loading stair sequence is still ground-to-B1. If the
            // alarm sounds while she is upstairs, she must first take a
            // real connector back down to G; the director retries the call.
            if (OnFlight || DeckAt(transform.position) == UpperDeck)
            {
                bayCalled = true;
                return false;
            }
            lastGroundPosition = transform.position;
            lastGroundFacing = transform.rotation;
            transform.SetPositionAndRotation(landing, Quaternion.identity);
            grid = dock;
            ChangeLanding(1.60f);
            Investigate(Flat(noise), 9f);
            return true;
        }

        public void ReturnToMall()
        {
            bayCalled = false;
            if (InBasement)
            {
                transform.SetPositionAndRotation(lastGroundPosition, lastGroundFacing);
                grid = ground;
                ChangeLanding(2.25f);
            }
            else
            {
                // Do not erase a real search or patrol when the lift returns.
                grace = Mathf.Max(grace, 1.45f);
                previousFootfall = Flat(TargetFeet);
            }
            dock = null;
        }

        void ChangeLanding(float headStart)
        {
            firstDescent = CanSeePlayer = witnessed = tracking = probing = false;
            visibleRun = recoveryBeat = 0f;
            ClearTrail();
            speed = memory = daze = doorTime = searchTime = listenDelay = grabDelay = 0f;
            trackingVelocity = Vector3.zero;
            previousFootfall = Flat(TargetFeet);
            grace = headStart;
            mood = Mood.Patrol;
            ResumePatrol();
        }

        public void InvestigateNoise(Vector3 source, float radius = 24f) =>
            HearFixed(source, radius, Evidence.Alarm);

        public void HearRadio(Vector3 speaker, float radius) =>
            HearFixed(speaker, radius, Evidence.Radio);

        void HearFixed(Vector3 source, float radius, Evidence kind)
        {
            if (!armed || Paused || witnessed || CanSeePlayer || OnFlight || mood == Mood.Caught ||
                DeckAt(source) != DeckAt(transform.position)) return;
            if (ProtectSight) return;
            if (coopAI && kind == Evidence.Radio) radius *= attention.RadioReach;
            if (!grid.Sound(transform.position, Flat(source), radius, true, out Vector3 cue)) return;

            // Each audible pulse masks faint footsteps for just over its
            // interval. No pulse can erase a witness or a visible target.
            // Refreshing the same radio should not restart a turn mid-stride.
            if (kind == Evidence.Radio)
            {
                radioHold = coopAI ? attention.RadioMask : 1.65f;
                if (SearchingRadio && (lastSeen - cue).sqrMagnitude < .01f) return;
            }
            else radioHold = 0f;
            float duration = Mathf.Max(SightMemory, (cue - transform.position).magnitude / 3.2f + 2.4f);
            if (coopAI && kind == Evidence.Radio && attention.Familiar)
                duration = Mathf.Min(duration, attention.ListenFor);
            Investigate(cue, duration, kind);
#if TWINS_QA
            if (kind == Evidence.Alarm) ++Film17HeardSerial;
#endif
        }

        void Investigate(Vector3 cue, float seconds, Evidence kind = Evidence.Alarm)
        {
            evidence = kind;
            inferredEntry = false;
            seenFlight = plannedLink = 0;
            lastSeen = cue;
            memory = seconds;
            searchTime = 0f;
            trackingVelocity = Vector3.zero;
            mood = Mood.Investigate;
            tracking = probing = Detouring = false;
        }

        // Sample the last exposed frame now. Once Hidden is true, a ray to
        // a closed cabinet cannot tell us whether the entry was witnessed.
        public void NotifyLockerEnter(Vector3 entrance)
        {
            NotifyLockerEnter(entrance, entrance + (entrance.x < 0f ? Vector3.left : Vector3.right) * .85f);
        }

        public void NotifyLockerEnter(Vector3 entrance, Vector3 lockerCenter)
        {
            if (!armed || Paused || !SameFloor || TargetHidden || daze > 0f) return;
            // A blind entry is not evidence. In particular, do not move our
            // search anchor or set the latch to a newly occupied locker.
            if (!Sees(Flat(TargetFeet)))
            {
                witnessed = CanSeePlayer = tracking = Detouring = SeesRider = false;
                seenFlight = 0; visibleRun = 0f;
                return;
            }
            StartWitness(entrance, lockerCenter);
        }

        void StartWitness(Vector3 entrance, Vector3 lockerCenter)
        {
            witnessed = true;
            CanSeePlayer = tracking = Detouring = SeesRider = false;
            seenFlight = 0;
            visibleRun = 0f;
            radioHold = searchTime = 0f;
            evidence = Evidence.Sighting;
            approach = Flat(entrance);
            Vector3 direction = Flat(lockerCenter) - approach;
            direction = direction.sqrMagnitude < .0001f ? Vector3.right : direction.normalized;
            latch = approach + direction * .46f;
            stand = approach - direction * .46f;
            lastSeen = approach;
            memory = SightMemory;
            doorTime = 0f;
            grid.Invalidate();
            mood = Mood.Locker;
        }

        bool Sees(Vector3 target)
        {
            Vector3 here = transform.position, delta = target - here;
            if (delta.sqrMagnitude > 25f * 25f) return false;
            // Look over low seating. A taller screen must hide both the
            // face and shoulders. Navigation and capture use body clearance.
            float limit = mood == Mood.Chase || mood == Mood.Investigate ? -.52f : .26f;
            if (delta.sqrMagnitude > 1.45f * 1.45f && Vector3.Dot(transform.forward, delta.normalized) < limit)
                return false;
            Vector3 eye = here + Vector3.up * 1.87f;
            if (!Physics.Linecast(eye, target + Vector3.up * SlicePlayer.EyeHeight,
                                  PursuitGrid.Solids, QueryTriggerInteraction.Ignore)) return true;
            // A thin pillar may occlude a face but not both shoulders.
            Vector3 shoulder = new Vector3(delta.z, 0, -delta.x).normalized * .165f;
            Vector3 chest = target + Vector3.up * 1.46f;
            return !Physics.Linecast(eye, chest + shoulder, PursuitGrid.Solids, QueryTriggerInteraction.Ignore) ||
                   !Physics.Linecast(eye, chest - shoulder, PursuitGrid.Solids, QueryTriggerInteraction.Ignore);
        }

        // Give the player time to reorient. She keeps the last observation,
        // not a projected velocity captured before control left the player.
        internal void ResumeFirstPursuit()
        {
            if (!armed || mood == Mood.Caught) return;
            speed = visibleRun = 0f;
            trackingVelocity = Vector3.zero;
            tracking = false;
            previousFootfall = Flat(TargetFeet);
            recoveryBeat = .55f;
            grace = Mathf.Max(grace, 2.80f);
            grid.Invalidate();
        }

        void Update() => TickPursuit(Mathf.Min(.0667f, Time.deltaTime));

        void TickPursuit(float dt)
        {
            if (Paused || !armed || !player || mood == Mood.Caught || coopReplica || dt <= 0f) return;
            SyncGrid();
            if (coopAI)
            {
                attention.Tick(dt);
                if (daze <= 0f) SelectGuard();
            }
            bool exposedFloor = SameFloor;
            // Grant the original head start at the first shared, stable
            // landing. Pursuit can travel during it, but later landings
            // do not refill the grace period.
            if (firstDescent && exposedFloor)
            {
                firstDescent = false;
                grace = 3.1f;
            }
            if (daze > 0f)
            {
                daze = Mathf.Max(0f, daze - dt);
                float flinch = Mathf.Sin(Mathf.PI * daze / SurgeDuration);
                Turn(Quaternion.Euler(0f, flinch * 66f, 0f) * recoilFacing, dt);
                if (rig) rig.Pose(dt, 0f, false, false, false);
                previousFootfall = Flat(TargetFeet);
                return;
            }
            Vector3 before = transform.position;
            // The head start protects against capture, not against movement.
            // Walking from behind the wall replaces the old stationary reveal.
            grace = Mathf.Max(0f, grace - dt);
            grabDelay = Mathf.Max(0f, grabDelay - dt);
            listenDelay = Mathf.Max(0f, listenDelay - dt);
            radioHold = Mathf.Max(0f, radioHold - dt);
            landingCooldown = Mathf.Max(0f, landingCooldown - dt);

            if (coopAI && bayCalled && (!GuardInBay || PriorityEvidence)) bayCalled = false;
            if (bayCalled && (coopAI ? GuardInBay : DeckAt(TargetFeet) < GroundDeck) && !InBasement)
            {
                CanSeePlayer = SeesRider = false;
                tracking = false;
                mood = Mood.Investigate;
                if (OnFlight) FinishAt(GroundDeck, 3.2f, dt, false);
                else if (DeckAt(before) == UpperDeck)
                    ApproachLink(ChooseLink(before, GroundDeck, null), 3.2f, dt);
                Pose(dt, (transform.position - before).magnitude / dt);
                return;
            }

            if (witnessed && !TargetHidden)
            {
                witnessed = false;
                Investigate(approach, SightMemory);
                grabDelay = .46f;
            }

            Vector3 feet = TargetFeet;
            Vector3 person = Flat(feet);
            int riderFlight = !InBasement ? FlightOf(feet) : 0;
            bool reachableFlight = riderFlight != 0 &&
                (OnFlight ? flight == riderFlight : ThroughMouth(riderFlight, feet, before, DeckAt(before)));
            bool reachableLanding = OnFlight && riderFlight == 0 && !InBasement &&
                ThroughMouth(flight, before, feet, DeckAt(feet));
            SeesRider = reachableFlight && !TargetHidden && Sees(feet);
            if (coopAI && firstDescent && SeesRider && OnFlight && flight == riderFlight)
            {
                firstDescent = false;
                grace = 3.1f;
            }
            CanSeePlayer = SeesRider || (!TargetHidden && (exposedFloor || reachableLanding) && Sees(feet));
            if (!CanSeePlayer) visibleRun = 0f;
            if (SeesRider) person = feet;
            else if (reachableLanding) person = AtDeck(feet, DeckAt(feet));
            if (CanSeePlayer)
            {
                // Only extrapolate consecutive real observations. A teleported
                // player emerging from a locker has no useful tracked velocity.
                Vector3 delta = person - lastSeen;
                int lane = SeesRider ? riderFlight : 0;
                if (coopAI) TrackGuard(delta, tracking && seenFlight == lane, dt);
                else if (tracking && seenFlight == lane && delta.sqrMagnitude < 64f * dt * dt)
                    trackingVelocity = Vector3.Lerp(trackingVelocity, delta / dt, 1f - Mathf.Exp(-9f * dt));
                else trackingVelocity = Vector3.zero;
                tracking = true;
                plannedLink = 0;
                lastSeen = person;
                seenFlight = lane;
                clearingConnector = false;
                landingBeat = .18f;
                if (OnFlight)
                {
                    if (lane == 0) connectorTo = DeckAt(person);
                    else if (Mathf.Abs(trackingVelocity.z) > .42f)
                        connectorTo = trackingVelocity.z > 0f ? UpperDeck : GroundDeck;
                    else if (Mathf.Abs(person.z - before.z) > .36f)
                        connectorTo = person.z > before.z ? UpperDeck : GroundDeck;
                }
                evidence = Evidence.Sighting;
                radioHold = 0f;
                Detouring = !OnFlight && !grid.CanTraverse(before,
                    SeesRider ? Mouth(lane, DeckAt(before)) : person);
                // Keep at least enough time to reach a distant *confirmed*
                // position. Do not extend this lease for silent, hidden motion.
                memory = Mathf.Max(SightMemory, (lastSeen - before).magnitude / 3.2f + .55f);
                searchTime = 0f;
                mood = Mood.Chase;
            }
            else
            {
                if (coopAI && tracking) LostGuard(before);
                tracking = false;
                Detouring = ProtectSight && !OnFlight && !grid.CanTraverse(before,
                    seenFlight != 0 ? Mouth(seenFlight, DeckAt(before)) : lastSeen);
                // Footsteps are sampled only while moving; do not leak the
                // location of a hidden or stationary player to the search AI.
                float moved = (person - previousFootfall).sqrMagnitude;
                if (coopAI) ListenForGuards(before);
                else if (exposedFloor && !witnessed && !TargetHidden && listenDelay <= 0f && grace <= 0f &&
                    radioHold <= 0f &&
                    moved > .3f * dt * dt && moved < 64f * dt * dt)
                {
                    listenDelay = TargetSprint ? .45f : .75f;
                    if (grid.Sound(before, person, TargetSprint ? 14.2f : 4.15f, false, out var cue))
                        Investigate(cue, SightMemory, Evidence.Footfall);
                }
            }
            previousFootfall = Flat(feet);


            if (recoveryBeat > 0f)
            {
                recoveryBeat = Mathf.Max(0f, recoveryBeat - dt);
                if (CanSeePlayer) Turn(lastSeen - before, dt);
                Pose(dt, 0f);
                return;
            }

            if (witnessed) OpenLocker(dt);
            else if (CanSeePlayer)
            {
                // Predict a short lead only along an observed, unobstructed run.
                float lead = Mathf.Clamp(((lastSeen - before).magnitude - 1.7f) * .042f, 0f, .28f);
                var aim = lastSeen + trackingVelocity * lead;
                if (SeesRider)
                {
                    if (ApproachLink(riderFlight, ChaseSpeed, dt))
                        StepOnFlight(Mathf.Clamp(aim.z, Escalator.BottomZ, Escalator.TopZ), ChaseSpeed, dt);
                    Face(lastSeen - transform.position, dt);
                }
                else if (OnFlight)
                {
                    FinishAt(connectorTo, ChaseSpeed, dt, false);
                    Face(lastSeen - transform.position, dt);
                }
                else
                {
                    float pace = DeckAt(before) == UpperDeck ? UpperChaseSpeed : ChaseSpeed;
                    Move(grid.CanTraverse(lastSeen, aim) ? aim : lastSeen, pace, dt);
                }
                Vector3 toPlayer = lastSeen - transform.position;
                if (FirstPursuit != null)
                {
                    visibleRun += dt;
                    // Ignore a single glancing ray, but intercept a close
                    // encounter before a grab, even on a slow frame.
                    if (visibleRun >= .12f || toPlayer.sqrMagnitude <= 1.35f * 1.35f)
                    {
                        FirstPursuit.Invoke();
                        if (Paused) return;
                    }
                }
                if (grace <= 0f && grabDelay <= 0f &&
                    (FirstPursuit == null || (coopAI && SeesRider && OnFlight)) &&
                    toPlayer.sqrMagnitude <= .96f * .96f &&
                    (SeesRider ? RideContact(feet) :
                        SameFloor && grid.CanTraverse(transform.position, lastSeen) && ClearContact(transform.position, lastSeen)))
                    Catch(lastSeen, SeesRider);
            }
            else if (OnFlight)
            {
                // Inspect the last real position first. Loss of the target
                // near a comb commits to a nearby landing, not to a retreat.
                mood = Mood.Investigate;
                memory = Mathf.Max(0f, memory - dt);
                bool riderMemory = seenFlight == flight;
                float pace = ProtectSight ? ChaseSpeed : 3.2f;
                float toward = (lastSeen.z - before.z) * (connectorTo == UpperDeck ? 1f : -1f);
                if (!clearingConnector && riderMemory && memory > 0f && (toward > .14f || toward < -.42f))
                    StepOnFlight(lastSeen.z, pace, dt);
                else if (!clearingConnector && riderMemory && (landingBeat -= dt) > 0f)
                {
                    speed = 0f;
                    Face(lastSeen - before, dt);
                }
                else
                {
                    clearingConnector = true;
                    FinishAt(connectorTo, pace, dt, riderMemory || memory <= 0f);
                }
            }
            else if (memory > 0f)
            {
                mood = Mood.Investigate;
                memory -= dt;
                float pace = ProtectSight ? (DeckAt(before) == UpperDeck ? UpperChaseSpeed : ChaseSpeed) : 3.2f;
                if (seenFlight != 0)
                {
                    if (ApproachLink(seenFlight, pace, dt))
                    {
                        if (coopAI && inferredEntry)
                        {
                            // The last sight was on the flat, not on a step.
                            // Inspect the connected landing without turning
                            // back toward the old flat point on the way up.
                            clearingConnector = true;
                            FinishAt(connectorTo, pace, dt, true);
                        }
                        else StepOnFlight(lastSeen.z, pace, dt);
                    }
                }
                else if (DeckAt(lastSeen) == DeckAt(before))
                {
                    Move(lastSeen, pace, dt);
                    if ((transform.position - lastSeen).sqrMagnitude < .38f * .38f)
                        BeginSearch();
                }
                else if (!InBasement && DeckAt(lastSeen) >= GroundDeck)
                    ApproachLink(ChooseLink(before, DeckAt(lastSeen), lastSeen), 3.2f, dt);
                else BeginSearch();
                if (!OnFlight && mood == Mood.Investigate && memory <= 0f)
                    BeginSearch();
            }
            else if (searchTime > 0f) SearchStep(dt);
            else if (Ah18ApproachFirstBeat(dt)) { }
            else
            {
                mood = Mood.Patrol;
                Vector3 waypoint = PatrolPoints[patrolIndex];
                Move(waypoint, coopAI && tension >= 3 ? 2.22f : 1.72f, dt);
                stuck = (transform.position - before).sqrMagnitude < .0000001f ? stuck + dt : 0f;
                if ((transform.position - waypoint).sqrMagnitude < .34f * .34f || stuck > 1.25f)
                {
                    patrolIndex = (patrolIndex + 1) % PatrolPoints.Length;
                    stuck = 0f;
                    grid.Invalidate();
                }
            }

            if (mood != Mood.Caught) Pose(dt, (transform.position - before).magnitude / dt);
        }

        void BeginSearch()
        {
            memory = speed = 0f;
            mood = Mood.Search;
            searchTime = coopAI && evidence == Evidence.Radio && attention.Familiar
                ? Mathf.Min(SearchDuration, attention.ListenFor * .52f) : SearchDuration;
            searchAnchor = transform.position;
            Vector3 travel = trackingVelocity;
            if (coopAI) travel.y = 0f; // A rider's last vertical speed is not a walkable heading.
            searchFacing = travel.sqrMagnitude > .85f ? travel.normalized : transform.forward;
            if (coopAI)
            {
                searchFacing.y = 0f;
                searchFacing = searchFacing.sqrMagnitude > .001f ? searchFacing.normalized : Vector3.forward;
            }
            grid.Invalidate();
            // The alarm at the far security desk is a known fixed machine,
            // not a sighting. Keep its existing inspection and patrol timings.
            if (evidence == Evidence.Alarm)
            {
                probe = searchAnchor + searchFacing * 2.45f;
                probing = grid.CanTraverse(searchAnchor, probe);
                searchLeg = probing ? 1 : 0;
                return;
            }

            // Lost person, nearby footfall or diverted search: stop at the
            // evidence, listen, check the likely aisle, then its near flank.
            // The still beats also stop the real 3D travel-based footfalls.
            probing = false;
            searchLeg = 0;
            listenBeat = .48f;
            legFacing = searchFacing;
            Vector3 right = new Vector3(searchFacing.z, 0f, -searchFacing.x);
            hand = Vector3.Dot(transform.forward, right) > 0f ? -1f : 1f;
        }

        bool PlanLeg()
        {
            // Direct, bounded capsule sweeps keep each guess local. Never let
            // a blocked guess turn into an A* trip around the whole building.
            Vector3 here = transform.position;
            Vector3 forward = searchLeg == 1 ? searchFacing :
                              Quaternion.Euler(0f, 86f * hand, 0f) * legFacing;
            for (int pass = 0; pass < 2; ++pass)
            {
                float reach = pass == 0 ? 1.85f : 1.04f;
                foreach (float angle in Bearings)
                {
                    Vector3 direction = Quaternion.Euler(0f, hand * angle, 0f) * forward;
                    Vector3 candidate = here + direction * reach;
                    float d = (candidate - searchAnchor).sqrMagnitude;
                    if (d > 3.1f * 3.1f || d < .55f * .55f ||
                        !grid.CanTraverse(here, candidate)) continue;
                    probe = candidate;
                    legFacing = direction;
                    return true;
                }
            }
            return false;
        }

        void SearchStep(float dt)
        {
            searchTime = Mathf.Max(0f, searchTime - dt);
            if (searchTime <= 0f)
            {
                ResumePatrol();
                return;
            }
            if (evidence == Evidence.Alarm)
            {
                if (probing && (probe - transform.position).sqrMagnitude > .09f && searchTime > 2.4f)
                    Move(probe, 1.9f, dt);
                else
                {
                    probing = false;
                    speed = 0f;
                    float sweep = 110f * Mathf.Sin((SearchDuration - searchTime) * 1.65f);
                    Turn(Quaternion.Euler(0f, sweep, 0f) * searchFacing, dt);
                }
                return;
            }

            if (probing && (probe - transform.position).sqrMagnitude < .0256f)
            {
                probing = false;
                listenBeat = .48f;
                speed = 0f;
            }
            if (!probing)
            {
                listenBeat -= dt;
                if (listenBeat <= 0f && searchLeg < 2 && searchTime > .75f)
                {
                    ++searchLeg;
                    probing = PlanLeg();
                    if (!probing) listenBeat = .48f;
                }
                if (!probing)
                {
                    float glance = searchLeg == 0 ? 35f : searchLeg == 1 ? 72f :
                                   85f * Mathf.Sin((.48f - listenBeat) * 5.2f);
                    Turn(Quaternion.Euler(0f, hand * glance, 0f) * legFacing, dt);
                    return;
                }
            }
            Move(probe, 1.9f, dt);
        }

        void ResumePatrol()
        {
            mood = Mood.Patrol;
            evidence = Evidence.None;
            probing = false;
            float best = float.PositiveInfinity;
            for (int i = 0; i < PatrolPoints.Length; i++)
            {
                float d = (PatrolPoints[i] - transform.position).sqrMagnitude;
                if (d < best) { patrolIndex = i; best = d; }
            }
            grid.Invalidate();
            stuck = 0f;
        }

        // Pick a legal portal once per unobserved cross-deck leg. The
        // scoring uses only the actor and last observation, not live feet.
        int ChooseLink(Vector3 here, int destination, Vector3? observation)
        {
            if (plannedLink != 0 && plannedDestination == destination) return plannedLink;
            int from = DeckAt(here);
            Vector3 goal = observation ?? here;
            float west = (Mouth(-1, from) - here).magnitude +
                         (observation.HasValue ? (Mouth(-1, destination) - goal).magnitude : .35f);
            float east = (Mouth(1, from) - here).magnitude +
                         (observation.HasValue ? (Mouth(1, destination) - goal).magnitude : 0f);
            plannedDestination = destination;
            return plannedLink = west < east ? -1 : 1;
        }

        bool ApproachLink(int side, float rate, float dt)
        {
            if (OnFlight) return flight == side;
            int deck = DeckAt(transform.position);
            if (deck < GroundDeck || side == 0 || !Escalator.Current) return false;
            var foot = Mouth(side, deck);
            if ((transform.position - foot).sqrMagnitude > .008f * .008f)
            {
                Move(foot, rate, dt);
                return false;
            }
            flight = side;
            connectorFrom = deck;
            connectorTo = deck == UpperDeck ? GroundDeck : UpperDeck;
            clearingConnector = false;
            grid.Invalidate();
            return true;
        }

        void FinishAt(int deck, float rate, float dt, bool searchOnArrival)
        {
            var end = Mouth(flight, deck);
            StepOnFlight(end.z, rate, dt);
            if ((transform.position - end).sqrMagnitude > .001f * .001f) return;
            // This point is already at deck height on the continuous track.
            // Handoff changes the planner only, not the actor pose.
            flight = plannedLink = 0;
            clearingConnector = false;
            SyncGrid();
            grid.Invalidate();
            if (connectorFrom != deck && landingCooldown <= 0f)
            {
                landingCooldown = 1.1f;
                grabDelay = Mathf.Max(grabDelay, .54f);
            }
            if (searchOnArrival)
            {
                seenFlight = 0;
                BeginSearch();
            }
        }

        void StepOnFlight(float goal, float rate, float dt)
        {
            var here = transform.position;
            speed = Mathf.MoveTowards(speed, rate, dt * 8.5f);
            float z = Mathf.MoveTowards(here.z, Mathf.Clamp(goal, MouthZ, UpperMouthZ), speed * dt);
            float x = Mathf.MoveTowards(here.x, flight * Escalator.LaneX, speed * dt);
            var next = new Vector3(x, Escalator.Profile(z), z);
            // Sweep the entire body, including both curved joins, over the
            // actual support used by the steps. Never cut a side rail.
            if (PursuitGrid.CanWalk(here, next) && !Physics.CheckCapsule(next + Vector3.up * .40f,
                next + Vector3.up * 1.53f, .285f, PursuitGrid.Solids, QueryTriggerInteraction.Ignore))
                transform.position = next;
            else speed = 0f;
            if (!CanSeePlayer) Face(next - here, dt);
        }

        void Face(Vector3 vector, float dt)
        {
            vector.y = 0f;
            Turn(vector, dt);
        }

        void Move(Vector3 goal, float targetSpeed, float dt)
        {
            Vector3 here = transform.position;
            Vector3 step = grid.Next(here, goal, dt) - here;
            float length = step.magnitude;
            if (length < .0001f) { speed = 0f; return; }
            Vector3 heading = step / length;
            speed = Mathf.MoveTowards(speed, targetSpeed, dt * 8.5f);
            Vector3 next = here + heading * Mathf.Min(speed * dt, length);
            if (grid.CanTraverse(here, next)) transform.position = next;
            else { speed = 0f; grid.Invalidate(); }
            // A tight detour may initially point away from the person.
            // Look over the counter while sidestepping rather than showing
            // the target our back and losing sight due to our own steering.
            float gaze = coopAI && Detouring ? 1.18f : .84f;
            Face(CanSeePlayer ? heading + gaze * (lastSeen - here).normalized : heading, dt);
        }

        void OpenLocker(float dt)
        {
            if ((transform.position - stand).sqrMagnitude > .15f * .15f)
            {
                Move(stand, ChaseSpeed, dt);
                return;
            }
            mood = Mood.Opening;
            speed = 0f;
            Turn(latch - transform.position, dt);
            doorTime += dt;
            float amount = doorTime < .26f
                ? .046f * Mathf.Abs(Mathf.Sin(doorTime * (Mathf.PI * 3f / .26f)))
                : Mathf.SmoothStep(0f, 1f, (doorTime - .26f) / .83f);
            LockerDoorProgress?.Invoke(amount);
            if (grace <= 0f && doorTime >= 1.09f && TargetHidden) Catch(latch);
        }

        void Turn(Vector3 heading, float dt)
        {
            if (heading.sqrMagnitude < .00001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading),
                                                          dt * 310f);
        }

        void Catch(Vector3 lookAt, bool rider = false)
        {
            if (!(rider ? RideContact(lookAt) : SameFloor)) return;
            Vector3 facing = lookAt - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > .00001f) transform.rotation = Quaternion.LookRotation(facing);
            if (coopAI)
            {
                // Continue toward the last known pose under network jitter,
                // but never confirm a grab from an old packet.
                if (!guards[TargetGuard].Live || guards[TargetGuard].Stale) return;
                onCaught?.Invoke();
                witnessed = tracking = CanSeePlayer = SeesRider = false;
                memory = speed = doorTime = searchTime = 0f;
                trackingVelocity = Vector3.zero;
                grace = 1.25f;
                seenFlight = 0;
                ResumePatrol();
                return;
            }
            mood = Mood.Caught;
            Detouring = false;
            armed = false;
            speed = 0f;
            onCaught?.Invoke();
        }

        void Pose(float dt, float measuredSpeed)
        {
            if (rig) rig.Pose(dt, measuredSpeed, mood == Mood.Chase ||
                mood == Mood.Locker || mood == Mood.Investigate, mood == Mood.Opening, false);
        }
    }
}
