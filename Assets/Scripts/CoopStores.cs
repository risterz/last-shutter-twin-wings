// Last Shutter: Twin Wings | Actual walk-in geometry for four existing tenants.
// Ground units only. Doors latch for the current round and never close on a guard.
// The solo lobby shares all the same meshes, stock, PBR materials and shop signs.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal static class CoopStores
    {
        const float Depth = 3.45f;
        internal const float HalfDoor = .80f;
        const float SlideTime = .58f;
        const int Count = 4;
        static readonly string[] Keys = { "MrDiy", "FamilyMart", "GSC", "Popular" };
        static readonly string[] Labels = { "MR.DIY", "FamilyMart", "GSC", "POPULAR" };
        static readonly Vector3[] Bays = {
            new Vector3(6,0,9.375f), new Vector3(6,0,-3.125f),
            new Vector3(-33,0,29f), new Vector3(-6,0,-9.375f)
        };
        // Positions in the storefront's own 'right' direction. FamilyMart's
        // entry is north of the locker bank. Neither threshold uses a step.
        static readonly float[] Offsets = { 1.80f, -1.90f, 1.64f, 1.80f };
        static readonly float[] Stock = { -1.05f, 1.10f, -.98f, -1.05f };
        static readonly Transform[] Display = new Transform[Count], Leaf = new Transform[Count];
        static readonly Vector3[] Before = new Vector3[Count], After = new Vector3[Count];
        static readonly BoxCollider[] Stops = new BoxCollider[Count];
        static readonly float[] Travel = new float[Count];
        static readonly List<BoxCollider> Blockers = new List<BoxCollider>(3);
        static readonly List<(MeshFilter target, Mesh normal, Mesh alternate)> Faces =
            new List<(MeshFilter, Mesh, Mesh)>();
        // A running pair swaps entire visual + physics wall batches. A solo
        // shift keeps the uncut original perimeter and allocates no annex props.
        static readonly List<(Transform wall, bool paired)> WingWalls =
            new List<(Transform, bool)>(4);
        internal static bool Expanded => active;
        internal static void WingWall(Transform wall, bool paired)
        {
            wall.gameObject.SetActive(!paired);
            if (owner && wall.IsChildOf(owner)) WingWalls.Add((wall,paired));
        }

        // Visitor 17's lift log was on the old wall, now the west dining
        // entrance. In co-op clip the same sheet to L-04's right reader rib
        // (LoadingBay.GroundLanding, front z = 12.8665). Both the use ray
        // and the physical journal read the same unscaled, unrotated parent.
        static Transform liftLog;
        static Vector3 soloLog;
        static readonly Vector3 PairedLog = new Vector3(12.53f,1.47f,12.868f);
        internal static void MountLiftLog(Transform sheet)
        {
            if (!owner || !sheet.IsChildOf(owner)) return;
            liftLog=sheet;
            soloLog=sheet.localPosition;
            if (active) liftLog.localPosition=PairedLog;
        }
        internal static Vector3 LiftLogPosition(Vector3 fallback) =>
            liftLog ? liftLog.localPosition : fallback;

        static Transform owner, shell;
        static Scene ownedScene;
        static bool active;

        internal static int Mask { get; private set; }
        // The network mask means motion requested. Navigation should only
        // invalidate its cached plan when the physical door has cleared.
        internal static int OpenMask
        {
            get
            {
                int opened=0;
                for (int i=0;i<Count;i++) if (Travel[i]>=1f) opened|=1<<i;
                return opened;
            }
        }
        internal static int Index(string key) => Array.IndexOf(Keys, key);
        // Display names are separate from the existing door and collider hierarchy IDs.
        static readonly string[] ShopNames = { "Skru Longgar", "Sepupu Mart", "CSG", "Plot Twist" };
        internal static string Name(int id) => ShopNames[id];
        internal static Vector3 Normal(int id) => id < 2 ? Vector3.left : Vector3.right;
        static Vector3 Across(int id) => id < 2 ? Vector3.back : Vector3.forward;
        internal static Vector3 Point(int id) => Bays[id] - Normal(id) * (Depth - .22f);
        internal static float Offset(int id) => Offsets[id];
        internal static float StockOffset(int id) => Stock[id];
        internal static Vector3 DoorPoint(int id) => Bays[id] + Across(id) * Offsets[id];

        internal static bool Contains(Vector3 p)
        {
            if (!active) return false;
            for (int i = 0; i < Count; i++)
            {
                float depth = (Bays[i].x - p.x) * Normal(i).x;
                if (depth >= 0f && depth <= Depth &&
                    Mathf.Abs(p.z - Bays[i].z) <= (i == 2 ? 2.75f : 3.05f)) return true;
            }
            return false;
        }

        // During room construction emit either a shared face (0), solo face (1)
        // or twin face (2). Both variants share the original PBR renderer. Only
        // batches with an actual cut-out need a second index list or mesh.
        internal static int Pass;
        internal sealed class FacesForMode
        {
            readonly List<int> original = new List<int>();
            List<int> alternate;
            internal List<int> Solo => original;

            static void Add(List<int> dst, int i)
            {
                dst.Add(i); dst.Add(i+1); dst.Add(i+2);
                dst.Add(i); dst.Add(i+2); dst.Add(i+3);
            }
            internal void Quad(int i)
            {
                if (Pass != 0 && alternate == null) alternate = new List<int>(original);
                if (Pass != 2) Add(original,i);
                if (Pass != 1 && alternate != null) Add(alternate,i);
            }
            // A quad owns four consecutive vertices and six indices. Preserve
            // their construction order and all authored vertex attributes.
            static T[] SoloStream<T>(T[] stream, List<int> triangles)
            {
                var saved = new T[triangles.Count / 6 * 4];
                for (int i = 0, dst = 0; i < triangles.Count; i += 6, dst += 4)
                    Array.Copy(stream, triangles[i], saved, dst, 4);
                return saved;
            }

            internal void Bind(MeshFilter target)
            {
                if (alternate == null) return;
                Mesh solo = target.sharedMesh;
                Mesh twin = Object.Instantiate(solo);
                twin.name = solo.name + " | Co-op";
                twin.SetTriangles(alternate,0);
                twin.RecalculateBounds();
                twin.UploadMeshData(true);
                // The detached twin keeps the original combined layout. Remove
                // twin-only vertices from the solo mesh too, not just its draw
                // indices, so stock glazing counts and bounds match the original.
                if (original.Count / 6 * 4 != solo.vertexCount)
                {
                    var positions = SoloStream(solo.vertices, original);
                    var normals = SoloStream(solo.normals, original);
                    var tangents = SoloStream(solo.tangents, original);
                    var uv = SoloStream(solo.uv, original);
                    original.Clear();
                    for (int i = 0; i < positions.Length; i += 4) Add(original, i);
                    solo.Clear();
                    solo.indexFormat = positions.Length > 65535
                        ? UnityEngine.Rendering.IndexFormat.UInt32
                        : UnityEngine.Rendering.IndexFormat.UInt16;
                    solo.vertices = positions;
                    solo.normals = normals;
                    solo.tangents = tangents;
                    solo.uv = uv;
                    solo.SetTriangles(original, 0);
                    solo.RecalculateBounds();
                }
                Faces.Add((target, solo, twin));
            }
        }

        internal static void Prepare(Transform root)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            Clear();
            owner = root;
            ownedScene = root.gameObject.scene;
            SceneManager.sceneUnloaded += Unloaded;
        }

        static void Unloaded(Scene scene)
        {
            if (scene.handle == ownedScene.handle) Clear();
        }

        static void Clear()
        {
            SceneManager.sceneUnloaded -= Unloaded;
            foreach (var slot in Faces)
                if (slot.alternate)
                {
                    if (Application.isPlaying) Object.Destroy(slot.alternate);
                    else Object.DestroyImmediate(slot.alternate);
                }
            Faces.Clear();
            Blockers.Clear();
            WingWalls.Clear();
            if (liftLog) liftLog.localPosition=soloLog;
            liftLog=null;
            Array.Clear(Display,0,Count);
            Array.Clear(Leaf,0,Count);
            Array.Clear(Stops,0,Count);
            Array.Clear(Travel,0,Count);
            owner = shell = null;
            active = false;
            Mask = Pass = 0;
        }

        internal static void RememberStock(int i, Transform parent, float oldShift)
        {
            Display[i] = parent.Find("Stock Display - " + (i == 2 ? "Gsc" : Keys[i]));
            if (!Display[i]) throw new InvalidOperationException("Missing shop display: " + Keys[i]);
            Before[i] = Display[i].localPosition;
            After[i] = Before[i] + Across(i) * (Stock[i] - oldShift);
        }

        internal static Transform MakeLeaf(int i)
        {
            var obj = new GameObject(Labels[i] + " | Sliding glass") { layer = 8 };
            obj.transform.SetParent(owner,false);
            obj.SetActive(false);
            Leaf[i] = obj.transform;
            return Leaf[i];
        }

        static BoxCollider Body(string label, Vector3 center, Vector3 size)
        {
            var obj = new GameObject(label) { layer = 8 };
            obj.transform.SetParent(shell,false);
            var col = obj.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
            return col;
        }

        // Preserve the exact outside bounds and structural header of each
        // original wall. The three original colliders are never destroyed.
        static void Split(BoxCollider old, params int[] shopIds)
        {
            Vector3 lo = owner.InverseTransformPoint(old.bounds.min);
            Vector3 hi = owner.InverseTransformPoint(old.bounds.max);
            float x = (lo.x+hi.x)*.5f, width = hi.x-lo.x;
            void Piece(float left, float right, float bottom)
            {
                if (right <= left || bottom >= hi.y) throw new InvalidOperationException("Invalid shop aperture: " + old.name);
                Body(old.name + (bottom > .1f ? " | Lintel" : " | Glass"),
                    new Vector3(x,(bottom+hi.y)*.5f,(left+right)*.5f),
                    new Vector3(width,hi.y-bottom,right-left));
            }
            float begin = lo.z;
            foreach (int id in shopIds)
            {
                float z = DoorPoint(id).z;
                Piece(begin, z-HalfDoor, lo.y);
                Piece(z-HalfDoor, z+HalfDoor, 2.17f);
                Stops[id] = Body(Labels[id]+" | Closed door",new Vector3(x,1.085f,z),
                    new Vector3(width,2.17f,HalfDoor*2f));
                begin = z+HalfDoor;
            }
            Piece(begin,hi.z,lo.y);
            Blockers.Add(old);
        }

        static void InstallBodies()
        {
            if (shell) return;
            if (WingWalls.Count!=4) throw new InvalidOperationException("Incomplete Twin Wings perimeter.");
            if (!owner) throw new InvalidOperationException("Co-op mall was not built.");
            var rooms = new GameObject("G | Twin Wings access") { layer=8 };
            shell = rooms.transform;
            shell.SetParent(owner,false);
            rooms.SetActive(false);
            Physics.SyncTransforms();
            foreach (var old in owner.GetComponentsInChildren<BoxCollider>(true))
            {
                if (old.name == "East wall") Split(old,1,0);
                else if (old.name == "West wall / south") Split(old,3);
                else if (old.name == "Outer flank") Split(old,2);
            }
            if (Blockers.Count != 3) throw new InvalidOperationException("Unexpected co-op perimeter layout.");
            // Both groups are world-space children of the disabled shared shell.
            // The complete scene goes live before the host/guest grids sample it.
            FoodCourtWing.Build(shell);
            MaintenanceWing.Build(shell);
            for (int i=0;i<Count;++i)
            {
                if (!Leaf[i] || !Stops[i] || !Display[i])
                    throw new InvalidOperationException("Incomplete entrance: " + Labels[i]);
                float half = i==2 ? 2.75f : 3.05f;
                void Solid(string name, float along, float y, float depth, float span, float height, float thick)
                {
                    Vector3 center = Bays[i]+Across(i)*along+Vector3.up*y-Normal(i)*depth;
                    Body(Labels[i]+" | "+name,center,new Vector3(thick,height,span));
                }
                Solid("Floor",0,-.1f,Depth*.5f,half*2,.2f,Depth);
                Solid("Ceiling",0,2.94f,Depth*.5f,half*2,.16f,Depth);
                Solid("Rear wall",0,1.43f,Depth+.06f,half*2,2.86f,.12f);
                Solid("South return",-half,1.43f,Depth*.5f,.08f,2.86f,Depth);
                Solid("North return", half,1.43f,Depth*.5f,.08f,2.86f,Depth);
                Solid("Display case",Stock[i],.91f,ShopStockCatalog.Setback,
                    i==1 ? 2.14f : 2.90f,1.82f,i==1 ? .66f : .84f);
                // Rear cabinets flank a 2.50 m clear mounting recess.
                for (int side=-1;side<=1;side+=2)
                    Solid("Side shelf",side*(half+1.125f)*.5f,1.15f,3.23f,
                        half-1.375f,2.30f,.44f);
            }
        }

        static void SetActive(bool value)
        {
            if (active==value) return;
            if (value) InstallBodies();
            foreach (var slot in Faces)
                if (slot.target) slot.target.sharedMesh = value ? slot.alternate : slot.normal;
            for (int i=0;i<Count;i++)
            {
                if (Display[i]) Display[i].localPosition = value ? After[i] : Before[i];
                if (Leaf[i])
                {
                    Leaf[i].localPosition=Vector3.zero;
                    Leaf[i].gameObject.SetActive(value);
                }
                if (Stops[i]) Stops[i].enabled = true;
            }
            foreach (var old in Blockers) if (old) old.enabled = !value;
            foreach (var entry in WingWalls)
                if (entry.wall) entry.wall.gameObject.SetActive(entry.paired==value);
            if (liftLog) liftLog.localPosition=value ? PairedLog : soloLog;
            if (shell) shell.gameObject.SetActive(value);
            active=value;
            Physics.SyncTransforms();
        }

        internal static void Reset()
        {
            if (active && owner) SetActive(false);
            Mask=0;
            Array.Clear(Travel,0,Count);
        }

        internal static void ApplyMask(int doors) => Mask |= doors & ((1 << Count)-1);

        static bool Near(Vector3 guard,Vector3 door)
        {
            Vector3 d=guard-door;
            return Mathf.Abs(d.y)<.75f && Mathf.Abs(d.z)<1.45f && Mathf.Abs(d.x)<2.25f;
        }

