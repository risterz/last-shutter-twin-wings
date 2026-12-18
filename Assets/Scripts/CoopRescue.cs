// BM world art: selected locally before scene load. Asset IDs stay stable.
using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        bool staffRoute;
        bool ShowStaff => staffRoute && !Trapped && duo.down!=0 && duo.watsons;
        bool CanWatchStairs
        {
            get
            {
                if (!InBasement || !Present || Other.y>=-3f || !duo.Available(guard,CoopId.Brace)) return false;
                if (duo.winding) return duo.winchBy!=guard;
                // Give the farther guard the stair assignment before the first
                // crank. A small deadband keeps the roles stable at the lift.
                float gap=Vector3.Distance(Here,bay.CrankPoint)-Vector3.Distance(Other,bay.CrankPoint);
                return Mathf.Abs(gap)<1.25f ? guard==1 : gap>0f;
            }
        }

        // Q only changes our local directions. It never authorises a release;
        // either panel still needs a visible, fresh, uninterrupted E hold.
        void RescueRouteKey()
        {
            if (Trapped || duo.down==0 || !duo.watsons || !MobileInput19.Down(KeyCode.Q)) return;
            staffRoute=!staffRoute;
            Notify(staffRoute ? L10n.T("Quiet release: Dr. Aduh staff passage. Hold E for 5s.", "Cara senyap: laluan staf Dr. Aduh. Tahan E selama 5s.") :
                L10n.T("Direct release: hold E for 2.5s. She can hear the latch.", "Cara pantas: tahan E selama 2.5s. Dia boleh dengar bunyi selak."),3.2f);
        }

        Vector3 RescueNoise => duo.trap==3 ? bay.UpArrival : props.LockerApproach(duo.trap);

        void RescueCall(int who,int extra)
        {
            if (!duo.RescueSignal(who,extra)) return;
            if (extra==0)
            {
                PingAt(who,CoopPoint((int)CoopId.Rescue),3);
                ghost.InvestigateNoise(RescueNoise,37f);
            }
            FlushChange();
        }

        void RescueReflection()
        {
            if (duo.down!=seen.down) staffRoute=false;
            if (duo.down==0 || duo.result!=0) return;
            if (duo.approachUntil>seen.approachUntil && duo.approachUntil>duo.clock)
                Notify(Trapped?L10n.T("Clear call sent silently.", "Isyarat selamat dihantar tanpa bunyi."):L10n.T("Your partner signals: approach now.", "Isyarat rakan: boleh datang sekarang."),2.6f);
            if (!duo.staffHold && duo.rescue>0f && (seen.rescue<=0f || seen.staffHold))
                effects.Ratchet(CoopPoint((int)CoopId.Rescue));
        }

        void RunRescueAndExits(float dt,int lead,bool together)
        {
            int by=Operator(CoopId.Rescue);
            int staff=by<0 ? Operator(CoopId.StaffRelease) : -1;
            bool wasDirect=duo.rescue>0f && !duo.staffHold;
            bool wasStaff=duo.staffHold;
            int wasWinch=duo.winchBy;
            duo.AdvanceFrame(dt,lead,Operator(CoopId.Crank),staff>=0?staff:by,
                together && SouthZone(Here) && SouthZone(Other),
                together && DockZone(Here) && DockZone(Other),staff>=0);
            bool direct=duo.down!=0 && duo.rescue>0f && !duo.staffHold;
            if (direct && !wasDirect && duo.result==0) ghost.InvestigateNoise(RescueNoise,25f);
            if (direct!=wasDirect || wasStaff!=duo.staffHold || duo.winchBy!=wasWinch) needsSend=true;
        }

        void DockPressure(float dt, bool occupied, bool distracted)
        {
            bool wasBraced=duo.braced, warning=duo.breach, pending=duo.alarm>0f;
            duo.braced=false;
            if (!occupied)
            {
                if (ghost.InBasement || pending)
                {
                    ghost.ReturnToMall();
                    ghost.RefreshBasement();
                }
                dockWait=duo.alarm=0f;
                duo.breach=false;
            }
            else if (!ghost.InBasement && !distracted && duo.clock>=dockWait)
            {
                duo.StairPressure(dt,Operator(CoopId.Brace));
                // A crank is not a teleport interrupt. Let a real visual chase
                // finish first; the door stays open when the alarm has sounded.
                if (duo.breach && duo.alarm>0f && duo.alarm<=duo.clock && !ghost.CanSeePlayer &&
                    ghost.EnterBay(bay.BreachPoint,duo.card && !duo.ExitReady ? MaintenanceWing.Stand(0) : bay.CrankPoint+Vector3.back))
                {
                    duo.alarm=0f;previousGhost=ghost.transform.position;
                }
            }
            if (wasBraced!=duo.braced || warning!=duo.breach || pending!=(duo.alarm>0f)) needsSend=true;
        }

        string RescueStatus()
        {
            string action=duo.approachUntil>CoopClock ? L10n.T("CALL: CLEAR", "ISYARAT: SELAMAT") :
                duo.pingKind==3 && duo.pingUntil>CoopClock ? L10n.T("KNOCK", "KETUKAN") : L10n.T("LOCKED", "TERKUNCI");
            return action+"   /   "+TrapLabel+"   /   "+
                Mathf.CeilToInt(Mathf.Max(0f,duo.deadline-CoopClock))+"s";
        }

        string DockStatus()
        {
            string role=duo.braced ? L10n.T("BRACED  ", "DITAHAN  ")+Mathf.CeilToInt(CoopSessionState.BraceLimit-duo.braceUsed)+"s" :
                duo.breach ? L10n.T("STAIRS OPEN", "PINTU TANGGA TERBUKA") : duo.winchBy==guard ? L10n.T("WINDING", "MEMUTAR ENGKOL") :
                CanWatchStairs ? L10n.T("E AT STAIR LATCH", "E DI SELAK TANGGA") : L10n.T("COVER PARTNER", "LINDUNGI RAKAN");
            return "B1   /   "+role+"   /   "+Mathf.RoundToInt(duo.crank*5f)+"%";
        }
    }

    // Two enamel interlocks, attached only to the co-op set. The staff unit is
    // on the inner west wall, the B1 unit on the fixed right stair jamb. Both
    // clear their collision envelopes and leave the existing navmesh intact.
    internal sealed partial class SliceProps
    {
        internal static readonly Vector3 StaffReleasePin=new Vector3(-14.86f,1.405f,7.34f);
        internal static readonly Vector3 BracePin=new Vector3(-3.96f,-4.68f,13.96f);
        Transform staffHandle, braceHandle;
        Renderer staffLamp, braceLamp;

        void BuildRescuePanels()
        {
            staffHandle=MakeInterlock("RELEASE",StaffReleasePin,Vector3.right,.178f,out staffLamp);
            braceHandle=MakeInterlock("BRACE",BracePin,Vector3.forward,.445f,out braceLamp);
        }

        void ReadRescuePanels(CoopSessionState d)
        {
            bool call=d.down!=0 && d.watsons;
            bool ready=d.ExitReady && d.crank<20f && !d.breach && d.braceUsed<CoopSessionState.BraceLimit;
            Material front=call?(d.staffHold?greenLens:amberLens):dialBlack;
            Material lower=ready?(d.braced?greenLens:amberLens):dialBlack;
            if (staffLamp.sharedMaterial!=front) staffLamp.sharedMaterial=front;
            if (braceLamp.sharedMaterial!=lower) braceLamp.sharedMaterial=lower;
            staffHandle.localRotation=Quaternion.Euler(d.staffHold?52f*d.rescue/d.ReleaseSeconds:0f,0f,0f);
            braceHandle.localRotation=Quaternion.Euler(d.braced?52f:0f,0f,0f);
        }

        Transform MakeInterlock(string label,Vector3 pin,Vector3 normal,float depth,out Renderer lamp)
        {
            var frame=Node("Staff interlock / "+label,root,pin);
            frame.localRotation=Quaternion.LookRotation(-normal);
            Box(frame,"Fixed return",new Vector3(0,0,(depth+.045f)*.5f),new Vector3(.305f,.483f,depth-.045f),dialBlack);
            Box(frame,"Folded rim",new Vector3(0,0,.042f),new Vector3(.339f,.515f,.038f),fireRed);
            Box(frame,"Dead front",new Vector3(0,0,.021f),new Vector3(.304f,.472f,.026f),dialBlack);
            lamp=Box(frame,"Status glass",new Vector3(0,.188f,.002f),new Vector3(.204f,.021f,.018f),dialBlack)
                .GetComponent<MeshRenderer>();
            StampedWord(frame,label);
            for(int side=-1;side<=1;side+=2)
                Box(frame,"Handle cheek",new Vector3(.106f*side,-.077f,-.009f),new Vector3(.018f,.217f,.044f),labelPaper);
            var h=Node("Hold to actuate",frame,new Vector3(0,.006f,-.031f));
            Box(h,"Tongue",new Vector3(0,-.066f,0),new Vector3(.042f,.143f,.026f),fireRed);
            Box(h,"Insulated grip",new Vector3(0,-.137f,-.006f),new Vector3(.174f,.038f,.044f),labelPaper);
            return h;
        }

        // Stamped 5x7 capitals in one mesh, facing the panel's local -Z.
        void StampedWord(Transform face,string label)
        {
            string stencil=L10n.T(label, label=="RELEASE" ? "LEPAS" : "TAHAN");
            var letters=new Dictionary<char,byte[]> {
                {'P',new byte[]{30,17,17,30,16,16,16}}, {'H',new byte[]{17,17,17,31,17,17,17}},
                {'T',new byte[]{31,4,4,4,4,4,4}}, {'N',new byte[]{17,25,25,21,19,19,17}},
                {'B',new byte[]{30,17,17,30,17,17,30}}, {'R',new byte[]{30,17,17,30,20,18,17}},
                {'A',new byte[]{14,17,17,31,17,17,17}}, {'C',new byte[]{15,16,16,16,16,16,15}},
                {'E',new byte[]{31,16,16,30,16,16,31}}, {'L',new byte[]{16,16,16,16,16,16,31}},
                {'S',new byte[]{15,16,16,14,1,1,30}}
            };
            var verts=new List<Vector3>(440);
            var tris=new List<int>(660);
            float unit=.246f/(stencil.Length*6-1);
            for(int i=0;i<stencil.Length;i++)
            {
                var rows=letters[stencil[i]];
                for(int y=0;y<7;y++) for(int x=0;x<5;x++)
                {
                    if ((rows[y]&(16>>x))==0) continue;
                    float left=-.123f+unit*(6*i+x), top=.129f-y*.0087f;
                    int n=verts.Count;
                    verts.Add(new Vector3(left,top-.0087f,0));verts.Add(new Vector3(left,top,0));
                    verts.Add(new Vector3(left+unit,top,0));verts.Add(new Vector3(left+unit,top-.0087f,0));
                    tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);
                }
            }
            var mesh=Keep(new Mesh {name=label+" / digits"});
            mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var plate=Node(label,face,Vector3.zero).gameObject;
            plate.AddComponent<MeshFilter>().sharedMesh=mesh;
            plate.AddComponent<MeshRenderer>().sharedMaterial=labelPaper;
        }
    }
}
