using System;

namespace LastShutter
{
    // Only the host runs these reducers. "Clear" is a teammate's call, not a
    // claim of danger detection by the game; it reveals nothing about the AI.
    internal sealed partial class CoopSessionState
    {
        internal const float DirectSeconds=2.5f, StaffSeconds=5f, BraceLimit=8f;
        // The indicator's existing 12 detents and 75-degree throw are kept.
        // One detent now takes half a second.
        internal const float DetentsPerSecond=2f;
        public float approachUntil, braceUsed;
        public bool staffHold, braced;
        public int winchBy=-1;
        [NonSerialized] float nextClear, nextKnock;
        internal float ReleaseSeconds => staffHold ? StaffSeconds : DirectSeconds;
        internal bool RescueValid => approachUntil>=0f && approachUntil<=clock+5.01f &&
            braceUsed>=0f && braceUsed<=BraceLimit && winchBy>=-1 && winchBy<=1 &&
            rescue>=0f && rescue<=ReleaseSeconds && (!winding || winchBy>=0);

        internal bool RescueSignal(int i, int extra)
        {
            if (result!=0 || movie!=0 || (uint)i>1u || down!=(1<<i) || deadline<=clock) return false;
            if (extra==1)
            {
                if (clock<nextClear) return false;
                nextClear=clock+1.8f;
                approachUntil=clock+5f;
                if (pingKind==3 || (pingKind>=4 && pingBy==i)) pingUntil=0f;
                return true;
            }
            if (extra!=0 || clock<nextKnock) return false;
            nextKnock=clock+1.8f;
            approachUntil=0f;
            ++knock;
            return true;
        }

        void BeginRescue()
        {
            approachUntil=0f;
            nextClear=clock;
            nextKnock=clock+1.2f; // let the capture's two initial knocks finish
            staffHold=false;
            rescue=0f;
            braced=false;
            ++knock;
        }

        void Aid(float dt, int by, bool staff)
        {
            if (clock>=deadline) { result=4; return; }
            if (!Free(by) || Locker(by)>=0 || (staff && !watsons))
            {
                staffHold=false; rescue=0f;
                return;
            }
            if (staffHold!=staff) rescue=0;
            staffHold=staff;
            rescue+=dt;
            if (rescue < ReleaseSeconds-.00005f) return;
            if (down==1) immune0=clock+3f; else immune1=clock+3f;
            down=0; deadline=0f; rescue=0f; staffHold=false;
            approachUntil=0f;
            if (pingKind==3) pingUntil=0f;
            ++rescues;
            Changed(by,43);
        }

        // Preserve the fuse-retrieval encounter below ground. After power,
        // there's no new stair warning until a guard actually turns the crank.
        // The other guard can delay that warning by holding a physical switch;
        // the eight seconds belong to the shift, not to a lift trip or a pull.
        internal void StairPressure(float dt, int cover)
        {
            braced=false;
            if (alarm<=0f)
            {
                if (card && !winding) return;
                alarm=clock+(winding?5.4f:13.6f);
            }
            if (winding && !breach && alarm>clock+2f && dt>0f && dt<=.5f &&
                cover!=winchBy && Available(cover,CoopId.Brace))
            {
                float delay=Math.Min(dt,BraceLimit-braceUsed);
                braceUsed=Math.Min(BraceLimit,braceUsed+delay);
                alarm+=delay;
                braced=delay>0f;
            }
            if (alarm<=clock+2f) breach=true;
        }
    }
}
