using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        // Interaction IDs are not permissions. A stale 'digit' action cannot
        // take advantage of yesterday's pose, a hidden partner or a closed CRT.
        bool ReadingPower(int i)
        {
            if (!duo.Free(i) || duo.Locker(i) >= 0) return false;
            bool onScreen = i == guard ? cctv.Viewing :
                Present && Partner.Age < .5f && (PeerFlag & 28) == 8;
            return onScreen && Reach(i,CoopId.Cctv);
        }

        void SamplePowerCrew()
        {
            if (!duo.installed || duo.Powered) return;
            int reader = -1, lever = -1;
            if (OnDuty && duo.down == 0)
            {
                if (duo.FeedLive)
                    reader = ReadingPower(0) ? 0 : ReadingPower(1) ? 1 : -1;
                else if (duo.FeedCut)
                    lever = Operator(CoopId.Bypass);
            }
            if (duo.PowerCrew(reader,lever)) needsSend = true;
        }

        void ReflectPower()
        {
            cctv.CoopLive = duo.FeedLive;
            if (duo.FeedCut && !seen.FeedCut)
            {
                // Lose the actual camera and its controls, not just the label.
                // E on the console remains unavailable until contact 04 closes.
                if (cctv.Viewing) { cctv.Close(); CoopControls(); }
                observedChannel = -1;
                lastSeenMonitor = false;
                effects.Ratchet(SliceProps.BypassPin);
            }
            if (duo.bypass != seen.bypass && duo.bypass >= 0)
                effects.Ratchet(SliceProps.BypassPin);
        }

        // Never publish the order just because the public seed exists. A
        // callout is tied to one decoded camera channel; after the outage the
        // holder can re-send the buffered reading while the handle is down.
        void PowerCallout()
        {
            if (!MobileInput19.Down(KeyCode.Space)) return;
            if (cctv.Viewing && duo.FeedLive && cctv.CoopDigit > 0)
                Request("tool",(int)CoopId.Cctv,4+cctv.ChannelIndex);
            else if (duo.ManualReady && duo.bypass == guard && grip)
                Request("tool",(int)CoopId.Bypass,4+duo.step);
        }

        int PowerScans => CoopSessionState.Bits(duo.channels) + ((duo.channels>>3)&1);
        CoopId PowerStop => guard == duo.panel ? CoopId.Breaker :
            duo.FeedCut ? CoopId.Bypass : CoopId.Cctv;

        string PowerMission()
        {
            if (duo.FeedCut)
            {
                if (PowerStop == CoopId.Bypass) return L10n.T("Hold the bypass at Cinema Walk", "Tahan tuil PINTAS di Cinema Walk");
                return duo.ManualReady ? L10n.T("Close contacts 03 and 04", "Masukkan kod 03 dan 04") : L10n.T("At the relay: partner holds bypass", "Di geganti, rakan tahan tuil PINTAS");
            }
            if (PowerStop == CoopId.Cctv)
                return duo.channels == 15 ? L10n.T("Stay on CCTV for contacts 01 + 02", "Kekal di CCTV untuk kod 01 dan 02") :
                    L10n.T("Scan CCTV 01 to 04 at Security", "Semak CCTV 01-04 di Bilik Kawalan");
            return duo.channels == 15 ? L10n.T("Enter 01 + 02 at the relay", "Masukkan kod 01 dan 02 di geganti") : L10n.T("Stand by at the Cinema Walk relay", "Tunggu di geganti Cinema Walk");
        }

        string PowerMonitorHelp()
        {
            if (!duo.FeedLive) return null;
            int n = cctv.ChannelIndex;
            string phase = duo.channels == 15 ? L10n.T("Stay on CCTV   /   ", "Kekal di CCTV   /   ")+duo.step+L10n.T(" of 2", " / 2") :
                L10n.T("Q   Scan 01-04   /   ", "Q   Semak 01-04   /   ")+PowerScans+L10n.T(" of 4", " / 4");
            if (cctv.CoopDigit <= 0) return phase;
            return phase + ((duo.calls & (1 << n)) == 0 ?
                L10n.T("      SPACE   Send contact 0", "      SPACE   Hantar kod 0")+(n+1) : "      0"+(n+1)+L10n.T(" sent to partner", " dihantar kepada rakan"));
        }

        string PowerPrompt()
        {
            if (!duo.installed) return L10n.T("Install three fuses", "Pasang tiga fius");
            if (duo.Powered) return L10n.T("Power restored", "Elektrik pulih");
            if (duo.channels != 15) return L10n.T("Partner scans CCTV   /   ", "Rakan semak CCTV   /   ")+PowerScans+L10n.T(" of 4", " / 4");
            if (duo.FeedLive && duo.reader < 0) return L10n.T("Partner must stay on CCTV", "Rakan perlu kekal di CCTV");
            if (duo.FeedCut && duo.bypass < 0) return L10n.T("Partner: hold left bypass", "Rakan: tahan PINTAS di kiri");
            if (duo.FeedCut && !duo.ManualReady) return L10n.T("Charging manual bypass...", "Pintasan manual sedang dicas...");
            return "CCTV 0"+(duo.step+1)+"   /   " + ((duo.calls & (1 << duo.step)) != 0 ?
                L10n.T("Press ", "Tekan ")+route.Contacts[duo.step]+L10n.T("  (partner)", "  (rakan)") : L10n.T("Ask for contact ", "Minta kod ")+(duo.step+1));
        }

        string BypassPrompt()
        {
            if (duo.bypass != guard) return duo.bypass < 0 ? L10n.T("Hold to feed the relay", "Tahan untuk bekalkan kuasa ke geganti") : L10n.T("Use the relay on the right", "Guna geganti di kanan");
            if (!duo.ManualReady) return L10n.T("Keep holding to charge", "Terus tahan untuk mengecas");
            int n = duo.step;
            return L10n.T("Hold   /   CAM 0", "Tahan   /   CCTV 0")+(n+1)+" : "+route.Contacts[n]+
                ((duo.calls & (1 << n)) != 0 ? L10n.T("   /   sent", "   /   dihantar") : L10n.T("   /   Space: send", "   /   Space: hantar"));
        }
    }
}
