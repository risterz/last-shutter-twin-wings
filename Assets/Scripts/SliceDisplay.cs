using System;
using UnityEngine;

namespace LastShutter
{
    // No Canvas, TMP import or online font dependencies. Draw in a reference
    // resolution, then scale once for the current Game view / native window.
    internal sealed partial class SliceDisplay
    {
        static readonly Color Paper = new Color32(243, 241, 222, 255);
        static readonly Color Ink = new Color32(9, 16, 17, 225);
        static readonly Color Gold = new Color32(242, 184, 103, 255);
        static readonly Color Tide = new Color32(139, 219, 196, 255);
        static readonly Color Grey = new Color32(170, 186, 181, 255);
        static readonly Color Danger = new Color32(250, 115, 86, 255);
        static readonly Color Night = new Color32(7, 15, 18, 250);
        static readonly Color Rim = new Color32(51, 72, 74, 255);
        static readonly Color Dim = new Color32(29, 46, 48, 245);
        static readonly Color East = new Color32(148, 201, 255, 255);
        static string[] Steps => L10n.BM ? StepsMs : StepsEn;
        static readonly string[] StepsEn = {
            "Take the pass at Dispatch", "Unlock the Stores cabinet", "Recover the spare fuse",
            "Fit the fuse in Cinema Walk", "Restart the three feeds", "Collect your security card",
            "Unlock the south shutter"
        };
        static readonly string[] StepsMs = {
            "Ambil pas di Dispatch", "Buka kabinet stor", "Ambil fius ganti",
            "Pasang fius di Cinema Walk", "Hidupkan semula tiga suis", "Ambil kad akses",
            "Buka pintu gulung selatan"
        };
        static string[] Tags => L10n.BM ? TagsMs : TagsEn;
        static readonly string[] TagsEn = { "DISPATCH", "STORES", "FUSE", "BREAKER", "FEEDS", "KEYCARD", "KELUAR" };
        static readonly string[] TagsMs = { "PAS", "STOR", "FIUS", "PEMUTUS", "SUIS", "KAD AKSES", "KELUAR" };
        static readonly string[] Chapters = { "01 / 07", "02 / 07", "03 / 07", "04 / 07", "05 / 07", "06 / 07", "07 / 07" };
        static string[] Prompts => L10n.BM ? PromptsMs : PromptsEn;
        static readonly string[] PromptsEn = {
            "", "Take the fuse", "Install the fuse", "Unlock the shutter",
            "Hide in the locker", "Leave the locker", "Take your keycard", "Get out! She is opening it.",
            "Take pass and feed order", "Use the maintenance pass"
        };
        static readonly string[] PromptsMs = {
            "", "Ambil fius", "Pasang fius", "Buka pintu gulung",
            "Sembunyi di dalam loker", "Keluar dari loker", "Ambil kad akses", "Keluar! Dia buka loker!",
            "Ambil pas dan urutan suis", "Guna pas penyelenggaraan"
        };

        internal static bool BetweenFloors(Vector3 p) => p.y > .16f && p.y < 3.87f && Escalator.InLane(p);

        static Vector3 ObjectivePin(Vector3 player, Vector3 objective, int leg)
        {
            bool goUp = leg < 3;
            if (goUp == (player.y >= 2f)) return objective;
            return (goUp ? SliceProps.UpLanding : SliceProps.DownLanding) + Vector3.up * 1.45f;
        }

        public bool FilmPaused, Practice, DispatchReady;
        public string SoundCue;
        public bool Dock, DockOpen, DockEscaped, DockPursuit, RadioOn, Boosted, Shortcut;
        public float DockProgress, DockAlarm;
        public string SidePrompt;

        internal int NightSite = -1;
        internal string NightResult,CaseReport18; internal bool ParkEscape18;
        internal string NightRoom => NightSite == 0 ? L10n.T("West gallery", "Galeri barat") :
                                      NightSite == 1 ? L10n.T("Stores entrance", "Pintu stor") : L10n.T("Stores east aisle", "Lorong timur stor");
        static string[] NightCabinetTasks => L10n.BM ? NightCabinetTasksMs : NightCabinetTasksEn;
        static readonly string[] NightCabinetTasksEn =
        {
            "West gallery: open cabinet", "Stores entrance: open cabinet", "Stores east aisle: open cabinet"
        };
        static readonly string[] NightCabinetTasksMs =
        {
            "Galeri barat: buka kabinet", "Pintu stor: buka kabinet", "Lorong timur stor: buka kabinet"
        };
        static string[] NightPickupTasks => L10n.BM ? NightPickupTasksMs : NightPickupTasksEn;
        static readonly string[] NightPickupTasksEn =
        {
            "West gallery: take fuse", "Stores entrance: take fuse", "Stores east aisle: take fuse"
        };
        static readonly string[] NightPickupTasksMs =
        {
            "Galeri barat: ambil fius", "Pintu stor: ambil fius", "Lorong timur stor: ambil fius"
        };

