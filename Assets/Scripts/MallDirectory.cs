using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    // The wall outlines come from the same Level colliders as the character.
    // The route comes from the live walkable grid, never a line through shops.
    internal sealed partial class SliceDisplay
    {
        static readonly Color WestFloor = new Color32(69, 52, 36, 255);
        static readonly Color EastFloor = new Color32(31, 57, 81, 255);
        static readonly Color MainFloor = new Color32(34, 62, 62, 255);
        static readonly Color Wall = new Color32(5, 11, 15, 255);
        static readonly Color RouteInk = new Color32(107, 250, 190, 255);
        static readonly Color Pin = new Color32(255, 139, 88, 255);
        static string[] Area => L10n.BM ? AreaMs : AreaEn;
        static readonly string[] AreaEn = { "Dispatch / L2", "Stores / L2", "Stores / L2", "Cinema Walk / West",
                                          "Cinema Walk / West", "Style & Tech / East", "South shutter" };
        static readonly string[] AreaMs = { "Dispatch / Aras 2", "Stor / Aras 2", "Stor / Aras 2", "Cinema Walk / Barat",
                                          "Cinema Walk / Barat", "Style & Tech / Timur", "Pintu gulung selatan" };
        static readonly string[] CoreWest = { "Plot Twist", "Kopi Zzz", "Dr. Aduh", "Resipi Bocor" };
        static readonly string[] CoreEast = { "Teh Lari", "Sepupu Mart", "Lipat Lah", "Skru Longgar" };
        static readonly string[] Numbers = { "01", "02", "03", "04", "05", "06", "07", "08" };
        static readonly Vector3[] Hides = { new Vector3(5,0,-3.5f), new Vector3(-27,0,25), new Vector3(27,0,25) };
        static readonly float[] OuterShops = { 23.30f, 29f, 34.7f };
        readonly List<Bounds> floorBlocks = new List<Bounds>(80), upperBlocks = new List<Bounds>(50);
        readonly List<Vector3> route = new List<Vector3>(80);
        readonly List<Bounds> dockBlocks = new List<Bounds>(48);
        bool surveyedDock, surveyedDoor, surveyedShortcut;
        float ScaleMetres => Dock ? (CoopStores.Expanded ? 13f : 17.60f) : upperPlan ? 11.65f : 8.40f;
        int lastLeg = -1;
        Vector3 lastPlace, lastGoal;
        bool floorBuilt, routeValid, upperPlan, wasInTransit;
        string distanceLabel = "";
        internal int VisitorRecordCount;
        static string[] VisitorHint => L10n.BM ? VisitorHintMs : VisitorHintEn;
        static readonly string[] VisitorHintEn = {
            "Optional: E at cream notices marked 17",
            "Notices  1 / 3    /    Close map, then J to read",
            "Notices  2 / 3    /    Close map, then J to read",
            "Notices  3 / 3    /    Close map, then J to read"
        };
        static readonly string[] VisitorHintMs = {
            "E pada notis krim bertanda 17",
            "Notis 1/3  /  Tutup peta, tekan J",
            "Notis 2/3  /  Tutup peta, tekan J",
            "Notis 3/3  /  Tutup peta, tekan J"
        };
        readonly GUIContent measureLabel = new GUIContent();

        static string Zone(Vector3 p)
        {
            if (p.y < -3f) return L10n.T("Loading bay", "Dok pemunggahan");
            if (p.x > 33f) return L10n.T("ManjaTek / Electronics", "ManjaTek / Elektronik");
            if (p.z < 12.5f && p.x < -9.45f) return L10n.T("Service passage", "Laluan servis");
            if (p.z < 12.5f && p.x < -6f) return L10n.T("Dr. Aduh / Pharmacy", "Dr. Aduh / Farmasi");
            if (p.z > 27.2f && p.z < 30.8f && p.x > 20.8f && p.x < 24.9f) return L10n.T("Security room", "Bilik Kawalan");
            if (BetweenFloors(p)) return p.x < 0f ? L10n.T("West escalator", "Eskalator barat") : L10n.T("East escalator", "Eskalator timur");
            if (p.y >= 2f)
            {
                if (p.z < 32f) return L10n.T("Upper landing", "Pelantar atas");
                if (p.z < 38.3f) return "Dispatch";
                return p.z > 49f && p.x > 7f ? L10n.T("Stores", "Stor") : L10n.T("Upper gallery", "Galeri atas");
            }
            if (p.z < 12.5f) return p.z < -8.5f ? L10n.T("South entrance", "Pintu masuk selatan") : L10n.T("Pharmacy arcade", "Arked farmasi");
            if (p.z < 20f) return L10n.T("Main concourse", "Ruang legar utama");
            if (p.x <= -7f) return L10n.T("Cinema Walk / West", "Cinema Walk / Barat");
            if (p.x >= 7f) return L10n.T("Style & Tech / East", "Style & Tech / Timur");
            return p.z >= 31.5f ? L10n.T("North passage", "Laluan utara") : L10n.T("Central atrium", "Atrium tengah");
        }

        void SurveyFloor()
        {
            dockBlocks.Clear();
            surveyedDock = Dock;
            surveyedDoor = DockOpen;
            surveyedShortcut = Shortcut;
            lastLeg = -1;
            floorBlocks.Clear();
            upperBlocks.Clear();
#if UNITY_6000_7_OR_NEWER
            var colliders = Object.FindObjectsByType<BoxCollider>();
#else
            var colliders = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
#endif
            foreach (var c in colliders)
            {
                if (!c.enabled || c.isTrigger || c.gameObject.layer != 8) continue;
                var b = c.bounds;
                if (Dock && b.max.y > -5.88f && b.min.y < -4.2f && b.max.z > 11f && b.min.z < 38f)
                    dockBlocks.Add(b);
                if (b.max.y > 4.12f && b.min.y < 5.80f && b.max.z >= 29f && b.min.z <= 57.3f &&
                    b.max.x > -16.4f && b.min.x < 16.4f)
                {
                    // Clip long, ground-floor return walls to the upper deck.
                    float left = Mathf.Max(b.min.x, -16.4f), right = Mathf.Min(b.max.x, 16.4f);
                    float z1 = Mathf.Max(b.min.z, 29f), z2 = Mathf.Min(b.max.z, 57.3f);
                    upperBlocks.Add(new Bounds(new Vector3((left+right)*.5f,4f,(z1+z2)*.5f),
                                               new Vector3(right-left,1f,z2-z1)));
                }
                if (b.max.y < .12f || b.min.y > 1.8f || b.max.x < -37f || b.min.x > 37f ||
                    b.max.z < -13f || b.min.z > 39f) continue;
                floorBlocks.Add(b);
            }
            floorBuilt = true;
        }

        void Chart(Vector3 player, Vector3 goal, int leg)
        {
            bool inTransit = BetweenFloors(player);
            player.y = goal.y = Dock ? -6f : upperPlan ? 4f : 0f;
            if (lastLeg == leg && wasInTransit == inTransit && (player - lastPlace).sqrMagnitude < .16f &&
                (goal - lastGoal).sqrMagnitude < .01f) return;
            lastLeg = leg;
            wasInTransit = inTransit;
            lastPlace = player;
            lastGoal = goal;
            route.Clear();
            if (inTransit)
            {
                routeValid = true;
                route.Add(player);
                route.Add(player.x < 0f ? SliceProps.UpLanding + Vector3.forward * 8.5f :
                                         SliceProps.DownLanding + Vector3.back * 8.5f);
                distanceLabel = player.x < 0f ? L10n.T("Ride north to the upper landing.", "Naik ke pelantar atas di utara.") : L10n.T("Ride south to the main concourse.", "Turun ke ruang legar di selatan.");
                return;
            }
            bool hiding = false;
            foreach (var locker in Hides)
            {
                if ((player - locker).sqrMagnitude > .15f) continue;
                player = locker + Vector3.left * (Mathf.Sign(locker.x) * .85f);
                hiding = true;
                break;
            }
            // Target a legal interaction point on the aisle side of each prop.
            bool changeFloor = (leg < 3) != upperPlan;
            goal.z += Dock ? (DockOpen ? 0f : -1.25f) : changeFloor ? (upperPlan ? 1.30f : -.90f) :
                leg == 6 ? .90f : NightSite == 0 && (leg == 1 || leg == 2) ? 1f : -1f;
            routeValid = GhostPursuit.TryMapRoute(player, goal, route) && route.Count > 0;
            if (!routeValid) { distanceLabel = L10n.T("Move into an aisle to find a route.", "Cari laluan dari lorong."); return; }
            float metres = 0f;
            for (int i = 1; i < route.Count; ++i) metres += Vector3.Distance(route[i-1], route[i]);
            distanceLabel = hiding ? L10n.T("Leave the locker to follow the route.", "Keluar dari loker untuk ikut laluan.") :
                metres < 1.2f ? (changeFloor ? L10n.T("Step onto the moving escalator.", "Naik eskalator yang bergerak.") :
                    leg == 4 ? L10n.T("Use keys 1, 2 and 3 at the panel.", "Tekan kekunci 1, 2 dan 3 di panel.") : L10n.T("Nearby  /  Look for the E prompt", "Berdekatan  /  Cari arahan E")) :
                Mathf.CeilToInt(metres) + L10n.T(" m  /  Follow the green line", " m  /  Ikut garisan hijau");
        }

        // Screen-safe width and height: Begin scales the smallest window dimension
        // to a minimum 1024 x 640 canvas. North is always +Z; labels never rotate.
        public void Map(Vector3 player, Vector3 goal, int leg, float heading = float.NaN, string savedOrder = "")
        {
            if(player.y< -8.5f){ParkMap18(player,Vector3.zero,false);return;}
            leg = Mathf.Clamp(leg, 0, Steps.Length - 1);
            upperPlan = player.y >= 2f;
            goal = ObjectivePin(player, goal, leg);
            if (!floorBuilt || Dock != surveyedDock || DockOpen != surveyedDoor ||
                Shortcut != surveyedShortcut) SurveyFloor();
            Chart(player, goal, leg);
            float x = (w - 988f) * .5f, y = (h - 600f) * .5f;
            var origin = new Vector2(x + 318f, y + 306f);
            Fade(.83f);
            Fill(x, y, 988, 600, Night);
            Fill(x, y, 988, 3, Tide);
            Fill(x + 634, y + 66, 1, 511, Rim);
            Fill(x + 22, y + 61, 944, 1, Rim);
            Text(x + 23, y + 13, 240, 37, Dock ? L10n.T("B1 / LOADING", "B1 / DOK") : upperPlan ? L10n.T("LEVEL 2", "ARAS 2") : L10n.T("GROUND FLOOR", "ARAS BAWAH"), 25, Paper, true);
            Text(x + 264, y + 14, 246, 37, L10n.T("GALERI SERI    /    MALL DIRECTORY", "GALERI SERI    /    DIREKTORI"), 13, Grey, true);
            if (!Dock || VisitorRecordCount > 0)
                Fit(x + 522, y + 14, 246, 37, VisitorHint[Mathf.Clamp(VisitorRecordCount,0,3)], 13, Gold);
            Key(x + 786, y + 22, 62, "M / ESC", Tide);
            Text(x + 856, y + 18, 113, 30, L10n.T("Close map", "Tutup peta"), 15, Paper, true);

            if (Dock) DrawDock(origin);
            else if (upperPlan) DrawUpper(origin);
            else
            {
                DrawFloor(origin);
                DrawStores(x, y, origin);
            }
            if (!Dock) DrawEscalators(origin);
            if (routeValid)
            {
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 1; i < route.Count; i++)
                        Stroke(Project(origin, route[i-1]), Project(origin, route[i]),
                               layer == 0 ? 6.5f : 3.25f, layer == 0 ? Wall : RouteInk);
            }
            if (!Dock && !upperPlan) foreach (var locker in Hides) LockerPin(Project(origin, locker));
            var g = Project(origin, goal);
            Diamond(g, 16, Wall);
            Diamond(g, 11, Pin);
            var mark = Project(origin, player);
            if (!float.IsNaN(heading))
            {
                float a = heading * Mathf.Deg2Rad;
                var tip = mark + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 15f;
                Stroke(mark, tip, 6f, Wall);
                Stroke(mark, tip, 3f, RouteInk);
            }
            Fill(mark.x - 7.5f, mark.y - 7.5f, 15, 15, Wall);
            Fill(mark.x - 5, mark.y - 5, 10, 10, RouteInk);
            if ((mark - g).sqrMagnitude < 20f * 20f)
            {
                // Target marker stays visible behind the player at the interaction point.
                Fill(mark.x - 3, mark.y - 3, 6, 6, Pin);
            }
            Fill(x + 23, y + 547, 590, 1, Rim);
            Fill(x + 32, y + 565, 10, 10, RouteInk);
            Text(x + 50, y + 558, 88, 24, L10n.T("You", "Anda"), 14, Paper, true);
            Diamond(new Vector2(x + 135, y + 570), 10, Pin);
            Text(x + 150, y + 558, 115, 24, L10n.T("Objective", "Tugas"), 14, Paper, true);
            if (Dock)
            {
                Fill(x + 258, y + 564, 9, 13, East);
                Text(x + 276, y + 558, 101, 24, L10n.T("Return lift", "Lif kembali"), 14, Paper, true);
            }
            else if (upperPlan)
            {
                Fill(x + 258, y + 564, 9, 13, East);
                Text(x + 276, y + 558, 101, 24, L10n.T("Escalator", "Eskalator"), 14, Paper, true);
            }
            else
            {
                LockerPin(new Vector2(x + 263, y + 570));
                Text(x + 276, y + 558, 113, 24, L10n.T("Locker", "Loker"), 14, Paper, true);
            }
            Fill(x + 381, y + 568, 27, 3, RouteInk);
            Text(x + 416, y + 558, 156, 24, L10n.T("Walking route", "Laluan"), 14, Grey, true);
            Text(x + 560, y + 558, 55, 24, L10n.T("N  ^", "U  ^"), 14, Grey, true);

            float sx = x + 654f;
            Text(sx, y + 77, 310, 18, L10n.T("YOU ARE HERE", "ANDA DI SINI"), 12, Tide, true);
            Text(sx, y + 95, 320, 36, Zone(player), 23, Paper, true);
            Fill(sx, y + 141, 313, 86, Dim);
            Fill(sx, y + 141, 3, 86, Pin);
            Text(sx + 13, y + 149, 295, 18, Chapters[leg] + "    /    " +
                (Dock ? L10n.T("Service exit / B1", "Pintu servis / B1") : NightSite >= 0 && (leg == 1 || leg == 2) ?
                 NightRoom + L10n.T(" / L2", " / Aras 2") : Area[leg]), 13, Pin, true);
            Text(sx + 13, y + 168, 296, 24, CurrentTask(player, leg), 16, Paper, true);
            Text(sx + 13, y + 194, 296, 22, distanceLabel, 14, routeValid ? RouteInk : Grey);
            if (Dock)
            {
                Text(sx, y + 244, 308, 20, L10n.T("B1    /    SHUTTER RELEASE", "B1    /    BUKA PINTU GULUNG"), 12, Gold, true);
                Fill(sx, y + 270, 310, 1, Rim);
                Text(sx, y + 282, 313, 23, DockOpen ? L10n.T("SHUTTER CLEAR", "PINTU TERBUKA") : L10n.T("HOLD E AT THE CRANK", "TAHAN E PADA ENGKOL"), 15, Tide, true);
                Text(sx, y + 307, 313, 23, DockOpen ? L10n.T("Cross the opening, then press E to escape.", "Lalui pintu, kemudian tekan E untuk keluar.") :
                    L10n.T("Let go to move. The ratchet holds.", "Lepaskan untuk bergerak. Pintu tak jatuh."), 14, Paper);
                Fill(sx, y + 339, 309, 6, Rim);
                Fill(sx, y + 339, 309 * Mathf.Clamp01(DockProgress), 6, Tide);
                Text(sx, y + 368, 313, 23, L10n.T("STAFF STAIR", "TANGGA STAF"), 15, Danger, true);
                Text(sx, y + 395, 313, 23, L10n.T("She can follow the sound into the bay.", "Dia boleh ikut bunyi itu hingga ke dok."), 14, Paper);
                Text(sx, y + 439, 313, 23, L10n.T("RETURN LIFT", "LIF KEMBALI"), 15, East, true);
                Text(sx, y + 466, 313, 23, L10n.T("Press E at the south doors to return to G.", "Tekan E di pintu selatan untuk ke G."), 14, Paper);
            }
            else if (upperPlan)
            {
                Text(sx, y + 244, 308, 20, L10n.T("AFTER-HOURS ACCESS", "AKSES SELEPAS WAKTU OPERASI"), 12, Grey, true);
                Fill(sx, y + 270, 310, 1, Rim);
                Text(sx, y + 282, 312, 25, L10n.T("01   /   DISPATCH", "01   /   PAS DISPATCH"), 15, Gold, true);
                Text(sx, y + 310, 313, 24, L10n.T("Collect the pass and note the feed order.", "Ambil pas dan catat urutan suis."), 14, Paper);
                Text(sx, y + 354, 312, 25, NightSite < 0 ? L10n.T("02   /   STORES", "02   /   STOR") :
                     leg == 0 ? L10n.T("02   /   ASSIGNED CABINET", "02   /   KABINET YANG DITETAPKAN") : NightSite == 0 ? L10n.T("02   /   WEST GALLERY", "02   /   GALERI BARAT") :
                     NightSite == 1 ? L10n.T("02   /   STORES ENTRANCE", "02   /   PINTU STOR") : L10n.T("02   /   STORES EAST AISLE", "02   /   LORONG TIMUR STOR"), 15, East, true);
                Text(sx, y + 382, 313, 24, NightSite < 0 ? L10n.T("Unlock the fuse locker with the pass.", "Guna pas untuk buka loker fius.") :
                     leg == 0 ? L10n.T("Dispatch will give you a locker location.", "Semak lokasi loker di Dispatch.") :
                     NightSite == 0 ? L10n.T("Left of Dispatch, facing the gallery seats.", "Kiri Dispatch, menghadap kerusi galeri.") :
                     NightSite == 1 ? L10n.T("Outside Stores, left of the doorway.", "Di luar stor, sebelah kiri pintu.") :
                     L10n.T("Inside Stores, at the back on the right.", "Di dalam stor, belakang sebelah kanan."), 14, Paper);
                Text(sx, y + 426, 312, 25, L10n.T("03   /   EAST ESCALATOR", "03   /   ESKALATOR TIMUR"), 15, Tide, true);
                Text(sx, y + 454, 313, 24, L10n.T("Return to Cinema Walk on the ground floor.", "Kembali ke Cinema Walk di aras bawah."), 14, Paper);
                Text(sx, y + 487, 313, 24, L10n.T("She can follow you upstairs.", "Dia boleh ikut anda naik."), 14, Grey);
            }
            else DrawDirectory(sx, y);
            Fill(sx, y + 546, 313, 1, Rim);
            if (!string.IsNullOrEmpty(savedOrder) && leg < 5)
            {
                Text(sx, y + 558, 164, 24, L10n.T("SAVED FEED ORDER", "URUTAN SUIS"), 13, Gold, true);
                Text(sx + 161, y + 555, 149, 28, savedOrder, 19, Paper, true, true);
            }
            else Text(sx, y + 558, 318, 24, Dock ? L10n.T("Your card still works at the south exit.", "Kad masih sah di pintu selatan.") :
                L10n.T("The south exit needs power and your card.", "Pintu selatan perlukan kuasa dan kad."), 14, Grey);
        }

        void DrawDirectory(float sx, float y)
        {
            Text(sx, y + 241, 307, 20, L10n.T("SHOP DIRECTORY", "DIREKTORI KEDAI"), 12, Grey, true);
            for (int side = -1; side <= 1; side += 2)
            {
                float column = sx + (side < 0 ? 0 : 162);
                Color tint = side < 0 ? Gold : East;
                Fill(column, y + 269, 151, 2, tint);
                Text(column, y + 275, 154, 24, side < 0 ? "CINEMA WALK" : "STYLE & TECH", 14, tint, true);
                for (int i = 0; i < 8; i++)
                {
                    float row = y + 301 + i * 19.5f;
                    Text(column, row, 23, 23, Numbers[i], 12, tint, true);
                    string label = MallWingStores.Label(side, i);
                    Fit(column + 23, row, 129, 23, label, 13, Paper);
                }
            }
            Fill(sx, y + 462, 310, 1, Rim);
            Fit(sx, y + 468, 312, 18, L10n.T("CCTV    /    Security room: R to lure her east", "CCTV / Bilik Kawalan: R umpan ke timur"), 13, Gold);
            Fit(sx, y + 486, 312, 18, Boosted ? L10n.T("06    /    ManjaTek: spare cell fitted", "06 / ManjaTek: bateri ganti dipasang") :
                L10n.T("06    /    ManjaTek: radio and spare torch cell", "06 / ManjaTek: radio dan bateri ganti"), 13, East);
            Fit(sx, y + 504, 312, 18, Shortcut ? L10n.T("Dr. Aduh    /    West shortcut open", "Dr. Aduh / Jalan pintas barat dibuka") :
                L10n.T("Dr. Aduh    /    Open the west shortcut inside", "Dr. Aduh / Buka jalan pintas barat di dalam"), 13, Tide);
            Fit(sx, y + 522, 312, 18, L10n.T("B1    /    East lift: keycard needed", "B1 / Lif timur: perlu kad akses"), 13, Gold);
        }

        void Fit(float x, float y, float width, float height, string label, int size, Color color)
        {
            measureLabel.text = label;
            style.fontStyle = FontStyle.Normal;
            style.fontSize = size;
            while (size > 10 && style.CalcSize(measureLabel).x > width) style.fontSize = --size;
            Text(x, y, width, height, label, size, color);
        }

        Vector2 Project(Vector2 o, Vector3 p) =>
            new Vector2(o.x + p.x * ScaleMetres, o.y - (p.z - (Dock ? 24.5f : upperPlan ? 40f : 12.75f)) * ScaleMetres);

        void Region(Vector2 o, float x, float z, float width, float depth, Color color)
        {
            var top = Project(o, new Vector3(x, 0, z + depth));
            Fill(top.x, top.y, Mathf.Max(1.7f, width * ScaleMetres), Mathf.Max(1.7f, depth * ScaleMetres), color);
        }

        void DrawDock(Vector2 o)
        {
            Region(o, -9f, 12f, 18f, 25f, MainFloor);
            if(CoopStores.Expanded)
            {
                Region(o,CoopWingLayout.PlantLeft,CoopWingLayout.PlantBack,
                    CoopWingLayout.PlantRight-CoopWingLayout.PlantLeft,
                    CoopWingLayout.PlantFront-CoopWingLayout.PlantBack,EastFloor);
                Region(o,9,CoopWingLayout.PlantNorth-CoopWingLayout.Half,.20f,CoopWingLayout.Door,Tide);
                Region(o,9,CoopWingLayout.PlantSouth-CoopWingLayout.Half,.20f,CoopWingLayout.Door,Tide);
            }
            for (int i = 0; i < dockBlocks.Count; i++)
            {
                Bounds b = dockBlocks[i];
                Region(o, b.min.x, b.min.z, b.size.x, b.size.z, Wall);
            }
            Vector2 lift = Project(o, new Vector3(0f,-6f,12.8f));
            Fill(lift.x - 21, lift.y - 4, 42, 8, East);
            Vector2 stair = Project(o, new Vector3(-5f,-6f,14.5f));
            Fill(stair.x - 5, stair.y - 5, 10, 10, Danger);
            Vector2 gate = Project(o, new Vector3(0f,-6f,31.8f));
            if(CoopStores.Expanded)
            {
                // Do not put labels over the plant's west entrance or off the map.
                Text(o.x-126,lift.y+16,104,22,L10n.T("STAFF STAIR", "TANGGA STAF"),12,Danger,true,true);
                Text(o.x-18,lift.y+16,100,22,L10n.T("LIFT 04 / G", "LIF 04 / G"),12,East,true,true);
                Text(o.x-114,gate.y-26,68,20,L10n.T("CRANK", "ENGKOL"),11,Gold,true,true);
                Text(o.x+37,gate.y-26,76,20,L10n.T("SHUTTER", "PINTU"),11,DockOpen?Tide:Pin,true,true);
                Fill(gate.x-29,gate.y-1.5f,58,3,DockOpen?Tide:Pin);
                return;
            }
            Text(o.x + 171, lift.y - 11, 111, 22, L10n.T("LIFT TO G", "LIF KE G"), 12, East, true);
            Text(o.x - 277, stair.y - 11, 104, 22, L10n.T("STAFF STAIR", "TANGGA STAF"), 12, Danger, true);
            Text(o.x + 171, gate.y - 11, 111, 22, L10n.T("SHUTTER", "PINTU"), 12, DockOpen ? Tide : Pin, true);
            Text(o.x - 277, gate.y - 3, 104, 22, L10n.T("CRANK", "ENGKOL"), 12, Gold, true);
        }

        void DrawUpper(Vector2 o)
        {
            Region(o, -6.85f, 29f, 13.70f, 9.30f, MainFloor);
            Region(o, -16f, 38.30f, 32f, 18.70f, MainFloor);
            Region(o, 7f, 49f, 9f, 8f, EastFloor);
            Region(o, -6.85f, 32.2f, 5.85f, 5.70f, WestFloor);
            for (int i = 0; i < upperBlocks.Count; ++i)
            {
                Bounds b = upperBlocks[i];
                Region(o, b.min.x, b.min.z, b.size.x, b.size.z, Wall);
            }

            var stores = Project(o, new Vector3(11.5f, 0f, 57f));
            Text(stores.x - 57, stores.y - 24, 114, 20, L10n.T("STORES", "STOR"), 12, East, true, true);
            var desk = Project(o, new Vector3(-6.85f, 0f, 36f));
            Text(desk.x - 126, desk.y - 11, 112, 22, L10n.T("DISPATCH", "PAS DISPATCH"), 12, Gold, true, true);
            Fill(desk.x - 21, desk.y - 1, 24, 2, Gold);
            var gallery = Project(o, new Vector3(-5, 0f, 51.3f));
            Text(gallery.x - 84, gallery.y - 11, 168, 22, L10n.T("UPPER GALLERY", "GALERI ATAS"), 13, Grey, true, true);
        }

        void DrawEscalators(Vector2 o)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float lane = side * 5f;
                Region(o, lane - 1.05f, 20.50f, 2.10f, 8.50f, Dim);
                for (int i = 0; i < 3; ++i)
                {
                    var at = Project(o, new Vector3(lane, 0f, 22.25f + i * 2.15f));
                    Stroke(at + new Vector2(-4, -2 * side), at + new Vector2(0, 2 * side), 1.7f, East);
                    Stroke(at + new Vector2(4, -2 * side), at + new Vector2(0, 2 * side), 1.7f, East);
                }
                var label = Project(o, new Vector3(lane, 0f, 24.45f));
                float left = upperPlan ? label.x + (side < 0 ? -105 : 20) : label.x + (side < 0 ? -26 : -2);
                if (L10n.BM && !upperPlan && side<0) left-=12;
                float top = upperPlan ? label.y - 10 : label.y - 26;
                float width = upperPlan ? 85 : (L10n.BM ? 40 : 28);
                Fill(left, top, width, 16, Night);
                Text(left, top, width, 16, upperPlan ? (side < 0 ? L10n.T("WEST / UP", "BARAT / NAIK") : L10n.T("EAST / DOWN", "TIMUR / TURUN")) :
                     (side < 0 ? L10n.T("UP", "NAIK") : L10n.T("DN", "TURUN")), 10, East, true, true);
            }
        }

        void DrawFloor(Vector2 o)
        {
            Region(o, -33, 12.5f, 66, 25.5f, MainFloor);
            Region(o, -6, -12.5f, 12, 25f, MainFloor);
            Region(o, -33, 20, 26, 18, WestFloor);
            Region(o, 7, 20, 26, 18, EastFloor);
            Region(o, 33f, 20.55f, 3.45f, 5.50f, EastFloor);
            Region(o, -9.45f, .075f, 3.45f, 6.1f, WestFloor);
            Region(o, -15.05f, 2.15f, 5.6f, 1.9f, MainFloor);
            Region(o, -15.05f, 4.05f, 1.9f, 8.45f, MainFloor);
            if(CoopStores.Expanded)
            {
                Region(o,CoopWingLayout.CourtLeft,CoopWingLayout.CourtBack,
                    CoopWingLayout.CourtRight-CoopWingLayout.CourtLeft,
                    CoopWingLayout.CourtFront-CoopWingLayout.CourtBack,WestFloor);
                Region(o,CoopWingLayout.CourtWest-CoopWingLayout.Half,12.30f,CoopWingLayout.Door,.20f,Tide);
                Region(o,CoopWingLayout.CourtEast-CoopWingLayout.Half,12.30f,CoopWingLayout.Door,.20f,Tide);
            }
            for (int i = 0; i < floorBlocks.Count; i++)
            {
                Bounds b = floorBlocks[i];
                Region(o, b.min.x, b.min.z, b.size.x, b.size.z, Wall);
            }
            var security = Project(o, new Vector3(23.58f,0,29.62f));
            Fill(security.x - 5, security.y - 5, 10, 10, Gold);
            Text(security.x - 44, security.y - 21, 70, 16, "CCTV", 11, Gold, true, true);
            var lift = Project(o, new Vector3(11f,0,12.87f));
            Fill(lift.x - 12, lift.y - 2, 24, 4, Gold);
            if(CoopStores.Expanded) Text(lift.x-43,lift.y+8,46,16,"04 / B1",11,Gold,true,true);
            else Text(lift.x - 22, lift.y + 5, 44, 16, "B1", 12, Gold, true, true);
            // Small floor stamps keep every route and door visible.
            var north = Project(o, new Vector3(0, 0, 34.3f));
            Text(north.x - 53, north.y - 8, 106, 16, L10n.T("NORTH LINK", "LALUAN UTARA"), 10, Grey, true, true);
            var pharmacy = Project(o, new Vector3(0, 0, 10.9f));
            Text(pharmacy.x - 44, pharmacy.y - 7, 88, 14, "FARMASI", 10, Tide, true, true);
            var centre = Project(o, new Vector3(0, 0, 16.2f));
            Text(centre.x - 63, centre.y - 9, 126, 18, L10n.T("CONCOURSE", "RUANG LEGAR"), 11, Grey, true, true);
        }

        void DrawStores(float x, float y, Vector2 o)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Color tint = side < 0 ? Gold : East;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 at = i < 5 ? new Vector3(side * (10 + 5*i), 0, 38)
                                       : new Vector3(side * 33, 0, OuterShops[i-5]);
                    Vector2 pin = Project(o, at);
                    // Give the walk-in wing shops legible names instead
                    // of a numbered badge over the active sliding threshold.
                    if (CoopNetClient.Active && (side<0 ? i==6 : i==5))
                    {
                        float width=side<0?40f:76f;
                        float px=pin.x-side*(side<0?27f:37f), py=pin.y-side*14f;
                        Fill(px-width*.5f,py-8,width,16,tint);
                        Text(px-width*.5f,py-8,width,16,side<0?"CSG":"MANJATEK",11,Wall,true,true);
                        continue;
                    }
                    if (i < 5) pin.y -= 15f; else pin.x += side * 16f;
                    Fill(pin.x-11, pin.y-8, 22, 16, tint);
                    Text(pin.x-11, pin.y-8, 22, 16, Numbers[i], 11, Wall, true, true);
                }
                float left = o.x + (side < 0 ? -284 : CoopNetClient.Active ? 89 : 79);
                var wing = Project(o, new Vector3(side * 19.6f, 0, 22.4f));
                Text(wing.x - 81, wing.y - 9, 162, 18, side < 0 ? "CINEMA WALK" : "STYLE & TECH", 12, tint, true, true);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 shop = Project(o, new Vector3(6f * side, 0, (i-1.5f)*6.25f));
                    bool accessible = (side<0 && i==2) ||
                        (CoopNetClient.Active && (side<0 ? i==0 : i==1 || i==3));
                    // Keep east unit names in the strip between the pharmacy
                    // and the new court, clear of the desks and their pins.
                    if(side>0 && CoopStores.Expanded)
                    {
                        string tag=i==0?"T. LARI":i==1?"SEPUPU":i==2?"LIPAT":"SKRU";
                        Fill(shop.x+2,shop.y-8,47,16,Night);
                        Text(shop.x+2,shop.y-8,47,16,tag,10,accessible?Tide:Paper,true,true);
                        continue;
                    }
                    if (!accessible) Fill(shop.x + (side < 0 ? -20 : 2), shop.y - 1, 18, 2, Rim);
                    Fit(left, shop.y - 11, side < 0 ? 147 : 169, 22, (side < 0 ? CoreWest : CoreEast)[i],
                        14, accessible ? Tide : Paper);
                }
            }
            Text(o.x - 54, y + 521, 108, 20, "KELUAR", 13, Pin, true, true);
        }

        static void LockerPin(Vector2 p)
        {
            Fill(p.x - 6, p.y - 7, 12, 14, Wall);
            Fill(p.x - 4, p.y - 5, 8, 10, Paper);
            Fill(p.x - 2, p.y - 3, 4, 1.7f, Wall);
        }

        static void Diamond(Vector2 p, float size, Color tint)
        {
            Matrix4x4 save = GUI.matrix;
            try
            {
                GUI.matrix = save * Matrix4x4.TRS(new Vector3(p.x, p.y, 0), Quaternion.Euler(0, 0, 45), Vector3.one);
                Fill(-size * .5f, -size * .5f, size, size, tint);
            }
            finally { GUI.matrix = save; }
        }

        static void Stroke(Vector2 from, Vector2 to, float size, Color color)
        {
            Vector2 d = to - from;
            float length = d.magnitude;
            if (length < .05f) return;
            Matrix4x4 save = GUI.matrix;
            try
            {
                GUI.matrix = save * Matrix4x4.TRS(new Vector3(from.x, from.y, 0),
                    Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
                Fill(-.5f * size, -.5f * size, length + size, size, color);
            }
            finally { GUI.matrix = save; }
        }
    }
}
