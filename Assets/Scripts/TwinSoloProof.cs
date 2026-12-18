#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TwinSoloProbe()
        {
            if(!TwinTestUrl("solo")) return;
            var game = UnityEngine.Object.FindAnyObjectByType<SliceDemo>();
            if(game) game.StartCoroutine(game.TwinSoloRun());
        }
        static bool TwinTestUrl(string mode)
        {
            if(!Uri.TryCreate(Application.absoluteURL,UriKind.Absolute,out var uri) ||
               uri.Scheme!="http" || (uri.Host!="127.0.0.1" && uri.Host!="localhost")) return false;
            return Array.IndexOf(uri.Query.TrimStart('?').Split('&'),"twinqa="+mode)>=0;
        }
        void TwinAssert(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException("TWIN_QA FAIL: "+message+" / "+stage+" / "+(player?player.transform.position.ToString():"no player"));
        }
        int twinWalkSteps, twinFixtures;
        bool TwinWalk(Vector3 goal)
        {
            var here=player.transform.position;
            if(Mathf.Abs(goal.y-here.y)>.16f || !playerBody.enabled) return false;
            here.y=goal.y;
            var route=new List<Vector3>();
            if(!GhostPursuit.TryMapRoute(here,goal,route)) return false;
            route.Add(goal);
            foreach(var at in route)
            {
                var delta=at-player.transform.position;
                delta.y=0;
                int steps=Mathf.CeilToInt(delta.magnitude/.15f);
                for(int k=0;k<steps;k++)
                {
                    playerBody.Move(delta/steps-Vector3.up*.02f);
                    twinWalkSteps++;
                }
                if((at-player.transform.position).magnitude>.19f) return false;
            }
            Physics.SyncTransforms();
            return true;
        }
        void TwinAt(float x,float y,float z)
        {
            var target=new Vector3(x,y,z);
            if(TwinWalk(target)) return;
            Debug.Log("TWIN_QA fixture positioning "+target);
            player.Travel(target);
            twinFixtures++;
        }
        void TwinRide(bool up)
        {
            TwinAt(up?-5:5,up?0:4,up?19.65f:30.25f);
            for(int n=0;n<200 && (up?player.transform.position.z<30.45f:player.transform.position.z>19.45f);n++)
                Escalator.Move(playerBody,Vector3.forward*(up?3.05f:-3.05f),.04f);
            Physics.SyncTransforms();
            TwinAssert(Mathf.Abs(player.transform.position.y-(up?4:0))<.14f,"escalator traversal");
            Debug.Log("TWIN_QA escalator "+player.transform.position);
        }
        void TwinTouch(ActionPoint expected)
        {
            var actual=Nearby();
            TwinAssert(actual==expected,"expected "+expected+" at "+player.transform.position+" got "+actual);
            Interact(actual);
            Physics.SyncTransforms();
            Debug.Log("TWIN_QA action "+expected+" -> "+stage);
        }
        IEnumerator TwinSoloRun()
        {
            yield return null;
            yield return null;
            Debug.Log("TWIN_QA solo boot "+stage+" Unity "+Application.unityVersion+" "+SystemInfo.graphicsDeviceName);
            TwinAssert(stage==Stage.Title && rig && rig.Ready && fixtures!=null && fountain!=null && atriumClock!=null &&
                opening!=null && surfaces!=null && shops!=null && cctv!=null && bay!=null && flash && flash.enabled,"scene or streamed asset not ready: "+error);
            BeginRun();
            TwinAssert(stage==Stage.Pass && !ghost.Paused && !player.Paused,"solo start");
            yield return null;
            if(paused) Pause(false);
            SetMap(true);
            TwinAssert(mapOpen && player.Paused && ghost.Paused,"solo map");
            SetMap(false);
            TwinAt(23.58f,0,28.67f);
            TwinTouch(ActionPoint.Cctv);
            for(int i=0;i<6;i++){ yield return null; cctv.Cycle(1); }
            TwinAssert(cctv.Viewing && cctv.Samples>0 && cctv.Surface && cctv.Surface.IsCreated(),"CCTV capture");
            Debug.Log("TWIN_QA CCTV samples="+cctv.Samples+" size="+cctv.Surface.width+"x"+cctv.Surface.height);
            LeaveMonitor();
            TwinRide(true);
            TwinAt(-3,4,34.75f);
            TwinTouch(ActionPoint.Pass);
            yield return null;
            TwinAt(11.5f,4,53.75f);
            TwinTouch(ActionPoint.Cabinet);
            yield return null;
            TwinTouch(ActionPoint.Cartridge);
            yield return null;
            if(Filming) SkipFilm();
            for(int i=0;i<160 && BlackoutDarkness<.1f;i++) yield return null;
            TwinAssert(BlackoutActive && BlackoutDarkness>.05f && RevealSeen,"blackout / lift reveal");
            Debug.Log("TWIN_QA blackout "+BlackoutDarkness+" "+ghost.StateLabel);
            TwinRide(false);
            TwinAt(-22,0,29);
            TwinTouch(ActionPoint.Switch);
            EnterRelay(1);
            TwinAssert(relayStep==0 && stage==Stage.Sequence,"wrong relay reset");
            EnterRelay(2); EnterRelay(3); EnterRelay(1);
            TwinAssert(stage==Stage.Keycard,"relay");
            yield return null;
            if(Filming) SkipFilm();
            TwinAt(22,0,29);
            TwinTouch(ActionPoint.Card);
            if(TwinB2Branch18())yield return TwinB2Route18();
            else
            {
                TwinAt(0,0,-10.5f);
                TwinTouch(ActionPoint.Gate);
            }
            for(int i=0;i<240 && stage==Stage.Escaping;i++) yield return null;
            TwinAssert(stage==Stage.Escaped,"solo exit");
            Debug.Log("TWIN_QA SOLO_PASS "+stage+" steps="+twinWalkSteps+" fixtureRepositions="+twinFixtures+" elapsed="+elapsed);
        }
    }
}
#endif
