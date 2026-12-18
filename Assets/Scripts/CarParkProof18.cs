#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        internal bool TwinB2Branch18()=>Uri.TryCreate(Application.absoluteURL,UriKind.Absolute,out var uri) &&
            Array.IndexOf(uri.Query.TrimStart('?').Split('&'),"twinb2=1")>=0;
        IEnumerator TwinB2Route18()
        {
            TwinAssert(stage==Stage.Exit && duo==null,"B2 main clearance");
            TwinAt(11,0,14.10f);TwinTouch(ActionPoint.Lift);yield return null;
            TwinAt(-2.4f,-6,13.72f);
            TwinAssert(B218Target()==100 && B218Apply(0,100,0),"validated B1 freight call");
            yield return null;
            TwinAssert(Here.y<-10 && Park18.b2Mask18==1,"arrival B2");
            TwinAssert(!B218Apply(0,106,0) && stage==Stage.Exit && !Park18.b2Finished18,"B2 exit denied before barrier and ramp");
            TwinAt(-17.8f,-11,14.76f);TwinAssert(B218Target()==101 && B218Apply(0,101,0),"return always available");
            yield return null;
            TwinAssert(Here.y>-7 && Park18.b2Mask18==0,"B1 return");
            TwinAt(-2.4f,-6,13.72f);TwinAssert(B218Apply(0,100,0),"second B2 trip");
            yield return null;
            for(int j=0;j<3;j++)
            {
                TwinAt(-28,-11,18.40f);
                TwinAssert(B218Target()==102 && B218Apply(0,102,0),"dispatch");
                yield return null;int correct=Park18.B2Lane18(j),wrong=(correct+1)%3;
                TwinAt(-28+5*wrong,-11,26.90f);
                TwinAssert(!B218Apply(0,103+wrong,0) && Park18.b2Step18==j,"wrong post recovers");
                TwinAt(-28+5*correct,-11,26.90f);
                TwinAssert(B218Target()==103+correct && B218Apply(0,103+correct,0),"post confirmation");
                yield return null;
            }
            for(int i=0;i<600 && Park18.b2Gate18<1;i++)yield return null;
            TwinAssert(Park18.b2Gate18>=1 && !Park18.b2Finished18,"barrier open but exit not earned");
            TwinAt(-23,-11,35.4f);TwinAssert(B218Target()==106 && B218Apply(0,106,0),"B2 actual escape");
            TwinAssert(soloB2Escaped18 && Park18.b2Finished18 && stage==Stage.Escaping,"solo B2 ending started");
            TwinAssert(duo==null && soloPark18.result==0 && !bayEscaped,"no paired route-credit result or legacy dock credit");
            for(int i=0;i<240 && stage==Stage.Escaping;i++)yield return null;
            TwinAssert(stage==Stage.Escaped && soloB2Escaped18 && soloPark18.result==0,"actual solo B2 ending complete");
            Debug.Log("TWIN18_B2_SOLO_PASS steps="+twinWalkSteps+" fixtureRepositions="+twinFixtures+" lights="+Park18.b2Lights18+" stage="+stage+" pairedResult="+soloPark18.result);
        }
    }
}
#endif
