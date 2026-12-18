using System;
using LastShutter;
public static class ScreeningProof
{
    static int n;
    static void Test(bool ok, string reason) {++n;if(!ok)throw new Exception(reason);}
    public static void Main()
    {
        var rng=new Random(170917);
        for(int rate=10;rate<=240;rate+=5)
        {
            var s=new CoopSessionState();
            Test(s.Screening17Valid(),"initial");
            Test(!s.Film17Use(81,true) && !s.Film17Use(83,true),"no pickup -> no skip");
            Test(s.Film17Use(80,false) && !s.Film17Use(80,false),"pickup once");
            Test(!s.Film17Use(81,false) && s.film17Phase==1,"silent before first fuse");
            Test(s.Film17Use(81,true) && !s.Film17Use(81,true),"two operators start once");
            for(int f=0;f<rate*3;f++){Test(!s.Film17Advance(1f/rate),"too early");}
            Test(s.Film17Use(82,true) && !s.Film17Use(82,true),"two operators cut once");
            var frozen=s.film17Seconds;
            for(int j=0;j<70;++j)Test(!s.Film17Advance(.1f),"motor off");
            Test(s.film17Seconds==frozen&&s.film17Phase==1,"resume mark kept");
            // Ordered relay snapshot replacement; only scalar state is transmitted, no local clock replay.
            var replica=new CoopSessionState {film17Phase=s.film17Phase,film17Seconds=s.film17Seconds};
            Test(replica.Screening17Valid()&&replica.Film17Use(81,true),"restore after disconnect/power cut");
            s=replica;
            int events=0;
            for(int f=0;f<rate*14;f++){
                if(s.Film17Advance(1f/rate))++events;
                Test(s.Screening17Valid(),"valid while running");
            }
            Test(events==1 && s.film17Phase==3 && s.film17Seconds==12,"one completion at 12s");
            Test(!s.Film17Use(82,true)&&!s.Film17Use(81,true),"no restarting empty reel");
            Test(s.Film17Use(83,true)&&!s.Film17Use(83,true)&&s.Screening17Valid(),"evidence filed once");
        }
        foreach(float bad in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,-1f,13f})
        {
            for(int phase=-1;phase<=5;phase++)Test(!new CoopSessionState{film17Phase=phase,film17Seconds=bad}.Screening17Valid(),"bad wire value");
        }
        for(int run=0;run<300;run++)
        {
            var s=new CoopSessionState();int before=0;float mark=0;
            for(int k=0;k<2300;k++)
            {
                if(rng.Next(8)==0)s.Film17Use(rng.Next(79,85),k>30);
                else s.Film17Advance((float)rng.NextDouble()*.1f);
                Test(s.Screening17Valid() && s.film17Seconds>=mark && !(before==4 && s.film17Phase!=4),"mixed inputs");
                before=s.film17Phase;mark=s.film17Seconds;
            }
        }
        Console.WriteLine("Last Screening: "+n+" assertions passed; 47 frame rates; 300 replicated-input stress traces.");
    }
}