        string CurrentTask(Vector3 player, int leg) => ShiftObjective(player,leg,Dock,DockOpen);
        internal string ShiftObjective(Vector3 player, int leg, bool dock, bool dockOpen)
        {
            if (NightSite >= 0 && !dock && player.y >= 2f && !BetweenFloors(player))
            {
                if (leg == 1) return NightCabinetTasks[NightSite];
                if (leg == 2) return NightPickupTasks[NightSite];
            }
            return LiveObjective(player, leg, dock, dockOpen);
        }

        internal static string LiveObjective(Vector3 player,int leg,bool dock,bool dockOpen)
        {
            if (dock) return dockOpen ? L10n.T("Get through the loading shutter", "Keluar melalui pintu dok") : L10n.T("Raise the loading shutter", "Buka pintu gulung dok");
            leg=Mathf.Clamp(leg,0,Steps.Length-1);
            if (BetweenFloors(player)) return player.x < 0f ? L10n.T("Riding up to Level 2", "Sedang naik ke Aras 2") : L10n.T("Returning to the ground floor", "Sedang turun ke aras bawah");
            if (leg < 3 && player.y < 2f) return L10n.T("Take the west escalator up", "Naik eskalator barat");
            if (leg >= 3 && player.y >= 2f) return L10n.T("Take the east escalator down", "Turun ikut eskalator timur");
            return leg == 6 ? L10n.T("South exit or east lift to B1", "Pintu selatan atau lif timur ke B1") : Steps[leg];
        }

        public bool ReducedMotion { get; set; }
        const int Window = 2048;
        readonly float[] ring = new float[Window], ordered = new float[Window];
        int cursor, count, pixelsX, pixelsY;
        double total;
        float warmup = 2f, report;
        string stats = L10n.T("Warming up", "Bersedia"), viewport = "";
        bool skip;
        GUIStyle style;
        Matrix4x4 savedMatrix;
        Color savedColor;
        float w, h;
        public bool Metrics { get; set; }
        public bool Clean { get; set; }

        public void SkipFrame() => skip = true;

        // All numbers are measured wall-clock frame intervals, not estimates of GPU time.
        // Omit title, pause, capture and first two seconds. A resize starts a fresh window.
        public void Sample(float seconds, int width, int height)
        {
            if (pixelsX != width || pixelsY != height)
            {
                pixelsX = width; pixelsY = height;
                warmup = 2f;
                total = 0;
                cursor = count = 0;
                report = 0f;
                stats = L10n.T("Warming up", "Bersedia");
                viewport = width + " x " + height + "   /   " +
                    (Application.isEditor ? L10n.T("Editor", "Penyunting") : L10n.T("Player", "Pemain")) + "   /   VSync " + QualitySettings.vSyncCount;
            }
            if (skip || seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) { skip = false; return; }
            if (warmup > 0f) { warmup -= seconds; return; }
            if (count == Window) total -= ring[cursor];
            else count++;
            ring[cursor] = seconds;
            total += seconds;
            cursor = (cursor + 1) % Window;
            report += seconds;
            if (report < .5f || count < 20) return;
            report = 0f;
            Array.Copy(ring, ordered, count);
            Array.Sort(ordered, 0, count);
            float percentile = ordered[Mathf.CeilToInt(.95f * count) - 1] * 1000f;
            stats = L10n.BM
                ? $"Purata {count / total:F1} fps   /   {percentile:F1} ms p95   /   {count} bingkai"
                : $"{count / total:F1} fps avg   /   {percentile:F1} ms p95   /   {count} frames";
        }

