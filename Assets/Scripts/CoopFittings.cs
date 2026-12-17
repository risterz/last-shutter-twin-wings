using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed partial class SliceProps
    {
        GameObject shiftDiagram;
        BoxCollider coopSouth;
        readonly GameObject[] wallBoxes = new GameObject[2];
        readonly Transform[] accessDoors = new Transform[2];
        readonly float[] boxTravel = new float[2];
        readonly GameObject[] assignment = new GameObject[4];
        Transform overrideGrip;
        GameObject fob;
        Material amberLens, greenLens, labelPaper, dialBlack, fireRed;

        static Vector3 LiftFob => Diagram + Vector3.back * .027f;
        internal static Vector3 OverridePin => new Vector3(24.48f,1.55f,28.495f);
        internal static Vector3 ShopAnchor(int i, bool electrical)
        {
            Vector3 n = CoopStores.Normal(i);
            return CoopStores.Point(i) + Vector3.forward * (electrical ? .51f : -.51f)
                + n * (electrical ? .22f : .10f) + Vector3.up * (electrical ? 1.24f : 1.45f);
        }
        internal static Vector3 DockAnchor(int i) => new Vector3(i==0 ? -4.57f : 5.26f,-4.76f,31.44f);
        internal static Vector3 ToolPoint => LiftFob;
        Material Lens(Color c)
        {
            var m = Paint(c,.04f,.25f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",c.linear * 1.76f);
            return m;
        }

        internal void TwinFittings(CoopSeed route)
        {
            dialBlack = Paint(new Color32(30,39,42,255),.44f,.24f);
            fireRed = Paint(new Color32(151,43,29,255),.23f,.29f);
            labelPaper = Paint(new Color32(242,231,196,255),.07f,.17f);
            amberLens = Lens(new Color32(255,177,63,255));
            greenLens = Lens(new Color32(126,226,194,255));
            BuildBypass();
            BuildRescuePanels();
            // Remove the old three-contact answer sheet. Dispatch is now
            // the service fob cradle; the order exists on live feeds only.
            shiftDiagram.transform.Find("Notice").gameObject.SetActive(false);
            var cradle = Node("Dispatch  /  remote lure",root,LiftFob + Vector3.forward*.146f);
            Box(cradle,"Slate",Vector3.zero,new Vector3(.475f,.36f,.044f),dialBlack);
            for (int i=0;i<4;++i)
                Box(cradle,"Cell",new Vector3(-.16f+i*.107f,-.131f,-.027f),new Vector3(.063f,.018f,.017f),greenLens);
            fob = Node("Shortwave key",cradle,new Vector3(0,.024f,-.044f)).gameObject;
            Box(fob.transform,"Radio case",Vector3.zero,new Vector3(.143f,.185f,.063f),fireRed);
            Box(fob.transform,"Push to call",new Vector3(0,.028f,-.034f),new Vector3(.079f,.062f,.019f),amberLens);
            Box(fob.transform,"Aerial",new Vector3(.048f,.111f,0),new Vector3(.014f,.075f,.013f),dialBlack);

            // The same hinge and travel as the original three contacts; a
            // fourth physical lever sits inside the existing enamel plate.
            System.Array.Resize(ref switches,4);
            System.Array.Resize(ref switchTravel,4);
            switches[3] = Object.Instantiate(switches[2],relayPanel.transform,false);
            switches[3].name = "Switch4";
            Box(relayPanel.transform,"Twin relay / retrofit",new Vector3(0,1.23f,.166f),
                new Vector3(.74f,.265f,.015f),dialBlack);
            for (int i=0;i<4;++i)
            {
                float x = .27f-.18f*i;
                switches[i].localPosition = new Vector3(x,1.23f,.179f);
                for (int k=0;k<=i;++k)
                    Box(relayPanel.transform,"Contact index",new Vector3(x + (k-i*.5f)*.022f,1.321f,.181f),
                        new Vector3(.011f,.034f,.009f),amberLens);
            }
            coopSouth = root.Find("South exit").GetComponent<BoxCollider>();
            // Preserve the closed shutter; remove the solid backing which
            // previously remained across the threshold after the solo ending.
            shutter.parent.Find("Service cavity").gameObject.SetActive(false);
            for (int i=0;i<4;++i)
            {
                var note = Node("Shift handover / "+CoopStores.Name(i),root,ShopAnchor(i,false));
                note.rotation = Quaternion.LookRotation(CoopStores.Normal(i));
                assignment[i] = note.gameObject;
                Box(note,"Carbon",new Vector3(0,0,-.093f),new Vector3(.412f,.52f,.089f),dialBlack);
                Box(note,"Card",new Vector3(0,0,-.035f),new Vector3(.341f,.45f,.036f),labelPaper);
                Box(note,"Lamp",new Vector3(0,.163f,-.013f),new Vector3(.28f,.031f,.014f),i==1?greenLens:amberLens);
                if (i==1)
                {
                    Box(note,"Can",new Vector3(0,-.014f,.019f),new Vector3(.112f,.225f,.116f),greenLens);
                    Box(note,"Cold lid",new Vector3(0,.103f,.019f),new Vector3(.115f,.012f,.122f),dialBlack);
                    Box(note,"Rack",new Vector3(0,-.146f,.024f),new Vector3(.252f,.031f,.149f),dialBlack);
                }
                else
                {
                    for (int k=0;k<6;++k)
                        Box(note,"Duty log",new Vector3(.019f*(k%2),.081f-.042f*k,-.013f),
                            new Vector3(k%2==0?.253f:.213f,.007f,.009f),dialBlack);
                    if (i==2) Box(note,"Cinema feed",new Vector3(0,-.146f,.018f),
                        new Vector3(.112f,.038f,.079f),fireRed);
                }
            }

            // Reuse the actual Night Works Blender cabinets; these two are
            // surface-mounted service-size units. Walkability is controlled
            // by the store envelope, not a decorative cylinder or moving door.
            for (int k=0;k<2;++k)
            {
                float scale = k==0?.69f:.52f;
                Vector3 normal = k==0?CoopStores.Normal(route.Shop):Vector3.back;
                Vector3 point = k==0?ShopAnchor(route.Shop,true):DockAnchor(route.Bay);
                Vector3 origin = point - normal*(.275f*scale) - Vector3.up*(1.22f*scale);
                var unit = wallBoxes[k] = LastShutterQuestProps.Cabinet(root,origin);
                unit.transform.localRotation = Quaternion.LookRotation(normal);
                unit.transform.localScale = Vector3.one*scale;
                accessDoors[k]=unit.transform.Find("Door");
                var box = unit.AddComponent<BoxCollider>();
                unit.layer=8;
                box.size=new Vector3(.8f,1.76f,.52f);
                box.center=new Vector3(0,.88f,0);
            }
            var handle = Node("Security  /  South interlock",root,OverridePin);
            handle.rotation = Quaternion.LookRotation(Vector3.left);
            Box(handle,"Iron",new Vector3(0,0,-.095f),new Vector3(.412f,.61f,.125f),fireRed);
            Box(handle,"Alarm strip",new Vector3(0,.233f,-.027f),new Vector3(.282f,.04f,.023f),amberLens);
            overrideGrip = Node("Spring release",handle,new Vector3(0,-.108f,-.024f));
            Box(overrideGrip,"Arm",new Vector3(0,.103f,0),new Vector3(.045f,.206f,.042f),dialBlack);
            Box(overrideGrip,"Grip",new Vector3(0,.204f,0),new Vector3(.251f,.054f,.062f),labelPaper);
        }

        internal void TwinTick(float dt, CoopSessionState shared)
        {
            TickBypass(dt,shared);
            fob.SetActive(shared.fob < 0);
            for (int i=0; i<4; ++i)
                assignment[i].SetActive(i==1 ? shared.drink < 0 :
                    (shared.memos & (i==3 ? 1 : i==2 ? 2 : 4)) == 0);
            if (shared.Ready && !unlocked) UnlockStores();
            if ((shared.fuses & 1) != 0 && fuse.gameObject.activeSelf) PickUp();
            for (int k=0; k<2; ++k)
            {
                if (shared.Ready && boxTravel[k] < 1f)
                {
                    LastShutterQuestProps.Power(wallBoxes[k], true);
                    boxTravel[k] = ReducedMotion ? 1f : Mathf.Min(1f,boxTravel[k]+dt*2.85f);
                    accessDoors[k].localRotation = Quaternion.Euler(0f,Mathf.SmoothStep(0,-104f,boxTravel[k]),0f);
                }
                if ((shared.fuses & (2<<k)) != 0) wallBoxes[k].transform.Find("Fuse").gameObject.SetActive(false);
            }
            ReadRescuePanels(shared);
            overrideGrip.localRotation = Quaternion.Euler(shared.arm*6.25f,0,0);
        }
    }
}

