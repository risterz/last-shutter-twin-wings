using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    [DefaultExecutionOrder(90)]
    internal sealed class Screening17Room : MonoBehaviour
    {
        SliceDemo director;
        GameObject projector, canister;
        Material screen, rail;
        Mesh screenMesh;
        AudioSource motor;
        int previousCard = -1;
        bool running, lampOn;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), GlowMap = Shader.PropertyToID("_EmissionMap");

        internal void Build(SliceDemo owner, Vector3 cart, Vector3 can, Vector3 sheet)
        {
            director=owner;
            projector=TwinQuestArt.Spawn("projector",transform,cart,Quaternion.Euler(0,-90,0));
            canister=TwinQuestArt.Spawn("reel",transform,can,Quaternion.Euler(0,22,0));
            director.TwCache21(80,canister); director.TwCache21(81,projector);
            // A single capsule-scale cart footprint, not a collider per authored prop part.
            var stool=new GameObject("CSG / cast base footprint"); stool.layer=8;
            stool.transform.SetParent(transform,false); stool.transform.localPosition=cart+new Vector3(0,.51f,0);
            var stop=stool.AddComponent<BoxCollider>();stop.size=new Vector3(.49f,1.02f,.50f);

            var speaker=new GameObject("CSG / optical sound head");
            speaker.transform.SetParent(transform,false); speaker.transform.localPosition=cart+Vector3.up*1.19f;
            motor=speaker.AddComponent<AudioSource>();
            motor.clip=Resources.Load<AudioClip>("Screening17/FilmMotor"); motor.loop=true; motor.playOnAwake=false;
            motor.spatialBlend=1f; motor.dopplerLevel=0f; motor.rolloffMode=AudioRolloffMode.Linear;
            motor.minDistance=1.4f; motor.maxDistance=23f; motor.volume=.57f; motor.priority=130;

            // A clipped portable projection sheet on the corridor side, not an emissive full-shop overlay.
            rail=new Material(Resources.Load<Material>("PharmacyShaders/PlainLit")){name="CSG / blackened aluminium rail"};
            rail.SetColor("_BaseColor",new Color(.061f,.070f,.073f,1));rail.SetFloat("_Metallic",.66f);rail.SetFloat("_Smoothness",.36f);
            const float width=1.40f,height=.875f;
            Bar("Top take-up cassette",sheet+new Vector3(-.032f,height*.5f+.023f,0),new Vector3(.080f,.077f,width+.085f));
            Bar("Weighted bottom seam",sheet+new Vector3(-.011f,-height*.5f-.017f,0),new Vector3(.035f,.042f,width+.028f));
            for(int k=-1;k<=1;k+=2)
                Bar("Mounting lug",sheet+new Vector3(-.094f,height*.5f+.022f,k*.58f),new Vector3(.194f,.038f,.045f));
            screenMesh=new Mesh{name="CSG / one-sided film screen"};
            // From the aisle, the player's screen-right is +Z. Normals face +X.
            screenMesh.vertices=new[]{new Vector3(0,-height*.5f,-width*.5f),new Vector3(0,height*.5f,-width*.5f),
                new Vector3(0,height*.5f,width*.5f),new Vector3(0,-height*.5f,width*.5f)};
            screenMesh.uv=new[]{new Vector2(.002f,.002f),new Vector2(.002f,.998f),new Vector2(.998f,.998f),new Vector2(.998f,.002f)};
            screenMesh.triangles=new[]{0,1,2,0,2,3}; screenMesh.RecalculateNormals(); screenMesh.RecalculateBounds();
            var sheetObj=new GameObject("CSG / optical projection");sheetObj.layer=8;sheetObj.transform.SetParent(transform,false);sheetObj.transform.localPosition=sheet;
            sheetObj.AddComponent<MeshFilter>().sharedMesh=screenMesh;
            var renderer=sheetObj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            screen=new Material(Resources.Load<Material>("PharmacyShaders/GlowLit")){name="CSG / silvered portable screen"};
            var atlas=Resources.Load<Texture2D>("Screening17/FilmFrames");
            screen.SetTexture(BaseMap,atlas);screen.SetTexture(GlowMap,atlas);
            screen.SetTextureScale("_BaseMap",new Vector2(.5f,.5f));
            screen.SetTextureScale("_EmissionMap",new Vector2(.5f,.5f));
            screen.SetColor("_BaseColor",new Color(.50f,.49f,.46f,1));screen.SetFloat("_Metallic",0);screen.SetFloat("_Smoothness",.15f);
            screen.EnableKeyword("_EMISSION");renderer.sharedMaterial=screen;
            SetCard(0);
        }

        void Bar(string label,Vector3 at,Vector3 size)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name="CSG / "+label;obj.layer=8;obj.transform.SetParent(transform,false);
            obj.transform.localPosition=at;obj.transform.localScale=size;
            var collider=obj.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            var r=obj.GetComponent<Renderer>();r.sharedMaterial=rail;r.shadowCastingMode=ShadowCastingMode.Off;
        }

        void SetCard(int i)
        {
            if(i==previousCard)return; previousCard=i;
            var off=new Vector2((i&1)*.5f,i<2?.5f:0f);
            screen.SetTextureOffset("_BaseMap",off);screen.SetTextureOffset("_EmissionMap",off);
            screen.SetColor("_EmissionColor",i==0?Color.black:new Color(.63f,.60f,.54f,1));
        }

