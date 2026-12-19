using System;
namespace LastShutter
{
    // Runtime feedback from *completed Unity frames*, not requestAnimationFrame or CSS refresh.
    // Use bounded windows rather than reacting to a single GC, resize or focus transition.
    internal sealed class MobileFramePolicy20
    {
        internal int Tier {get;private set;}
        internal int Target {get;private set;}
        // Numbers are part of the local shell bridge. Never use a desktop/global
        // Unity quality-level switch: assets, lighting, UI and gameplay stay intact.
        internal int Preset22 {get;private set;}
        internal static int Valid22(int p)=>p==0||p==2?p:1;
        internal int MaxTier22=>Preset22==2?3:2;
        internal bool SetPreset22(int requested)
        {
            int mode=Valid22(requested);if(mode==Preset22)return false;
            Preset22=mode;
            // Preserve accumulated pressure across manual changes, including a
            // backed-off frame cap. Avoid an expensive maximum-detail burst.
            Tier=Math.Min(Tier,MaxTier22);
            ResetWindow();return true;
        }
        int samples,late,bad,good;
        double spent,settle;
        internal MobileFramePolicy20(bool software,int preset=1){Preset22=Valid22(preset);Target=software?30:60;settle=1.25;}
        internal float Multiplier {
            get {
                if(Preset22==0)return Tier==0?.78f:Tier==1?.69f:.60f;
                if(Preset22==2)return Tier==0?1.40f:Tier==1?1.16f:Tier==2?.98f:.80f;
                return Tier==0?1f:Tier==1?.87f:.75f;
            }
        }
        internal float SceneScale22(float v21Base) {
            float max=Preset22==2?.84f:Preset22==0?.468f:.60f;
            return Math.Max(.1f,Math.Min(max,v21Base*Multiplier));
        }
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
            if(bad>=2 && Tier<MaxTier22){++Tier;ResetWindow();return true;}
            if(bad>=3 && Tier==MaxTier22 && Target==60){Target=30;ResetWindow();return true;}
            // A capped 30 Hz renderer has no reliable spare-time measurement. A long run of
            // on-time samples is required for each one-notch quality recovery.
            if(good>=15 && Tier>0){--Tier;ResetWindow();return true;}
            return false;
        }
    }
}
