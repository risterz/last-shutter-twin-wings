using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        // -1 follows the current deck. Q overrides this guard's compass only;
        // neither the selected route nor an abandoned half-turn locks the team.
        int exitGuide=-1;
        bool CanChangeExit => duo.ExitReady && duo.down==0 && duo.crank<20f && !duo.gate;
        bool GuideDock => duo.ExitReady && !duo.gate && (duo.crank>=20f || exitGuide==1 ||
            exitGuide<0 && (InBasement || duo.crank>0f));
        bool SouthViaLift => InBasement && duo.ExitReady && duo.down==0 && !GuideDock;

        internal static Vector3 SealStand(CoopId id) => id<CoopId.PlantBoard ?
            FoodCourtWing.Stand((int)id-50) : MaintenanceWing.Stand((int)id-55);

        static Vector3 SealPoint(CoopId id)
        {
            if (id<CoopId.StampA) return FoodCourtWing.Monitor((int)id-50);
            if (id<CoopId.PlantBoard) return FoodCourtWing.Stamp((int)id-52);
            return MaintenanceWing.Point((int)id-55);
        }

        static bool SealSide(Vector3 p,CoopId id,Vector3 pin)
        {
            Vector3 stand=SealStand(id), front=stand-pin;
            front.y=0f;
            return Mathf.Abs(p.y-stand.y)<.42f && Vector3.Dot(p-pin,front.normalized)>.05f;
        }

        // A nearby closed station can explain its prerequisite without
        // accepting the wrong action. Accessible world items take precedence.
        int NearbySeal()
        {
            if (duo.down!=0 || duo.ExitReady || player.Hidden) return -1;
            bool plant=InBasement;
            if (plant ? Here.x<9f : Here.x<12f || Here.z>12.5f || Here.y>=2f) return -1;
            if (!plant && duo.stamps==3) return -1;
            int start=plant?55:50, end=plant?60:54;
            for (int k=start;k<=end;k++)
                if (Reach(guard,(CoopId)k)) return k;
            return -1;
        }

        void TryUseSeal(CoopId id)
        {
            if (!Reach(guard,id) || duo.Locker(guard)>=0 || duo.down!=0) return;
            if (!duo.Available(guard,id))
            {
                Notify(SealPrompt(id),2.2f);
                return;
            }
            if (id>=CoopId.StampA && id<=CoopId.Gauge3) Request("use",(int)id);
            // Desk and plant pressure come exclusively from replicated E holds.
        }

        void SampleSealCrew()
        {
            if (!duo.SealActive && !duo.HoldingSeal) return;
            int cam=-1,a=-1,b=-1;
            if (duo.stamps<3)
            {
                CoopId id=duo.FoodDesk;
                cam=duo.deskBy>=0 && Holds(duo.deskBy,id) ? duo.deskBy : Operator(id);
            }
            else if (duo.inspected==3)
            {
                a=Operator(CoopId.PlantA);
                b=Operator(CoopId.PlantB);
            }
            int oldDesk=duo.deskBy, oldA=duo.panelA, oldB=duo.panelB;
            duo.SealCrew(cam,a,b);
            if (oldDesk!=duo.deskBy || oldA!=duo.panelA || oldB!=duo.panelB) needsSend=true;
        }

        bool ResolveSeal(int i,CoopId id)
        {
            if (!duo.SealActive || id<CoopId.StampA || id>CoopId.Gauge3) return false;
            if (i!=guard && (!Present || Partner.Age>=.26f || (PeerFlag&28)!=0)) return false;
            if (!Reach(i,id)) return false;
            SampleSealCrew();
            if (!duo.UseSeal(i,id,route)) return false;
            if (duo.eventId==62)
            {
                // Preserve the normal quiet B1 route on a clean inspection.
                // An error rings locally and starts the normal stair warning,
                // not an instant teleport or a reset of the team's readings.
                if (!ghost.InBasement && duo.alarm<=0f && !duo.breach) duo.alarm=duo.clock+12f;
                if (ghost.InBasement) ghost.InvestigateNoise(SealStand(id),40f);
            }
            else if (id<=CoopId.StampC) ghost.InvestigateNoise(SealStand(id),15f);
            return true;
        }

        void PaintSeals()
        {
            int cam=duo.deskBy>=0 ? duo.stamps : -1;
            FoodCourtWing.PaintFood(duo.stamps,cam,duo.deskBy==guard ? cam : -1);
            MaintenanceWing.PaintPlant(route.Gauges[0],route.Gauges[1],route.Gauges[2],
                duo.inspected,duo.balance/CoopSessionState.BalanceSeconds,duo.panelA>=0,duo.panelB>=0);
        }

        void ReflectSeals()
        {
            if (duo.deskBy>=0 && (seen.deskBy<0 || seen.stamps!=duo.stamps))
                effects.Ratchet(SealPoint(duo.FoodStamp));
            if (duo.stamps>seen.stamps)
                effects.ShopAction(FoodCourtWing.Stamp(duo.stamps-1),ShopAccess.Lever);
            if (duo.inspected>seen.inspected)
            {
                int pin=duo.inspected==0?0:1+route.Gauges[duo.inspected-1];
                effects.ShopAction(MaintenanceWing.Point(pin),ShopAccess.RightDock);
            }
            if (duo.eventId==62 && duo.change!=seen.change) effects.Ratchet(Feet(duo.who)+Vector3.up);
            if (duo.panelA>=0 && seen.panelA<0) effects.ShopAction(MaintenanceWing.Point(4),ShopAccess.Lever);
            if (duo.panelB>=0 && seen.panelB<0) effects.ShopAction(MaintenanceWing.Point(5),ShopAccess.Lever);
            if (duo.ExitReady && !seen.ExitReady)
            {
                effects.Ratchet(MaintenanceWing.Point(4));
                effects.Ratchet(MaintenanceWing.Point(5));
            }
        }

        void ExitRouteKey()
        {
            if (!CanChangeExit || !MobileInput19.Down(KeyCode.Q)) return;
            exitGuide=GuideDock ? 0 : 1;
            Notify(GuideDock ? L10n.T("B1 selected. One at the winch, one on the stair brace.", "B1 dipilih. Seorang putar engkol, seorang tahan pintu tangga.") :
                InBasement ? L10n.T("South selected. Both guards take Lift 04 back to G.", "Selatan dipilih. Naik Lif 04 bersama untuk kembali ke G.") :
                L10n.T("South selected. Hold Security override; partner opens KELUAR.", "Selatan dipilih. Tahan suis di Bilik Kawalan. Rakan buka pintu KELUAR."),3f);
        }
    }
}
