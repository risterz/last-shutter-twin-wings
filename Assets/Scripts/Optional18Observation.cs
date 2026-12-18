#if TWINS_QA
using System;
using UnityEngine;
namespace LastShutter {
public sealed partial class SliceDemo {
 [Serializable] sealed class Observation18 {
   public int actor,seed,ah18Order,variant,evidenceSeed,bag18Evidence,bag18Outcome,bag18Seed,bag18Choice,b2Step18,b2Guide18,b2Dispatch18,b2Mask18,b2Lights18,target,ahTarget,b2Target,bagTarget;
   public float x,y,z,b2Gate18;
   public bool paired,b2Finished18,exitReady,upperBeat,shopperB2;
   public string lang,prompt,bagLead,b2Lead,ahLead,caseReport;
 }
 float obsAt18;string seen18;
 void Observe18(){
   if(Time.unscaledTime<obsAt18)return;obsAt18=Time.unscaledTime+.25f;
   var v=Park18;int a=Ah18Target(),b=B218Target(),c=Bag18Target();int id=a>=0?a:b>=0?b:c;
   string stamp=Ah18Order+":"+B18S.bag18Evidence+":"+B18S.bag18Outcome+":"+bagChoice+":"+v.b2Step18+":"+v.b2Dispatch18+":"+v.b2Guide18+":"+v.b2Mask18+":"+v.b2Lights18+":"+Mathf.RoundToInt(v.b2Gate18*10)+":"+v.b2Finished18+":"+id+":"+Mathf.RoundToInt(Here.x)+":"+Mathf.RoundToInt(Here.y)+":"+Mathf.RoundToInt(Here.z);
   if(stamp==seen18)return;seen18=stamp;
   var q=new Observation18{actor=duo==null?0:guard,seed=duo==null?soloPark18.seed:duo.seed,ah18Order=Ah18Order,evidenceSeed=Ah18EvidenceSeed,variant=Ah18EvidenceSeed,bag18Evidence=B18S.bag18Evidence,bag18Outcome=B18S.bag18Outcome,bag18Seed=Bag18Seed,bag18Choice=bagChoice,b2Step18=v.b2Step18,b2Guide18=v.b2Guide18,b2Dispatch18=v.b2Dispatch18,b2Mask18=v.b2Mask18,b2Lights18=v.b2Lights18,b2Gate18=v.b2Gate18,b2Finished18=v.b2Finished18,target=id,ahTarget=a,b2Target=b,bagTarget=c,paired=duo!=null,exitReady=B2Clear18,x=Here.x,y=Here.y,z=Here.z,lang=L10n.BM?"ms":"en",upperBeat=AfterHoursOrder18.Upper(Ah18Order),shopperB2=ghost.IsPark18,prompt=Ah18Prompt()??B218Prompt()??Bag18Prompt()??"",bagLead=Bag18Lead(),b2Lead=B218Lead(),ahLead=Ah18Lead(),caseReport=Bag18Debrief()};
   Debug.Log("V18_OBS "+JsonUtility.ToJson(q));
 }
}
}
#endif
