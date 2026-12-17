// BM world art: selected locally before scene load. Asset IDs stay stable.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // Art is from this game's own Blender exports. World boxes are deliberately
    // separate from render meshes: the ghost must not catch on a hinge or screw.
    internal sealed partial class SliceProps : IDisposable
    {
        // Reach points lie just outside the collision shells so rays never
        // hit the cabinet they are meant to select. The item itself sits inside.
        internal static readonly Vector3 Pass = new Vector3(-3f, 5.21f, 35.63f);
        internal static readonly Vector3 Diagram = new Vector3(-4.65f, 5.32f, 35.73f);
        internal static readonly Vector3 Fuse = new Vector3(11.5f, 5.22f, 54.69f);
        internal static readonly Vector3 Relay = new Vector3(-20.94f, 1.23f, 29.78f);
        internal static readonly Vector3 UpLanding = new Vector3(-5f, 0f, 20.50f);
        internal static readonly Vector3 DownLanding = new Vector3(5f, 4f, 29f);
        internal static readonly Vector3 Breaker = new Vector3(-22f, 1.23f, 30f);
        internal static readonly Vector3 Keycard = new Vector3(22f, 1.10f, 30f);
        internal static readonly Vector3 Exit = new Vector3(0, 0, -11.8f);
        internal static readonly Vector3 Locker = new Vector3(5f, 0f, -3.5f);
        internal static readonly Vector3 Approach = new Vector3(4.15f, 0f, -3.5f);
        static readonly Vector3[] Cabinets = { Locker, new Vector3(-27f, 0, 25f), new Vector3(27f, 0, 25f) };
        readonly Transform root, fuse, lever, shutter, keycard, stockDoor, installedFuse, pass;
        readonly GameObject dispatch, stock, relayPanel;
        readonly Transform stockBlock;
        Transform[] switches = new Transform[3];
        float[] switchTravel = new float[3];
        float openTravel;
        bool unlocked;
        int contacts;
        readonly Transform[] doors = new Transform[Cabinets.Length];
        readonly Material signal, releaseSignal;
        readonly Light exitLight, surgeLight, securityLight;
        int activeLocker;
        internal Transform LockerDoor => doors[activeLocker];
        public int LockerCount => doors.Length;
        public Vector3 LockerHide(int index) => Cabinets[index];
        public Vector3 LockerApproach(int index) => Cabinets[index] + LockerFront(index) * .85f;
        public Vector3 LockerTarget(int index) => Cabinets[index] + LockerFront(index) * .49f + Vector3.up * 1.36f;
        public Transform LockerDoorAt(int index) => doors[index];
        public float LockerYaw(int index) => Cabinets[index].x < 0 ? 90f : -90f;
        static Vector3 LockerFront(int index) => Cabinets[index].x < 0 ? Vector3.right : Vector3.left;

        public void SetActiveLocker(int index)
        {
            if ((uint)index >= (uint)doors.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (index == activeLocker) return;
            doors[activeLocker].localRotation = Quaternion.identity;
            activeLocker = index;
        }

        readonly List<Object> generated = new List<Object>();
        readonly Shader lit;
        float leverProgress, shutterProgress, surge;
        bool powered;
        public bool ReducedMotion { get; set; }

        public SliceProps(Transform parent)
        {
            root = Node("Pharmacy | interactive set", parent, Vector3.zero);
            lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("URP/Lit was not included. Prepare the Pharmacy project first.");
            var pieces = ReadBlenderProps("InteractionProps");

            var deskPosition = new Vector3(Pass.x, 4f, 36f);
            var diagramPosition = new Vector3(Diagram.x, 4f, 36f);
            var storesPosition = new Vector3(Fuse.x, 4f, 55f);
            var relayPosition = new Vector3(Relay.x, 0f, 30.09f);
            dispatch = LastShutterQuestProps.Console(root, deskPosition, 180f);
            shiftDiagram = LastShutterQuestProps.Diagram(root, diagramPosition, 180f);
            stock = LastShutterQuestProps.Cabinet(root, storesPosition, 180f);
            relayPanel = LastShutterQuestProps.Component(root, relayPosition, 180f);
            pass = Part(dispatch, "Pass");
            stockDoor = Part(stock, "Door");
            fuse = Part(stock, "Fuse");
            for (int i = 0; i < switches.Length; ++i)
                switches[i] = Part(relayPanel, "Switch" + (i + 1));
            Block("Dispatch desk", deskPosition + Vector3.up * .73f, new Vector3(1.14f, 1.46f, .64f));
            Block("Feed order stand", diagramPosition + Vector3.up * .825f, new Vector3(.66f, 1.65f, .44f));
            stockBlock = Block("Stores locker", storesPosition + Vector3.up * .88f, new Vector3(.81f, 1.76f, .52f));
            Block("Feed control", relayPosition + Vector3.up * .845f, new Vector3(.92f, 1.69f, .46f));

            // Reuse the original cartridge model for the mounted view only.
            // There is no second pickup or inactive geometry at the pharmacy.
            installedFuse = pieces["fuse"];
            installedFuse.localPosition = relayPosition + new Vector3(0f, .78f, -.14f);
            installedFuse.gameObject.SetActive(false);

            Material steel = Paint(new Color32(85, 104, 105, 255), .53f, .39f);
            Material shadow = Paint(new Color32(28, 39, 43, 255), .52f, .28f);
            Material brass = Paint(new Color32(188, 146, 82, 255), .61f, .48f);
            Material stripe = Paint(new Color32(183, 71, 39, 255), .13f, .32f);

            var panel = pieces["breaker"];
            panel.localPosition = Breaker;
            lever = pieces["breakerLever"];
            lever.SetParent(panel, false);
            lever.localPosition = new Vector3(.118f, .012f, -.091f);
            lever.localRotation = Quaternion.Euler(-34f, 0f, 0f);
            var station = Node("Cinema Walk | power distribution", root, new Vector3(Breaker.x, 0, Breaker.z));
            Box(station, "Distribution stand", new Vector3(0, .84f, .202f), new Vector3(.91f, 1.68f, .2f), steel);
            Box(station, "Kick plate", new Vector3(0, .08f, .1f), new Vector3(.99f, .16f, .48f), shadow);
            Box(station, "Breaker hood", new Vector3(0, 1.67f, .09f), new Vector3(1f, .06f, .48f), steel);
            Box(station, "Breaker label trim", new Vector3(0, .59f, .079f), new Vector3(.84f, .20f, .045f), shadow);
            Sign(station, "02 | Power", new Vector3(0, .59f, .054f), .8f, .167f, L10n.T("BreakerWayfinding", "BreakerWayfindingBM"), .85f);
            Block("Distribution box", station.localPosition + new Vector3(0, .85f, .09f), new Vector3(.96f, 1.7f, .48f));
            surgeLight = Node("Restored mains", station, new Vector3(.55f, 2.46f, -.90f)).gameObject.AddComponent<Light>();
            surgeLight.type = LightType.Point;
            surgeLight.color = new Color(.71f, .91f, 1f);
            surgeLight.range = 7f;
            surgeLight.intensity = .8f;

            // The authored Blender credential includes a cutout, print, barcode and contacts.
            // It rests against a 25 degree return cradle; the front is clear for linecasts.
            keycard = ReadBlenderProps("SecurityCard")["keycard"];
            keycard.localPosition = Keycard;
            keycard.localRotation = Quaternion.Euler(25f, 0, 0);
            var kiosk = Node("Style and Tech | security return", root, new Vector3(Keycard.x, 0, Keycard.z));
            Box(kiosk, "Rubber plinth", new Vector3(0, .063f, .10f), new Vector3(1.09f, .126f, .64f), shadow);
            Box(kiosk, "Security podium", new Vector3(0, .526f, .125f), new Vector3(.89f, .85f, .47f), steel);
            Box(kiosk, "Enamel fascia", new Vector3(0, .535f, -.119f), new Vector3(.83f, .72f, .024f), shadow);
            Box(kiosk, "Brass sill", new Vector3(0, .904f, .10f), new Vector3(1.08f, .045f, .61f), brass);
            Box(kiosk, "Work surface", new Vector3(0, .94f, .10f), new Vector3(1.11f, .052f, .65f), shadow);
            var cradle = Node("Badge cradle", kiosk, new Vector3(0, 1.10f, 0));
            cradle.localRotation = keycard.localRotation;
            Box(cradle, "Cradle recess", new Vector3(0, 0, .023f), new Vector3(.205f, .275f, .033f), steel);
            Box(cradle, "Turned lip", new Vector3(0, -.118f, -.006f), new Vector3(.205f, .014f, .039f), brass);
            Box(kiosk, "Cradle support", new Vector3(0, 1.033f, .077f), new Vector3(.15f, .14f, .13f), shadow);
            releaseSignal = Paint(new Color32(55, 65, 57, 255), .07f, .39f);
            releaseSignal.EnableKeyword("_EMISSION");
            releaseSignal.SetColor("_EmissionColor", new Color(1.35f, .18f, .012f));
            Box(cradle, "Card release indicator", new Vector3(0, .125f, .004f), new Vector3(.141f, .008f, .005f), releaseSignal);
            for (int i=0;i<4;i++)
                Box(kiosk, "Vent", new Vector3(0, .293f + i * .038f, -.134f), new Vector3(.47f, .015f, .012f), steel);
            Sign(kiosk, "03 | Keycard", new Vector3(0, .689f, -.136f), .79f, .165f, L10n.T("CardWayfinding", "CardWayfindingBM"), .84f);
            Block("Security return", kiosk.localPosition + new Vector3(0, .48f, .10f), new Vector3(1.11f, .96f, .65f));
            securityLight = Node("Security desk light", kiosk, new Vector3(-.31f, 1.90f, -.40f)).gameObject.AddComponent<Light>();
            securityLight.type = LightType.Point;
            securityLight.color = new Color(.6f, .95f, .88f);
            securityLight.range = 3.8f;
            securityLight.intensity = .38f;

            var lockers = pieces["lockerCabinet"];
            doors[0] = pieces["lockerDoor"];
            doors[0].SetParent(lockers, false);
            doors[0].localPosition = new Vector3(-.327f, 0f, -.391f);
            // Clones share the same immutable Blender meshes/materials but not a door transform.
            for (int i = 0; i < doors.Length; ++i)
            {
                var bank = i == 0 ? lockers : Object.Instantiate(lockers, root, false);
                bank.name = i == 0 ? "Pharmacy lockers" : i == 1 ? "Cinema Walk lockers" : "Style and Tech lockers";
                bank.localPosition = Cabinets[i];
                bank.localRotation = Quaternion.Euler(0f, -LockerYaw(i), 0f);
                if (i > 0) doors[i] = bank.Find("lockerDoor");
                if (!doors[i]) throw new InvalidDataException("Missing locker hinge on bank " + i);
                Block("Steel lockers | " + i, Cabinets[i] + Vector3.up * 1.105f, new Vector3(.86f, 2.21f, 2.12f));
            }

            var gate = Node("South exit | shutter 04", root, Exit);
            gate.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box(gate, "Service cavity", new Vector3(0, 1.3f, .41f), new Vector3(2.93f, 2.6f, .15f), shadow);
            Block("South exit", Exit + new Vector3(0, 1.4f, -.16f), new Vector3(3.15f, 2.8f, .5f));
            for (int side = -1; side <= 1; side += 2)
            {
                Box(gate, "Guide rail", new Vector3(side * 1.43f, 1.3f, .015f), new Vector3(.14f, 2.6f, .3f), steel);
                Box(gate, "Guide channel", new Vector3(side * 1.34f, 1.3f, 0f), new Vector3(.053f, 2.6f, .17f), shadow);
                Box(gate, "Safety strip", new Vector3(side * 1.43f, 1.18f, -.14f), new Vector3(.11f, .06f, .02f), brass);
            }
            shutter = Node("Roller curtain", gate, Vector3.zero);
            Box(shutter, "Roller backing", new Vector3(0, 1.25f, .062f), new Vector3(2.7f, 2.5f, .09f), shadow);
            for (int i = 0; i < 24; i++)
            {
                var slat = Box(shutter, "Folded lath", new Vector3(0, .147f + .1f * i, 0f), new Vector3(2.67f, .096f, .052f), steel);
                slat.localRotation = Quaternion.Euler(8f, 0f, 0f);
            }
            Box(shutter, "Emergency bar", new Vector3(0, .067f, -.016f), new Vector3(2.67f, .1f, .10f), stripe);
            Box(gate, "Valance", new Vector3(0, 2.625f, .01f), new Vector3(3.12f, .37f, .48f), shadow);
            var reader = pieces["reader"];
            reader.SetParent(gate, false);
            reader.localPosition = new Vector3(1.43f, 1.39f, -.155f);
            signal = Paint(new Color32(49, 56, 54, 255), 0f, .42f);
            signal.EnableKeyword("_EMISSION");
            signal.SetColor("_EmissionColor", new Color(1.45f, .27f, .025f));
            Box(gate, "Mains indicator", new Vector3(1.43f, 1.462f, -.183f), new Vector3(.081f, .009f, .002f), signal);
            Box(gate, "KELUAR housing", new Vector3(0, 2.63f, -.242f), new Vector3(1.258f, .324f, .04f), steel);
            Sign(gate, "KELUAR", new Vector3(0, 2.63f, -.264f), 1.23f, .297f, "ExitWayfinding", 1.20f);
            exitLight = Node("Emergency wash", gate, new Vector3(0f, 2.24f, -.55f)).gameObject.AddComponent<Light>();
            exitLight.type = LightType.Point;
            exitLight.range = 3.6f;
            exitLight.intensity = .58f;
            exitLight.color = new Color(.34f, .93f, .72f);
        }

        static Transform Part(GameObject holder, string name)
        {
            var part = holder.transform.Find(name);
            if (!part) throw new InvalidDataException("Missing " + name + " on " + holder.name);
            return part;
        }

        public void TakePass()
        {
            pass.gameObject.SetActive(false);
            LastShutterQuestProps.Power(dispatch, true);
        }

        // Reuse the complete authored cabinet: reader, light, hinge, fuse
        // and collision wall. This runs once, before the first movement tick.
        internal void PlaceNightCabinet(Vector3 centre, bool facesNorth)
        {
            stock.transform.localPosition = centre;
            stock.transform.localRotation = Quaternion.Euler(0f, facesNorth ? 0f : 180f, 0f);
            stockBlock.localPosition = centre + Vector3.up * .88f;
        }

        public void UnlockStores()
        {
            unlocked = true;
            LastShutterQuestProps.Power(stock, true);
        }

        public void PickUp() => fuse.gameObject.SetActive(false);

        public void InstallFuse() => installedFuse.gameObject.SetActive(true);

        public void CloseContact(int number)
        {
            contacts = number == 0 ? 0 : contacts | (1 << (number - 1));
        }

        public void PowerOn()
        {
            powered = true;
            LastShutterQuestProps.Power(relayPanel, true);
            surge = 1f;
            releaseSignal.SetColor("_EmissionColor", new Color(.08f, 2f, .47f));
            securityLight.intensity = 1.75f;
            exitLight.intensity = 1.22f;
        }

        public void TakeKeycard()
        {
            if (!powered || !keycard.gameObject.activeSelf) return;
            keycard.gameObject.SetActive(false);
            releaseSignal.SetColor("_EmissionColor", new Color(.02f, .12f, .11f));
            securityLight.intensity = .54f;
            signal.SetColor("_EmissionColor", new Color(.08f, 2f, .47f));
            exitLight.intensity = 3f;
        }

        public void Tick(float dt, float door, bool escaping)
        {
            if (unlocked && openTravel < 1f)
            {
                openTravel = ReducedMotion ? 1f : Mathf.Min(1f, openTravel + dt * 2.85f);
                stockDoor.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, -104f, openTravel), 0f);
            }
            for (int i = 0; i < switches.Length; ++i)
            {
                float target = (contacts & (1 << i)) != 0 ? 1f : 0f;
                if (target == switchTravel[i]) continue;
                switchTravel[i] = ReducedMotion ? target : Mathf.MoveTowards(switchTravel[i], target, dt * 9f);
                switches[i].localRotation = Quaternion.Euler(-54f * switchTravel[i], 0f, 0f);
            }
            LockerDoor.localRotation = Quaternion.Euler(0, Mathf.Clamp01(door) * 96f, 0);
            leverProgress = Mathf.MoveTowards(leverProgress, powered ? 1f : 0f, dt * 5f);
            lever.localRotation = Quaternion.Euler(Mathf.SmoothStep(-34f, 34f, leverProgress), 0, 0);
            if (powered)
            {
                surge = Mathf.MoveTowards(surge, 0f, dt * .74f);
                surgeLight.intensity = 3.5f + (ReducedMotion ? 0f : surge * surge * 13f);
            }
            if (escaping)
            {
                shutterProgress = Mathf.Min(1f, shutterProgress + dt * 1.45f);
                if (coopSouth && shutterProgress >= .88f && coopSouth.enabled) { coopSouth.enabled=false; Physics.SyncTransforms(); }
                shutter.localPosition = Vector3.up * Mathf.SmoothStep(0, 2.5f, shutterProgress);
            }
        }

        static Transform Node(string name, Transform parent, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        T Keep<T>(T item) where T : Object { generated.Add(item); return item; }

        Material Paint(Color c, float metal, float smooth)
        {
            var mat = Keep(new Material(lit));
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Smoothness", smooth);
            return mat;
        }

        Transform Block(string name, Vector3 position, Vector3 size)
        {
            GameObject solid = Node(name, root, position).gameObject;
            solid.layer = 8;
            solid.AddComponent<BoxCollider>().size = size;
            return solid.transform;
        }

        static Transform Box(Transform parent, string label, Vector3 position, Vector3 size, Material material)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = label;
            var collider = g.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = position;
            g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = material;
            return g.transform;
        }

        // The visible face of a Unity cube has a rotated UV island. Each printed board
        // instead uses the same explicit, single-sided layout in the local -Z plane:
        // bottom left -> top left -> top right -> bottom right. A 180° gate yaw then
        // faces north, so the observer looking south reads left-to-right toward -X.
        void Sign(Transform parent, string label, Vector3 position, float width, float height,
                  string resource, float glow)
        {
            var texture = Resources.Load<Texture2D>(resource);
            if (!texture) throw new InvalidDataException("Missing printed placard " + resource);
            float x = width * .5f, y = height * .5f;
            var mesh = Keep(new Mesh { name = label + " | upright face" });
            mesh.vertices = new[] { new Vector3(-x,-y,0), new Vector3(-x,y,0),
                                    new Vector3(x,y,0), new Vector3(x,-y,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0,1,2,0,2,3 };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var mat = Paint(Color.white, 0f, .26f);
            mat.name = label;
            mat.SetTexture("_BaseMap", texture);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", texture);
            mat.SetColor("_EmissionColor", Color.white * glow);
            var face = Node(label, parent, position).gameObject;
            face.AddComponent<MeshFilter>().sharedMesh = mesh;
            face.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // LSP1: gzip, sRGB palette, rigid parts and material batches. Each vertex is
        // x/y/z float32, signed normal xyz int16, palette-index uint16; indices uint16.
        // Export already mirrors Z and reverses winding for Unity's handedness.
        Dictionary<string, Transform> ReadBlenderProps(string resource)
        {
            var source = Resources.Load<TextAsset>(resource);
            if (!source) throw new InvalidDataException("Missing Assets/Resources/" + resource + ".bytes");
            var parts = new Dictionary<string, Transform>();
            using (var raw = new MemoryStream(source.bytes, false))
            using (var gz = new GZipStream(raw, CompressionMode.Decompress))
            using (var data = new BinaryReader(gz))
            {
                if (Encoding.ASCII.GetString(data.ReadBytes(4)) != "LSP1")
                    throw new InvalidDataException("Invalid Blender props pack.");
                int colors = data.ReadUInt16();
                var palette = Keep(new Texture2D(colors, 1, TextureFormat.RGBA32, false));
                palette.wrapMode = TextureWrapMode.Clamp;
                palette.filterMode = FilterMode.Point;
                for (int i = 0; i < colors; i++)
                    palette.SetPixel(i, 0, new Color32(data.ReadByte(), data.ReadByte(), data.ReadByte(), 255));
                palette.Apply(false, true);
                int count = data.ReadByte();
                for (int i = 0; i < count; i++)
                {
                    string name = Encoding.ASCII.GetString(data.ReadBytes(data.ReadByte()));
                    var part = Node(name, root, Vector3.zero);
                    parts.Add(name, part);
                    int groups = data.ReadUInt16();
                    for (int batch = 0; batch < groups; batch++)
                    {
                        Material material = Paint(Color.white, data.ReadSingle(), data.ReadSingle());
                        material.SetTexture("_BaseMap", palette);
                        Color emission = new Color(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                        if (emission.maxColorComponent > 0f)
                        {
                            material.EnableKeyword("_EMISSION");
                            material.SetColor("_EmissionColor", emission);
                        }
                        int n = data.ReadUInt16(), nIndices = data.ReadInt32();
                        var positions = new Vector3[n];
                        var normals = new Vector3[n];
                        var uvs = new Vector2[n];
                        for (int v = 0; v < n; v++)
                        {
                            positions[v] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                            normals[v] = new Vector3(data.ReadInt16(), data.ReadInt16(), data.ReadInt16()).normalized;
                            uvs[v] = new Vector2((data.ReadUInt16() + .5f) / colors, .5f);
                        }
                        int[] triangles = new int[nIndices];
                        for (int j = 0; j < nIndices; j++) triangles[j] = data.ReadUInt16();
                        if (name == "lockerCabinet")
                            triangles = SplitLockerScareBatch(part, material, positions, normals, uvs, triangles);
                        var mesh = Keep(new Mesh { name = name + " / " + batch });
                        mesh.vertices = positions;
                        mesh.normals = normals;
                        mesh.uv = uvs;
                        mesh.triangles = triangles;
                        mesh.RecalculateBounds();
                        mesh.UploadMeshData(true);
                        GameObject body = Node(mesh.name, part, Vector3.zero).gameObject;
                        body.AddComponent<MeshFilter>().sharedMesh = mesh;
                        body.AddComponent<MeshRenderer>().sharedMaterial = material;
                    }
                }
            }
            Resources.UnloadAsset(source);
            return parts;
        }

        public void Dispose()
        {
            foreach (var obj in generated) if (obj) Object.Destroy(obj);
            generated.Clear();
        }
    }
}
