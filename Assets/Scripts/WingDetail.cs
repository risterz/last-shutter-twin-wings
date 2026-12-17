// Coupled to the hand-authored contact maps for the three Galeri Seri extensions.
// Every finish stays on the project's retained Lit variants; no new shader pass,
// trigger, rigidbody, reflection camera, or light is introduced.
using UnityEngine;
namespace LastShutter
{
    internal static class WingDetail
    {
        internal static bool Fine => !TwinWebQuality.Low;

        internal static void Slab(Material m,string asset,float polish,float relief)
        {
            var albedo=Resources.Load<Texture2D>(asset);
            var normal=Resources.Load<Texture2D>(asset+"Relief");
            var finish=Resources.Load<Texture2D>(asset+"Finish");
            if(!albedo || !normal || !finish)
                throw new System.InvalidOperationException("Missing finish maps: "+asset);
            m.SetTexture("_BaseMap",albedo);
            m.SetColor("_BaseColor",Color.white);
            m.SetTexture("_BumpMap",normal);
            m.SetTexture("_MetallicGlossMap",finish);
            m.SetFloat("_BumpScale",relief);
            m.SetFloat("_Smoothness",polish);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        internal static void Patina(Material m,string asset)
        {
            var tile=Resources.Load<Texture2D>(asset);
            if(!tile) throw new System.InvalidOperationException("Missing finish: "+asset);
            m.SetTexture("_BaseMap",tile);
        }
    }
}
