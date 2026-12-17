using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        // Read-only presentation. Operator(), the relay, hitboxes and the 20 s
        // shutter law do not read these targets. The hand follows the spindle's
        // current rendered pose, including the guest's visual interpolation.
        void PaintWinchGrip()
        {
            RemoteGuardAvatar ownGuard = CoopNetClient.LocalBody;
            RemoteGuardAvatar otherGuard = Partner;
            Vector3 center = Vector3.zero, axis = Vector3.zero, tangent = Vector3.zero;
            int operatorId = duo == null ? -1 : duo.winchBy;
            bool visible = OnDuty && duo.winding && operatorId >= 0 && operatorId <= 1 &&
                duo.Free(operatorId) && duo.Locker(operatorId) < 0 && !bay.Open &&
                bay.TryCrankGrip(out center, out axis, out tangent);
            bool mine = visible && operatorId == guard && grip && !player.Hidden &&
                !paused && !mapOpen && !ReadingRecord && !cctv.Viewing;
            bool theirs = visible && operatorId != guard && otherGuard &&
                otherGuard.Ready && otherGuard.Age < .26f && (otherGuard.Flags & 60) == 32;
            if (ownGuard) ownGuard.SetCrankGrip(mine, center, axis, tangent);
            if (otherGuard) otherGuard.SetCrankGrip(theirs, center, axis, tangent);
        }
    }
#if UNITY_EDITOR
    // Assembly-CSharp-Editor cannot reach internal art implementation types.
    public static class TwinFittingsImport
    {
        public static void Verify()
        {
            ServiceLiftArt.VerifyForBuild();
            SeriCctvControl.VerifyForBuild();
            B1MechanismArt.VerifyForBuild();
            WinchGrip.VerifyForBuild();
        }
    }
#endif

}
