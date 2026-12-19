using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        static readonly Vector3 CallMount23=new Vector3(14.75f,1.38f,12.54f);
        // Audio/target sits proud of the south-facing perimeter collider; aisle is on +Z.
        static readonly Vector3 CallFace23=CallMount23+Vector3.forward*.101f;
        static readonly Vector3[] CallSlips23={new Vector3(-10.60f,4.490f,42.734f),new Vector3(-10.60f,4.490f,50.136f)};
        readonly LastCallFile23 callFile23=new LastCallFile23();
        LastCallIntercom23 callBox23;
        Transform callRoot23;
        AudioSource callSpeaker23;
        AudioClip callStart23,callEnd23,callBell23;
        Mesh callSlipMesh23;
        Material[] callMats23;
        bool callSuspended23,callRang23;
        int callSpeech23;
        float callAge23;
        string LastCallCaption23 {
            get {
                if(callSpeech23==0 || !Playing || !callRoot23)return null;
                if(callSpeech23==1) {
                    if(callAge23<1.097f)return L10n.T("Lin: “Lift four.”","Lin: “Lif empat.”");
                    if(callAge23<4.004f)return L10n.T("“Check both slips on the west gallery benches.”","“Periksa dua slip di bangku galeri barat.”");
                    return L10n.T("“If the bell rings after I clock off...” [line cuts]","“Kalau loceng berbunyi selepas syif saya...” [terputus]");
                }
                if(callAge23<2.194f)return L10n.T("Filed / Lin: “I recorded this for the timer.”","Kes ditutup / Lin: “Ini rakaman untuk pemasa.”");
                return L10n.T("“When my voice comes back, the lift is empty.”","“Apabila suara saya kedengaran lagi, lif itu kosong.”");
            }
        }
        void BeginCallSpeech23(int take) {
            callSpeech23=take;callAge23=0f;
            if(!warning)noticeTime=0f;
            PlayCall23(take==1?callStart23:callEnd23);
        }
        float callHysteresis23;
        // Quest is reachable only in ordinary active Solo play. No action if a notebook,
        // camera, map, cutscene, menu, lift transition or hidden locker owns the input.
        bool CallUsable23 => callRoot23 && duo==null && !CoopNetClient.Active && Optional17Usable &&
            !InBasement && (soloPark18.b2Mask18&1)==0 && !cctv.Viewing && Time.unscaledTime>=caseBookUntil && liftFade<=0f;
        string LastCallLead23 {
            get {
                if (!callFile23.Answered) return L10n.T("A call lamp is flashing beside Lift 04 (G).","Lampu interkom berkelip di sebelah Lif 04 (G).");
                if (callFile23.Closed) return L10n.T("Filed: the lift played Lin’s test recording after she had clocked out. Replay the recovered call at Lift 04.","Kes ditutup: lif memainkan rakaman ujian Lin selepas dia tamat syif. Dengar semula di Lif 04.");
                if (callFile23.Marks==3) return L10n.T("Both times are recorded. Return to the intercom at Lift 04 (G) to close the incident.","Kedua-dua waktu sudah dicatat. Kembali ke interkom Lif 04 (G) untuk menutup kes.");
                if (callFile23.Marks==1) return L10n.T("Clock-out: 02:11. Check the second bench farther along the west L2 gallery.","Tamat syif: 02:11. Periksa bangku kedua di hujung galeri barat Aras 2.");
                if (callFile23.Marks==2) return L10n.T("Automatic line test: 02:17. Check the first west gallery bench nearer Dispatch (L2).","Ujian talian automatik: 02:17. Periksa bangku pertama dekat Dispatch di galeri barat Aras 2.");
                return L10n.T("Compare both maintenance slips on the west gallery benches, Level 2.","Bandingkan dua slip penyelenggaraan di atas bangku galeri barat, Aras 2.");
            }
        }
        string LastCallRecord23 {
            get {
                if (!callFile23.Answered) return L10n.T("No call logged. This case is optional; it never locks an exit.","Tiada panggilan direkodkan. Kes ini pilihan dan tidak mengunci laluan keluar.");
                if (callFile23.Closed) return L10n.T("02:11 / Lin signed out. 02:17 / line test. Recovered tape: “I recorded this for the timer. When my voice comes back, the lift is empty.”","02:11 / Lin tamat syif. 02:17 / ujian talian. Rakaman: “Ini rakaman untuk pemasa. Apabila suara saya kedengaran lagi, lif itu kosong.”");
                return L10n.T("Tape, Lin: “Lift four. Check both slips on the west gallery benches. If the bell rings after I clock off...” [line cuts]","Rakaman Lin: “Lif empat. Periksa kedua-dua slip di bangku galeri barat. Kalau loceng berbunyi selepas syif saya tamat...” [talian terputus]");
            }
        }
        void BuildLastCall23()
        {
            if (duo!=null || CoopNetClient.Active || callRoot23) return;
            callRoot23=Child("LIFT 04 / Last Call",transform,Vector3.zero).transform;
            callBox23=LastCallIntercom23.Create(callRoot23,CallMount23,Quaternion.identity);
            if(!callBox23){Destroy(callRoot23.gameObject);callRoot23=null;return;}
            callBox23.SetState(1);
            var audioNode=Child("Lift 04 / line playback",callRoot23,CallFace23);
            callSpeaker23=audioNode.AddComponent<AudioSource>(); callSpeaker23.playOnAwake=false;
            callSpeaker23.spatialBlend=.78f;callSpeaker23.rolloffMode=AudioRolloffMode.Linear;
            callSpeaker23.minDistance=1.4f;callSpeaker23.maxDistance=8f;callSpeaker23.dopplerLevel=0f;
            callSpeaker23.volume=.60f;
            callStart23=Resources.Load<AudioClip>("LastCall23/BrokenLine");
            callEnd23=Resources.Load<AudioClip>("LastCall23/RecoveredLine");
            callBell23=Resources.Load<AudioClip>("LastCall23/Ring");
            callSlipMesh23=new Mesh{name="Inspection slip / curled corners"};
            callSlipMesh23.vertices=new[]{new Vector3(-.18f,.009f,-.13f),new Vector3(-.18f,.002f,.13f),new Vector3(.18f,.008f,.13f),new Vector3(.18f,.001f,-.13f)};
            callSlipMesh23.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
            callSlipMesh23.triangles=new[]{0,1,2,0,2,3};callSlipMesh23.RecalculateNormals();callSlipMesh23.RecalculateBounds();
            callMats23=new Material[2];
            for(int i=0;i<2;i++) {
                var go=Child(i==0?"Lin / clock-out slip":"Line 04 / scheduled replay docket",callRoot23,CallSlips23[i]);
                go.transform.localRotation=Quaternion.Euler(0,i==0?7f:-10f,0);
                go.AddComponent<MeshFilter>().sharedMesh=callSlipMesh23;
                var mat=callMats23[i]=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.name=i==0?"Clock ribbon / ochre":"Service docket / blue";
                mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(i==0?"LastCall23/ClockRoll":"LastCall23/RelayTest"));
                mat.SetFloat("_Smoothness",.15f);mat.SetFloat("_Metallic",0f);
                var render=go.AddComponent<MeshRenderer>();render.sharedMaterial=mat;render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        void DisposeLastCall23()
        {
            if(callSpeaker23)callSpeaker23.Stop();
            if(callMats23!=null)foreach(var mat in callMats23)if(mat)Destroy(mat);
            if(callSlipMesh23)Destroy(callSlipMesh23);
        }
        void PlayCall23(AudioClip clip)
        {
            if (!callSpeaker23 || !clip) return;
            callSpeaker23.Stop();callSpeaker23.clip=clip;callSpeaker23.mute=muted;
            callSuspended23=false;callSpeaker23.Play();
        }
        void TickLastCall23()
        {
            if (!callSpeaker23)return;
            if(callBox23)callBox23.ReadableFinish(flash);
            callSpeaker23.mute=muted;
            if (!Playing || reloading || duo!=null) { if(callSpeaker23.clip){callSpeaker23.Stop();callSpeaker23.clip=null;}return; }
            bool freeze=paused || mapOpen || Filming || ReadingRecord || EpilogueActive || Time.timeScale==0f;
            if(freeze && !callSuspended23 && callSpeaker23.isPlaying){callSpeaker23.Pause();callSuspended23=true;}
            if(!freeze && callSuspended23){callSuspended23=false;callSpeaker23.UnPause();}
            if(!freeze && callSpeech23!=0) {
                callAge23+=Mathf.Max(0f,Time.unscaledDeltaTime);
                if(callAge23>=(callSpeech23==1?8.4f:7.3f))callSpeech23=0;
            }
            if(freeze || !CallUsable23 || callFile23.Answered)return;
            float d=(player.transform.position-CallFace23).sqrMagnitude;
            if(d>81f)callRang23=false;
            if(!callRang23 && d<31f && Time.unscaledTime>=callHysteresis23) {
                callRang23=true;callHysteresis23=Time.unscaledTime+20f;PlayCall23(callBell23);
            }
        }
        // Keyboard and raw taps use the same floor, reach and line-of-sight tests.
        bool CallReach23(int id)
        {
            if(!CallUsable23 || id<0 || id>2)return false;
            var at=id==0?CallFace23:CallSlips23[id-1]+Vector3.up*.018f;
            if(id==0 && player.transform.position.z<=CallMount23.z+.07f)return false;
            return Within(at,id==0?1.85f:1.55f);
        }
        static ActionPoint CallAction23(int id) => id==0?ActionPoint.CallPhone23:id==1?ActionPoint.CallClock23:ActionPoint.CallTimer23;
        ActionPoint CallNear23()
        {
            if(!CallUsable23)return ActionPoint.None;
            for(int i=0;i<3;i++)if(Want21(CallAction23(i)) && CallReach23(i))return CallAction23(i);
            return ActionPoint.None;
        }
        void PickLastCall23()
        {
            if(!CallUsable23)return;
            for(int i=0;i<3;i++) {
                if(!CallReach23(i))continue;
                if(i==0)Box21(1,(int)CallAction23(i),0,CallMount23+Vector3.forward*.055f,.30f,.50f,.12f);
                else {
                    // Bound actual rotated, printed slip. The two benches are 7.4m apart.
                    // Narrow y and 26mm stock touch tolerance: never select the full bench.
                    var box=new Bounds(CallSlips23[i-1]+Vector3.up*.005f,new Vector3(i==1?.389f:.400f,.020f,i==1?.303f:.319f));
                    Hit21(1,(int)CallAction23(i),0,box,"Gallery seat");
                }
            }
        }
        string CallPrompt23(int i)
        {
            if(i==1)return L10n.T("Read the clock-out slip","Baca slip tamat syif");
            if(i==2)return L10n.T("Read the line-test docket","Baca borang ujian talian");
            if(callFile23.Closed)return L10n.T("Replay the recovered call","Dengar semula panggilan penuh");
            if(!callFile23.Answered)return L10n.T("Answer the intercom","Jawab interkom");
            return callFile23.Marks==3?L10n.T("File the call and recover its ending","Failkan kes dan dengar rakaman penuh"):
                L10n.T("Replay the broken call","Dengar semula panggilan terputus");
        }
        void UseLastCall23(int id)
        {
            if(!CallReach23(id))return;
            var result=callFile23.Inspect(id);
            switch(result) {
                case LastCallFile23.Result.Caller:
                    callBox23.SetState(2);
                    if(ghost)ghost.InvestigateNoise(CallFace23+Vector3.forward*.65f,13f);
                    goto case LastCallFile23.Result.RepeatCaller;
                case LastCallFile23.Result.RepeatCaller: case LastCallFile23.Result.NeedOther:
                    BeginCallSpeech23(1);break;
                case LastCallFile23.Result.Unassigned:
                    Notify(L10n.T("Lift 04 maintenance record. The intercom beside the lift is still flashing (G).","Rekod penyelenggaraan Lif 04. Lampu interkom di sebelah lif masih berkelip (G)."),5.2f);break;
                case LastCallFile23.Result.SignOut:
                    if(callFile23.Marks==3){Notify(L10n.T("Clock-out slip / LIN / 02:11","Slip tamat syif / LIN / 02:11"),3.8f);break;}
                    Notify(L10n.T("CLOCK-OUT / LIN / 02:11. The other slip is on the next west gallery bench.","TAMAT SYIF / LIN / 02:11. Slip kedua di atas bangku sebelah di galeri barat."),5.5f);break;
                case LastCallFile23.Result.TimedTest:
                    if(callFile23.Marks==3){Notify(L10n.T("Line 04 / automatic test / 02:17","Talian 04 / ujian automatik / 02:17"),3.8f);break;}
                    Notify(L10n.T("LINE TEST / 02:17 / TIMER. The other slip is on the west bench nearer Dispatch.","UJIAN TALIAN / 02:17 / PEMASA. Slip kedua di bangku barat yang lebih dekat dengan Dispatch."),5.5f);break;
                case LastCallFile23.Result.BothRead:
                    Notify(L10n.T("Lin signed out at 02:11. The line played at 02:17. Report back at Lift 04 (G).","Lin tamat syif pada 02:11. Rakaman dimainkan pada 02:17. Lapor semula di Lif 04 (G)."),7f);break;
                case LastCallFile23.Result.Filed:
                    callBox23.SetState(3);
                    goto case LastCallFile23.Result.ReplayFile;
                case LastCallFile23.Result.ReplayFile:
                    BeginCallSpeech23(2);break;
            }
        }
    }
}