        public void Begin()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label) {
                    padding = new RectOffset(0, 0, 0, 0), wordWrap = false,
                    clipping = TextClipping.Clip, richText = false
                };
            savedMatrix = GUI.matrix;
            savedColor = GUI.color;
            float scale = UiScale;
            w = Screen.width / scale;
            h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        }

        public void End()
        {
            GUI.matrix = savedMatrix;
            GUI.color = savedColor;
        }

        static void Fill(float x, float y, float width, float height, Color tint)
        {
            if (width <= 0 || height <= 0 || tint.a <= 0) return;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        }

        void Text(float x, float y, float width, float height, string value, int size, Color tint,
                  bool bold = false, bool center = false)
        {
            GUI.color = Color.white;
            style.fontSize = size;
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            style.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            style.normal.textColor = tint;
            // Malay captions, optional route notices and live partner callouts
            // vary with the destination. Measure the full composed string with
            // this exact font and weight, never truncate or scale the whole HUD.
            if (L10n.BM && !style.wordWrap && !string.IsNullOrEmpty(value) && value.Length * size > width)
            {
                measureLabel.text = value;
                while (size > 10 && style.CalcSize(measureLabel).x > width)
                    style.fontSize = --size;
            }
            GUI.Label(new Rect(x, y, width, height), value, style);
        }

        public void Fade(float value) => Fill(0, 0, w, h, new Color(0, 0, 0, value));

        void Key(float x, float y, float width, string key, Color tint)
        {
            Fill(x, y, width, 22, tint);
            Text(x, y, width, 22, key, 12, Night, true, true);
        }

        static float UiScale => Mathf.Max(.01f, Mathf.Min(Screen.width / 1024f, Screen.height / 640f));
        const float ExtraCardHeight = 52f;
        static Rect SecondaryRow(float width, float height) =>
            new Rect(width * .055f + 27f, (height - 384f - ExtraCardHeight) * .5f + 340f, 416f, 44f);

        // The hit target and paint use the same rect even after resize or
        // rotation. Unity input is bottom-up; OnGUI is top-down.
        internal static bool OnSecondaryRow(Vector3 mouse)
        {
            float scale = UiScale;
            return SecondaryRow(Screen.width / scale, Screen.height / scale)
                .Contains(new Vector2(mouse.x / scale, (Screen.height - mouse.y) / scale));
        }

        public void Card(bool title, bool paused, bool caught, float elapsed, bool muted)
        {
            bool complete = !title && !paused;
            Color accent = caught ? Danger : (complete ? Tide : Gold);
            bool option = (caught && DispatchReady) || (paused && Practice);
            float height = 384f + (option ? ExtraCardHeight : 0f);
            float x = w * .055f, y = (h - height) * .5f;
            Fade(title ? .20f : .52f);
            Fill(x, y, 472, height, Night);
            Fill(x, y, 4, height, accent);
            x += 27;
            Text(x, y + 21, 422, 19, Practice ? L10n.T("GALERI SERI    /    DISPATCH PRACTICE", "GALERI SERI    /    LATIHAN DISPATCH") :
                 "GALERI SERI    /    KUALA LUMPUR    /    02:17", 13, accent, true);
            string headline = title ? "LAST SHUTTER" : paused ? L10n.T("PAUSED", "JEDA") : caught ? L10n.T("SHE FOUND YOU", "DIA JUMPA ANDA") : L10n.T("YOU GOT OUT", "ANDA SELAMAT");
            Text(x - 2, y + 43, 426, 57, headline, 42, Paper, true);
            if (complete)
            {
                Text(x, y + 106, 422, 24, caught ? (Dock ? L10n.T("The crank holds. Let go and move if she gets close.", "Lepaskan engkol dan lari jika dia mendekat.") :
                     L10n.T("Get out of sight before hiding. She checks lockers.", "Elak pandangannya. Dia periksa loker.")) :
                     ParkEscape18?L10n.T("The B2 ramp opens onto the wet street.","Tanjakan B2 menuju ke jalan yang basah.") :
                     DockEscaped ? L10n.T("The loading bay opens onto a quiet street.", "Di luar dok, jalan sunyi sepi.") :
                     L10n.T("Your card cleared the gate. You're outside.", "Kad anda membuka pintu. Anda selamat."), 16, Paper);
                if(!caught && !string.IsNullOrEmpty(CaseReport18)) Fit(x,y+130,418,18,CaseReport18,13,Tide);
                Fill(x, y + 151, 416, 1, Rim);
                Text(x, y + 172, 195, 20, Practice ? L10n.T("PRACTICE", "LATIHAN") : L10n.T("SHIFT TIME", "TEMPOH SYIF"), 13, Grey, true);
                if (Practice) Text(x, y + 193, 195, 46, L10n.T("Untimed", "Tanpa had masa"), 24, accent, true);
                else Text(x, y + 193, 195, 46, $"{Mathf.FloorToInt(elapsed / 60):00}:{Mathf.FloorToInt(elapsed % 60):00}", 32, accent, true);
                Text(x + 199, y + 172, 221, 20, Practice ? L10n.T("ATTEMPT", "CUBAAN") : NightSite >= 0 ? L10n.T("NIGHT SHIFT", "SYIF MALAM") : L10n.T("ROUTE", "LALUAN"), 13, Grey, true);
                Text(x + 199, y + 193, 221, 46, caught ? L10n.T("Interrupted", "Terhenti") : ParkEscape18?L10n.T("Car Park B2","Parkir B2") : DockEscaped ? L10n.T("Loading bay", "Dok pemunggahan") : L10n.T("South exit", "Pintu selatan"), 24, Paper, true);
            }
            else
            {
                Text(x, y + 102, 424, 24, FilmPaused ? L10n.T("Playback and the chase are paused.", "Babak dan kejar-mengejar dijeda.") : paused && Dock ? L10n.T("Hold E to crank. Release to move or take the lift.", "Tahan E untuk memutar. Lepaskan untuk bergerak.") :
                    Practice ? L10n.T("Practice starts with your Dispatch pass.", "Latihan bermula dengan pas Dispatch.") :
                    L10n.T("Take the west escalator to Dispatch on Level 2.", "Naik eskalator barat ke Dispatch di Aras 2."), 16, Paper);
                Text(x, y + 126, 420, 24, FilmPaused ? L10n.T("Resume, then press Space to skip the scene.", "Sambung, kemudian tekan Space untuk langkau babak.") : paused && Dock ? L10n.T("She can hear the shutter. The ratchet holds your progress.", "Dia dengar bunyi pintu. Engkol kekal pada kedudukannya.") :
                    L10n.T("Get your card. Choose the south shutter or the B1 lift.", "Ambil kad. Pilih pintu selatan atau lif ke B1."), 14, Grey);
                Fill(x, y + 164, 416, 1, Rim);
                Text(x, y + 177, 426, 22, FilmPaused ? L10n.T("ESC / P   Resume       SPACE   Skip after resuming", "ESC / P   Sambung       SPACE   Langkau selepas sambung") : L10n.T("WASD  Move     Mouse  Look     Shift  Sprint     E  Use", "WASD  Gerak     Tetikus  Pandang     Shift  Pecut     E  Guna"), 15, Paper);
                Text(x, y + 200, 426, 22, FilmPaused ? L10n.T("H  Reduced motion      V  Sound      F4  Hide captions", "H  Kurangkan gerakan      V  Bunyi      F4  Sorok sari kata") : L10n.T("F  Torch     M  Map     Esc / P  Pause     F3  Stats     F4  HUD", "F  Lampu suluh    M  Peta    Esc / P  Jeda    F3  Statistik    F4  HUD"), 14, Grey);
                Key(x, y + 239, 22, "V", muted ? Gold : Tide);
                Text(x + 30, y + 238, 118, 24, muted ? L10n.T("Sound off", "Bunyi mati") : L10n.T("Sound on", "Bunyi hidup"), 14, Paper, true);
                Key(x + 160, y + 239, 22, "H", ReducedMotion ? Tide : Grey);
                Text(x + 190, y + 238, 227, 24, ReducedMotion ? L10n.T("Reduced motion on", "Kurangkan gerakan: hidup") : L10n.T("Reduced motion off", "Kurangkan gerakan: mati"), 14, Paper, true);
            }
            Fill(x, y + 284, 416, 48, accent);
            Text(x, y + 284, 416, 48, title ? L10n.T("ENTER    /    BEGIN SHIFT", "ENTER    /    MULA SYIF") : paused ? L10n.T("ESC    /    RESUME", "ESC    /    SAMBUNG") : L10n.T("R    /    FULL RESTART", "R    /    MULA SEMULA"), 17, Night, true, true);
            if (option)
            {
                Rect row = SecondaryRow(w, h);
                Color hint = caught ? Tide : Gold;
                Fill(row.x, row.y, row.width, row.height, Dim);
                Fill(row.x, row.y, 3, row.height, hint);
                Key(row.x + 14, row.y + 11, 24, caught ? "C" : "R", hint);
                Text(row.x + 50, row.y, 242, row.height, caught ? L10n.T("Practice from Dispatch", "Latihan dari Dispatch") : L10n.T("Leave practice", "Tamatkan latihan"), 16, Paper, true);
                Text(row.x + 300, row.y, 107, row.height, caught ? L10n.T("UNTIMED", "TANPA MASA") : L10n.T("FULL RESET", "MULA SEMULA"), 12, hint, true, true);
            }
            Text(x, y + 340 + (option ? ExtraCardHeight : 0f), 420, 24,
                 title ? L10n.T("Click or press Enter. Contains a sudden scare and loud sound.", "Klik atau tekan Enter. Awas: kejutan dan bunyi kuat.") :
                 !paused && !caught && NightResult != null ? NightResult :
                 option && caught ? L10n.T("Practice keeps the pass, not the fuse or later progress.", "Dalam latihan, hanya pas anda dikekalkan.") :
                 option ? L10n.T("A full reset clears your Dispatch checkpoint.", "Mula semula memadam titik simpanan Dispatch.") :
                 FilmPaused ? L10n.T("Click to resume the scene.", "Klik untuk sambung babak.") : paused ? L10n.T("Click to return to the mall.", "Klik untuk kembali ke pusat beli-belah.") : L10n.T("Or click to return to the title.", "Atau klik untuk kembali ke menu utama."), 13, Grey);
        }

        public void Play(Camera camera, int leg, Vector3 goal, int prompt, bool hidden, float stamina, float danger, bool muted,
                         Vector3 player, int relayStep, string notice, bool noticeIsWarning)
        {
            leg = Mathf.Clamp(leg, 0, Steps.Length - 1);
            if(MobileViewport19.Active){MobileSoloHUD19(camera,leg,goal,prompt,hidden,stamina,danger,muted,player,relayStep,notice,noticeIsWarning);return;}
            Color accent = leg == Steps.Length - 1 ? Tide : Gold;
            bool riding = BetweenFloors(player);
            Fill(22, 21, 355, 60, Ink);
            Fill(22, 21, 3, 60, accent);
            Text(37, 28, 90, 16, Chapters[leg], 12, accent, true);
            for (int i = 0; i < Steps.Length; i++) Fill(101 + i * 23, 35, 19, 3, i < leg ? Tide : i == leg ? accent : Rim);
            Text(280, 27, 84, 18, player.y< -8.5f ? "B2" : Dock ? "B1" : riding ? L10n.T("TRANSIT", "ESKALATOR") : player.y >= 2f ? L10n.T("LEVEL 2", "ARAS 2") : L10n.T("GROUND", "ARAS BAWAH"), 11, Tide, true, true);
            Text(37, 45, 334, 29, CurrentTask(player, leg), 17, Paper, true);
            Key(23, 88, 22, "M", Tide);
            Text(50, 87, 130, 24, L10n.T("Floor plan", "Pelan aras"), 14, Paper, true);
            if (muted)
            {
                Key(145, 88, 22, "V", Grey);
                Text(173, 87, 114, 24, L10n.T("Muted", "Senyap"), 14, Paper, true);
            }
            if (Practice || NightSite >= 0)
            {
                Fill(257, 87, 120, 24, Ink);
                Fill(257, 87, 3, 24, Tide);
                Text(260, 87, 117, 24, Practice ? (NightSite >= 0 ? L10n.T("NIGHT PRACTICE", "LATIHAN MALAM") : L10n.T("PRACTICE", "LATIHAN")) :
                     L10n.T("NIGHT SHIFT", "SYIF MALAM"), 12, Tide, true, true);
            }
            if (Dock)
            {
                Fill(22, 117, 355, 48, Ink);
                string warningText = DockPursuit ? L10n.T("STAIR OPEN    /    SHE IS INSIDE", "TANGGA TERBUKA    /    DIA SUDAH MASUK") :
                    DockAlarm > 0f ? L10n.T("NOISE    /    FOOTSTEPS ON THE STAIR", "BUNYI TAPAK KAKI DI TANGGA") :
                    DockOpen ? L10n.T("LOADING SHUTTER    /    OPEN", "PINTU DOK    /    TERBUKA") : L10n.T("RATCHET    /    RELEASE TO MOVE", "ENGKOL    /    LEPASKAN UNTUK BERGERAK");
                Text(36, 122, 328, 22, warningText, 13, DockPursuit || DockAlarm > 0f ? Danger : Tide, true);
                Fill(36, 148, 326, 6, Rim);
                Fill(36, 148, 326 * Mathf.Clamp01(DockProgress), 6, DockOpen ? Tide : Gold);
            }
            else if (RadioOn || Boosted)
            {
                Fill(22, 117, 234, 26, Ink);
                Text(32, 118, 213, 24, RadioOn ? L10n.T("MANJATEK    /    RADIO LIVE", "MANJATEK    /    RADIO HIDUP") : L10n.T("TORCH    /    SPARE CELL", "LAMPU SULUH    /    BATERI GANTI"), 12, Tide, true);
            }
            if (!hidden)
            {
                Fill(24, h - 33, 153, 5, Ink);
                Fill(24, h - 33, 153 * Mathf.Clamp01(stamina), 5, stamina < .21f ? Gold : Tide);
                Fill(w * .5f - 2, h * .5f - 2, 4, 4, Paper);
                if (!riding && (prompt == 0 || prompt == 4))
                {
                    var target = ObjectivePin(player, goal, leg);
                    string tag = Dock ? (DockOpen ? L10n.T("EXIT", "KELUAR") : L10n.T("CRANK", "ENGKOL")) :
                        target != goal ? (leg < 3 ? L10n.T("WEST UP", "NAIK BARAT") : L10n.T("EAST DN", "TURUN TIMUR")) :
                        NightSite >= 0 && leg == 1 ? L10n.T("LOCKER", "LOKER") : Tags[leg];
                    if (TryGuide(player, target, leg, out var pin))
                    {
                        // Put the live tag below PASS and EAST DOWN, never
                        // on their lettering. The map uses the original goal.
                        if (player.y >= 2f && (leg == 0 || (leg >= 3 && player.z >= 49f)))
                            pin.y = UpperMall.Elevation + 1f;
                        Marker(camera, pin, tag, accent);
                    }
                }
            }
            // Let PA and physical sound captions coexist with E prompts,
            // notices and reduced motion. The mute switch never hides them.
            if (!string.IsNullOrEmpty(SoundCue))
            {
                float cueY = h - (prompt == 10 ? 168f : prompt > 0 ? 137f : 68f);
                if (prompt > 0 && !hidden && !string.IsNullOrEmpty(notice)) cueY -= 41f;
                float maxWidth = Mathf.Min(w - 404f, 720f);
                measureLabel.text = SoundCue;
                style.fontStyle = FontStyle.Normal;
                int size = 17;
                style.fontSize = size;
                while (size > 12 && style.CalcSize(measureLabel).x > maxWidth - 40f) style.fontSize = --size;
                float width = Mathf.Min(maxWidth, Mathf.Ceil(style.CalcSize(measureLabel).x) + 40f);
                float left = (w - width) * .5f;
                Fill(left, cueY, width, 36, Night);
                Fill(left, cueY, 3, 36, Gold);
                Text(left + 9, cueY, width - 18, 36, SoundCue, size, Paper, false, true);
            }
            if (!string.IsNullOrEmpty(notice) && !hidden)
            {
                float messageY = h - (prompt == 10 ? 168f : 137f);
                Fill(w * .5f - 250, messageY, 500, 34, Ink);
                Text(w * .5f - 244, messageY, 488, 34, notice, 14, noticeIsWarning ? Danger : Tide, true, true);
            }
            if (prompt == 10)
            {
                // Feed progress stays visible without obscuring the switches
                // or taking away movement while the shopper closes in.
                float x = w * .5f - 187f, y = h - 123f;
                Fill(x, y, 374, 79, Night);
                Text(x + 14, y + 8, 218, 19, L10n.T("FEED CONTROL   /   PRESS A KEY", "SUIS   /   TEKAN KEKUNCI"), 12, Gold, true);
                for (int i = 0; i < 3; ++i)
                {
                    Key(x + 242 + i * 40, y + 10, 34, i == 0 ? "1" : i == 1 ? "2" : "3", Paper);
                    Fill(x + 14 + i * 72, y + 31, 65, 4, i < relayStep ? Tide : Rim);
                }
                Text(x + 14, y + 44, 169, 23, L10n.T("E  Read Dispatch note", "E  Baca nota Dispatch"), 14, Paper, true);
                Text(x + 202, y + 44, 161, 23, L10n.T("Wrong feed = reset", "Salah = mula semula"), 14, Grey);
            }
            else if (prompt > 10 && !string.IsNullOrEmpty(SidePrompt))
            {
                float x = w * .5f - 171f, y = h - 93f;
                Fill(x, y, 342, 45, Night);
                Key(x + 11, y + 11, 25, "E", Gold);
                Fit(x + 50, y, 282, 45, SidePrompt, 17, Paper);
            }
            else if (prompt > 0 && prompt < Prompts.Length)
            {
                float x = w * .5f - 160f, y = h - 93f;
                Fill(x, y, 320, 45, Night);
                Key(x + 11, y + 11, 25, "E", prompt == 7 ? Danger : Paper);
                Text(x + 50, y, 263, 45, Prompts[prompt], 17, prompt == 7 ? Danger : Paper, true);
            }
            if (danger > .3f && !ReducedMotion)
            {
                var warning = new Color(.64f, .09f, .035f, (danger - .3f) * .65f);
                Fill(0, 0, w, 3, warning);
                Fill(0, h - 3, w, 3, warning);
            }
        }

        // The directory diamond stays at the real objective. In the live
        // view, point through the next opening rather than through its wall.
        // Use authored, stable sightlines on the main path, not a wandering
        // nearest grid cell. No mission state, motion or input lives here.
        internal static Vector3 RoutePin(Vector3 feet, Vector3 target, int leg)
        {
            float x = feet.x, z = feet.z;
            Vector3 At(float px, float pz) => new Vector3(px, target.y, pz);
            if (feet.y < -3f) return target;
            if (feet.y < 2f)
            {
                if (leg < 3)
                {
                    if (z < 13.08f && Mathf.Abs(x) < 6f)
                        return At(-1.95f, Mathf.Abs(x) > 2.68f ? 11.6f : 13.7f);
                    // Keep the pin ahead through the flat comb, until the
                    // moving flight takes over, not behind a boarding player.
                    return At(-5f, Mathf.Abs(x + 5f) > .64f ? 19.3f : 22.1f);
                }
                if ((leg == 3 || leg == 4) && z > 12.5f && z < 26f)
                {
                    // Dismount before turning west. Enter W1, then turn
                    // beyond its jamb but south of the low Cinema bench.
                    if (Mathf.Abs(x) < 7f && z > 19.35f)
                        return At(x < 0f ? -5f : 4f, 17.4f);
                    if (x > -11.2f && z < 19.55f) return At(-12f, 18.2f);
                    if (x < -9f && x > -15f && z < 21.72f) return At(-12f, 22.45f);
                    if (x < -9f && x > -20.35f && z >= 21.72f) return At(-21.6f, 23.08f);
                }
                return target;
            }

            if (leg == 0) return target;
            if (leg == 1 || leg == 2)
            {
                // Clear the desk and the east end of its partition first.
                if (x < -1.25f && z < 36.55f)
                    return x < -3.86f && z > 35.2f ? At(-3.95f, 34.7f) : At(-.65f, 34.8f);
                bool west = target.x < 0f;
                if (z < 38.72f) return At(west ? -.05f : 4.75f, 39.8f);
                if (west) return x > -11.5f ? At(-14.1f, 40.5f) : target;
                if (target.z < 49f) return target; // Locker outside Stores.
                if (x < 7f && z > 48.55f) return At(5f, 46.8f);
                if (z < 49.52f)
                {
                    if (Mathf.Abs(x - 11.5f) > .74f || z < 45.4f) return At(11.5f, 47.3f);
                    if (target.x > 12.5f) return At(11.5f, 50.45f);
                }
                return target;
            }

            // Return through the same Stores door, not its solid west jamb.
            if (x > 7f && z >= 48.55f)
                return At(11.5f, z > 49.32f && Mathf.Abs(x - 11.5f) > 1.35f ? 50.65f : 47.3f);
            if (z >= 38.62f && x > 5.37f) return At(4.75f, 39.8f);
            if (z >= 38.62f && x < -1.25f) return At(.05f, 40.25f);
            return At(5f, Mathf.Abs(x - 5f) > .64f ? 30.45f : 27.35f);
        }

        // Off the signed route, ask the same map probe a player gets with M.
        // Its scratch path is independent of the pursuer's committed route.
        // Never run a path search every repaint, and never display a blocked
        // straight-line fallback when the probe cannot find a walkable corner.
        readonly System.Collections.Generic.List<Vector3> guidePath = new System.Collections.Generic.List<Vector3>(32);
        Vector3 guideOrigin, guideGoal, guideBend, guidePoint, guideProbe;
        int guideLeg = -1;
        bool guideShortcut, guideValid;

        static bool ClearAisle(Vector3 feet, Vector3 point)
        {
            // The gallery and Stores span the whole upper slab north
            // of the lintel. Clip the part below that line to the 13.70 m
            // balcony: a clear cast alone would not prove floor support.
            if (feet.y >= 2f)
            {
                const float lintel = 38.30f, edge = 6.85f;
                var south = feet.z < point.z ? feet : point;
                var north = feet.z < point.z ? point : feet;
                if (south.z < Escalator.TopZ || north.z > 57f ||
                    Mathf.Abs(feet.x) > 16f || Mathf.Abs(point.x) > 16f) return false;
                if (south.z < lintel)
                {
                    float x = north.z <= lintel ? north.x :
                        Mathf.Lerp(south.x, north.x, (lintel - south.z) / (north.z - south.z));
                    if (Mathf.Abs(south.x) > edge || Mathf.Abs(x) > edge) return false;
                }
            }
            return PursuitGrid.CanWalk(feet, point);
        }

        bool TryGuide(Vector3 feet, Vector3 target, int leg, out Vector3 pin)
        {
            pin = target;
            if (Dock) return true;
            var bend = RoutePin(feet, target, leg);
            bool upper = feet.y >= 2f, transit = (leg < 3) != upper;
            // The comb itself is walkable by Escalator.Move, not a flat map
            // cell. Approach it only from the correct, aligned mouth.
            if (transit && Mathf.Abs(feet.x - target.x) <= .64f &&
                Mathf.Abs(feet.z - target.z) < 2.5f)
            {
                pin = bend;
                return true;
            }
            feet.y = upper ? UpperMall.Elevation : 0f;
            bool same = guideLeg == leg && guideGoal == target && guideBend == bend &&
                        guideShortcut == Shortcut && guideOrigin.y == feet.y;
            if (same && feet == guideOrigin)
            {
                pin = guidePoint;
                return guideValid;
            }
            guideLeg = leg;
            guideGoal = target;
            guideBend = bend;
            guideShortcut = Shortcut;
            guideOrigin = feet;
            var approach = target;
            approach.y = feet.y;
            approach.z += transit ? (upper ? 1.30f : -.90f) :
                leg == 6 ? .90f : NightSite == 0 && (leg == 1 || leg == 2) ? 1f : -1f;
            var aim = bend;
            aim.y = feet.y;
            if (bend == target) aim = approach;
            else if (transit && Mathf.Abs(bend.x - target.x) < .01f &&
                     (upper ? bend.z < target.z : bend.z > target.z)) aim = approach;

            if (ClearAisle(feet, aim))
            {
                pin = guidePoint = bend;
                return guideValid = true;
            }
            // Validate a remembered turn on every move, including a strafe
            // around a jamb. Reroute on occlusion, not for every footstep.
            var corner = guidePoint;
            corner.y = feet.y;
            if (same && guideValid && guidePoint != bend &&
                (corner - feet).sqrMagnitude > .36f && ClearAisle(feet, corner))
            {
                pin = guidePoint;
                return true;
            }
            if (same && !guideValid && (feet - guideProbe).sqrMagnitude < .0625f) return false;
            guideProbe = feet;
            if (GhostPursuit.TryMapRoute(feet, approach, guidePath) && guidePath.Count > 1)
            {
                pin = guidePath[1];
                pin.y = target.y;
                guidePoint = pin;
                return guideValid = true;
            }
            return guideValid = false;
        }

        void Marker(Camera camera, Vector3 goal, string label, Color accent)
        {
            Vector3 screen = camera.WorldToViewportPoint(goal);
            float x = screen.x * w, y = (1f - screen.y) * h;
            if (screen.z <= .01f || screen.x < 0f || screen.x > 1f)
            {
                bool right = Vector3.Dot(goal - camera.transform.position, camera.transform.right) > 0;
                x = right ? w - 78 : 78;
                y = h * .49f;
                label = right ? label + "   >" : "<   " + label;
            }
            x = Mathf.Clamp(x, 78, w - 78);
            y = Mathf.Clamp(y, 148f, h - 130f);
            // Measure the bold, fully composed label (including either arrow).
            // A 70-unit half width keeps at least 8 units inside either edge
            // without moving the existing marker point.
            const float maxHalfWidth = 70f, inset = 6f;
            measureLabel.text = label;
            style.fontStyle = FontStyle.Bold;
            int size = 13;
            style.fontSize = size;
            while (size > 10 && style.CalcSize(measureLabel).x > 2f * (maxHalfWidth - inset))
                style.fontSize = --size;
            float halfWidth = Mathf.Clamp(Mathf.Ceil(style.CalcSize(measureLabel).x * .5f) + inset,
                L10n.BM ? 65f : 52f, maxHalfWidth);
            float textWidth = 2f * (halfWidth - inset);
            Fill(x - halfWidth, y - 30, halfWidth * 2, 25, Ink);
            Text(x - halfWidth + inset, y - 30, textWidth, 25, label, size, accent, true, true);
            Fill(x - 2, y - 4, 4, 8, accent);
        }

        public void Slits(float progress)
        {
            float closed = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .77f, progress));
            Color steel = new Color(.011f, .025f, .026f, .995f * closed);
            Color edge = new Color(.17f, .25f, .24f, .58f * closed);
            Fill(0, 0, w, h * .32f, steel);
            Fill(0, h * .68f, w, h * .32f, steel);
            Fill(0, h * .32f, w * .12f, h * .36f, steel);
            Fill(w * .88f, h * .32f, w * .12f, h * .36f, steel);
            for (int i = 0; i <= 3; i++)
            {
                float y = h * (.32f + i * .12f);
                Fill(0, y - 8, w, 16, steel);
                Fill(w * .12f, y + 8, w * .76f, 1.8f, edge);
            }
        }

        // Keep the AI enum label stable for tests and diagnostics. Only F3 is translated.
        static string MoodForDisplay(string state)
        {
            if (!L10n.BM) return state;
            switch (state)
            {
                case "DAZED": return "TERGAMAM";
                case "PATROL": return "MERONDA";
                case "CHASE": return "MENGEJAR";
                case "LAST SEEN": return "LOKASI TERAKHIR";
                case "SEARCH": return "MENCARI";
                case "WITNESSED": return "NAMPAK ANDA BERSEMBUNYI";
                case "OPENING LOCKER": return "MEMBUKA LOKER";
                case "CAUGHT": return "DITANGKAP";
                case "WAITING": return "MENUNGGU";
                default: return state;
            }
        }

        public void Stats(string state, bool sees)
        {
            float x = w - 345;
            Fill(x, 21, 323, 79, Ink);
            Text(x + 12, 28, 307, 20, viewport, 13, Grey);
            Text(x + 12, 50, 307, 20, stats, 14, Paper, true);
            Text(x + 12, 72, 307, 20, "AI   /   " + MoodForDisplay(state) + (sees ? L10n.T("   /   VISIBLE", "   /   KELIHATAN") : ""), 13, sees ? Danger : Tide, true);
        }

        public void Fault(string error)
        {
            Fade(.94f);
            Text(50, h * .5f - 85, w - 100, 35, L10n.T("MALL SCENE COULD NOT LOAD", "PUSAT BELI-BELAH GAGAL DIMUATKAN"), 23, Danger, true);
            style.wordWrap = true;
            Text(50, h * .5f - 44, w - 100, 112, error + L10n.T("\nOpen the Unity Console for details.", "\nBuka konsol Unity untuk butiran."), 17, Paper);
            style.wordWrap = false;
        }
    }
}