#if TWINS_QA
        [System.Serializable] sealed class Film17ProjectorTrace
        {
            public bool paired,motor,lamp,audio,stationary,can;public int actor,phase,card,audioLoadState;public float seconds;
        }
        int film17TraceKey=-1;
        TwinQuestProjectorMotor proofDrive;Transform proofLamp;
#endif
        void LateUpdate()
        {
            if (!director || !screen || !projector || !canister || !motor) return;
            director.Film17Present(out int phase,out float t,out bool active,out bool sound);
            if (canister.activeSelf != (phase==0)) canister.SetActive(phase==0);
            bool on=phase==2 && active;
            bool changed=running!=on;
            if (changed) {running=on;TwinQuestArt.SetRunning(projector,on);}
            bool inspection=on || phase==3;
            if (changed || lampOn!=inspection) {lampOn=inspection;TwinQuestArt.SetLamp(projector,inspection);}
            bool audible=on && sound;
            if(audible && !motor.isPlaying && motor.clip) motor.Play();
            else if(!audible && motor.isPlaying) motor.Stop();
            // End-of-reel interlock stops the motor but leaves the still on an inspection lamp
            // until a guard files it. A late-arriving partner can read the same final frame.
            SetCard(phase==3 ? 3 : on ? (t<2.25f ? 1 : t<7.65f ? 2 : 3) : 0);
#if TWINS_QA
            if(!proofDrive)proofDrive=projector.GetComponent<TwinQuestProjectorMotor>();
            if(!proofLamp)proofLamp=projector.transform.Find("HotLens");
            bool turns=proofDrive && proofDrive.enabled, lit=proofLamp && proofLamp.gameObject.activeSelf, playing=motor.isPlaying;
            int tag=phase*256+previousCard*32+(turns?16:0)+(lit?8:0)+(playing?4:0)+(canister.activeSelf?2:0);
            if(tag!=film17TraceKey)
            {
                film17TraceKey=tag;
                var v=new Film17ProjectorTrace{paired=director.IsCoop,actor=director.Film17TraceActor,phase=phase,card=previousCard,
                    motor=turns,lamp=lit,audio=playing,stationary=!turns,can=canister.activeSelf,seconds=t,
                    audioLoadState=motor.clip?(int)motor.clip.loadState:-1};
                Debug.Log("TWIN17_PROJECTOR "+JsonUtility.ToJson(v));
            }
#endif
        }
        void OnDestroy()
        {
            if(screen)Destroy(screen);if(rail)Destroy(rail);if(screenMesh)Destroy(screenMesh);
        }
    }
}
