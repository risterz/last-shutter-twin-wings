// Missing Guard, optional shift case. No Unity dependency or ending/save writes.
namespace LastShutter
{
    internal sealed partial class CoopSessionState
    {
        public int guardCase, guardReader;
        internal bool Guard17Valid() => GuardCase17.Valid(guardCase,guardReader);
    }

    internal static class GuardCase17
    {
        internal const int Desk=70, FirstPocket=71, Badge=74;
        internal static int CorrectPocket(int seed) => FirstPocket+(int)((uint)seed%3u);
        internal static bool Valid(int step,int reader) =>
            step==0 ? reader==0 : (uint)(step-1)<5u && (reader==1||reader==2);

        // First reader is chosen by interaction, not by host/guest identity.
        // Replays and mistaken inspections do not alter any shared state.
        internal static bool Advance(ref int step,ref int reader,int seed,bool paired,int actor,int target)
        {
            if (!Valid(step,reader) || (uint)actor>1u || (!paired && actor!=0)) return false;
            bool desk=target==Desk, same=reader==actor+1;
            switch(step)
            {
                case 0: if (!desk) return false; reader=actor+1; break;
                case 1: if (target!=CorrectPocket(seed)||(paired&&same)) return false; break;
                case 2: if (!desk||(paired&&!same)) return false; break;
                case 3: if (target!=Badge||(paired&&same)) return false; break;
                case 4: if (!desk||(paired&&!same)) return false; break;
                default:return false;
            }
            ++step;
            return true;
        }
    }
}
