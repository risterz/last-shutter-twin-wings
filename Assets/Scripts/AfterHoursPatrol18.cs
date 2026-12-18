using UnityEngine;
namespace LastShutter
{
    public sealed partial class GhostPursuit
    {
        bool ah18UpperBeat, ah18BeatReached;
        internal void Ah18ChooseFirstFloor(bool upper)
        {
            ah18UpperBeat=upper;
            ah18BeatReached=false;
        }

        // Only consulted where vanilla is about to start/continue an idle beat.
        // A sighting, the lift reveal, an audible cue, rescue, search or live chase
        // always takes precedence. The actor takes a physical flight; no warp.
        bool Ah18ApproachFirstBeat(float dt)
        {
            if(!ah18UpperBeat || ah18BeatReached || InBasement || coopReplica) return false;
            if(DeckAt(transform.position)==UpperDeck)
            {
                ah18BeatReached=true;
#if TWINS_QA
                Debug.Log("TWIN18_FIRST_BEAT floor=L2 y="+transform.position.y.ToString("F2"));
#endif
                ResumePatrol();
                return false;
            }
            mood=Mood.Patrol;
            if(ApproachLink(-1,1.98f,dt)) clearingConnector=true;
            return true;
        }
    }
}
