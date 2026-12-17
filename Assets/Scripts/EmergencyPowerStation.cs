// BM world art: selected locally before scene load. Asset IDs stay stable.
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed partial class SliceProps
    {
        // G / Cinema Walk. The switch-room fixtures face -Z. This reach point
        // stays in front of both the handle's sweep and the steel enclosure.
        internal static readonly Vector3 BypassPin = new Vector3(-23.04f, 1.09f, 29.57f);
        Transform springArm;
        float springTravel;
        readonly MeshRenderer[] springMeter = new MeshRenderer[3];

        // Sideways cylinders keep the insulated grip round at close range.
        static Transform BypassAxle(Transform parent,string name,Vector3 at,float length,float diameter,Material paint)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var shape = part.GetComponent<CapsuleCollider>();
            if (shape) { shape.enabled = false; Object.Destroy(shape); }
            part.name = name;
            var t = part.transform;
            t.SetParent(parent,false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f,0f,90f);
            t.localScale = new Vector3(diameter,length*.5f,diameter);
            part.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return t;
        }

        // A service bay rather than an exposed podium. The rear transom
        // remains open for the actual CAM 04 lens; the two full-height
        // entrances keep a pursuer or a guard from being boxed in.
        void BuildSwitchBay(Material steel)
        {
            var station = Node("G / Switch room 02",root,Vector3.zero);
            var brass=Paint(new Color32(174,132,74,255),.7f,.34f);
            var plating=Paint(new Color32(85,76,65,255),.46f,.26f);
            // Batch all fixed pieces by finish. No extra lamps or trigger
            // volumes; existing circuit 10 shines through the opening above.
            var g=new Dictionary<Material,List<CombineInstance>>();
            // Source vertices remain readable for CombineMeshes on WebGL,
            // independent of built-in cube import settings.
            var unit=new Mesh { name="Switchroom unit panel" };
            var points=new List<Vector3>(24);
            var faces=new List<int>(36);
            void Side(Vector3 normal,Vector3 across)
            {
                var up=Vector3.Cross(across,normal);
                var origin=(normal-across-up)*.5f;
                int start=points.Count;
                points.Add(origin); points.Add(origin+up);
                points.Add(origin+up+across); points.Add(origin+across);
                faces.Add(start); faces.Add(start+1); faces.Add(start+2);
                faces.Add(start); faces.Add(start+2); faces.Add(start+3);
            }
            Side(Vector3.back,Vector3.right); Side(Vector3.forward,Vector3.left);
            Side(Vector3.up,Vector3.right); Side(Vector3.down,Vector3.left);
            Side(Vector3.left,Vector3.back); Side(Vector3.right,Vector3.forward);
            unit.SetVertices(points); unit.SetTriangles(faces,0); unit.RecalculateNormals();
            void Part(Material m,float x,float y,float z,float w,float h,float d)
            {
                if (!g.TryGetValue(m,out var bank)) { bank=new List<CombineInstance>(); g.Add(m,bank); }
                bank.Add(new CombineInstance {
                    mesh=unit,transform=Matrix4x4.TRS(new Vector3(x,y,z),
                    Quaternion.identity,new Vector3(w,h,d))
                });
            }
            void Wall(string label,float x,float z,float w,float h,float d)
            {
                Part(plating,x,h*.5f,z,w,h,d);
                Block(label,new Vector3(x,h*.5f,z),new Vector3(w,h,d));
                bool across=w>d;
                foreach(int side in new[] {-1,1})
                {
                    float dx=across?0f:side*w*.5f, dz=across?side*d*.5f:0f;
                    Part(dialBlack,x+dx,.118f,z+dz,across?w-.01f:.042f,.222f,across?.042f:d-.01f);
                    Part(brass,x+dx,1.031f,z+dz,across?w-.01f:.03f,.041f,across?.03f:d-.01f);
                    Part(steel,x+dx,.616f,z+dz,across?w-.06f:.018f,.685f,across?.018f:d-.06f);
                }
            }
            Wall("Switchroom rear sill",-22,30.585f,4.36f,1.396f,.12f);
            Wall("Switchroom west",-24.12f,28.965f,.12f,2.53f,3.12f);
            Wall("Switchroom east return",-19.88f,30.105f,.12f,2.53f,.84f);
            Wall("Switchroom west jamb",-23.856f,27.345f,.648f,2.53f,.12f);
            Wall("Switchroom east jamb",-20.275f,27.345f,.91f,2.53f,.12f);
            // Horizontal shades on the aisle face. Offset the frames from the
            // masonry and leave a shadow gap around the kick plates.
            for(int i=0;i<3;i++)
            {
                float z=27.946f+i*1.02f;
                Part(dialBlack,-24.188f,1.712f,z,.046f,1.141f,.919f);
                for(int k=0;k<9;k++)
                    Part(steel,-24.223f,1.252f+k*.114f,z,.047f,.026f,.834f);
                Part(dialBlack,-24.05f,1.699f,z,.039f,1.086f,.925f);
                Part(steel,-24.022f,1.695f,z,.028f,.990f,.832f);
            }
            // The red emergency fitting is at (-22, 2.661, 30.294).
            // The forward canopy stops short of the entire lamp cone.
            Part(dialBlack,-22,2.576f,28.593f,4.38f,.1f,2.694f);
            Part(plating,-22,2.522f,28.678f,4.034f,.03f,2.37f);
            Part(dialBlack,-22.131f,2.365f,27.345f,2.802f,.32f,.14f);
            Part(brass,-22.131f,2.353f,27.262f,2.768f,.166f,.039f);
            Part(dialBlack,-22.131f,2.353f,27.233f,2.604f,.143f,.029f);
            for(int i=0;i<7;++i)
                Part(amberLens,-23.256f+i*.375f,2.352f,27.209f,.241f,.023f,.025f);
            Part(dialBlack,-19.88f,2.36f,28.545f,.14f,.33f,2.282f);
            Part(brass,-19.805f,2.292f,28.545f,.035f,.048f,2.223f);
            // Backing beam ends sit away from the existing overhead sign.
            Part(steel,-22,1.423f,30.585f,4.376f,.058f,.148f);
            foreach(float x in new[] {-23.884f,-20.114f})
            {
                Part(dialBlack,x,1.914f,30.569f,.096f,1.009f,.11f);
                Part(steel,x,2.465f,30.265f,.118f,.112f,.714f);
            }
            foreach(var row in g)
            {
                var mesh=Keep(new Mesh { name="Switchroom / fixed surfaces" });
                mesh.CombineMeshes(row.Value.ToArray(),true,true);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                var batch=Node("Partition",station,Vector3.zero).gameObject;
                batch.AddComponent<MeshFilter>().sharedMesh=mesh;
                batch.AddComponent<MeshRenderer>().sharedMaterial=row.Key;
            }
            Object.Destroy(unit);
        }

        void BuildBypass()
        {
            var basePoint = new Vector3(BypassPin.x,0,30.08f);
            var frame = Node("Cinema Walk  /  manual spring bypass",root,basePoint);
            Block("Bypass cabinet",basePoint + new Vector3(0,.838f,-.01f),new Vector3(.835f,1.676f,.46f));
            var steel = Paint(new Color32(111,126,123,255),.65f,.35f);
            BuildSwitchBay(steel);
            Box(frame,"Cast foot",new Vector3(0,.056f,0),new Vector3(.83f,.112f,.442f),dialBlack);
            Box(frame,"Enamel housing",new Vector3(0,.856f,.01f),new Vector3(.791f,1.54f,.376f),steel);
            Box(frame,"Recessed door",new Vector3(0,.856f,-.187f),new Vector3(.727f,1.46f,.044f),dialBlack);
            Box(frame,"Top return",new Vector3(0,1.644f,-.015f),new Vector3(.84f,.054f,.467f),steel);
            Box(frame,"Red guard",new Vector3(0,1.049f,-.215f),new Vector3(.605f,.60f,.033f),fireRed);
            Box(frame,"Mechanism",new Vector3(0,1.049f,-.233f),new Vector3(.513f,.549f,.026f),dialBlack);
            for (int side=-1;side<=1;side+=2)
            {
                Box(frame,"Retainer",new Vector3(side*.259f,1.09f,-.266f),new Vector3(.051f,.143f,.082f),steel);
                Box(frame,"Porcelain stop",new Vector3(side*.317f,1.468f,-.218f),new Vector3(.021f,.068f,.023f),labelPaper);
            }
            BypassAxle(frame,"Steel hinge",new Vector3(0,1.09f,-.287f),.595f,.065f,steel);
            springArm = Node("Spring return",frame,new Vector3(0,1.09f,-.287f));
            for (int side=-1;side<=1;side+=2)
                Box(springArm,"Fork",new Vector3(side*.168f,.088f,0),new Vector3(.032f,.186f,.041f),labelPaper);
            BypassAxle(springArm,"Insulated pull",new Vector3(0,.175f,0),.435f,.072f,fireRed);
            BypassAxle(springArm,"Ribbed sleeve",new Vector3(0,.175f,0),.270f,.082f,dialBlack);
            springArm.localRotation = Quaternion.Euler(-30f,0,0);
            Box(frame,"Volt plate",new Vector3(0,.636f,-.222f),new Vector3(.598f,.125f,.037f),steel);
            for (int i=0;i<3;++i)
            {
                var led = Box(frame,"Load bar "+(i+1),new Vector3((i-1)*.177f,.636f,-.248f),
                    new Vector3(.142f,.045f,.022f),dialBlack);
                springMeter[i] = led.GetComponent<MeshRenderer>();
            }
            for(int i=0;i<4;++i)
                Box(frame,"Cooling louvre",new Vector3(0,.252f+.063f*i,-.219f),
                    new Vector3(.498f,.018f,.038f),steel);
            BypassLettering(frame);
        }

        // One atlas-free embossed label, not dozens of text objects. Only its
        // front surface is visible; the enamel door is 5 mm behind it.
        void BypassLettering(Transform frame)
        {
            // PINTAS / BYPASS: six cut-metal capitals with identical margins.
            int[,] masks = L10n.BM ? new int[,] {
                {30,17,17,30,16,16,16}, {14,4,4,4,4,4,14},
                {17,25,25,21,19,19,17}, {31,4,4,4,4,4,4},
                {14,17,17,31,17,17,17}, {15,16,16,14,1,1,30}
            } : new int[,] {
                {30,17,17,30,17,17,30}, {17,17,10,4,4,4,4},
                {30,17,17,30,16,16,16}, {14,17,17,31,17,17,17},
                {15,16,16,14,1,1,30}, {15,16,16,14,1,1,30}
            };
            var v = new List<Vector3>();
            var t = new List<int>();
            const float cell=.015f;
            for (int g=0;g<6;g++)
            for (int y=0;y<7;y++)
            for (int x=0;x<5;)
            {
                if ((masks[g,y] & (16>>x))==0) { x++; continue; }
                float left = (g*6 + x - 17.5f)*cell, top = (3.5f-y)*cell;
                while (x<5 && (masks[g,y] & (16>>x))!=0) ++x;
                float right = (g*6 + x - 17.5f)*cell;
                int k = v.Count;
                v.Add(new Vector3(left,top-cell,0)); v.Add(new Vector3(left,top,0));
                v.Add(new Vector3(right,top,0)); v.Add(new Vector3(right,top-cell,0));
                t.Add(k); t.Add(k+1); t.Add(k+2); t.Add(k); t.Add(k+2); t.Add(k+3);
            }
            var m = Keep(new Mesh { name="BYPASS / amber stencil" });
            m.SetVertices(v); m.SetTriangles(t,0); m.RecalculateNormals(); m.RecalculateBounds();
            m.UploadMeshData(true);
            var sign = Node("BYPASS",frame,new Vector3(0,1.468f,-.214f)).gameObject;
            sign.AddComponent<MeshFilter>().sharedMesh=m;
            sign.AddComponent<MeshRenderer>().sharedMaterial=amberLens;
        }

        void TickBypass(float dt,CoopSessionState shift)
        {
            bool held = shift.bypass >= 0;
            float target = held || shift.Powered ? 1f : 0f;
            if (target != springTravel)
            {
                springTravel = ReducedMotion ? target : Mathf.MoveTowards(springTravel,target,dt*5f);
                springArm.localRotation = Quaternion.Euler(Mathf.SmoothStep(-30f,-145f,springTravel),0f,0f);
            }
            // Only the replicated host state authorises green; local prediction
            // never gives the second guard a false 'go' signal.
            bool ready = shift.Powered || shift.ManualReady;
            float load = held ? (shift.clock-shift.contactAt)/CoopSessionState.ContactTime : 0f;
            for (int i=0;i<3;i++)
            {
                Material ink = ready ? greenLens :
                    shift.FeedCut && (i==0 || load>=i/3f) ? amberLens : dialBlack;
                if (springMeter[i].sharedMaterial != ink) springMeter[i].sharedMaterial = ink;
            }
        }
    }
}
