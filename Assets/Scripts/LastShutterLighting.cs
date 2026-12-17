// GALERI SERI | closing-time lighting
// Split warm hospitality sources from cool observation-gallery fill.
// Direct pools are aligned with the existing fixtures; static indirect light
// and reflection zones come from RealMallSurfaces. No new real-time lights,
// shadow maps, render passes or per-frame lighting controller.
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    public static class LastShutterLighting
    {
        enum Bank { None, Farmasi, Concourse, Fountain, Cinema, Style, Balcony, Gallery, Stores, Dock, ExitLane, Desk }

        // Trilight approximates reflected energy from the opal fixtures and pale
        // floor. In contrast, the direct sources stay local and supply the pools.
        const int sky=0x868b8e, horizon=0x777772, bounce=0x62594d;

        readonly struct Recipe
        {
            public readonly int sRGB;
            public readonly float power, reach, cone, core;
            public readonly Vector3 at, aim;
            public readonly bool shift, look;

            public Recipe(int tint,float power=-1,float reach=0,float cone=0,float core=0)
            {
                sRGB=tint; this.power=power; this.reach=reach; this.cone=cone; this.core=core;
                at=aim=Vector3.zero; shift=look=false;
            }

            public Recipe(int tint,float power,float reach,float cone,float core,Vector3 at,Vector3? aim=null)
            {
                sRGB=tint; this.power=power; this.reach=reach; this.cone=cone; this.core=core;
                this.at=at; this.aim=aim.GetValueOrDefault(); shift=true; look=aim.HasValue;
            }
        }

        static Color Tint(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        static Vector3 At(float x,float y,float z) => new Vector3(x,y,z);

        static Bank Scope(Transform mall,Transform lamp)
        {
            Transform area=lamp.parent;
            if(!area) return Bank.None;
            Transform owner=area.parent;
            if(owner==mall)
                return area.name=="G–04  •  Farmasi" ? Bank.Farmasi : Bank.None;
            if(!owner) return Bank.None;
            if(owner.parent==mall)
            {
                // Match names as components, not Transform.Find paths. Several
                // original room names contain slashes and double spaces.
                if(owner.name=="GALERI SERI  /  G")
                {
                    switch(area.name)
                    {
                        case "01 / Concourse": return Bank.Concourse;
                        case "02 / Fountain court": return Bank.Fountain;
                        case "03 / Cinema Walk": return Bank.Cinema;
                        case "04 / Style and Tech": return Bank.Style;
                    }
                }
                if(owner.name=="GALERI SERI  /  LEVEL 2")
                {
                    switch(area.name)
                    {
                        case "L2.01  /  Clock balcony": return Bank.Balcony;
                        case "L2.02  /  Lantern court": return Bank.Gallery;
                        case "L2.03  /  Stores": return Bank.Stores;
                    }
                }
                if(owner.name=="Pharmacy | interactive set" && area.name=="Style and Tech | security return")
                    return Bank.Desk;
            }
            if(owner.name=="B1 / Receiving dock" && owner.parent &&
                owner.parent.name=="Service lift  /  G + B1" && owner.parent.parent==mall)
            {
                if(area.name=="B1 / receiving hall") return Bank.Dock;
                if(area.name=="B1 / exit lane") return Bank.ExitLane;
            }
            return Bank.None;
        }

        static Recipe Tune(Bank bank,string label,Vector3 p)
        {
            switch(bank)
            {
                case Bank.Farmasi:
                    switch(label)
                    {
                        case "Arcade light":   return new Recipe(0xffeed8,24.9f,9f,116f,71f,At(-2.65f,4.14f,0f),At(-1.94f,.66f,.26f));
                        case "North rim":     return new Recipe(0xe9f2fc,22.6f,9f,117f,69f,At(2.65f,4.14f,4.8f),At(1.79f,.72f,4.76f));
                        case "Exit spill":    return new Recipe(0xf3f4e8,19.2f,9.6f,120f,78f,At(2.65f,4.14f,-4.8f),At(2.25f,.63f,-4.81f));
                        case "Breaker pool": return new Recipe(0xffe3bf,16.7f,7.9f,112f,69f,At(-2.65f,4.14f,9.6f),At(-3.46f,.67f,8.83f));
                        case "Emergency light": return new Recipe(0xff985d,2.55f,4.8f);
                    }
                    break;

                case Bank.Concourse:
                    if(label=="Concourse downlight")
                    {
                        // Lower the origin to just under the frosted lenses.
                        // Far outer bays remain dimmer on the overnight circuit.
                        float power=Mathf.Abs(p.x)>23f?22.1f:Mathf.Abs(p.x)>16f?26.9f:30.4f;
                        return new Recipe(p.x<0?0xffe5c8:0xe8f0fa,power,10f,114f,69f,At(p.x,5.68f,p.z));
                    }
                    break;

                case Bank.Fountain:
                    if(label=="Service utility")
                        return new Recipe(0xe8f0e8,Mathf.Abs(p.x)<1f?12.1f:15.7f,7f,114f,74f);
                    if(label=="Moon pool") return new Recipe(0xc1d9f2,34.8f,10.5f,128f,87f);
                    if(label=="Clock face") return new Recipe(0xffe4bd,3.82f,3.85f);
                    break;

                case Bank.Cinema:
                case Bank.Style:
                    bool cinema=bank==Bank.Cinema;
                    if(label=="Wing downlight")
                    {
                        bool low=(Mathf.Abs(p.x)>27f)==(p.z<28f);
                        return new Recipe(cinema?0xffdfb7:0xe4eef7,low?22.6f:29.9f,10.4f,119f,69f,At(p.x,4.783f,p.z));
                    }
                    if(label=="Recovery desk spill")
                        return new Recipe(cinema?0xffe1c1:0xffefdb,14.1f,6.95f,111f,71f);
                    break;

                case Bank.Balcony:
                    if(label=="Dispatch reading light") return new Recipe(0xffe3bb,10.42f,4.65f,116f,76f);
                    if(label=="Balcony return") return new Recipe(0xe5f0fa,11.35f,4.62f,119f,77f,At(4f,2.285f,31.56f));
                    break;

                case Bank.Gallery:
                    switch(label)
                    {
                        case "Gallery / lantern":  return new Recipe(0xffd6ae,21.4f,7.09f,110f,66f);
                        case "Gallery / front":    return new Recipe(0xffefda,24.2f,7.80f,114f,71f);
                        case "Gallery / night":    return new Recipe(0xd0e2f6,20.9f,8.82f,118f,68f);
                        case "Gallery / north":    return new Recipe(0xe0ebf7,20.1f,8.20f,115f,66f);
                        case "Stores / threshold": return new Recipe(0xffe9ce,22.7f,7.30f,115f,72f);
                    }
                    break;

                case Bank.Stores:
                    if(label=="Stores / work lamp")
                        return new Recipe(0xe8f1eb,16.1f,6.08f,124f,75f,At(11.5f,3.10f,54.136f));
                    break;

                case Bank.Dock:
                    if(label=="Pool / dock strip")
                    {
                        bool sodium=(p.z>17f && p.z<20f)||p.z>26f;
                        return new Recipe(sodium?0xffd89d:0xdcecec,p.z>17f&&p.z<20f?17.92f:24.1f,8.8f,116f,71f);
                    }
                    if(label=="Cold spill / storage") return new Recipe(0xc6dbe6,7.13f,5.10f);
                    if(label=="Tail / forklift") return new Recipe(0xff864a,4.24f,4.50f);
                    break;

                case Bank.ExitLane:
                    if(label=="Street / blue spill") return new Recipe(0xc8dcf5,23.21f,6.45f);
                    break;

                case Bank.Desk:
                    // Keep the director-owned multiplier and timed state.
                    if(label=="Security desk light") return new Recipe(0xffe9c8);
                    break;
            }
            // Unlisted lamps are untouched, including partner, stair breach,
            // interlocks, chase, opening timing, CCTV and the film's two keys.
            return default;
        }

        public static void Apply(Transform mall)
        {
            if(!mall) return;
            bool farmasi=false;
            foreach(Light lamp in mall.GetComponentsInChildren<Light>(true))
            {
                Transform t=lamp.transform;
                if (lamp.type==LightType.Spot && lamp.name=="Hand torch" &&
                    t.parent && t.parent.name=="Main Camera")
                {
                    // A flashlight with a compact LED core and a wide secondary
                    // reflector. Preserve the player's switch, battery boost,
                    // luminous power, range, axis and actual shadow behaviour.
                    lamp.spotAngle=54f;
                    lamp.innerSpotAngle=16.5f;
                    lamp.color=Tint(0xfff3df);
                    continue;
                }
                Bank bank=Scope(mall,t);
                Recipe r=Tune(bank,lamp.name,t.localPosition);
                if(r.sRGB==0) continue;
                farmasi|=bank==Bank.Farmasi;
                lamp.color=Tint(r.sRGB);
                if(r.power>=0) lamp.intensity=r.power;
                if(r.reach>0) lamp.range=Mathf.Min(lamp.range,r.reach);
                if(r.cone>0 && lamp.type==LightType.Spot)
                {
                    lamp.spotAngle=r.cone;
                    lamp.innerSpotAngle=r.core;
                }
                if(r.shift) t.localPosition=r.at;
                if(r.look) t.localRotation=Quaternion.LookRotation(r.aim-t.localPosition,Vector3.forward);
            }
            if(farmasi && RenderSettings.ambientMode==AmbientMode.Trilight)
            {
                RenderSettings.ambientSkyColor=Tint(sky);
                RenderSettings.ambientEquatorColor=Tint(horizon);
                RenderSettings.ambientGroundColor=Tint(bounce);
                // Retain the 44 m streaming/culling boundary, and move the
                // tint away from a green cast without changing the fog mode.
                if(RenderSettings.fog && RenderSettings.fogMode==FogMode.Linear)
                    RenderSettings.fogColor=Tint(0x202935);
            }
        }
    }
}

