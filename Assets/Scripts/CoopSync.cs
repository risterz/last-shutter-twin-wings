using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        void CoopControls()
        {
            if (duo==null) return;
            if (CoopNetClient.LinkHeld) { player.Paused=ghost.Paused=true; return; }
            bool menu=paused || mapOpen || duo.result!=0 || reloading;
            player.Paused=menu || cctv.Viewing || Trapped || duo.movie!=0;
            // Local reading, pause, monitor use and pointer-lock loss never
            // suspend a partner's escape, the Shopper or a rescue timer.
            ghost.Paused=!IsHost || duo.movie!=0 || duo.result!=0 || reloading;
            if (wantsPointer==menu)
            {
                wantsPointer=!menu;
                CursorMode(wantsPointer);
            }
        }

        void CoopPause(bool value)
        {
            if (duo.result!=0 || reloading) return;
            if (value) { cctv.Close(); PutAwayRecord(); mapOpen=false; grip=false; }
            paused=value;
            CoopControls();
        }

        GuardTarget TargetFor(int i)
        {
            bool local=guard==i;
            return new GuardTarget
            {
                Feet=Feet(i), Live=duo.Vulnerable(i) && (local || Present),
                Hidden=duo.Locker(i)>=0,
                Stale=!local && (!Present || Partner.Age>.30f),
                Sprinting=local ? player.IsSprinting : (PeerFlag&1)!=0,
                Speed=local ? player.GroundDistanceThisFrame/Mathf.Max(.001f,Mathf.Min(Time.deltaTime,.0667f)) :
                    Present ? Partner.Speed : 0f
            };
        }

        void FeedTargets()
        {
            if (IsHost) ghost.FeedGuards(TargetFor(0),TargetFor(1),duo.Count);
        }

        void CoopForced(float v)
        {
            int door=duo.Locker(ghost.TargetGuard);
            if (!OnDuty || !IsHost || door<0) return;
            if (duo.forceDoor!=door)
            {
                rig.LockerDoor=props.LockerDoorAt(door);
                needsSend=true;
            }
            duo.forceDoor=door;
            duo.force=Mathf.Clamp01(v);
        }

        void CoopCaught()
        {
            if (!IsHost || !OnDuty || !ghost.CaptureSurface) return;
            int id=ghost.TargetGuard;
            Vector3 feet=Feet(id);
            int site=3;
            if (feet.y>=-.5f && feet.y<=.5f)
            {
                float best=(feet-bay.UpArrival).sqrMagnitude;
                for (int j=0; j<props.LockerCount; ++j)
                {
                    if (duo.Locker(1-id)==j) continue;
                    float d=(feet-props.LockerApproach(j)).sqrMagnitude;
                    if (d>=best) continue;
                    site=j; best=d;
                }
            }
            if (!duo.Trap(id,site)) return;
            duo.forceDoor=-1; duo.force=0f;
            FlushChange();
        }

        void CoopFirstPursuit()
        {
            if (!IsHost || !OnDuty || !ghost.CanSeePlayer || !RevealSeen || ChaseSeen ||
                ghost.OnFlight || Escalator.InLane(ghost.TargetFeet) ||
                Mathf.Abs(ghost.TargetFeet.y-ghost.transform.position.y)>.28f) return;
            ghost.FirstPursuit=null;
            StartMovie(true);
            FlushChange();
        }

        void StartMovie(bool chase)
        {
            duo.ClearSealCrew();
            duo.movie=chase?2:1;
            duo.movieSec=0f;
            Vector3 at=ghost.transform.position, target=ghost.TargetFeet;
            duo.filmX=at.x;duo.filmY=at.y;duo.filmZ=at.z;
            duo.heroX=target.x;duo.heroY=target.y;duo.heroZ=target.z;
            if (chase) duo.firstSight=duo.clock;
        }

        void SyncFilm()
        {
            if (observedMovie==duo.movie) return;
            if (observedMovie!=0)
            {
                bool chase=observedMovie==2;
                film.Finish(); effects.EndFilm(chase);
                if (!chase) alcove.Pose(ShopperFilm.RevealDuration);
                previousPlayer=Here;
                previousGhost=ghost.transform.position;
                hud.SkipFrame();
                if (IsHost)
                {
                    if (chase) ghost.ResumeFirstPursuit();
                    else
                    {
                        ghost.Paused=false;
                        ghost.InvestigateNoise(new Vector3(22f,0f,29f),34f);
                    }
                }
                incomingGhost=null;
            }
            observedMovie=duo.movie;
            if (duo.movie==0) { CoopControls(); return; }
            if (opening.Active) { opening.Finish(); effects.Announcement=false; }
            cctv.Close(); PutAwayRecord(); mapOpen=false; grip=false;
            CoopControls();
            bool pursuit=duo.movie==2;
            if (pursuit)
            {
                ChaseSeen=true;
                ghost.transform.position=new Vector3(duo.filmX,duo.filmY,duo.filmZ);
            }
            else { RevealSeen=true; alcove.Pose(0f); }
            film.PlayFrom(pursuit,hud.ReducedMotion,new Vector3(duo.heroX,duo.heroY,duo.heroZ));
            effects.BeginFilm(pursuit);
        }

        internal void CoopSkip()
        {
            if (!IsHost || duo.movie==0 || reloading) return;
            duo.movie=0; duo.movieSec=0f;
            FlushChange();
        }

        void MovieTick(float dt)
        {
            if (IsHost)
            {
                duo.movieSec+=dt;
                if (duo.movieSec>=film.Duration || MobileInput19.Down(KeyCode.Space))
                {
                    CoopSkip(); return;
                }
            }
            float next=Mathf.Min(film.Duration-.001f,duo.movieSec+
                (IsHost?0f:Mathf.Min(.24f,Time.realtimeSinceStartup-guestAt)));
            if (duo.movie==1) alcove.Pose(next);
            if (next>film.Seconds) film.Tick(next-film.Seconds);
        }

        void Reflect()
        {
            if (duo.pass && !seen.pass) { props.TakePass(); effects.TakePass(); }
            if (duo.watsons!=seen.watsons || duo.torch!=seen.torch)
            {
                shops.CoopSync(duo.watsons,duo.torch>=0);
                if (duo.watsons!=seen.watsons)
                {
                    ghost.RefreshGround();
                    effects.ShopAction(shops.ShortcutPoint,2);
                }
                player.CoopPower(duo.torch==guard);
                if (duo.torch>=0 && seen.torch<0) effects.ShopAction(shops.BatteryPoint,1);
            }
            if (duo.drink==guard && seen.drink<0) player.Drink();
            if (duo.fuses!=seen.fuses)
            {
                for (int i=0; i<3; ++i)
                {
                    if (((duo.fuses^seen.fuses)&(1<<i))==0) continue;
                    effects.FusePosition=CoopPoint(i+7);
                    effects.Pickup();
                }
                if (seen.fuses==0) ghost.SetArmed(true);
            }
            if (duo.installed && !seen.installed) { props.InstallFuse(); effects.FitFuse(); }
            ReflectPower();
            ReflectSeals();
            if (duo.step!=seen.step || duo.strikes!=seen.strikes)
            {
                props.CloseContact(0);
                for (int i=0;i<duo.step;++i) props.CloseContact(route.Contacts[i]);
                effects.Contact(duo.strikes==seen.strikes);
                if (duo.Powered) { props.PowerOn(); effects.Relay(); }
            }
            if (duo.card && !seen.card) { props.TakeKeycard(); effects.CardRelease(); }
            if (duo.gate && !seen.gate) effects.DockOpen(SliceProps.Exit+Vector3.up);
            if (duo.crank>=20f && seen.crank<20f)
            {
                bay.TickCoop(0f,1f,duo.breach); ghost.RefreshBasement(); effects.DockOpen(bay.CrankPoint);
            }
            if (!seen.breach && duo.breach) effects.Stairs();
            if (duo.echo!=seen.echo) CoopNetClient.Mimic(new Vector3(duo.echoX,duo.echoY,duo.echoZ));
            RescueReflection();
            if (duo.knock!=seen.knock && duo.result==0)
                CoopNetClient.Mimic(CoopPoint((int)CoopId.Rescue), true);
            if (duo.notes!=seen.notes)
                for (int i=0;i<3;++i)
                    if ((duo.notes&(1<<i))!=0 && !records.Has(i)) records.Open(i);
            if (stagedRecord>=0 && records.Has(stagedRecord))
            {
                records.Open(stagedRecord); stagedRecord=-1;
                if (CanOpenJournal) OpenJournal();
            }
            if (duo.result==0)
            {
                stage=!duo.pass?Stage.Pass:duo.fuses==0?Stage.Cabinet:
                    !duo.installed?Stage.Breaker:!duo.Powered?Stage.Sequence:!duo.card?Stage.Keycard:Stage.Exit;
                if (duo.change!=seen.change) CoopNotice();
                SyncLocker();
                SyncFilm();
            }
            else if (seen.result==0) CoopFinish();
            seen=duo.Copy();
        }

        void SyncLocker()
        {
            if (seen.forceDoor>=0 && seen.forceDoor!=duo.forceDoor)
                props.LockerDoorAt(seen.forceDoor).localRotation=Quaternion.identity;
            bool wasDown=(seen.down & (1<<guard))!=0;
            int current=duo.Locker(guard), old=seen.Locker(guard);
            if (Trapped && !wasDown)
            {
                cctv.Close(); PutAwayRecord(); paused=mapOpen=grip=false;
                if (player.Hidden) player.Hidden=false;
                activeLocker=duo.trap;
                player.Hidden=true;
                bay.InBasement=false;
                Vector3 p=activeLocker==3?alcove.Start:props.LockerHide(activeLocker);
                player.transform.SetPositionAndRotation(p,activeLocker==3?Quaternion.identity:LockerRotation(0));
                previousPlayer=Here;
                catchLight.enabled=!hud.ReducedMotion;
                catchLight.intensity=.22f;
                effects.Stairs();
                liftFade=.46f;
                CoopControls(); return;
            }
            if (!Trapped && wasDown)
            {
                player.Hidden=false;
                player.Travel(seen.trap==3?bay.UpArrival:props.LockerApproach(seen.trap));
                if (seen.trap!=3) player.transform.rotation=Quaternion.Euler(0f,props.LockerYaw(seen.trap),0f);
                activeLocker=0;
                view.fieldOfView=NormalFov;
                catchLight.enabled=false;
                previousPlayer=Here;
                effects.Lift(Here);
                CoopControls(); return;
            }
            if (Trapped) return;
            if (current!=old)
            {
                activeLocker=current>=0?current:old;
                props.SetActiveLocker(activeLocker);
                // A local door change must not pull the Shopper's hand off her target.
                if (duo.forceDoor<0) rig.LockerDoor=props.LockerDoorAt(activeLocker);
                if (current>=0)
                {
                    player.Hidden=true;
                    player.transform.SetPositionAndRotation(props.LockerHide(current),LockerRotation(0));
                }
                else
                {
                    player.transform.SetPositionAndRotation(props.LockerApproach(old),LockerRotation(0));
                    player.Hidden=false;
                    view.fieldOfView=NormalFov;
                }
                LockerChange();
            }
            if (duo.forceDoor>=0 && seen.forceDoor!=duo.forceDoor)
            {
                rig.LockerDoor=props.LockerDoorAt(duo.forceDoor);
                effects.LockerPosition=props.LockerTarget(duo.forceDoor);
                effects.Rattle();
            }
        }

        // Only the host's first terminal success is an unlock. Guests see
        // that same result via the seed-checked full snapshot, even while a
        // resumed link is still held. Notes are reflected before this point.
        internal static int CoopEndingUnlockMask(CoopSessionState completed, int previousResult, bool secretEnding)
        {
            if (previousResult != 0 || !completed.ExitReady || completed.down != 0 ||
                completed.locker0 >= 0 || completed.locker1 >= 0) return 0;
            int routeBit = completed.result == 1 && completed.gate ? 1 :
                           completed.result == 2 && completed.crank >= 20f ? 2 :
                           completed.result == 5 && completed.b2Finished18 ? 8 : 0;
            return routeBit != 0 && secretEnding && completed.notes == 7 ? routeBit | 4 : routeBit;
        }

        void CoopFinish()
        {
            paused=mapOpen=grip=false;
            PutAwayRecord(); cctv.Close(); StopRadio();
            opening.Finish();
            catchLight.enabled=false;
            blackoutLighting?.Restore();
            if (duo.result==1 || duo.result==2 || duo.result==5)
            {
                stage=Stage.Escaped;
                bool secretEnding=SecretEnding;
                // Store the route and optional epilogue together, before the
                // cinematic. Skipping or replaying it does not grant anything.
                if (!reloading)
                    CoopNetClient.RecordEnding(CoopEndingUnlockMask(duo,seen.result,secretEnding));
                if (duo.result==1) effects.Escaped(); else effects.DockEscape(duo.result==5?new Vector3(-23,-11,36):bay.EscapePoint);
                if (secretEnding) BeginEpilogue();
            }
            else { stage=Stage.Caught; effects.Caught(); }
            CoopControls();
        }

        void CoopNotice()
        {
            string prefix=duo.who==guard?L10n.T("You", "Anda"):L10n.T("Partner", "Rakan");
            int k=duo.eventId;
            switch(k)
            {
                case 0: Notify(L10n.T("Pass shared. B1 lift and service panels unlocked.", "Pas dikongsi. Lif B1 dan panel servis kini boleh digunakan.")); break;
                case 1: Notify(L10n.T("Dr. Aduh shortcut open. Follow the green strip west.", "Pintasan Dr. Aduh dibuka. Ikut jalur hijau ke barat.")); break;
                case 2: Notify(prefix+L10n.T(" equipped the ManjaTek super-torch.", " memasang lampu suluh berkuasa tinggi dari ManjaTek.")); break;
                case 3: Notify(prefix+L10n.T(" took the radio fob. T calls the lure.", " mengambil alat kawalan radio. Tekan T untuk mengumpan.")); break;
                case 4: case 5: case 6: Notify(L10n.T("SHIFT MEMO ", "MEMO SYIF ")+(k-3)+"   /   "+FuseLabel(k-4),5f); break;
                case 7: case 8: case 9:
                    Notify(duo.Count==1?L10n.T("Lift 04 has moved.", "Lif 04 bergerak tadi."):duo.Count==2?L10n.T("The wing lights are failing. She can hear you.", "Lampu di sayap ini mula padam. Dia boleh dengar anda."):
                        L10n.T("Emergency supply only. Take all three fuses to Cinema Walk.", "Hanya bekalan kecemasan. Bawa ketiga-tiga fius ke Cinema Walk."),4.8f,true); break;
                case 10: Notify(L10n.T("EMERGENCY POWER   /   One at Security CCTV. One at the relay.", "KUASA KECEMASAN   /   Seorang di CCTV Bilik Kawalan, seorang di geganti."),5.2f); break;
                case 11: Notify(L10n.T("Keycard shared. Clear the Food Court and B1 Plant before leaving.", "Kad dikongsi. Selesaikan tugas di Medan Selera dan Bilik Loji B1 dahulu."),4.4f); break;
                case 52: Notify(L10n.T("A stamped. Keep CCTV 1 held for B / Mi Kari.", "Cop A direkodkan. Terus tahan E di CCTV 1 untuk B / Mi Kari.")); break;
                case 53: Notify(duo.stampBy==guard ? L10n.T("Swap roles. You hold CCTV 2 for your partner.", "Tukar peranan. Anda tahan E di CCTV 2 untuk rakan.") :
                    L10n.T("Swap roles. You collect stamp C / Kopi Tarik.", "Tukar peranan. Anda ambil cop C / Kopi Tarik."),4.5f); break;
                case 54: Notify(L10n.T("Food Court cleared. Take Lift 04 to the B1 Plant clipboard.", "Medan Selera selesai. Turun ke B1 ikut Lif 04. Cari papan klip di Bilik Loji."),4.5f); break;
                case 55: Notify(L10n.T("B1 inspection order:  ", "Urutan B1:  ")+GaugeOrder()+L10n.T(". Wrong gauges ring the stair alarm.", ". Salah tolok, penggera tangga berbunyi."),5f); break;
                case 56: case 57: case 58:
                    Notify(duo.inspected==3 ? L10n.T("Readings complete. Hold both plant panels for five seconds.", "Bacaan lengkap. Tahan kedua-dua panel loji serentak selama 5s.") :
                        L10n.T("Gauge 0", "Tolok 0")+(k-55)+L10n.T(" logged. Next: 0", " direkodkan. Seterusnya: 0")+(1+route.Gauges[duo.inspected])+".",3.2f); break;
                case 61: Notify(L10n.T("Exits live: South, B1 or Car Park B2. Find the B2 freight panel beside the B1 lift.", "Pilih selatan, B1 atau parkir B2. Panel lif barang ke B2 di sisi lif B1."),5f); break;
                case 62: Notify(L10n.T("Wrong gauge. Alarm sounded. Logged readings are safe.", "Salah tolok. Penggera berbunyi. Bacaan terdahulu kekal."),3.5f,true); break;
                case 13: Notify(L10n.T("KELUAR open. Both guards must cross together.", "Pintu KELUAR dibuka. Kedua-dua pengawal mesti keluar bersama.")); break;
                case 18: Notify(duo.radioEnd>duo.clock?L10n.T("ManjaTek radio transmitting.", "Radio di ManjaTek berbunyi."):L10n.T("ManjaTek radio silent.", "Radio di ManjaTek sudah dimatikan.")); break;
                case 19: Notify(prefix+L10n.T(" used the last cold drink.", " menghabiskan minuman sejuk terakhir.")); break;
                case 28: Notify(L10n.T("Dispatch confirmed the equipment swap.", "Pertukaran alat disahkan di Dispatch.")); break;
                case 40:
                    if (duo.step==2) Notify(L10n.T("CCTV LOST   /   Meet at Cinema Walk. Hold left bypass + finish relay.", "CCTV TERPUTUS / Cinema Walk: tahan PINTAS kiri dan lengkapkan geganti."),6f,true);
                    else Notify(duo.Powered?L10n.T("Power restored. Collect the security card.", "Elektrik pulih. Ambil kad akses."):L10n.T("Relay accepted   /   ", "Kod diterima   /   ")+duo.step+L10n.T(" of 4", " daripada 4"),2.4f);
                    break;
                case 41: Notify(L10n.T("Wrong switch. She heard it. Your progress is safe.", "Salah suis. Dia dengar! Langkah yang betul kekal."),3.4f,true);break;
                case 42: Notify(Trapped?L10n.T("Space attracts her. R quietly signals your partner.", "Space menarik perhatiannya. R beri isyarat senyap kepada rakan."):L10n.T("Direct rescue is noisy. Q: quiet staff release.", "Selak ini bising. Q: buka senyap melalui laluan staf."),4f,true); break;
                case 43: Notify(L10n.T("Rescue complete. Move now.", "Bantuan berjaya. Bergerak sekarang."),3f); break;
                case 44: Notify(duo.owner==guard?L10n.T("Override latched. Partner must raise KELUAR.", "Suis kecemasan aktif. Rakan perlu buka pintu KELUAR."):L10n.T("Your turn: raise the South shutter.", "Giliran anda: buka pintu gulung selatan.")); break;
                case 45: Notify(L10n.T("B1 clear. Both guards through the shutter.", "Laluan B1 terbuka. Keluar bersama melalui pintu gulung.")); break;
            }
        }
    }
}

