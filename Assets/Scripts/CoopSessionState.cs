// The shift reducer has no Unity dependencies. Only the host runs its mutators;
// the second browser receives complete, monotonic snapshots (including holds).
using System;

namespace LastShutter
{
    public enum CoopId
    {
        None = -1, Pass = 0, Watsons = 1, Torch = 2, Fob = 3, MemoL = 4, MemoG = 5,
        MemoB = 6, FuseL = 7, FuseG = 8, FuseB = 9, Breaker = 10, Card = 11,
        Override = 12, Gate = 13, Crank = 14, Lift = 15, Return = 16, Cctv = 17,
        Radio = 18, Drink = 19, Rescue = 20, Locker0 = 21, Locker1 = 22,
        Locker2 = 23, Leave = 24, Record0 = 25, Record1 = 26, Record2 = 27, Swap = 28,
        Bypass = 29, StaffRelease = 33, Brace = 34,
        FoodDesk1 = 50, FoodDesk2 = 51, StampA = 52, StampB = 53, StampC = 54,
        PlantBoard = 55, Gauge1 = 56, Gauge2 = 57, Gauge3 = 58, PlantA = 59, PlantB = 60
    }

    internal sealed class CoopSeed
    {
        internal readonly int L2, Shop, Bay, Patrol;
        internal readonly int[] Contacts = { 1, 2, 3, 4 };
        internal readonly int[] Gauges = { 0, 1, 2 };
        uint value;

        internal CoopSeed(int seed)
        {
            value = (uint)seed ^ 0x9E3779B9u;
            L2 = Next(3);
            Shop = Next(4);
            Bay = Next(2);
            Patrol = 1 + Next(3);
            for (int i=3; i>0; --i)
            {
                int j = Next(i+1);
                int v = Contacts[j]; Contacts[j] = Contacts[i]; Contacts[i] = v;
            }
            // Keep the established patrol / echo RNG sequence independent.
            uint saved=value;
            for (int i=2;i>0;--i)
            {
                int j=Next(i+1);
                int v=Gauges[j]; Gauges[j]=Gauges[i]; Gauges[i]=v;
            }
            value=saved;
        }

        internal int Next(int size)
        {
            value ^= value << 13; value ^= value >> 17; value ^= value << 5;
            return (int)(value % (uint)size);
        }
    }

    [Serializable]
    internal sealed partial class CoopSessionState
    {
        // No Unity object or mutable array in the wire state. World anchors
        // come from the seed. No UI string or world coordinate comes from A.
        public int seed, fuses, memos, notes, step, channels, strikes;
        public bool pass, watsons, installed, card, gate, breach, winding;
        public int torch = -1, fob = -1, drink = -1, owner = -1;
        public int locker0 = -1, locker1 = -1, down, trap = -1, rescues, spots;
        public float clock, deadline, rescue, immune0, immune1, arm, crank, gateAt;
        public int result; // 1: both south, 2: both B1, 3: double capture, 4: timeout, 5: Car Park B2.
        public float radioEnd, radioReady, alarm, reveal = -1f, firstSight = -1f;
        public float flashAt, nextEcho, echoX, echoY, echoZ, pingX, pingY, pingZ, pingUntil;
        public int echo, knock, pingKind, pingBy, who, change, eventId = -1;
        public float force;
        public int forceDoor = -1, doorMask, movie;
        public float movieSec, filmX, filmY, filmZ, heroX, heroY, heroZ;

