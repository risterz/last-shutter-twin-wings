using UnityEngine;
namespace LastShutter
{
    public sealed partial class GhostPursuit
    {
        const int ParkDeck18=-2;
        internal bool IsPark18=>transform.position.y<-8.50f;
        PursuitGrid parkGrid18;
        static readonly Vector3[] ParkBeat18={
            new Vector3(-32,-11,15.2f),new Vector3(-26,-11,19f),new Vector3(-21.5f,-11,21.5f),
            new Vector3(-21.5f,-11,26),new Vector3(-25,-11,29.7f),new Vector3(-27.6f,-11,31.1f),
            new Vector3(-29,-11,23.5f),new Vector3(-26.1f,-11,17.8f)
        };
        internal void RefreshPark18()
        {
            parkGrid18=new PursuitGrid(false,false,true);
            if(IsPark18)grid=parkGrid18;
        }
        internal void CallPark18(Vector3 breach,Vector3 lift,Vector3 entry,Vector3 alarmPoint)
        {
            if(!armed || Paused || coopReplica || !player || !player.gameObject.activeSelf ||
               witnessed || CanSeePlayer || IsPark18 || mood==Mood.Caught || (coopAI && PriorityEvidence))return;
            if(!InBasement)
            {
                // Existing service-stair gate preserves actual upper-to-ground traversal and sightings.
                if(dock==null)RefreshBasement();
                EnterBay(breach,lift);return;
            }
            Vector3 p=transform.position;
            float dx=p.x-lift.x, dz=p.z-lift.z;
            // No target teleport: first walk the B1 floor to the service deck landing.
            // Gaining sight of a B1 guard interrupts the call.
            if(dx*dx+dz*dz>2.35f*2.35f)
            {
                InvestigateNoise(new Vector3(lift.x,-6f,14.05f),45f);return;
            }
            RefreshPark18();transform.SetPositionAndRotation(entry,Quaternion.identity);
            grid=parkGrid18;ChangeLanding(2.4f);Investigate(alarmPoint,8f);
        }
        internal void LeavePark18()
        {
            if(!IsPark18)return;
            if(dock==null)dock=new PursuitGrid(false,true);
            transform.SetPositionAndRotation(new Vector3(-2.35f,-6,14.13f),Quaternion.identity);
            grid=dock;ChangeLanding(1.7f);
        }
    }
}
