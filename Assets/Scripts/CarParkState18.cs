using System;
namespace LastShutter
{
    internal sealed partial class CoopSessionState
    {
        // Only fixed-width value types cross the same host snapshot channel as the old endings.
        public int b2Mask18, b2Step18, b2Dispatch18, b2Guide18=-1, b2Lights18;
        public bool b2Finished18;
        public float b2Gate18, b2LampAt18, b2AlertAt18=-1f;
        internal const int B2Down18=100, B2Up18=101, B2GuideUse18=102, B2PostA18=103, B2Exit18=106;
        internal int B2Lane18(int step)
        {
            // Three genuinely different sector bearings. Never mutate the old shift RNG.
            uint h=unchecked((uint)seed*2654435761u+2246822519u); h^=h>>16;
            return (int)((h%3u+(uint)step*((h&8u)==0?1u:2u))%3u);
        }
        internal bool B218Valid()
        {
            return (uint)b2Mask18<=3 && (uint)b2Step18<=3 && (uint)b2Dispatch18<=1 &&
                b2Guide18>=-1 && b2Guide18<=1 && (b2Dispatch18==0 ? b2Guide18==-1 : b2Step18<3 && b2Guide18>=0) &&
                (b2Lights18==0 || b2Lights18==1 || b2Lights18==3 || b2Lights18==7 || b2Lights18==15) &&
                !float.IsNaN(b2LampAt18) && !float.IsInfinity(b2LampAt18) && b2LampAt18>=0 &&
                !float.IsNaN(b2AlertAt18) && !float.IsInfinity(b2AlertAt18) && b2AlertAt18>=-1 &&
                b2Gate18>=0 && b2Gate18<=1 && (b2Gate18==0 || b2Step18==3) &&
                (!b2Finished18 || b2Gate18>=1) && (result!=5 || b2Finished18);
        }
        internal bool B2Use18(int i,int id,bool solo,bool passOK,bool clearance,bool togetherOnApron,float now)
        {
            if(!Free(i) || Locker(i)>=0 || !B218Valid() || b2Finished18 || (solo && i!=0))return false;
            int bit=1<<i;
            if(id==B2Down18 && passOK && (b2Mask18&bit)==0)
            { b2Mask18|=bit; Changed(i,id);return true; }
            if(id==B2Up18 && (b2Mask18&bit)!=0)
            { B2Leave18(i);Changed(i,id);return true; }
            if((b2Mask18&bit)==0 || !clearance)return false;
            if(id==B2GuideUse18 && b2Step18<3 && (b2Dispatch18==0 || (b2Guide18!=i && (b2Mask18&(1<<b2Guide18))==0)))
            {
                b2Guide18=i;b2Dispatch18=1;
                if(b2AlertAt18<0)b2AlertAt18=now+5f;
            }
            else if(id>=B2PostA18 && id<B2PostA18+3 && b2Dispatch18!=0 &&
                    (solo || (i!=b2Guide18 && (b2Mask18&(1<<b2Guide18))!=0)) &&
                    id-B2PostA18==B2Lane18(b2Step18))
            { b2Step18++;b2Guide18=-1;b2Dispatch18=0; }
            else if(id==B2Exit18 && b2Gate18>=1 && down==0 && (solo || (b2Mask18==3 && togetherOnApron)))
            { b2Finished18=true;if(!solo)result=5; }
            else return false;
            Changed(i,id);return true;
        }
        internal void B2Leave18(int i)
        {
            b2Mask18&=~(1<<i);
            if(b2Guide18==i){b2Guide18=-1;b2Dispatch18=0;}
            if(b2Mask18==0){b2Lights18=0;b2LampAt18=0;b2AlertAt18=-1f;}
        }
        internal bool B2Advance18(float dt,int occupiedBand,float now)
        {
            if(result!=0 || dt<=0f || float.IsNaN(dt) || float.IsInfinity(dt))return false;
            bool change=false;
            if(b2Step18==3 && b2Gate18<1f)
            {
                float q=b2Gate18+(float)Math.Min(.12f,dt)/2.2f;b2Gate18=q>.9999f?1f:q;
                change=true;
            }
            if(b2Mask18!=0 && occupiedBand>0 && b2Lights18<15 && now>=b2LampAt18)
            {
                int k=b2Lights18==0?0:b2Lights18==1?1:b2Lights18==3?2:3;
                if(occupiedBand>k){b2Lights18|=1<<k;b2LampAt18=now+.44f;change=true;}
            }
            return change;
        }
    }
}