        // Serialized clocks are float seconds (sub-millisecond precision at
        // 20 minutes); the host sums frame deltas in double to avoid drift.
        [NonSerialized] double hostClock;
        internal CoopSessionState Copy() => (CoopSessionState)MemberwiseClone();
        internal bool Valid() => Ah18Valid() && B218Valid() && Bag18Valid() && Guard17Valid() && Screening17Valid() && ScareFrameValid() && RescueValid && seed>0 && (uint)down<=3 && trap>=-1 && trap<=3 &&
            (uint)fuses<=7 && (uint)memos<=7 && (uint)notes<=7 && (uint)channels<=15 &&
            (uint)step<=4 && (uint)result<=5 && (uint)movie<=2 &&
            locker0>=-1 && locker0<=2 && locker1>=-1 && locker1<=2 &&
            (uint)doorMask<=15 && forceDoor>=-1 && forceDoor<=2 && (uint)pingKind<=5 &&
            (uint)pingBy<=1 && (uint)who<=1 && torch>=-1 && torch<=1 &&
            fob>=-1 && fob<=1 && owner>=-1 && owner<=1 && (down==0 || trap>=0) &&
            clock>=0f && arm>=0f && arm<=12f && crank>=0f && crank<=20f &&
            ValidSeals() && ValidPower() && (!installed || fuses==7) && (!card || Powered) && (!Powered || installed);
        public bool Ready => pass && watsons && memos == 7;
        public bool Powered => step == 4;
        public int Count => Bits(fuses);
        internal bool Free(int i) => (uint)i < 2u && result == 0 && (down & (1 << i)) == 0;
        internal bool Vulnerable(int i) => Free(i) && clock >= (i == 0 ? immune0 : immune1);
        internal int Locker(int i) => i == 0 ? locker0 : locker1;
        internal static int Bits(int bits) => (bits & 1) + ((bits >> 1) & 1) + ((bits >> 2) & 1);
        internal void SetLocker(int i, int slot)
        {
            if (i == 0) locker0 = slot; else locker1 = slot;
        }

        internal bool Available(int i, CoopId id)
        {
            if (!Free(i)) return false;
            if (Locker(i) >= 0) return id == CoopId.Leave;
            if (IsSeal(id)) return SealAvailable(i,id);
            int k = (int)id;
            if (k >= 4 && k <= 6) return (memos & (1 << (k-4))) == 0;
            if (k >= 7 && k <= 9) return Ready && (fuses & (1 << (k-7))) == 0;
            if (k >= 21 && k <= 23) return Locker(1-i) != k-21 && (down == 0 || trap != k-21);
            if (k >= 25 && k <= 27) return true;
            switch (id)
            {
                case CoopId.Pass: return !pass;
                case CoopId.Watsons: return !watsons;
                case CoopId.Torch: return torch < 0 && fob != i;
                case CoopId.Fob: return fob < 0 && torch != i;
                case CoopId.Swap: return torch >= 0 && fob >= 0 && down == 0;
                case CoopId.Drink: return drink < 0;
                case CoopId.Breaker: return fuses == 7 && !Powered;
                case CoopId.Bypass: return FeedCut;
                case CoopId.Card: return Powered && !card;
                case CoopId.Override: return ExitReady && arm < 12f;
                case CoopId.Gate: return ExitReady && arm >= 12f && owner != i && !gate;
                case CoopId.Crank: return ExitReady && crank < 20f;
                case CoopId.Lift: return pass;
                case CoopId.Cctv: return !FeedCut;
                case CoopId.Return:
                case CoopId.Radio: return true;
                case CoopId.Rescue: return down == (1 << (1-i));
                case CoopId.StaffRelease: return watsons && down == (1 << (1-i));
                case CoopId.Brace: return ExitReady && down==0 && !breach && crank<20f && braceUsed<BraceLimit;
                default: return false;
            }
        }

        internal void Changed(int actor, int value)
        {
            ++change; who = actor; eventId = value;
        }

        // Called after a fresh deck, LOS and reach check. A stale or repeated
        // action may never advance the next step on the same physical object.
        internal bool Use(int i, CoopId id)
        {
            if (!Available(i, id)) return false;
            int k = (int)id;
            if (k >= 4 && k <= 6) memos |= 1 << (k-4);
            else if (k >= 7 && k <= 9)
            {
                if (fuses == 0) reveal = clock;
                fuses |= 1 << (k-7);
                if (fuses == 7) nextEcho = clock + 37f;
                flashAt = clock;
            }
            else if (k >= 21 && k <= 23)
            {
                if (reader == i || bypass == i) PowerCrew(-1,-1);
                if (deskBy==i || panelA==i || panelB==i) ClearSealCrew();
                SetLocker(i, k-21);
            }
            else if (k >= 25 && k <= 27) notes |= 1 << (k-25);
            else switch (id)
            {
                case CoopId.Pass: pass = true; break;
                case CoopId.Watsons: watsons = true; break;
                case CoopId.Torch: torch = i; break;
                case CoopId.Fob: fob = i; break;
                case CoopId.Drink: drink = i; break;
                case CoopId.Swap: torch = 1-torch; fob = 1-fob; break;
                case CoopId.Breaker:
                    if (installed) return false;
                    installed = true; panel = i; break;
                case CoopId.Card: card = true; break;
                case CoopId.Gate: gate = true; gateAt = clock; break;
                case CoopId.Leave:
                    // Compare before vacating: the other guard may be under attack.
                    if (forceDoor == Locker(i)) { forceDoor = -1; force = 0f; }
                    SetLocker(i, -1);
                    break;
                default: return false;
            }
            Changed(i,k);
            return true;
        }

