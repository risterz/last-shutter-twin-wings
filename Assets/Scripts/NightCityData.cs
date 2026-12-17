using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // StreamingAssets is identical in the editor and the Windows Mono build.
    // All inputs ship with Last Shutter; the mall does not use external URLs.
    internal static class NightCityData
    {
        // The original UpperMall owns all generated objects. These two pure
        // C# mesh builders need no new scene script bindings in existing saves.
        [ThreadStatic] static List<Object> current;

        internal sealed class Scope : IDisposable
        {
            readonly List<Object> previous;

            internal Scope(List<Object> owner)
            {
                previous = current;
                current = owner;
            }

            public void Dispose() => current = previous;
        }

        internal static T Keep<T>(T asset) where T : Object
        {
            if (current == null) throw new InvalidOperationException("Night city outside its owner scope.");
            current.Add(asset);
            return asset;
        }

        internal static Stream Open(string name)
        {
            if (name != "District.bytes" && name != "District.png" && name != "Petronas.bytes")
                throw new InvalidDataException("Unknown night district asset: " + name);
            string path = Path.Combine("NightCity", name);
            var input = PacketIO.OpenPacket(path);
            if (input.Length >= 64 && input.Length <= 64L*1024*1024) return input;
            input.Dispose();
            throw new InvalidDataException("Invalid night district asset size: " + name);
        }

        internal static Texture2D Texture(string name)
        {
            byte[] bytes;
            using (var input=Open(name))
            using (var reader=new BinaryReader(input))
                bytes = reader.ReadBytes((int)input.Length);
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            try
            {
                if (!ImageConversion.LoadImage(atlas, bytes, false) ||
                    atlas.width != 2048 || atlas.height != 2048)
                    throw new InvalidDataException("Invalid city atlas: " + name);
                if (atlas.mipmapCount < 2)
                {
                    var pixels=atlas.GetPixels32();
                    if (Application.isPlaying) Object.Destroy(atlas);
                    else Object.DestroyImmediate(atlas);
                    atlas=new Texture2D(2048,2048,TextureFormat.RGBA32,true);
                    atlas.SetPixels32(pixels);
                }
                atlas.Apply(true,true);
                atlas.name = "Kuala Lumpur / Facade atlas";
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.filterMode = FilterMode.Trilinear;
                atlas.anisoLevel = 2;
                return atlas;
            }
            catch
            {
                if (Application.isPlaying) Object.Destroy(atlas);
                else Object.DestroyImmediate(atlas);
                throw;
            }
        }

        internal static void Atmosphere(Transform parent, List<Object> owned)
        {
            // One inward shell, one emissive material and one lookup texture.
            // Keep the shell outside the entire mall and district. A smaller shell
            // centered on the gallery intersects the ground-floor wings and can
            // occlude their storefronts when viewed from the upstairs railing.
            // The dome lies beyond interior linear fog. Sample its own
            // atmospheric radiance instead of flattening it at the fog wall.
            // Never move the dome inward: it must not cover the lower shops.
            var clouds=Resources.Load<TextAsset>("ClosingTimeClouds");
            var shader=Resources.Load<Shader>("ClosingTimeSky");
            bool authored=clouds && shader && shader.isSupported;
            Texture2D lut=null;
            if (authored)
            {
                lut=new Texture2D(2,2,TextureFormat.RGB24,false);
                owned.Add(lut);
                authored=ImageConversion.LoadImage(lut,clouds.bytes,true) && lut.width==1536 && lut.height==640;
            }
            if (!authored)
            {
                var rgb=EquatorialAir.Lookup();
                var pixels=new Color32[EquatorialAir.Width*EquatorialAir.Height];
                for(int i=0;i<pixels.Length;++i)
                    pixels[i]=new Color32(rgb[3*i],rgb[3*i+1],rgb[3*i+2],255);
                lut=new Texture2D(EquatorialAir.Width,EquatorialAir.Height,TextureFormat.RGBA32,false);
                owned.Add(lut);
                lut.SetPixels32(pixels);
                lut.Apply(false,true);
                shader=Shader.Find("Universal Render Pipeline/Lit");
                Debug.LogWarning("Using original KL sky lookup.");
            }
            lut.name="Equatorial haze";
            lut.wrapModeU=TextureWrapMode.Repeat;
            lut.wrapModeV=TextureWrapMode.Clamp;
            lut.filterMode=FilterMode.Bilinear;
            var surface=new Material(shader);
            owned.Add(surface);
            surface.name="City / Rainclouds";
            if (!authored)
            {
                surface.SetColor("_BaseColor",Color.black);
                surface.SetFloat("_Smoothness",0f);
                surface.SetFloat("_Metallic",0f);
                surface.EnableKeyword("_EMISSION");
                surface.SetColor("_EmissionColor",Color.white);
            }
            surface.SetTexture("_EmissionMap",lut);

            const int around=80, rings=36, stride=around+1;
            var positions = new Vector3[(rings+1)*stride];
            var normals   = new Vector3[positions.Length];
            var uv        = new Vector2[positions.Length];
            var faces     = new List<int>(around*(rings-1)*6);
            for (int j=0; j<=rings; ++j)
            {
                float v=j/(float)rings, angle=(v-.5f)*Mathf.PI;
                float r=j==0 || j==rings ? 0f : Mathf.Cos(angle);
                float y=Mathf.Sin(angle);
                for (int i=0; i<=around; ++i)
                {
                    float u=i/(float)around, a=i==around ? 0f : u*Mathf.PI*2f;
                    var direction = new Vector3(Mathf.Sin(a)*r, y, Mathf.Cos(a)*r);
                    int k=i+j*stride;
                    positions[k] = direction*75f;
                    normals[k] = -direction;
                    uv[k] = new Vector2(u,(v*(lut.height-1)+.5f)/lut.height);
                    if (i==around || j==rings) continue;
                    if (j<rings-1) { faces.Add(k); faces.Add(k+stride); faces.Add(k+stride+1); }
                    if (j>0) { faces.Add(k); faces.Add(k+stride+1); faces.Add(k+1); }
                }
            }
            var dome = new Mesh { name = "Equatorial night  /  air volume" };
            owned.Add(dome);
            dome.vertices=positions; dome.normals=normals; dome.uv=uv;
            dome.SetTriangles(faces,0);
            dome.RecalculateBounds();
            dome.UploadMeshData(true);
            var air = new GameObject("Night atmosphere");
            air.transform.SetParent(parent,false);
            air.transform.localPosition = new Vector3(-4f,1.62f,44f);
            air.AddComponent<MeshFilter>().sharedMesh = dome;
            var renderer = air.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
        }
    }

    // Analytic night atmosphere. This lookup stores air colour only: no
    // buildings, outlines or baked skyline. Geometry supplies all parallax.
    internal static class EquatorialAir
    {
        internal const int Width = 768, Height = 240;

        static double Smooth(double t) => t * t * (3.0 - 2.0 * t);

        static double Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)x * 0x68bc21ebu ^ (uint)y * 0x02e5be93u ^ 0x09fa52bdu;
                n ^= n >> 16; n *= 0x7feb352du; n ^= n >> 15;
                n *= 0x846ca68bu; n ^= n >> 16;
                return (n & 0xffffu) / 65535.0;
            }
        }

        static double Noise(double x, double y)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(y);
            double fx = Smooth(x-a), fy = Smooth(y-b);
            double top = Hash(a,b)*(1-fx) + Hash(a+1,b)*fx;
            double bottom = Hash(a,b+1)*(1-fx) + Hash(a+1,b+1)*fx;
            return top + (bottom - top)*fy;
        }

        static byte Gamma(double light)
        {
            double x = Math.Min(1.0, Math.Max(0.0, light));
            double s = x < .0031308 ? 12.92*x : 1.055*Math.Pow(x, 1.0/2.4)-.055;
            return (byte)(s * 255.0 + .5);
        }

        // Azimuth increases from +Z towards +X. The first row is nadir.
        internal static byte[] Lookup()
        {
            byte[] rgb = new byte[Width*Height*3];
            var x = new double[Width]; var z = new double[Width];
            for (int i=0; i<Width; ++i)
            {
                double a = (i+.5)*Math.PI*2/Width;
                x[i]=Math.Sin(a); z[i]=Math.Cos(a);
            }
            for (int j=0; j<Height; ++j)
            {
                double pitch = Math.PI*(j/(double)(Height-1)-.5);
                double h = Math.Sin(pitch), altitude = Math.Abs(h);
                double depth = Math.Cos(pitch)/(altitude+.165);
                double water = Math.Exp(-6.05*altitude), haze = Math.Exp(-3.12*altitude);
                for (int i=0; i<Width; ++i)
                {
                    double a=x[i]*depth, b=z[i]*depth;
                    double body = .54*Noise(a*1.7,b*2.8) + .27*Noise(a*3.55+5.2,b*5.7)
                                + .13*Noise(a*7.3,b*11.5-8.4) + .06*Noise(a*15.2,b*23.3);
                    double cloud = Math.Max(-.43,Math.Min(.57,(body-.49)*1.98)) * haze;
                    double glow = .5*(1.0+z[i]*.89-x[i]*.32)*water;
                    int p=(i+j*Width)*3;
                    rgb[p]   = Gamma(.006 + .163*water + .011*haze + .051*glow + .085*cloud);
                    rgb[p+1] = Gamma(.018 + .210*water + .039*haze + .018*glow + .102*cloud);
                    rgb[p+2] = Gamma(.052 + .238*water + .070*haze + .116*cloud);
                }
            }
            return rgb;
        }
    }
}
