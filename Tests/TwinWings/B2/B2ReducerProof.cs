using System;
using LastShutter;
// Compile with the exact game reducers, not a mirror implementation.
class B2ReducerProof {
 static int checks;static void C(bool x,string why){checks++;if(!x)throw new Exception(why);}
 static void Play(int seed,bool solo,int guide,bool withdraw) {
  var s=new CoopSessionState{seed=seed};float now=1;int runner=solo?0:1-guide;
  Func<int,int,bool> apply=(i,id)=>s.B2Use18(i,id,solo,true,true,true,now);
  C(s.B218Valid(),"fresh");C(!s.B2Use18(0,100,solo,false,false,false,now),"early visit");C(!apply(guide,102),"guide must physically be below");
  C(apply(0,100),"down"); if(!solo)C(apply(1,100),"peer down");
  C(!s.B2Use18(guide,102,solo,true,false,false,now),"early clearance");
  C(!apply(runner,106),"closed gate");C(apply(guide,101),"lift always returns");C(apply(guide,100),"re-enter");
  for(int band=1;band<=4;band++){now+=1;C(s.B2Advance18(.08f,band,now),"sensor");C(s.b2Lights18==(1<<band)-1,"ordered sensors");}
  int seen=0;
  for(int j=0;j<3;j++){
   int n=s.B2Lane18(j);C(n>=0&&n<=2&&(seen&(1<<n))==0,"permutation");seen|=1<<n;
   C(!apply(runner,103+n),"no dispatch");C(apply(guide,102),"dispatch");C(!apply(guide,102),"no double dispatch");
   if(withdraw){C(apply(guide,101),"depart");C(s.b2Dispatch18==0,"lost guide releases call");C(!apply(runner,103+n),"no stale call");C(apply(guide,100),"return");C(apply(guide,102),"new dispatch");}
   C(!apply(runner,103+(n+2)%3) && s.b2Step18==j,"wrong lane recoverable");
   if(!solo)C(!apply(guide,103+n),"must split roles");
   var before=s.Copy();C(s.B2Use18(runner,103+n,solo,true,true,false,now),"correct");C(s.b2Step18==j+1,"progress");
   C(before.b2Dispatch18==1 && before.b2Step18==j,"snapshot not aliased");
   s=s.Copy();C(s.B218Valid(),"snapshot recovery");C(!apply(runner,103+n),"duplicate denied");
  }
  C(seen==7,"all lanes");C(!apply(runner,106),"gate not yet open");
  for(int j=0;j<45;j++){now+=.05f;s.B2Advance18(.05f,4,now);}
  C(s.b2Gate18==1 && s.B218Valid(),"raised");
  if(!solo){C(!s.B2Use18(runner,106,false,true,true,false,now),"two must cross");s.down=1;C(!apply(runner,106),"rescue first");s.down=0;}
  C(apply(runner,106),"exit");C(s.b2Finished18&&s.result==(solo?0:5),"new ending only");C(s.B218Valid(),"final");C(!apply(runner,106),"no repeat");
  C(!s.pass && !s.gate && s.fuses==0 && s.crank==0 && s.memos==0,"legacy values untouched");
 }
 static void Main(){
   for(int i=1;i<=1024;i++)for(int w=0;w<2;w++){Play(i,true,0,w==1);Play(i,false,0,w==1);Play(i,false,1,w==1);}
   var s=new CoopSessionState{seed=22,b2Gate18=float.NaN};C(!s.B218Valid(),"bad gate");s.b2Gate18=0;s.b2Lights18=5;C(!s.B218Valid(),"out of order");
   Console.WriteLine("PASS B2 reducer / 6144 complete routes and reconnect copies; "+checks+" assertions");
 }
}
