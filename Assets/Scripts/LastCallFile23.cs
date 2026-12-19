namespace LastShutter
{
    // Deliberately per-director, never persisted or serialized into a co-op packet.
    internal sealed class LastCallFile23
    {
        public enum Result { None, Unassigned, Caller, RepeatCaller, SignOut, TimedTest, NeedOther, BothRead, Filed, ReplayFile }
        public bool Answered { get; private set; }
        public int Marks { get; private set; }
        public bool Closed { get; private set; }
        public Result Inspect(int id)
        {
            if (id < 0 || id > 2) return Result.None;
            if (id == 0) {
                if (!Answered) { Answered=true; return Result.Caller; }
                if (Closed) return Result.ReplayFile;
                if (Marks == 3) { Closed=true; return Result.Filed; }
                return Marks==0 ? Result.RepeatCaller : Result.NeedOther;
            }
            if (!Answered) return Result.Unassigned;
            int bit=1<<(id-1);
            bool newMark=(Marks&bit)==0;
            Marks|=bit;
            if (newMark && Marks==3) return Result.BothRead;
            return id==1 ? Result.SignOut : Result.TimedTest;
        }
    }
}

