using System;
using LastShutter;
internal class Bag18Audit {
 static long n,routes;
 static void Check(bool yes,string why){n++;if(!yes)throw new Exception(why);}
 static void Main(){
  int[] profiles=new int[4],codes=new int[8];
  for(int seed=-170;seed<=170;seed++){
   int answer=BagTrail18.Answer(seed),code=BagTrail18.Codes(seed);profiles[answer]++;codes[code]++;
   int matches=0;int[] k={0,0,0};for(int i=0;i<4;i++){
    int v=BagTrail18.Record(seed,i);if(v==code)matches++;
    for(int bit=0;bit<3;bit++)if((v&~(1<<bit))==(code&~(1<<bit)))k[bit]++;
   }
   Check(matches==1&&BagTrail18.Record(seed,answer)==code,"unique true claim");
   Check(k[0]==2&&k[1]==2&&k[2]==2,"without any one clue, two candidates remain");
   for(int bits=-1;bits<=8;bits++)for(int state=-1;state<=3;state++)
   for(int actor=-1;actor<=2;actor++)foreach(bool pair in new[]{false,true})for(int id=119;id<=128;id++) {
    int e=bits,s=state;bool can=BagTrail18.Valid(bits,state)&&actor>=0&&actor<(pair?2:1);
    bool want=can&&((id>=120&&id<=122&&(bits&(1<<(id-120)))==0)||(id==123+answer&&bits==7&&state==0)||(id==127&&state==1));
    bool ok=BagTrail18.Apply(ref e,ref s,seed,actor,id,pair);Check(ok==want,"state matrix");
    Check(ok?BagTrail18.Valid(e,s):e==bits&&s==state,"unchanged on invalid");
    if(ok&&id<=122)Check(e==(bits|(1<<(id-120)))&&s==state,"evidence only");
   }
   foreach(var order in new[]{new[]{120,121,122},new[]{120,122,121},new[]{121,120,122},new[]{121,122,120},new[]{122,120,121},new[]{122,121,120}})
   for(int assign=0;assign<33;assign++) {
    bool paired=assign!=32;int e=0,s=0;
    for(int j=0;j<3;j++)Check(BagTrail18.Apply(ref e,ref s,seed,paired?(assign>>j)&1:0,order[j],paired),"collect");
    for(int j=0;j<4;j++)if(j!=answer)Check(!BagTrail18.Apply(ref e,ref s,seed,0,123+j,paired)&&e==7&&s==0,"wrong candidate recoverable");
    Check(BagTrail18.Apply(ref e,ref s,seed,paired?(assign>>3)&1:0,123+answer,paired)&&s==1,"matched not returned");
    Check(BagTrail18.Apply(ref e,ref s,seed,paired?(assign>>4)&1:0,127,paired)&&s==2,"returned");routes++;
   }
  }
  for(int j=0;j<4;j++)Check(profiles[j]>0,"all claims generated");
  for(int j=0;j<8;j++)Check(codes[j]>0,"all clue triples generated");
  Console.WriteLine("PASS "+n+" assertions; "+routes+" complete routes; 341 seeds; all evidence permutations and pair assignments; every two-clue subset ambiguous; unique three-clue match");
 }
}
