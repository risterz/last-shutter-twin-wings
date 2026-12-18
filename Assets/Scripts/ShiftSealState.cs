// Host-authoritative closing checklist. Only small scalar values go on the
// wire. The gauge permutation is reconstructed from the original room seed.
using System;

namespace LastShutter
{
    internal sealed partial class CoopSessionState
    {
        internal const float ShutterSeconds=.9f, BalanceSeconds=5f;
        public int stamps, deskBy=-1, stampBy=-1, inspected=-1, panelA=-1, panelB=-1;
        public float chargeAt, balance;
        [NonSerialized] float nextFault;

        internal bool ExitReady => card && stamps==3 && inspected==3 && balance>=BalanceSeconds;
        internal bool HoldingSeal => deskBy>=0 || panelA>=0 || panelB>=0;
        internal bool ShutterReady => deskBy>=0 && stamps<3 && clock-chargeAt>=ShutterSeconds-.0001f;
        internal static bool IsSeal(CoopId id) => id>=CoopId.FoodDesk1 && id<=CoopId.PlantB;
        internal bool SealActive => card && !ExitReady && result==0 && down==0 && movie==0;
        internal CoopId FoodDesk => stamps<2 ? CoopId.FoodDesk1 : CoopId.FoodDesk2;
        internal CoopId FoodStamp => (CoopId)((int)CoopId.StampA+stamps);

        bool ValidSeals()
        {
            if ((uint)stamps>3 || inspected< -1 || inspected>3 || stampBy< -1 || stampBy>1 ||
                deskBy< -1 || deskBy>1 || panelA< -1 || panelA>1 || panelB< -1 || panelB>1 ||
                !(balance>=0f && balance<=BalanceSeconds) || !(chargeAt>=0f && chargeAt<=clock) ||
                float.IsInfinity(clock)) return false;
            if (!card && stamps!=0 || (stamps==0)!=(stampBy<0) || stamps<3 && inspected!=-1) return false;
            if (HoldingSeal && !SealActive) return false;
            if (deskBy<0 ? chargeAt!=0f : stamps>=3 || Locker(deskBy)>=0 || stamps==2 && stampBy!=deskBy) return false;
            if (panelA>=0 && (panelA==panelB || Locker(panelA)>=0) || panelB>=0 && Locker(panelB)>=0) return false;
            if (inspected!=3 && (panelA>=0 || panelB>=0 || balance!=0f)) return false;
            if (balance>0f && balance<BalanceSeconds && (panelA<0 || panelB<0)) return false;
            return ExitReady || (!gate && arm==0f && owner==-1 && crank==0f && !winding && !braced &&
                braceUsed==0f && result!=1 && result!=2 && result!=5);
        }

        bool SealAvailable(int i,CoopId id)
        {
            if (!SealActive) return false;
            if (stamps<3)
            {
                if (id==FoodDesk) return stamps!=2 || stampBy==i;
                return id==FoodStamp && ShutterReady && i!=deskBy;
            }
            if (id==CoopId.PlantBoard) return inspected<0;
            if (id>=CoopId.Gauge1 && id<=CoopId.Gauge3) return inspected>=0 && inspected<3;
            return inspected==3 && (id==CoopId.PlantA || id==CoopId.PlantB);
        }

        // The sampler supplies a seat only for a recent, in-reach hold. Camera
        // charge never carries across operators; the two panels need two seats
        // throughout the same five seconds. Completed milestones survive loss.
        internal void SealCrew(int camera,int a,int b)
        {
            if (!Available(camera,FoodDesk)) camera=-1;
            if (!Available(a,CoopId.PlantA)) a=-1;
            if (a==b || !Available(b,CoopId.PlantB)) b=-1;
            if (camera!=deskBy) chargeAt=camera<0 ? 0f : clock;
            if (balance<BalanceSeconds && (a!=panelA || b!=panelB || a<0 || b<0)) balance=0f;
            deskBy=camera; panelA=a; panelB=b;
        }

        internal void ClearSealCrew() => SealCrew(-1,-1,-1);

        void AdvanceSeals(float dt)
        {
            if (!SealActive) { if (HoldingSeal) ClearSealCrew(); return; }
            if (panelA<0 || panelB<0) return;
            balance+=dt;
            if (balance<BalanceSeconds-.00005f) return;
            balance=BalanceSeconds;
            Changed(panelB,61);
            ClearSealCrew();
        }

        // Use only for discrete presses. A different stamp/gauge is a
        // different physical target, so retries can never skip a step.
        internal bool UseSeal(int i,CoopId id,CoopSeed route)
        {
            if (!IsSeal(id) || !Available(i,id)) return false;
            if (id>=CoopId.StampA && id<=CoopId.StampC)
            {
                stampBy=i;
                if (++stamps==1) chargeAt=clock;
                else ClearSealCrew();
            }
            else if (id==CoopId.PlantBoard) inspected=0;
            else if (id>=CoopId.Gauge1 && id<=CoopId.Gauge3)
            {
                int index=(int)id-(int)CoopId.Gauge1;
                if (route.Gauges[inspected]!=index)
                {
                    // A retransmission of an already-inspected gauge is inert.
                    for (int n=0;n<inspected;n++) if (route.Gauges[n]==index) return false;
                    if (clock<nextFault) return false;
                    nextFault=clock+.95f;
                    Changed(i,62);
                    return true;
                }
                ++inspected;
            }
            else return false;
            Changed(i,(int)id);
            return true;
        }
    }
}
