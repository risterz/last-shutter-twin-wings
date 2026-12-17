// GALERI SERI | Medan Selera twin wash stations.
// Runtime material instances belong to FoodCourtWing. The six finish swatches
// are original, shared and imported with ordinary trilinear mipmaps. This code
// does not add lights, change the flashlight or sample the camera.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    internal sealed class WashStationFinish
    {
        const string MaterialRoot = "PharmacyShaders/";
        const string TextureRoot = "WashFinishes/";
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        static readonly int Metal = Shader.PropertyToID("_Metallic");
        static readonly int Smooth = Shader.PropertyToID("_Smoothness");
        static readonly int Relief = Shader.PropertyToID("_BumpScale");
        static readonly int Source = Shader.PropertyToID("_SmoothnessTextureChannel");
        static readonly int Albedo = Shader.PropertyToID("_BaseMap");
        static readonly int Normal = Shader.PropertyToID("_BumpMap");
        static readonly int Finish = Shader.PropertyToID("_MetallicGlossMap");
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");

        static readonly string[] Roles = {
            "stone","glaze","brushed","polished","rubber","cold","hot",
            "laminate","plinth","tile","grout","mirror","frame","dispenser",
            "window","label","opal"
        };
        readonly Dictionary<string,Material> made = new Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> allowed = new HashSet<string>(Roles,StringComparer.OrdinalIgnoreCase);
        readonly Func<Material,Material> own;
        readonly string location;

        WashStationFinish(int side,Func<Material,Material> own)
        {
            if(side!=-1 && side!=1) throw new ArgumentOutOfRangeException(nameof(side));
            this.own = own ?? throw new ArgumentNullException(nameof(own));
            location = side < 0 ? "West " : "East ";
        }

        internal static WashStationFinish Create(int side, Func<Material,Material> own)
            => new WashStationFinish(side,own);

        internal bool TryGet(string slot,out Material material)
        {
            material=null;
            if(string.IsNullOrEmpty(slot) || !allowed.Contains(slot)) return false;
            if(made.TryGetValue(slot,out material)) return material;
            string role=slot.ToLowerInvariant();
            material=Draw(role);
            made.Add(role,material);
            return true;
        }

        Material Draw(string slot)
        {
            // sRGB paint values within photographed material limits.
            // Smoothness uses alpha in the packed metallic map, never the
            // albedo alpha. Mirrors use the existing Selera room probe like
            // all other glossy meshes, not a planar camera or flat photo.
            switch(slot)
            {
                case "stone":     return Surface(slot,0x737269,.00f,1.00f,"Quartz",.78f,1.44f);
                case "glaze":     return Surface(slot,0xc6c3b7,.00f,.70f,"Glaze",.32f,1.00f);
                case "brushed":   return Surface(slot,0xb7b7b4,.94f,.95f,"Steel",.55f,1.00f);
                case "polished":  return Surface(slot,0xcfd0cd,.98f,.78f);
                case "rubber":    return Surface(slot,0x252928,.00f,.27f);
                case "cold":      return Surface(slot,0x357294,.00f,.56f);
                case "hot":       return Surface(slot,0x963d35,.00f,.57f);
                case "laminate":  return Surface(slot,0x536d63,.00f,.95f,"Laminate",.60f,1.62f);
                case "plinth":    return Surface(slot,0x353934,.00f,.39f);
                case "tile":      return Surface(slot,0x315d53,.00f,1.00f,"Tile",.54f,1.00f);
                case "grout":     return Surface(slot,0x494b43,.00f,.23f);
                case "mirror":    return Surface(slot,0x93a09a,.72f,.99f,"Mirror",.25f,1.00f);
                case "frame":     return Surface(slot,0xb1b2a8,.94f,.88f,"Steel",.51f,2.02f);
                case "dispenser": return Surface(slot,0xb7ae96,.00f,.43f);
                case "window":    return Surface(slot,0x304846,.08f,.65f);
                case "label":     return Surface(slot,0xc7c7af,.00f,.37f);
                case "opal":      return Surface(slot,0xc6c4ae,.00f,.42f,null,0f,1f,true);
                default:          throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        static T Resource<T>(string path) where T : UnityEngine.Object
        {
            var asset=Resources.Load<T>(path);
            if(!asset) throw new InvalidOperationException("Missing wash station finish resource "+path);
            return asset;
        }

        Material Surface(string slot,int rgb,float metal,float smooth,string map=null,float bump=0f,float scale=1f,bool litPanel=false)
        {
            var keep = Resource<Material>(MaterialRoot+(litPanel?"GlowLit":map!=null?"StoneLit":"PlainLit"));
            var m = own(new Material(keep) {name = "Selera wash / "+location+slot});
            m.SetColor(Tint,new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            m.SetFloat(Metal,metal);
            m.SetFloat(Smooth,smooth);
            m.SetFloat(Source,0f);
            m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            if(map!=null)
            {
                m.SetTexture(Albedo,Resource<Texture2D>(TextureRoot+map+"Base"));
                m.SetTexture(Normal,Resource<Texture2D>(TextureRoot+map+"Normal"));
                m.SetTexture(Finish,Resource<Texture2D>(TextureRoot+map+"Finish"));
                m.SetTextureScale("_BaseMap",Vector2.one*scale);
                if(slot=="glaze")
                {
                    // Both bowl X centers (+/-.692 m) map to the same wrapped
                    // UV centre .5; V uses the same physical basin depth. This
                    // matches the exact geometry ray bake without changing FBX.
                    // V period also phase-matches the rear wall UV fallback
                    // where metric height plus depth is near 1.452 m.
                    m.SetTextureScale("_BaseMap",new Vector2(1f/1.384f,1f/1.452f));
                    m.SetTextureOffset("_BaseMap",new Vector2(0f,.5f+.382f/1.452f));
                }
                m.SetFloat(Relief,bump);
                m.EnableKeyword("_NORMALMAP");
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if(litPanel)
            {
                // Only the frosted acrylic itself is luminous. Existing four
                // FoodCourt opal lights continue to illuminate actual surfaces.
                m.SetTexture("_EmissionMap",Texture2D.whiteTexture);
                m.SetColor(Glow,new Color(.24f,.219f,.183f,1f));
                m.EnableKeyword("_EMISSION");
            }
            return m;
        }
    }
}
