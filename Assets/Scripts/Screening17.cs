// CSG's Last Screening. Physical motor, independent controls, hearing pulses and optional journal.
// The equipment lives outside CSG's closed solo glazing, clear of its multiplayer door.
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        static readonly Vector3 Film17Cart = new Vector3(-32.15f, 0f, 27.70f);
        // Authored top of existing seat slats: y=.436+.084/2. Not the invisible .94m collision top.
        static readonly Vector3 Film17Can = new Vector3(-28.75f, .479f, 31.08f);
        static readonly Vector3 Film17Screen = new Vector3(-32.80f, 1.82f, 27.70f);
        readonly CoopSessionState soloFilm17 = new CoopSessionState();
        internal CoopSessionState Film17State => duo ?? soloFilm17;
        #if TWINS_QA
        [System.Serializable] sealed class Film17HearingTrace
        {
            public bool paired,visible,accepted;public int actor,beforeSerial,afterSerial;
            public float seconds;public string before,after;public Vector3 source,position,beforeKnown,afterKnown;
        }
        internal int Film17TraceActor => duo==null?0:guard;
#endif
        bool Film17Power => duo != null ? duo.fuses != 0 && duo.movie == 0 : RevealSeen;
        float film17Pulse;
        int lastFilm17Phase = -1;
        Screening17Room film17Room;

        static bool Film17Reach(Vector3 feet, int target)
        {
            if (Mathf.Abs(feet.y) > .47f || feet.x < -32.71f) return false;
            Vector3 p = target == CoopSessionState.Film17Pickup ? Film17Can : Film17Cart;
            float dx = feet.x - p.x, dz = feet.z - p.z;
            return dx*dx + dz*dz <= 1.72f * 1.72f;
        }

        bool Film17Actor(int i)
        {
            if (!Playing || reloading || Filming || player == null) return false;
            if (duo == null) return i == 0 && !paused && !mapOpen && !ReadingRecord && !cctv.Viewing && !player.Hidden;
            if (!OnDuty || !duo.Free(i) || duo.Locker(i) >= 0) return false;
            if (i == guard) return !paused && !mapOpen && !ReadingRecord && !cctv.Viewing && !player.Hidden;
            return IsHost && Present && Partner.Age < .30f && (PeerFlag & (4 | 8 | 16)) == 0;
        }

        int Screening17Target()
        {
            int actor = duo == null ? 0 : guard;
            if (!Film17Actor(actor)) return -1;
            int phase = Film17State.film17Phase;
            if (phase == 0 && Film17Reach(Here, CoopSessionState.Film17Pickup)) return CoopSessionState.Film17Pickup;
            if (!Film17Reach(Here, CoopSessionState.Film17Run)) return -1;
            switch (phase)
            {
                case 1: return Film17Power ? CoopSessionState.Film17Run : -1;
                case 2: return CoopSessionState.Film17Cut;
                case 3: return CoopSessionState.Film17File;
                default: return -1;
            }
        }

        string Screening17Prompt()
        {
            int actor = duo == null ? 0 : guard;
            if (!Film17Actor(actor)) return null;
            int t = Screening17Target();
            if (t == CoopSessionState.Film17Pickup) return L10n.T("Take the dented CSG reel can", "Ambil tin gelendong CSG yang kemik");
            if (t == CoopSessionState.Film17Run) return Film17State.film17Seconds > 0f ?
                L10n.T("Resume the noisy projector", "Sambung tayangan projektor yang bising") :
                L10n.T("Thread the reel and start the projector", "Pasang gelendong dan hidupkan projektor");
            if (t == CoopSessionState.Film17Cut) return L10n.T("Cut projector power", "Matikan projektor");
            if (t == CoopSessionState.Film17File) return L10n.T("File the final frame", "Simpan bingkai terakhir");
            // I opens the notebook when no physical action is possible; never show a dead switch.
            if (Film17Reach(Here, CoopSessionState.Film17Run) && Film17State.film17Phase == 1 && !Film17Power)
                return L10n.T("No emergency feed. Check the fuse note", "Bekalan kecemasan terputus. Semak nota fius");
            if (Film17Reach(Here, CoopSessionState.Film17Run) && Film17State.film17Phase == 0)
                return L10n.T("Projector empty. Read the reel note", "Projektor kosong. Baca nota gelendong");
            return null;
        }

        string Screening17Lead()
        {
            var s = Film17State;
            switch (s.film17Phase)
            {
                case 0: return L10n.T("CSG: find the dented film can on the bench outside the cinema.", "CSG: cari tin filem yang kemik di bangku luar pawagam.");
                case 1: if (!Film17Power) return L10n.T("Reel recovered. Take the first shift fuse to give the CSG projector emergency power.", "Gelendong ditemui. Ambil fius syif pertama untuk bekalan kecemasan projektor CSG.");
                        return s.film17Seconds == 0f ? L10n.T("Use the projector outside CSG. Its motor carries down Cinema Walk.", "Gunakan projektor di luar CSG. Bunyi motornya bergema di Cinema Walk.") :
                               L10n.T("Power cut. Resume at CSG; the reel is still on its mark.", "Projektor dimatikan. Sambung di CSG; kedudukan filem masih sama.");
                case 2: return L10n.T("Stay for the final frame, or cut the motor if the Shopper draws near.", "Tunggu bingkai terakhir atau matikan motor jika si Pembeli menghampiri.");
                case 3: return L10n.T("The reel is spent. File the final frame at the CSG projector.", "Gelendong habis dimainkan. Simpan bingkai terakhir di projektor CSG.");
                default:return L10n.T("Filed: one seat stayed down in an empty cinema. Row F, seat 17.", "Bukti disimpan: satu kerusi masih terbuka dalam pawagam kosong. Baris F, kerusi 17.");
            }
        }

        bool Screening17Apply(int i, int target, int extra)
        {
            if (extra != 0 || target < 80 || target > 83 || (duo != null && !IsHost) || !Film17Actor(i)) return false;
            if (!Film17Reach(duo == null ? Here : Feet(i), target)) return false;
            if (!Film17State.Film17Use(target, Film17Power)) return false;
            if (target == CoopSessionState.Film17Run) film17Pulse = 0f;
            if (duo != null) needsSend = true;
            return true;
        }

        void Screening17Tick(float dt)
        {
            if (!Playing || reloading || Filming || (duo == null ? paused || mapOpen || ReadingRecord : !OnDuty)) return;
            if (!film17Room)
            {
                film17Room = new GameObject("CSG / last screening").AddComponent<Screening17Room>();
                film17Room.transform.SetParent(transform, false);
                film17Room.Build(this,Film17Cart,Film17Can,Film17Screen);
            }
            var s = Film17State;
            if ((duo == null || IsHost) && s.film17Phase == 2 && dt > 0f)
            {
                dt = Mathf.Min(dt, .10f);
                film17Pulse -= dt;
                if (film17Pulse <= 0f)
                {
                    film17Pulse = 2.4f;
                    // The same sight-, deck-, obstruction- and hearing-aware path used by the B1 alarm.
                    // Never calls SetArmed, teleports the Shopper or overwrites a known sighting.
                    if (Film17Power)
                    {
                        Vector3 source = Film17Cart + Vector3.right*.58f;
#if TWINS_QA
                        var trace = new Film17HearingTrace { paired=duo!=null, actor=duo==null?0:guard, seconds=s.film17Seconds,
                            source=source, position=ghost.transform.position, before=ghost.StateLabel, beforeKnown=ghost.LastKnown,
                            visible=ghost.CanSeePlayer, beforeSerial=ghost.Film17HeardSerial };
#endif
                        ghost.InvestigateNoise(source,34f);
#if TWINS_QA
                        trace.afterSerial=ghost.Film17HeardSerial;trace.accepted=trace.afterSerial!=trace.beforeSerial;
                        trace.after=ghost.StateLabel;trace.afterKnown=ghost.LastKnown;
                        Debug.Log("TWIN17_HEARING "+JsonUtility.ToJson(trace));
#endif
                    }
                }
                if (s.Film17Advance(dt) && duo != null) needsSend = true;
            }
            int p = s.film17Phase;
            if (p != lastFilm17Phase && (Here - Film17Cart).sqrMagnitude < 64f && !paused && !mapOpen && !ReadingRecord && !cctv.Viewing)
            {
                // Do not replay a cue on first sight of a restored snapshot.
                if (lastFilm17Phase >= 0 && p == 1 && s.film17Seconds == 0f)
                    Notify(L10n.T("CSG / Final reel recovered.", "CSG / Gelendong terakhir ditemui."),2.5f);
                else if (lastFilm17Phase >= 0 && p == 3)
                    Notify(L10n.T("Motor stopped. The inspection lamp holds the final frame.", "Motor berhenti. Lampu pemeriksaan menerangi bingkai terakhir."),3.2f);
                else if (lastFilm17Phase >= 0 && p == 4)
                    Notify(L10n.T("Filed: ROW F / SEAT 17. The hall was empty.", "Disimpan: BARIS F / KERUSI 17. Dewan itu kosong."),4f);
            }
            lastFilm17Phase = p;
        }

        // Called late even on frames for which base gameplay returns before ticking quest clocks.
        internal void Film17Present(out int phase, out float seconds, out bool active, out bool sound)
        {
            var s = Film17State;
            phase = s.film17Phase; seconds = s.film17Seconds;
            active = Playing && !reloading && !Filming && (duo == null ?
                !paused && !mapOpen && !ReadingRecord : OnDuty);
            sound = active && !muted && !paused;
        }
    }
}

#if TWINS_QA
namespace LastShutter
{
    public sealed partial class GhostPursuit
    {
        internal int Film17HeardSerial;
    }
}
#endif
