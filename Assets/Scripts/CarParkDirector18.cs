using UnityEngine;
namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        readonly CoopSessionState soloPark18=new CoopSessionState();
        internal CoopSessionState Park18=>duo??soloPark18;
        bool wasParkLocal18,soloB2Escaped18;
        float b2NextNoise18;
        CarParkRoom18 park18;
        static readonly Vector3 b2Call18=new Vector3(-2.4f,-6,12.7f), b1Arrival18=new Vector3(-2.35f,-6,14.13f);
        static readonly Vector3 b2Arrival18=new Vector3(-18,-11,16), b2Return18=new Vector3(-17.8f,-11,14.35f),
            b2Desk18=new Vector3(-28,-11,17.5f), b2Exit18=new Vector3(-23,-11,35.5f);
        static Vector3 B2Post18(int k)=>new Vector3(-28+5*k,-11,28);
        static bool B2Near18(Vector3 p,Vector3 q,float radius)
        {
            float x=p.x-q.x,z=p.z-q.z;
            return Mathf.Abs(p.y-q.y)<.36f && x*x+z*z<=radius*radius;
        }
        static bool B2Apron18(Vector3 p)=>Mathf.Abs(p.y+11)<.38f && p.x>=-25.65f && p.x<=-20.35f && p.z>=34f && p.z<=36.9f;
        bool B2Clear18=>duo==null?stage==Stage.Exit:duo.ExitReady;
        bool B2Pass18=>duo==null?stage==Stage.Exit:duo.pass;
        float B2Time18=>duo==null?elapsed:duo.clock;
        bool B2Crew18(int i)
        {
            if(!Playing || reloading || Filming || player==null || (uint)i>1u)return false;
            if(duo==null)return i==0 && !paused && !mapOpen && !ReadingRecord && !cctv.Viewing && !player.Hidden;
            if(!OnDuty || !duo.Free(i) || duo.Locker(i)>=0)return false;
            if(i==guard)return !paused && !mapOpen && !ReadingRecord && !cctv.Viewing && !player.Hidden;
            return IsHost && Present && Partner.Age<.32f && (PeerFlag&(4|8|16))==0;
        }
        static int B2Station18(Vector3 p)
        {
            if(B2Near18(p,b2Call18,1.57f) && p.z>=12.22f)return 100;
            if(B2Near18(p,b2Return18,1.35f) && p.z>=13.55f)return 101;
            if(B2Near18(p,b2Desk18,1.70f) && p.z>=17.58f)return 102;
            for(int k=0;k<3;k++)if(B2Near18(p,B2Post18(k),1.62f) && p.z<=28.10f)return 103+k;
            return B2Apron18(p)?106:-1;
        }
        int B218Target()
        {
            int i=duo==null?0:guard;
            if(!B2Crew18(i))return -1;
            int k=B2Station18(Here); var s=Park18;
            if(k==100)return B2Pass18 && (s.b2Mask18&(1<<i))==0?k:-1;
            if((s.b2Mask18&(1<<i))==0)return -1;
            if(k==101)return k;
            if(!B2Clear18)return -1;
            if(k==102)return s.b2Step18<3 && s.b2Dispatch18==0?k:-1;
            if(k>=103 && k<=105)return s.b2Dispatch18!=0 && (duo==null || i!=s.b2Guide18)?k:-1;
            return k==106 && s.b2Gate18>=1?k:-1;
        }
        static string B2Letter18(int k)=>k==0?"A":k==1?"B":"C";
        string B218Prompt()
        {
            int i=duo==null?0:guard;
            if(!B2Crew18(i))return null;
            var s=Park18; int k=B2Station18(Here);
            if(k==100)return B2Pass18?L10n.T("Ride the freight lift to Car Park B2","Naik lif kargo ke Parkir B2"):null;
            if(k==101)return L10n.T("Return to the B1 loading dock","Kembali ke dok pemunggahan B1");
            if((s.b2Mask18&(1<<i))==0)return null;
            if(k<102)return null;
            if(!B2Clear18)return L10n.T("Ramp interlock: finish the main shift before opening this exit.","Pintu ramp dikunci: lengkapkan tugasan syif utama dahulu.");
            if(k==102 && s.b2Step18<3)
            {
                string lane=B2Letter18(s.B2Lane18(s.b2Step18));
                return s.b2Dispatch18==0?L10n.T("CCTV sees lane "+lane+" • radio the operator","CCTV: lorong "+lane+" • maklumkan operator"):
                    L10n.T("Signal sent: lane "+lane+". Wait for acknowledgement.","Isyarat dihantar: lorong "+lane+". Tunggu pengesahan.");
            }
            if(k>=103 && k<=105 && s.b2Step18<3)
            {
                if(s.b2Dispatch18==0)return L10n.T("Call post "+B2Letter18(k-103)+" • waiting for CCTV dispatch","Pondok "+B2Letter18(k-103)+" • menunggu arahan CCTV");
                if(duo!=null && s.b2Guide18==i)return L10n.T("Your partner must answer this dispatch.","Rakan anda perlu menjawab arahan ini.");
                return L10n.T("Acknowledge call post "+B2Letter18(k-103)+" • radio: "+B2Letter18(s.B2Lane18(s.b2Step18)),"Sahkan pondok "+B2Letter18(k-103)+" • radio: "+B2Letter18(s.B2Lane18(s.b2Step18)));
            }
            if(k==106 && s.b2Gate18>=1)return L10n.T("Exit Car Park B2 • all guards on ramp","Keluar Parkir B2 • semua pengawal di ramp");
            return null;
        }
        string B218Lead()
        {
            var s=Park18;
            if(s.b2Finished18)return L10n.T("Filed: B2 vehicle ramp escape.","Rekod: keluar melalui ramp Parkir B2.");
            if(s.b2Step18==3)return L10n.T("Barrier rising. Gather on the marked ramp beyond it, then confirm your exit.","Palang dibuka. Berkumpul di ramp selepas palang, kemudian sahkan untuk keluar.");
            if(s.b2Dispatch18!=0)return L10n.T("CCTV calls lane "+B2Letter18(s.B2Lane18(s.b2Step18))+". Acknowledge at that post.","CCTV memanggil lorong "+B2Letter18(s.B2Lane18(s.b2Step18))+". Sahkan di pondok itu.");
            return s.b2Mask18==0?L10n.T("At B1, take the freight lift beside the return lift. Complete your main shift for ramp clearance.","Di B1, naik lif kargo di sebelah lif pulang. Lengkapkan syif utama untuk buka ramp."):
                L10n.T("B2: check the booth's CCTV and route three calls to the lane posts. The freight lift always returns to B1.","B2: semak CCTV di pondok dan salurkan tiga panggilan ke lorong. Lif kargo sentiasa boleh kembali ke B1.");
        }
        bool B218Apply(int i,int id,int extra)
        {
            if(extra!=0 || id<100 || id>106 || !B2Crew18(i) || (duo!=null && !IsHost))return false;
            Vector3 p=duo==null?Here:Feet(i);
            if(B2Station18(p)!=id)return false;
            bool together=duo!=null && Present && Partner.Age<.35f && B2Apron18(Here) && B2Apron18(Other);
            var s=Park18;
            if(id==CoopSessionState.B2Exit18 && duo==null && !B2SoloRampReady18(s))return false;
            if(!s.B2Use18(i,id,duo==null,B2Pass18,B2Clear18,together,B2Time18))
            {
                if(i==(duo==null?0:guard) && id>=103 && id<=105 && s.b2Dispatch18!=0)
                    Notify(L10n.T("Wrong lane. Listen for "+B2Letter18(s.B2Lane18(s.b2Step18))+".","Lorong salah. Dengar panggilan "+B2Letter18(s.B2Lane18(s.b2Step18))+"."),2.4f);
                if(i==(duo==null?0:guard) && id==106)Notify(L10n.T("Wait for your partner on the marked ramp.","Tunggu rakan di ramp bertanda."),2.4f);
                return false;
            }
            if(id==CoopSessionState.B2Exit18 && duo==null)BeginSoloEscape18(true);
            if(duo!=null)needsSend=true;
            B2Reflect18();
            return true;
        }
        bool B2SoloRampReady18(CoopSessionState s)
        {
            return duo==null && stage==Stage.Exit && B2Crew18(0) && (s.b2Mask18&1)!=0 &&
                   s.b2Gate18>=1f && park18 && park18.RampOpen18 && B2Apron18(Here);
        }

        // Only a route that has already validated reach may commit the solo transition.
        // The South/B1 callers arrive via Interact/Nearby; the B2 caller uses the physical B2 ramp instead.
        void BeginSoloEscape18(bool carPark=false)
        {
            if(duo!=null || stage!=Stage.Exit || (carPark && (!soloPark18.b2Finished18 || !B2SoloRampReady18(soloPark18))))return;
            soloB2Escaped18=carPark;
            fullEscape = !Practice && !NightShift && passTaken && RevealSeen && relayStep == Circuit.Length;
            checkpoint.Clear();
            stage = Stage.Escaping;
            transition = 0f;
            player.Paused = ghost.Paused = true;
            StopRadio();
            if(carPark)effects.DockEscape(b2Exit18+Vector3.forward*.50f);
            else if(bayEscaped)effects.DockEscape(bay.EscapePoint);
            else effects.Escaped();
        }

        void B2Reflect18()
        {
            int i=duo==null?0:guard;bool below=(Park18.b2Mask18&(1<<i))!=0;
            if(wasParkLocal18==below)return;
            wasParkLocal18=below;
            if(duo!=null && (!duo.Free(i) || duo.Locker(i)>=0))return;
            if(!below && Here.y>-8.5f)return; // revived by the original rescue flow on G already.
            if(below && Here.y<-8.5f)return;
            player.Travel((below?b2Arrival18:b1Arrival18)+Vector3.right*(duo==null?0:i==0?-.38f:.38f));
            previousPlayer=Here; previousGhost=ghost.transform.position; danger=0f;liftFade=.32f;
            effects.Lift(Here);if(duo!=null)CoopPublish();
            Notify(below?L10n.T("B2 / Car park. Find the CCTV booth; the freight lift remains open.","B2 / Parkir. Cari pondok CCTV; lif kargo sentiasa tersedia."):L10n.T("B1 / Loading dock","B1 / Dok pemunggahan"),3.0f);
        }
        void B218Tick(float dt)
        {
            if(!Playing || player==null || reloading || (duo!=null && !OnDuty))return;
            if(!park18)
            {
                park18=new GameObject("Car Park B2 / freight and escape").AddComponent<CarParkRoom18>();
                park18.transform.SetParent(transform,false);park18.Build();
                if(duo==null && soloPark18.seed==0)soloPark18.seed=NightShift?Mathf.Max(1,Mathf.RoundToInt(NightCabinets.Length+elapsed)):23;
            }
            var s=Park18;
            bool host=duo==null || IsHost;
            if(host && duo!=null)for(int i=0;i<2;i++)if(!s.Free(i) && (s.b2Mask18&(1<<i))!=0){s.B2Leave18(i);needsSend=true;}
            B2Reflect18();
            bool active=duo!=null || (!paused && !mapOpen && !ReadingRecord && !Filming);
            if(host && active)
            {
                int band=B2Band18(Here);
                if(duo!=null && Present && Partner.Age<.35f)band=Mathf.Max(band,B2Band18(Other));
                if(ghost.IsPark18)band=Mathf.Max(band,B2Band18(ghost.transform.position));
                bool open=s.b2Gate18>=1; int oldLights=s.b2Lights18;
                if(s.B2Advance18(dt,band,B2Time18) && duo!=null && (oldLights!=s.b2Lights18 || open!=(s.b2Gate18>=1)))needsSend=true;
                if(s.b2Mask18!=0 && s.b2AlertAt18>=0 && B2Time18>=s.b2AlertAt18 && B2Time18>=b2NextNoise18)
                {
                    b2NextNoise18=B2Time18+1.25f;
                    if(!ghost.IsPark18)ghost.CallPark18(bay.BreachPoint,b2Call18,CarParkRoom18.EmergencyDoor18,B2Post18(1));
                    else if(s.b2Step18<3 || s.b2Gate18<1)ghost.InvestigateNoise(B2Post18(1),25f);
                }
                if(s.b2Mask18==0 && ghost.IsPark18){ghost.LeavePark18();previousGhost=ghost.transform.position;}
            }
            park18.Present(s,Here,active,ghost);
        }
        static int B2Band18(Vector3 p)=>p.y>-8.5f?0:p.z>=30.2f?4:p.z>=26.1f?3:p.z>=22.1f?2:p.z>=17.7f?1:0;
    }
}
