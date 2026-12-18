// Standalone .NET test; never included in player assemblies (outside Assets).
using System;
using System.Linq;
using System.Collections.Generic;
using LastShutter;

static class AfterHours18Proof
{
    static int n;
    static void Check(bool value,string why){++n;if(!value)throw new Exception(why);}
    // Portals, not guessed world rectangles: G side blades are authored by
    // MallExpansion.Arcade.Wing; its other station attachments do not change.
    // Prove deleting two thresholds preserves baseline reach even if NOT using
    // shortcuts, open storefronts, other decks, or quests to bridge that cut.
    static HashSet<string> Reach(int order,bool paired,int stage)
    {
        var g=new Dictionary<string,List<string>>();
        void Edge(string a,string b){if(!g.ContainsKey(a))g[a]=new List<string>();if(!g.ContainsKey(b))g[b]=new List<string>();g[a].Add(b);g[b].Add(a);}
        void Many(string s,params string[] set){foreach(var p in set)Edge(s,p);}
        Many("G-south","G-concourse","G-escape","Plot Twist","Dr Aduh","bag receipt 0","bag tag 3");
        for(int i=0;i<4;++i)
        {
            string id=AfterHoursOrder18.Gate(i);
            Edge("G-concourse",id+" south");Edge(i<2?"Cinema Walk":"Style Tech",id+" north");
            if(i!=AfterHoursOrder18.Closed(order,false)&&i!=AfterHoursOrder18.Closed(order,true))Edge(id+" south",id+" north");
        }
        Many("G-concourse","Lift 04","B2 transfer","West escalator","East escalator");
        Many("Cinema Walk","West relay","CSG","CSG reel","archive bypass","bag tag 0","bag tag 1","bag tag 2","bag register");
        Many("Style Tech","Security","ManjaTek","bag receipt 1","bag receipt 2","bag receipt 3","bag phone");
        Many("West escalator","L2 landing");Many("East escalator","L2 landing");
        Many("L2 landing","Dispatch","Stores","bag debrief");
        if(paired){Many("G-concourse","Selera gate A","Selera gate B");Many("Selera","Selera gate A","Selera gate B","CCTV A","CCTV B","stamp A","stamp B","stamp C");}
        if(stage>=1){Many("Lift 04","B1 landing");Many("B1 landing","B1 crank","B1 streethatch");if(paired)Many("B1 landing","Plant board","gauges","plate A","plate B");}
        if(stage>=2)Many("B2 transfer","B2 dispatch","B2 ramp","B2 exit");
        var seen=new HashSet<string>{"G-south"};var q=new Queue<string>();q.Enqueue("G-south");
        while(q.Count>0)foreach(string c in g[q.Dequeue()])if(seen.Add(c))q.Enqueue(c);
        return seen;
    }
    public static int Main()
    {
        var catalog=new HashSet<string>();var population=new int[25];int configurations=0,graphChecks=0;
        for(int i=1;i<=10000;i++)
        {
            int order=AfterHoursOrder18.FromSeed(i);Check(order==AfterHoursOrder18.FromSeed(i),"nondeterministic");population[order]++;
            var state=new CoopSessionState{seed=i,ah18Order=order};Check(state.Ah18Valid(),"canonical snapshot rejected");
            for(int j=1;j<=24;j++)if(j!=order){state.ah18Order=j;Check(!state.Ah18Valid(),"accepted unbound order");}
            state.ah18Order=0;Check(state.Ah18Valid(),"ordinary snapshot rejected");
        }
        for(int order=0;order<=24;order++)
        {
            int w=AfterHoursOrder18.Closed(order,false),e=AfterHoursOrder18.Closed(order,true),ev=AfterHoursOrder18.Evidence(order);
            if(order==0){Check(w==-1&&e==-1&&ev==0&&!AfterHoursOrder18.Upper(order),"standard not vanilla");}
            else
            {
                ++configurations;Check(population[order]>0,"unreachable order");
                Check(w==0||w==1,"wrong west");Check(e==2||e==3,"wrong east");Check(ev>=1&&ev<=3,"wrong evidence");
                Check(catalog.Add(w+":"+e+":"+ev+":"+AfterHoursOrder18.Upper(order)),"duplicate mode");
                Check(AfterHoursOrder18.Centre(w)<0f&&AfterHoursOrder18.Centre(e)>0f,"wrong wing sign");
                Check(AfterHoursOrder18.Width(w)==(w==0?6f:5f),"wrong west gap");
                Check(AfterHoursOrder18.Width(e)==(e==2?6f:5f),"wrong east gap");
            }
            foreach(var paired in new[]{false,true})for(int stage=0;stage<=2;stage++)
            { ++graphChecks;Check(Reach(order,paired,stage).SetEquals(Reach(0,paired,stage)),"station lost");}
        }
        foreach(int order in new[]{-1,25,100,int.MinValue,int.MaxValue})
        {Check(!AfterHoursOrder18.Valid(order),"invalid accepted");Check(AfterHoursOrder18.Closed(order,true)==-1&&AfterHoursOrder18.Evidence(order)==0,"invalid effects");}
        for(int i=-1;i<=2;i++)for(int s=0;s<=1;s++)for(int p=0;p<2;p++)for(int near=0;near<2;near++)
        for(int crew=0;crew<2;crew++)for(int pair=0;pair<2;pair++)
        {
            bool ok=AfterHoursOrder18.CanSign(s,p==1,crew==1,near==1,i,pair==1);
            Check(ok==(s==0&&p==0&&crew==1&&near==1&&(i==0||(pair==1&&i==1))),"authority/case lock");
        }
        Check(AfterHoursOrder18.NearDocket(2.15f,.025f,-6.75f),"normal sign stance");
        Check(!AfterHoursOrder18.NearDocket(2.15f,4f,-6.75f)&&!AfterHoursOrder18.NearDocket(2.15f,0,-4.80f),"wrong floor or behind");
        Check(!AfterHoursOrder18.WithinEntry(3f,0,21f)&&!AfterHoursOrder18.WithinEntry(float.NaN,0,-7),"late crew accepted");
        Console.WriteLine($"PASS {n} assertions; {configurations}/24 complete layouts; {graphChecks} progression/solo/co-op graph comparisons; 10,000 canonical host seeds; 230,000 wrong-seed variant snapshots rejected.");
        return 0;
    }
}
