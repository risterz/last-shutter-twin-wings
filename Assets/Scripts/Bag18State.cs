// Unclaimed Bag: optional paper trail, no ending masks, player inventory or quest dependencies.
namespace LastShutter {
 internal sealed partial class CoopSessionState {
  public int bag18Evidence, bag18Outcome;
  internal bool Bag18Valid() => BagTrail18.Valid(bag18Evidence,bag18Outcome);
 }
 internal static class BagTrail18 {
  internal const int Receipt=120,Tag=121,Voice=122,Form=123,Deposit=127;
  internal static bool Valid(int evidence,int outcome) =>
      (uint)evidence<8u && (uint)outcome<3u && (outcome==0 || evidence==7);
  internal static uint Mix(int seed) {
      uint n=unchecked((uint)seed+0xD1B54A35u); n^=n>>16; n=unchecked(n*0x7feb352du);
      n^=n>>15; n=unchecked(n*0x846ca68bu); return n^(n>>16);
  }
  internal static int Answer(int seed) => (int)(Mix(seed)&3u);
  internal static int Codes(int seed) => (int)((Mix(seed)>>8)&7u);
  internal static int Record(int seed,int claimant) {
      int rank=(claimant-Answer(seed)+4)%4; return Codes(seed)^(rank==0?0:1<<(rank-1));
  }
  internal static bool Apply(ref int evidence,ref int outcome,int seed,int actor,int id,bool paired) {
      if(!Valid(evidence,outcome)||(uint)actor>1u||(!paired&&actor!=0))return false;
      if(id>=Receipt&&id<=Voice) {
          int bit=1<<(id-Receipt); if((evidence&bit)!=0)return false;
          evidence|=bit;return true;
      }
      if(id>=Form&&id<Form+4 && outcome==0&&evidence==7&&id-Form==Answer(seed)) {
          outcome=1;return true;
      }
      if(id==Deposit&&outcome==1){outcome=2;return true;}
      return false;
  }
 }
}
