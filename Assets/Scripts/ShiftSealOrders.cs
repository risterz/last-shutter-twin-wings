using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        static string StampName(int n) => n==0 ? "A / Nasi Lemak" : n==1 ? "B / Mi Kari" : "C / Kopi Tarik";
        string GaugeOrder() => "0"+(1+route.Gauges[0])+"   >   0"+(1+route.Gauges[1])+"   >   0"+(1+route.Gauges[2]);
        static string SealLabel(CoopId id)
        {
            switch (id)
            {
                case CoopId.FoodDesk1: return "CCTV 1";
                case CoopId.FoodDesk2: return "CCTV 2";
                case CoopId.StampA: return L10n.T("STAMP A", "COP A");
                case CoopId.StampB: return L10n.T("STAMP B", "COP B");
                case CoopId.StampC: return L10n.T("STAMP C", "COP C");
                case CoopId.PlantBoard: return "LOG";
                case CoopId.PlantA: return "PANEL A";
                case CoopId.PlantB: return "PANEL B";
                default: return L10n.T("GAUGE 0", "TOLOK 0")+((int)id-55);
            }
        }

        // Recommend an initial split, but permit either operator. The only
        // forced exchange is B -> C; a rescue cannot erase the handoff.
        CoopId SealStop()
        {
            if (duo.stamps<3)
            {
                int op=duo.deskBy>=0 ? duo.deskBy : duo.stamps==2 ? duo.stampBy :
                    duo.stampBy>=0 ? 1-duo.stampBy : 0;
                return guard==op ? duo.FoodDesk : duo.FoodStamp;
            }
            if (duo.inspected<0) return CoopId.PlantBoard;
            if (duo.inspected<3) return (CoopId)(56+route.Gauges[duo.inspected]);
            int seat=duo.panelA>=0 ? duo.panelA : duo.panelB>=0 ? 1-duo.panelB : 0;
            return guard==seat ? CoopId.PlantA : CoopId.PlantB;
        }

        string SealMission()
        {
            CoopId goal=SealStop();
            if (duo.stamps<3)
            {
                if (goal==duo.FoodDesk)
                    return duo.stamps==2 ? L10n.T("Swap / Hold CCTV 2 for stamp C", "Tukar tugas / Tahan E di CCTV 2 untuk C") :
                        L10n.T("Food Court / Hold CCTV 1 for ", "Medan Selera / Tahan E di CCTV 1 untuk ")+(duo.stamps==0?"A":"B");
                return L10n.T("Food Court / Stamp ", "Medan Selera / Ambil cop ")+StampName(duo.stamps);
            }
            if (duo.inspected<0) return InBasement ? L10n.T("B1 Plant / Read the clipboard", "Bilik Loji B1 / Baca papan klip") : L10n.T("Take Lift 04 to the B1 Plant", "Turun ke Bilik Loji B1 dengan Lif 04");
            if (!InBasement) return L10n.T("Return to B1 Plant via Lift 04", "Kembali ke Bilik Loji B1 melalui Lif 04");
            if (duo.inspected<3) return L10n.T("Plant / Check gauge 0", "Loji / Semak tolok 0")+(1+route.Gauges[duo.inspected])+"   ("+(1+duo.inspected)+"/3)";
            return L10n.T("Both hold E for 5s / You: ", "Tahan E serentak 5s / Anda: ")+SealLabel(goal);
        }

        string SealPrompt(CoopId id)
        {
            if (!duo.card) return L10n.T("Locked / Security keycard required", "Terkunci / Perlu kad akses");
            if (duo.ExitReady) return L10n.T("Inspection cleared", "Pemeriksaan selesai");
            if (id<=CoopId.StampC)
            {
                if (duo.stamps>=3) return L10n.T("Food Court cleared", "Medan Selera selesai");
                if (id<=CoopId.FoodDesk2)
                {
                    if (id!=duo.FoodDesk) return L10n.T("Use ", "Guna ")+SealLabel(duo.FoodDesk)+L10n.T(" for this shutter", " untuk pintu ini");
                    if (duo.stamps==2 && duo.stampBy!=guard || duo.deskBy==1-guard)
                        return L10n.T("Partner operates / Go to ", "Rakan di CCTV / Ke ")+StampName(duo.stamps);
                    return (duo.deskBy==guard?L10n.T("Keep holding", "Terus tahan"):L10n.T("Hold", "Tahan"))+L10n.T(" / Open ", " / Buka ")+StampName(duo.stamps);
                }
                if (id!=duo.FoodStamp) return id<duo.FoodStamp ? L10n.T("Stamp logged / Follow your marker", "Cop direkodkan / Ikut penanda") :
                    L10n.T("First collect ", "Ambil dahulu cop ")+StampName(duo.stamps);
                if (duo.stamps==2 && guard==duo.stampBy) return L10n.T("Your turn to hold CCTV 2", "Giliran anda tahan E di CCTV 2");
                if (duo.deskBy<0) return L10n.T("Partner must hold ", "Rakan perlu tahan E di ")+SealLabel(duo.FoodDesk);
                return duo.ShutterReady ? L10n.T("Take stamp ", "Ambil cop ")+StampName(duo.stamps) : L10n.T("Shutter opening / Wait for green", "Pintu dibuka / Tunggu lampu hijau");
            }
            if (duo.stamps<3) return L10n.T("First clear G / Food Court", "Selesaikan Medan Selera di G dahulu");
            if (id==CoopId.PlantBoard) return duo.inspected<0 ? L10n.T("Read inspection clipboard", "Baca papan klip pemeriksaan") : L10n.T("Order: ", "Urutan: ")+GaugeOrder();
            if (duo.inspected<0) return L10n.T("First read the clipboard", "Baca papan klip dahulu");
            if (id<=CoopId.Gauge3)
            {
                int index=(int)id-56;
                for (int n=0;n<duo.inspected;n++)
                    if (route.Gauges[n]==index) return L10n.T("Reading already logged", "Bacaan sudah direkodkan");
                return L10n.T("Log gauge 0", "Catat bacaan tolok 0")+(index+1)+L10n.T(" / Check order", " / Semak urutan");
            }
            if (duo.inspected!=3) return L10n.T("Finish all three readings first", "Lengkapkan ketiga-tiga bacaan dahulu");
            if ((id==CoopId.PlantA ? duo.panelA : duo.panelB)==1-guard) return L10n.T("Partner here / Go to the other panel", "Rakan di sini / Guna panel satu lagi");
            return duo.balance>0f ? L10n.T("Keep holding / Balancing", "Terus tahan / Menstabilkan tekanan") : L10n.T("Hold with partner for 5s", "Tahan bersama rakan selama 5s");
        }

        string SealSignal()
        {
            if (duo.stamps<3)
            {
                if (duo.deskBy<0) return duo.stamps==2 ? L10n.T("SWAP   /   Guard 0", "TUKAR TUGAS   /   Pengawal 0")+(1+duo.stampBy)+L10n.T(" must hold CCTV 2", " perlu tahan E di CCTV 2") : null;
                return SealLabel(duo.FoodDesk)+"   /   "+StampName(duo.stamps)+(duo.ShutterReady?L10n.T("    OPEN", "    DIBUKA"):L10n.T("    OPENING", "    MULA TERBUKA"));
            }
            if (duo.alarm>0f && InBasement) return duo.breach ? L10n.T("STAIR ALARM   /   Watch the door", "PENGGERA TANGGA   /   Awasi pintu") :
                L10n.T("STAIR ALARM   /   ", "PENGGERA TANGGA   /   ")+Mathf.Max(0,Mathf.CeilToInt(duo.alarm-duo.clock))+"s";
            if (duo.inspected<0) return null;
            if (duo.inspected<3) return L10n.T("GAUGES   /   ", "TOLOK   /   ")+GaugeOrder();
            if (duo.balance>0f) return L10n.T("BOTH CONNECTED   /   ", "KEDUA-DUA PANEL AKTIF   /   ")+(CoopSessionState.BalanceSeconds-duo.balance).ToString("0.0")+"s";
            if (duo.panelA>=0 || duo.panelB>=0) return L10n.T("HOLD   /   Waiting for panel ", "TAHAN   /   Menunggu panel ")+(duo.panelA>=0?"B":"A");
            return null;
        }
    }

    internal sealed partial class SliceDisplay
    {
        CoopSeed sealMapSeed;
        int sealMapKey;
        void DrawSealOrders(CoopSessionState d,float sx,float y)
        {
            bool food=d.stamps<3;
            if (sealMapSeed==null || sealMapKey!=d.seed)
            {
                sealMapKey=d.seed;
                sealMapSeed=new CoopSeed(d.seed);
            }
            Text(sx,y+235,313,20,food?L10n.T("G   /   FOOD COURT   ·   ", "G   /   MEDAN SELERA   ·   ")+d.stamps+"/3":L10n.T("B1   /   PLANT INSPECTION", "B1   /   PEMERIKSAAN LOJI"),13,Gold,true);
            for (int k=0;k<3;k++)
            {
                bool done=k<(food?d.stamps:d.inspected), current=k==(food?d.stamps:d.inspected);
                string job=food ? (k==0?"CCTV 1    /    A   Nasi Lemak":k==1?"CCTV 1    /    B   Mi Kari":"CCTV 2    /    C   Kopi Tarik") :
                    d.inspected<0 ? L10n.T("Read the clipboard first", "Baca papan klip dahulu") : L10n.T("CHECK 0", "SEMAK 0")+(k+1)+L10n.T("    /    GAUGE 0", "    /    TOLOK 0")+(1+sealMapSeed.Gauges[k]);
                Color tint=done ? Tide : current ? Gold : Grey;
                float line=y+263+k*27;
                Fill(sx,line+2,3,18,tint);
                Fit(sx+10,line,303,23,(done?"OK   ":current?">     ":"       ")+job,15,tint);
                if (!food && d.inspected<0) break;
            }
            Fill(sx,y+349,313,1,Rim);
            if (food)
            {
                Fit(sx,y+358,313,24,d.deskBy<0 ? L10n.T("CCTV   /   Awaiting operator", "CCTV   /   Menunggu pengawal") : L10n.T("CCTV   /   Guard 0", "CCTV   /   Pengawal 0")+(d.deskBy+1)+(d.ShutterReady?L10n.T("   OPEN", "   DIBUKA"):L10n.T("   OPENING", "   MULA TERBUKA")),15,Paper);
                Fit(sx,y+383,313,24,L10n.T("Hold E at the indicated CCTV desk.", "Tahan E di meja CCTV yang ditanda."),14,Paper);
                Fit(sx,y+408,313,24,L10n.T("Partner: tap E at the open hatch.", "Rakan: tekan E di kaunter yang terbuka."),14,Paper);
                Fit(sx,y+433,313,24,L10n.T("After B, the runner operates CCTV 2.", "Yang ambil cop B, jaga CCTV 2."),14,Gold);
                Fit(sx,y+458,313,24,L10n.T("Then: Lift 04 to the B1 Plant.", "Kemudian: Lif 04 ke Bilik Loji B1."),14,Grey);
            }
            else
            {
                Fit(sx,y+358,313,24,d.inspected<3 ? L10n.T("Tap E in order. Mistakes ring an alarm.", "Tekan E ikut urutan. Silap, penggera berbunyi.") : L10n.T("Hold E on both panels together.", "Tahan E di kedua-dua panel serentak."),14,Paper);
                Fit(sx,y+383,313,24,"PANEL A     /     "+(d.panelA<0?L10n.T("Open", "Kosong"):L10n.T("Guard 0", "Pengawal 0")+(d.panelA+1)),14,d.panelA<0?Grey:Tide);
                Fit(sx,y+408,313,24,"PANEL B     /     "+(d.panelB<0?L10n.T("Open", "Kosong"):L10n.T("Guard 0", "Pengawal 0")+(d.panelB+1)),14,d.panelB<0?Grey:Tide);
                Fit(sx,y+433,313,24,L10n.T("BALANCE     /     ", "IMBANGAN     /     ")+d.balance.ToString("0.0")+L10n.T(" of 5 seconds", " daripada 5 saat"),14,Gold);
                Fill(sx,y+465,313,4,Dim);
                Fill(sx,y+465,313*d.balance/CoopSessionState.BalanceSeconds,4,Tide);
            }
        }
    }
}
