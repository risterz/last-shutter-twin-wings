using System;
using LastShutter;
class Audit {
 static int n;
 static void Check(bool val,string where){ ++n; if(!val) throw new Exception(where); }
 static bool Correct(int step,int who,int actor,bool pair,int target,int seed){
   bool same=who==actor+1; if(!pair && actor!=0)return false;
   if(step==0)return target==70;
   if(step==1)return target==71+((uint)seed%3u)&&(!pair||!same);
   if(step==2||step==4)return target==70&&(!pair||same);
   if(step==3)return target==74&&(!pair||!same);
   return false;
 }
 static int Main(){
  foreach(bool pair in new[]{false,true}) foreach(int seed in new[]{-1,0,1,2,3,17, 12541, int.MaxValue, int.MinValue})
  for(int owner=0;owner<(pair?2:1);owner++){
   int step=0,r=0;var order=new[]{70,GuardCase17.CorrectPocket(seed),70,74,70};
   for(int s=0;s<=5;s++){
    Check(GuardCase17.Valid(step,r),"valid before");
    for(int actor=-1;actor<=2;actor++)for(int tar=69;tar<=75;tar++){
     int c=step,d=r;bool hit=GuardCase17.Advance(ref c,ref d,seed,pair,actor,tar);
     bool exp=actor>=0&&actor<=1&&Correct(step,r,actor,pair,tar,seed);
     Check(hit==exp,"reach/stage role matrix "+s+"/"+tar+"/"+actor);Check(c==step+(hit?1:0),"guard step");Check(d==(hit&&step==0?actor+1:r),"reader unchanged");
    }
    if(s==5)break;int who=pair&&(s==1||s==3)?1-owner:owner;
    Check(GuardCase17.Advance(ref step,ref r,seed,pair,who,order[s]),"canonical");
    Check(step==s+1,"canonical monotonic");
   }
  }
  for(int s=-3;s<=12;s++)for(int r=-3;r<=6;r++){bool v=GuardCase17.Valid(s,r);
   Check(v==(s==0?r==0:s>=1&&s<=5&&r>=1&&r<=2),"serde range");
   if (!v){int ss=s,rr=r;Check(!GuardCase17.Advance(ref ss,ref rr,4,true,0,70)&&ss==s&&rr==r,"malformed inputs must not mutate");}
  }
  Console.WriteLine("PASS "+n+" reducer assertions | 27 complete paths; both reader assignments; 9 seeds; 0 invalid mutations");return 0;
 }
}
