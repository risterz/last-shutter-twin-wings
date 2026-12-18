using System;
namespace LastShutter
{
    // Runtime feedback from *completed Unity frames*, not requestAnimationFrame or CSS refresh.
    // Use bounded windows rather than reacting to a single GC, resize or focus transition.
    internal sealed class MobileFramePolicy20
    {
        internal int Tier {get;private set;}
        internal int Target {get;private set;}
        int samples,late,bad,good;
        double spent,settle;
        internal MobileFramePolicy20(bool software){Target=software?30:60;settle=1.25;}
        internal float Multiplier=>Tier==0?1f:Tier==1?.87f:.75f;
        internal void ResetWindow(){samples=late=bad=good=0;spent=0;settle=1.25;}
        internal bool Frame(double seconds)
        {
            // With e.g. a 250ms software renderer, short recurring frames must still count.
            if(!(seconds>0)||seconds>1.2){ResetWindow();return false;}
            if(settle>0){settle-=seconds;return false;}
            spent+=seconds;samples++;if(seconds>(Target>=60?.023:.042))late++;
            if(spent<1.00||samples<5)return false;
            bool slow=late*3>=samples, fast=late*14<=samples;
            bad=slow?bad+1:0;good=fast?good+1:0;
            samples=late=0;spent=0;
            // Only spend a 60 Hz budget if the device actually delivers it; once backed off,
            // do not oscillate the frame-rate cap/battery draw during the same scene.
            if(bad>=2 && Tier<2){++Tier;ResetWindow();return true;}
            if(bad>=3 && Tier==2 && Target==60){Target=30;ResetWindow();return true;}
            // A capped 30 Hz renderer has no reliable spare-time measurement. A long run of
            // on-time samples is required for each one-notch quality recovery.
            if(good>=15 && Tier>0){--Tier;ResetWindow();return true;}
            return false;
        }
    }
}