        internal bool SeeChannel(int i,int feed)
        {
            if (!FeedLive || !Free(i) || Locker(i) >= 0 || (uint)feed >= 4u) return false;
            int mask = 1 << feed;
            if ((channels & mask) != 0) return false;
            channels |= mask;
            return true;
        }

        internal bool Radio(int i, bool remote)
        {
            if (!Free(i) || (remote && fob != i)) return false;
            if (radioEnd > clock)
            {
                if (remote) return false;
                radioEnd = clock;
            }
            else
            {
                if (clock < radioReady) return false;
                radioEnd = clock + 11f;
                radioReady = clock + 25f;
            }
            Changed(i,18);
            return true;
        }

        internal bool Trap(int i, int site)
        {
            if (fuses == 0 || !Vulnerable(i) || (uint)site > 3u) return false;
            PowerCrew(-1,-1);
            ClearSealCrew();
            SetLocker(i,-1);
            down |= 1 << i;
            if (down == 3) result = 3;
            else
            {
                trap = site;
                deadline = clock + 45f;
                BeginRescue();
            }
            Changed(i,42);
            return true;
        }

        // One host clock. Continuous actions are revalidated every step,
        // never driven by a client-advertised duration. The ratchet holds,
        // the override and rescue reset on release or stale movement.
        internal void AdvanceFrame(float dt, int armBy, int crankBy, int rescueBy,
                                   bool bothSouth, bool bothDock, bool staff=false)
        {
            if (!(dt>0f) || float.IsInfinity(dt) || result!=0) return;
            // A sleeping tab cannot bank an entire hold or an extraction
            // on its next sample. The rescue deadline still keeps running.
            if (dt>.50f)
            {
                PowerCrew(-1,-1);
                ClearSealCrew();
                armBy=crankBy=rescueBy=-1;
                bothSouth=bothDock=false;
                dt=Math.Min(60f,dt);
            }
            while (dt>.25f && result==0)
            {
                Advance(.25f,armBy,crankBy,rescueBy,bothSouth,bothDock,staff);
                dt-=.25f;
            }
            Advance(dt,armBy,crankBy,rescueBy,bothSouth,bothDock,staff);
        }

        internal void Advance(float dt, int armBy, int crankBy, int rescueBy,
                              bool bothSouth, bool bothDock, bool staff=false)
        {
            if (result != 0 || !(dt > 0f) || dt > .25f) return;
            if ((float)hostClock!=clock) hostClock=clock;
            hostClock+=dt;
            clock=(float)hostClock;
            if (down != 0)
            {
                Aid(dt,rescueBy,staff);
                if (result!=0) return;
            }
            if (!ExitReady) { AdvanceSeals(dt); return; }
            if (arm < 12f)
            {
                if (!Free(armBy) || Locker(armBy) >= 0) { arm=0f; owner=-1; }
                else
                {
                    if (owner != armBy) { arm = 0f; owner=armBy; }
                    arm += dt*DetentsPerSecond;
                    if (arm >= 11.99995f) { arm=12f; Changed(owner,44); }
                }
            }
            winding = crank < 20f && Free(crankBy) && Locker(crankBy)<0;
            if (winding)
            {
                crank += dt;
                if (crank >= 19.99990f) { crank=20f; winding=false; Changed(crankBy,45); }
            }
            winchBy = winding ? crankBy : -1;
            if (down != 0 || locker0 >= 0 || locker1 >= 0) return;
            if (gate && clock >= gateAt+.7f && bothSouth) result=1;
            else if (crank >= 20f && bothDock) result=2;
        }
    }
}

