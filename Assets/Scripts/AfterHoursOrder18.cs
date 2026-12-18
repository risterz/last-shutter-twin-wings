// All After Hours state is shift-local. This one integer rides existing complete
// snapshots; it has no connection to the persistent ending/unlock preferences.
namespace LastShutter
{
    internal static class AfterHoursOrder18
    {
        internal const int Sign=90, Count=24;
        internal static bool Valid(int order) => (uint)order <= Count;
        // Four paired closure patterns x two patrol floors x three evidence plans.
        internal static int FromSeed(int source)
        {
            uint x=unchecked((uint)source);
            x^=x>>16; x=unchecked(x*0x7feb352du); x^=x>>15;
            x=unchecked(x*0x846ca68bu); x^=x>>16;
            return 1+(int)(x%Count);
        }
        internal static int Closed(int order,bool east)
        {
            if(order<1 || order>Count) return -1;
            return east ? 2+(((order-1)>>1)&1) : (order-1)&1;
        }
        internal static bool Upper(int order) => order>0 && Valid(order) && (((order-1)>>2)&1)!=0;
        internal static int Evidence(int order) => order>0 && Valid(order) ? 1+(order-1)/8 : 0;
        internal static string Gate(int gate) => gate==0?"W1":gate==1?"W2":gate==2?"E1":gate==3?"E2":"";
        internal static float Centre(int gate) => gate==0?-12f:gate==1?-27.5f:gate==2?12f:gate==3?27.5f:0f;
        internal static float Width(int gate) => (gate&1)==0?6f:5f;
        internal static bool WithinEntry(float x,float y,float z) =>
            y>=-.45f && y<=.45f && x>=-4.85f && x<=4.85f && z>=-9.30f && z<=-2.90f;
        internal static bool NearDocket(float x,float y,float z)
        {
            float dx=x-2.15f,dz=z+5.55f;
            return WithinEntry(x,y,z) && dz<=.15f && dx*dx+dz*dz<=1.90f*1.90f;
        }
        internal static bool CanSign(int current,bool progressed,bool allAtEntry,bool atDocket,int actor,bool paired) =>
            current==0 && !progressed && allAtEntry && atDocket && (actor==0 || (paired&&actor==1));
    }
    internal sealed partial class CoopSessionState
    {
        public int ah18Order;
        internal bool Ah18Valid() => AfterHoursOrder18.Valid(ah18Order) &&
            (ah18Order==0 || (seed>0 && ah18Order==AfterHoursOrder18.FromSeed(seed)));
    }
}