#if TWINS_QA
        // Read-only checks after the real physics transforms and the host's
        // own route grid have updated. Never move an actor or force a door.
        static void CheckDoor(int id, bool open)
        {
            Vector3 n=Normal(id), center=DoorPoint(id);
            const int mask = 1 << 8;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            void Verify(bool pass,string reason)
            {
                if (!pass) throw new InvalidOperationException("TWIN_QA FAIL "+Keys[id]+" / "+reason);
            }
            for(int k=-1;k<=1;++k)
            {
                Vector3 source=center+n*1.04f+Across(id)*(.36f*k);
                bool hit=Physics.CapsuleCast(source+Vector3.up*.40f,source+Vector3.up*1.53f,
                    .325f,-n,2.10f,mask,ignore);
                Verify(hit!=open,"capsule "+k);
            }
            for(int k=-1;k<=1;k+=2)
            {
                var p=center+Vector3.up*1.24f+Across(id)*(.96f*k);
                Verify(Physics.Linecast(p+n*.45f,p-n*.45f,mask,ignore),"side glass "+k);
            }
            var inRoom=Point(id)+n*1.12f;
            Verify(Physics.Raycast(inRoom+Vector3.up*.2f,Vector3.down,.3f,mask,ignore),"floor");
            int waypoints=0;
            if(open && CoopNetClient.Host)
            {
                var steps=new List<Vector3>();
                var start=center+n*1.04f;
                Verify(!PursuitGrid.CanWalk(start,inRoom),"probe must require a turn");
                Verify(GhostPursuit.TryMapRoute(start,inRoom,steps) && steps.Count>=3,"A* route");
                for(int j=1;j<steps.Count;j++)
                    Verify(PursuitGrid.CanWalk(steps[j-1],steps[j]),"obstructed path segment");
                Verify((steps[steps.Count-1]-inRoom).sqrMagnitude<.01f,"short route");
                waypoints=steps.Count;
            }
            Debug.Log("TWIN_QA DOOR "+Keys[id]+" open="+open+" capsules=3 glass=2 floor=1 waypoints="+waypoints);
        }
