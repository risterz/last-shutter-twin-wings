using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        internal static readonly Vector3 Ah18Docket=new Vector3(2.15f,1.28f,-5.55f);
        readonly List<Vector3> ah18Witness=new List<Vector3>(40);
        int ah18SoloOrder,ah18Chosen=-1,ah18Seed;
        readonly float[] ah18DetourLength=new float[4];
        bool ah18HasSeed;
        AfterHoursFixtures18 ah18Kit;
        int Ah18Order => IsCoop?duo.ah18Order:ah18SoloOrder;
        internal int Ah18EvidenceSeed => AfterHoursOrder18.Evidence(Ah18Order);
        int Ah18Actor => IsCoop?guard:0;

        void Ah18Tick(float dt)
        {
            if(!Playing || !player || !ghost || reloading) return;
            if(!ah18Kit)
            {
                var obj=new GameObject("G-04 / NIGHT ROSTER");
                obj.transform.SetParent(transform,false);
                ah18Kit=obj.AddComponent<AfterHoursFixtures18>(); ah18Kit.Build();
            }
            if(ah18Chosen!=Ah18Order) Ah18World(Ah18Order);
        }
        void Ah18World(int order)
        {
            bool first=ah18Chosen<0;
            ah18Kit.SetOrder(order);
            if(!first || order!=0)
            {
                Physics.SyncTransforms();
                ghost.RefreshGround();
                if(hud!=null) hud.Ah18Resurvey();
            }
            if(!IsCoop || IsHost) ghost.Ah18ChooseFirstFloor(AfterHoursOrder18.Upper(order));
            ah18Chosen=order;
        }

        bool Ah18HasProgress()
        {
            if(Bag18Started || Guard17State.guardCase>0 || Film17State.film17Phase>0) return true;
            if(!IsCoop)return Practice || stage!=Stage.Pass;
            return duo.pass || duo.memos!=0 || duo.fuses!=0 || duo.watsons || duo.torch>=0 || duo.fob>=0 ||
                duo.notes!=0 || duo.drink>=0;
        }
        bool Ah18CrewReady()
        {
            if(!AfterHoursOrder18.WithinEntry(Here.x,Here.y,Here.z))return false;
            if(!IsCoop)return true;
            if(!Present || Partner.Age>.70f || !duo.Free(1-guard) || duo.Locker(1-guard)>=0) return false;
            var f=Feet(1-guard);
            return AfterHoursOrder18.WithinEntry(f.x,f.y,f.z);
        }
        bool Ah18Near(int actor)
        {
            if((uint)actor>1u || (!IsCoop && actor!=0) || !player || reloading || !Playing || Filming)return false;
            if(IsCoop)
            {
                if(!OnDuty || !duo.Free(actor) || duo.Locker(actor)>=0)return false;
                if(actor!=guard && (!Present || Partner.Age>.40f || (PeerFlag&28)!=0))return false;
            }
            if((!IsCoop || actor==guard)&&(paused||mapOpen||ReadingRecord||player.Hidden||cctv.Viewing))return false;
            var f=IsCoop?Feet(actor):Here;
            return AfterHoursOrder18.NearDocket(f.x,f.y,f.z) &&
                !Physics.Linecast(f+Vector3.up*SlicePlayer.EyeHeight,Ah18Docket+Vector3.back*.115f,1<<8,QueryTriggerInteraction.Ignore);
        }
        int Ah18Target() => Ah18Near(Ah18Actor) && !Ah18HasProgress() && Ah18Order==0 && Ah18CrewReady()?AfterHoursOrder18.Sign:-1;
        string Ah18Prompt()
        {
            if(!Ah18Near(Ah18Actor))return null;
            if(Ah18Order>0)return null;
            if(Ah18HasProgress())return null;
            return Ah18CrewReady()?L10n.T("Sign for After Hours (optional remix)","Daftar Syif Lewat (mod pilihan)"):
                L10n.T("Both guards must return to the entrance to sign","Kedua-dua pengawal perlu kembali ke pintu masuk");
        }
        string Ah18Lead()
        {
            int n=Ah18Order;
            if(n==0)return L10n.T("Standard shift. For After Hours, sign the brass roster at the south entrance before investigating.",
                "Syif biasa. Untuk Syif Lewat, daftar di papan loyang pintu masuk selatan sebelum menyiasat.");
            string pass=AfterHoursOrder18.Gate(AfterHoursOrder18.Closed(n,false)^1)+" / "+
                AfterHoursOrder18.Gate(AfterHoursOrder18.Closed(n,true)^1);
            return L10n.T("After Hours: use gates ","Syif Lewat: guna laluan ")+pass+L10n.T(". First patrol: ",". Rondaan awal: ")+
                (AfterHoursOrder18.Upper(n)?"L2":"G")+".";
        }
        // A closure replaces just one crossing at each physical blade wall. A
        // full capsule route between BOTH sides of each shutter is a constructive
        // proof that the cut cannot disconnect previously reachable objectives.
        // Validate against colliders as they exist NOW, not an artist's nav sketch.
        internal bool Ah18HasDetour(int gate)
        {
            if((uint)gate>3u)return false;
            float gx=AfterHoursOrder18.Centre(gate);
            var south=new Vector3(gx,0,18.25f);var north=new Vector3(gx,0,21.85f);
            bool found=!PursuitGrid.CanWalk(south,north) && GhostPursuit.TryMapRoute(south,north,ah18Witness) &&
                ah18Witness.Count>=3 && (ah18Witness[ah18Witness.Count-1]-north).sqrMagnitude<.05f;
            float length=0;
            if(found)for(int i=1;i<ah18Witness.Count;++i)length+=Vector3.Distance(ah18Witness[i-1],ah18Witness[i]);
            ah18DetourLength[gate]=length;return found;
        }
        bool Ah18Apply(int actor,int id,int extra)
        {
            if(id!=AfterHoursOrder18.Sign || extra!=0 || (IsCoop&&!IsHost) || !ah18Kit ||
                !AfterHoursOrder18.CanSign(Ah18Order,Ah18HasProgress(),Ah18CrewReady(),Ah18Near(actor),actor,IsCoop))return false;
            if(!ah18HasSeed)
            {
                ah18Seed=IsCoop?duo.seed:NightShift?NightSeed:System.Guid.NewGuid().GetHashCode();
                ah18HasSeed=true;
            }
            int n=AfterHoursOrder18.FromSeed(ah18Seed);
            Ah18World(n);
            if(!Ah18HasDetour(AfterHoursOrder18.Closed(n,false)) || !Ah18HasDetour(AfterHoursOrder18.Closed(n,true)))
            {
                // Never promise a seeded escape if actual collision changes in
                // a future build; retain the standard, playable shift instead.
                Ah18World(0);
                Notify(L10n.T("Roster held: a bypass is obstructed. Standard shift remains open.",
                    "Papan ditutup: laluan ganti terhalang. Syif biasa masih dibuka."),4f);
                return false;
            }
            if(IsCoop)duo.ah18Order=n;
            else ah18SoloOrder=n;
            #if TWINS_QA
            Debug.Log("TWIN18_AH order="+n+" west="+AfterHoursOrder18.Closed(n,false)+
                " east="+AfterHoursOrder18.Closed(n,true)+" westMetres="+ah18DetourLength[AfterHoursOrder18.Closed(n,false)].ToString("F2")+
                " eastMetres="+ah18DetourLength[AfterHoursOrder18.Closed(n,true)].ToString("F2")+" upper="+AfterHoursOrder18.Upper(n));
#endif
            Notify(Ah18Lead(),6f);
            return true;
        }
    }

    internal sealed partial class SliceDisplay
    {
        internal void Ah18Resurvey(){floorBuilt=false;lastLeg=-1;}
    }
}