#endif

        internal static void Tick(Vector3 a, Vector3 b, GhostPursuit ghost, float dt)
        {
            int changed=0;
#if TWINS_QA
            bool starting=!active;
#endif
            SetActive(true);
#if TWINS_QA
            if (starting) for (int i=0;i<Count;++i) CheckDoor(i,false);
#endif
            for (int i=0;i<Count;++i)
            {
                if (Travel[i] >= 1f) continue;
                if (CoopNetClient.Host && (Near(a,DoorPoint(i)) || Near(b,DoorPoint(i))))
                    Mask |= 1 << i;
                if ((Mask & (1 << i)) == 0) continue;
                Travel[i] = Mathf.Min(1f,Travel[i]+Mathf.Max(0,dt)/SlideTime);
                float t = Mathf.SmoothStep(0f,1f,Travel[i]);
                Leaf[i].localPosition = Across(i)*(-Mathf.Sign(Offsets[i]) * 1.73f*t);
                if (Travel[i]<1f) continue;
                Stops[i].enabled=false;
                changed|=1<<i;
            }
            if (changed==0) return;
            Physics.SyncTransforms();
            if (ghost) ghost.RefreshGround();
#if TWINS_QA
            for (int i=0;i<Count;++i) if ((changed & (1<<i))!=0) CheckDoor(i,true);
#endif
        }
    }
}
