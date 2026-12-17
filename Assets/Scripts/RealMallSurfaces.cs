using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // A scene-owned set of authored surface finishes. Install after the mall
    // builders and before the lighting pass; dispose with the scene director.
    public sealed class RealMallSurfaces : IDisposable
    {
        public const string PacketName = "RealMallSurfaces.bytes";
        public const int DesktopTextureBytes = 10486360;
        const int Families = 9, Channels = 3;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
        static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
        static readonly int FinishMap = Shader.PropertyToID("_MetallicGlossMap");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int SmoothnessSource = Shader.PropertyToID("_SmoothnessTextureChannel");
        static readonly string[] Labels = {
            "Champagne terrazzo", "Vein-cut wall stone", "Brushed alloy",
            "Rolled shutters", "Honed slate", "Trowel finish",
            "Meranti", "Honed travertine", "Powder coat"
        };
        readonly Texture2D[,] tiles = new Texture2D[Families, Channels];
        readonly List<Object> owned = new List<Object>(40);
        bool disposed;
        public int BoundRenderers { get; private set; }
        public int BoundSlots { get; private set; }

        enum Area { None, Pharmacy, Concourse, Upper, Tenants, Escalators, Stores }
        enum Look { Ground, LinkFloor, UpperFloor, ShopFloor, Plaster, LobbyPlaster, Backwall,
                    InteriorLining, Stainless, ShopSteel, Louvre, UpperLouvre, NeutralFrame, PublicStone,
                    SatinBrass, Bronze, RetailWood, Timber, Treads, MidnightGlass }
        readonly struct Change
        {
            public readonly MeshRenderer renderer;
            public readonly Material[] old, updated;
            public readonly int count;
            public Change(MeshRenderer renderer, Material[] old, Material[] updated, int count)
            {
                this.renderer = renderer;
                this.old = old;
                this.updated = updated;
                this.count = count;
            }
        }

        // No asset or binding failure is allowed to replace the level with a
        // fault screen. The original textures and renderers already exist.
        public static RealMallSurfaces Apply(Transform root)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            var surfaces = new RealMallSurfaces();
            try
            {
                surfaces.Load();
                surfaces.InstallProbes(root);
                surfaces.Bind(root);
                Debug.Log("CLOSING_TIME ART / PBR "+surfaces.BoundRenderers+" renderers / "+
                    surfaces.BoundSlots+" materials, "+Families+" sets, "+RoomCount+
                    " baked probes. Ground radiance="+(surfaces.deckShader!=null)+".");
                return surfaces;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is UnityException ||
                                      e is InvalidOperationException)
            {
                surfaces.Dispose();
                Debug.LogWarning("Real mall finish pack unavailable. Keeping original surfaces. " + e.Message, root);
                return null;
            }
        }

        static Area Region(Transform start, Transform root)
        {
            bool stores = false;
            for (var t = start; t && t != root; t = t.parent)
            {
                switch (t.name)
                {
                    case "GALERI SERI  /  G": return Area.Concourse;
                    case "GALERI SERI  /  LEVEL 2": return stores ? Area.Stores : Area.Upper;
                    case "L2.03  /  Stores": stores = true; break;
                    case "L2.04  /  Kuala Lumpur": return Area.None;
                    case "Fountain Court | linked escalators G / L2": return Area.Escalators;
                    case "G–04  •  Farmasi": return Area.Pharmacy;
                    case "Cinema Walk | Tenants":
                    case "Style & Tech | Tenants": return Area.Tenants;
                }
            }
            return Area.None;
        }

        // Exact finish and section allow-list: no storefront lettering, glass,
        // emissive signs, props, quest materials, stock or exterior meshes.
        static Look? Match(Area area, string name)
        {
            switch (area)
            {
                case Area.Pharmacy:
                    switch (name)
                    {
                        case "Repolished terrazzo": return Look.LinkFloor;
                        case "Mineral panels": return Look.LobbyPlaster;
                        case "Rolled steel shutters": return Look.Louvre;
                        case "Brushed steel": return Look.Stainless;
                        case "Service brass": return Look.SatinBrass;
                        case "Powder-coated frames": return Look.NeutralFrame;
                    }
                    goto case Area.Tenants;
                case Area.Concourse:
                    switch (name)
                    {
                        case "Brushed terrazzo": return Look.Ground;
                        case "Mineral cladding": return Look.Plaster;
                        case "Brushed aluminium": return Look.Stainless;
                        case "Fluted panels": return Look.Louvre;
                        case "Travertine": return Look.PublicStone;
                        case "Satin brass": return Look.SatinBrass;
                        case "Gilded relief": return Look.Bronze;
                        case "Meranti bench": return Look.Timber;
                        case "Midnight roof glazing": return Look.MidnightGlass;
                        case "Manganese frame": return Look.NeutralFrame;
                    }
                    break;
                case Area.Stores:
                    switch (name)
                    {
                        case "L2 / Pearl terrazzo": return Look.ShopFloor;
                        case "L2 / Warm mineral": return Look.Backwall;
                    }
                    goto case Area.Upper;
                case Area.Upper:
                    switch (name)
                    {
                        case "L2 / Pearl terrazzo": return Look.UpperFloor;
                        case "L2 / Warm mineral": return Look.Plaster;
                        case "L2 / Brushed silver": return Look.Stainless;
                        case "L2 / Roll grille": return Look.UpperLouvre;
                        case "L2 / Champagne bronze": return Look.SatinBrass;
                        case "L2 / Oiled meranti": return Look.Timber;
                        case "L2 / Night enamel": return Look.NeutralFrame;
                    }
                    break;
                case Area.Tenants:
                    switch (name)
                    {
                        case "Interior slate floor": return Look.ShopFloor;
                        case "Satin shop lining": return Look.InteriorLining;
                        case "Brushed return": return Look.ShopSteel;
                        case "Shop grille": return Look.Louvre;
                        case "Dark aluminium": return Look.NeutralFrame;
                        case "Oak joinery":
                        case "Walnut veneer": return Look.RetailWood;
                        case "Brass nosing": return Look.SatinBrass;
                    }
                    break;
                case Area.Escalators:
                    if (name == "Satin steel") return Look.Stainless;
                    if (name == "Aged brass") return Look.Bronze;
                    if (name == "Treads") return Look.Treads;
                    break;
            }
            return null;
        }

        void Bind(Transform root)
        {
            var materials = new Dictionary<(Material, Look, int), Material>();
            var changes = new List<Change>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var area = Region(renderer.transform, root);
                if (area == Area.None) continue;
                var old = renderer.sharedMaterials;
                Material[] updated = null;
                int changed = 0;
                for (int i = 0; i < old.Length; ++i)
                {
                    var original = old[i];
                    if (!original || !original.shader || original.shader.name != "Universal Render Pipeline/Lit" ||
                        original.renderQueue >= 2500 || original.GetTag("RenderType", false, "Opaque") != "Opaque")
                        continue;
                    var look = Match(area, original.name);
                    if (!look.HasValue) continue;
                    int room = SlabRoom(renderer.transform.parent,look.Value);
                    var key = (original, look.Value, room);
                    if (!materials.TryGetValue(key, out var replacement))
                    {
                        bool deck=room>=0 && deckShader;
                        replacement = deck ? new Material(deckShader) : new Material(original);
                        replacement.name=original.name;
                        owned.Add(replacement);
                        Assign(replacement, look.Value, area);
                        if (deck)
                        {
                            int level=look.Value==Look.UpperFloor?1:0;
                            replacement.SetTexture("_DeckLight",floorLight[level]);
                            replacement.SetVector("_DeckSpace",floorSpace[level]);
                            BindRadiance(replacement,RoomNames[room]);
                        }
                        materials.Add(key, replacement);
                    }
                    if (updated == null) updated = (Material[])old.Clone();
                    updated[i] = replacement;
                    ++changed;
                }
                if (updated != null) changes.Add(new Change(renderer, old, updated, changed));
            }
            if (changes.Count == 0) throw new InvalidDataException("No matching architectural finishes.");
            int committed = 0;
            try
            {
                for (; committed < changes.Count; ++committed)
                {
                    var change = changes[committed];
                    change.renderer.sharedMaterials = change.updated;
                    BoundSlots += change.count;
                }
                BoundRenderers = committed;
            }
            catch
            {
                for (int i = 0; i < committed; ++i)
                    changes[i].renderer.sharedMaterials = changes[i].old;
                throw;
            }
        }

        void Assign(Material m, Look style, Area area)
        {
            Vector2 scale = Vector2.one, phase = Vector2.zero;
            float smooth = 1f, bump = .69f;
            int family = 0, tint = 0xffffff;
            switch (style)
            {
                case Look.LinkFloor:
                    // CorridorArt starts this slab at UV (0,0); the remaining
                    // concourse is world-phased. The terrazzo pours now meet.
                    phase = new Vector2(-6f / 3.2f, -12.5f / 3.2f);
                    break;
                case Look.UpperFloor:
                    tint = 0xf5f3ee;
                    smooth = .94f;
                    break;
                case Look.ShopFloor:
                    family = 4;
                    // Floor UVs are 2.0 m in the shop and 3.2 m in Stores.
                    scale *= area == Area.Stores ? 3.2f / 1.8f : 2f / 1.8f;
                    tint = area == Area.Stores ? 0xe4e4e3 : 0xfffaf2;
                    smooth = .94f;
                    bump = .82f;
                    break;
                case Look.Plaster:
                    family = 1;
                    scale *= area == Area.Upper ? 1.7f / 1.6f : 1f;
                    bump = .75f;
                    break;
                case Look.LobbyPlaster:
                    family = 1;
                    scale *= 1.35f / 1.6f;
                    tint = 0xfbf5e9;
                    bump = .70f;
                    break;
                case Look.InteriorLining:
                    family = 5;
                    scale *= 1.50f / 1.60f;
                    tint = 0xf4f0e7;
                    bump = .68f;
                    break;
                case Look.Backwall:
                    family = 5;
                    scale *= 1.70f / 1.60f;
                    bump = .84f;
                    break;
                case Look.Stainless:
                    family = 2;
                    smooth = .81f;
                    bump = .78f;
                    break;
                case Look.ShopSteel:
                    family = 2;
                    smooth = .82f;
                    bump = .68f;
                    break;
                case Look.Louvre:
                    family = 3;
                    if (area == Area.Concourse) scale *= 1.55f / 1.6f;
                    if (area == Area.Tenants || m.name == "Shop grille")
                        scale = new Vector2(1.4f, 1.73f);
                    smooth = .82f;
                    bump = .74f;
                    break;
                case Look.UpperLouvre:
                    family = 3;
                    phase = new Vector2(.10f, .2f);
                    scale *= 1.62f / 1.60f;
                    tint = 0xf1eee2;
                    smooth = .76f;
                    bump = .78f;
                    break;
                case Look.PublicStone:
                    family=7;
                    scale *= 1.70f/1.60f;
                    bump=.69f;
                    break;
                case Look.SatinBrass:
                case Look.Bronze:
                    family=2;
                    scale *= 1.4f;
                    tint=style==Look.SatinBrass?0xffd393:0xdeb073;
                    smooth=style==Look.SatinBrass?.96f:.84f;
                    bump=.63f;
                    break;
                case Look.Timber:
                    family=6;
                    scale *= area==Area.Upper?.86f/.95f:.90f/.95f;
                    smooth=.97f;
                    bump=.68f;
                    break;
                case Look.RetailWood:
                    family=6;
                    tint=m.name=="Walnut veneer"?0xd6bcb7:0xfff5ec;
                    scale=new Vector2(1.25f,.69f);
                    bump=.48f;
                    break;
                case Look.NeutralFrame:
                    family=8;
                    scale *= 1.24f;
                    tint=0xb4bec3;
                    smooth=.85f;
                    bump=.61f;
                    break;
                case Look.Treads:
                    // Preserve the existing safety nosing and moving UVs.
                    // The low-level upward return is proportional to that map.
                    m.SetTexture("_EmissionMap",m.GetTexture(BaseMap));
                    m.SetColor("_EmissionColor",new Color(.070f,.073f,.076f,1f));
                    m.EnableKeyword("_EMISSION");
                    m.SetFloat(Smoothness,.57f);
                    return;
                case Look.MidnightGlass:
                    m.SetColor("_EmissionColor",new Color(.051f,.084f,.122f,1f));
                    m.SetFloat(Smoothness,.71f);
                    return;
            }
            m.SetTexture(BaseMap, tiles[family, 0]);
            m.SetTexture(BumpMap, tiles[family, 1]);
            m.SetTexture(FinishMap, tiles[family, 2]);
            m.SetTextureScale(BaseMap, scale);
            m.SetTextureOffset(BaseMap, phase);
            m.SetColor(BaseColor, new Color32((byte)(tint >> 16), (byte)(tint >> 8), (byte)tint, 255));
            m.SetFloat(Smoothness, smooth);
            m.SetFloat(SmoothnessSource, 0f);
            m.SetFloat(BumpScale, bump);
            // Keep embossed details visible even on the sleeping concession
            // circuit. The emissive map must align with the new albedo.
            if(m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionMap"))
            {
                m.SetTexture("_EmissionMap",tiles[family,0]);
                if(style==Look.RetailWood) m.SetColor("_EmissionColor",new Color(.132f,.121f,.104f,1f));
                if(style==Look.InteriorLining) m.SetColor("_EmissionColor",new Color(.102f,.096f,.084f,1f));
                if(style==Look.ShopFloor) m.SetColor("_EmissionColor",new Color(.084f,.080f,.072f,1f));
                if(style==Look.Louvre) m.SetColor("_EmissionColor",new Color(.046f,.046f,.043f,1f));
            }
            if (m.shader==deckShader) return; // dedicated deck always carries all three maps
            m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }


        // World-space floor occlusion is static. Keeping each room's light field
        // separate prevents an upstairs wall from casting into the arcade.
        const int RoomCount = 10;
        static readonly string[] RoomNames = {
            "Arcade", "Concourse", "Cinema", "Style", "Fountain", "Balcony",
            "Gallery", "Selera", "Dock", "Plant"
        };
        readonly Texture2D[] floorLight = new Texture2D[2];
        readonly Vector4[] floorSpace = new Vector4[2];
        readonly Cubemap[] maps = new Cubemap[RoomCount];
        readonly Vector3[] eye = new Vector3[RoomCount], low = new Vector3[RoomCount], high = new Vector3[RoomCount];
        Shader deckShader;
        static byte[] Exact(BinaryReader reader, int count)
        {
            byte[] data = reader.ReadBytes(count);
            if (data.Length != count) throw new EndOfStreamException("Incomplete gallery light bake.");
            return data;
        }
        static Vector3 Location(BinaryReader reader)
        {
            var p = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            if (!(p.sqrMagnitude < 128f * 128f)) throw new InvalidDataException("Bad room coordinates.");
            return p;
        }
        void LoadDecks(BinaryReader reader)
        {
            for (int k=0; k<2; ++k)
            {
                int w=reader.ReadUInt16(), h=reader.ReadUInt16();
                if (w!=(k==0?1024:512) || h!=(k==0?768:448))
                    throw new InvalidDataException("Unknown floor map.");
                float x=reader.ReadSingle(), z=reader.ReadSingle();
                float dx=reader.ReadSingle()-x, dz=reader.ReadSingle()-z;
                if (!(dx>1f && dx<80f && dz>1f && dz<80f))
                    throw new InvalidDataException("Corrupt floor footprint.");
                floorSpace[k]=new Vector4(1/dx,1/dz,-x/dx,-z/dz);
                byte[] texels=Exact(reader,w*h*4);
                var tex=new Texture2D(w,h,TextureFormat.RGBA32,false,true) {
                    name=k==0?"G / Arcade bounce":"L2 / Gallery bounce",
                    filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp
                };
                owned.Add(tex);
                tex.LoadRawTextureData(texels);
                tex.Apply(false,true);
                floorLight[k]=tex;
            }
            deckShader=Resources.Load<Shader>("ClosingTimeFloor");
            if (!deckShader || !deckShader.isSupported)
            {
                Debug.LogWarning("Closing Time floor unavailable; retaining the ordinary polished Lit surface.");
                deckShader=null;
            }
        }
        void LoadRooms(BinaryReader reader)
        {
            if (reader.ReadByte()!=RoomCount) throw new InvalidDataException("Incomplete lighting zones.");
            bool hdr=SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf);
            for (int k=0;k<RoomCount;++k)
            {
                int id=reader.ReadByte(), n=reader.ReadUInt16();
                if(id!=k || n!=(k<7?128:64)) throw new InvalidDataException("Unexpected radiance map.");
                eye[k]=Location(reader);
                low[k]=Location(reader);
                high[k]=Location(reader);
                Vector3 delta=high[k]-low[k];
                if (delta.x<1f || delta.y<1f || delta.z<1f ||
                    !new Bounds((high[k]+low[k])*.5f,delta).Contains(eye[k]))
                    throw new InvalidDataException("Invalid reflection zone.");
                // Already mip-filtered in linear light. No runtime convolution.
                // Keep an LDR path on devices that cannot sample half textures.
                var cube=new Cubemap(n,hdr?TextureFormat.RGBAHalf:TextureFormat.RGBA32,true) {
                    name="Closing Time / "+RoomNames[k],
                    wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
                };
                owned.Add(cube);
                int mip=0;
                for(int side=n; side>=1; side>>=1,++mip)
                for(int face=0;face<6;++face)
                {
                    var bits=Exact(reader,side*side*8);
                    if(hdr) cube.SetPixelData(bits,mip,(CubemapFace)face);
                    else
                    {
                        var rgba=new byte[side*side*4];
                        for (int j=0; j<rgba.Length; ++j)
                        {
                            float v=Mathf.HalfToFloat((ushort)(bits[2*j]|(bits[2*j+1]<<8)));
                            rgba[j]=(byte)Mathf.RoundToInt(255f*Mathf.Clamp01(Mathf.LinearToGammaSpace(v)));
                        }
                        cube.SetPixelData(rgba,mip,(CubemapFace)face);
                    }
                }
                cube.Apply(false,true);
                maps[k]=cube;
            }
        }
        internal bool BindRadiance(Material target,string zone)
        {
            int i=Array.IndexOf(RoomNames,zone);
            if (disposed || !target || i<0 || !maps[i] || !target.HasProperty("_RoomLight")) return false;
            var o=eye[i];
            target.SetTexture("_RoomLight",maps[i]);
            target.SetVector("_RoomOrigin",new Vector4(o.x,o.y,o.z,maps[i].width==128?1f:.84f));
            target.SetVector("_RoomMin",low[i]);
            target.SetVector("_RoomMax",high[i]);
            return true;
        }

        static int SlabRoom(Transform owner,Look look)
        {
            if (look==Look.LinkFloor) return 0;
            if (look==Look.Ground || look==Look.UpperFloor)
            {
                switch(owner.name)
                {
                    case "02 / Fountain court": return 4;
                    case "03 / Cinema Walk": return 2;
                    case "04 / Style and Tech": return 3;
                    case "L2.01  /  Clock balcony": return 5;
                    case "L2.02  /  Lantern court": return 6;
                    default: return look==Look.UpperFloor?6:1;
                }
            }
            return -1;
        }

        void InstallProbes(Transform root)
        {
            // Replace only the three existing static-architecture captures.
            // A single startup capture used to require 18 extra camera faces.
            // Other rooms use matching box-projected proxies with no cameras.
            var found = root.GetComponentsInChildren<UnityEngine.ReflectionProbe>(true);
            for (int k=0;k<RoomCount;++k)
            {
                ReflectionProbe probe=null;
                foreach(var old in found)
                {
                    if(k==0 && old.name=="Atrium cubemap • static architecture") { probe=old; break; }
                    if((k==2 || k==3) && old.name=="Storefront reflections" &&
                        (old.transform.localPosition.x<0f)==(k==2)) { probe=old; break; }
                }
                if(!probe)
                {
                    var go=new GameObject("Closing Time / "+RoomNames[k]) { layer=8 };
                    owned.Add(go);
                    go.transform.SetParent(root,false);
                    probe=go.AddComponent<ReflectionProbe>();
                }
                probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Custom;
                probe.customBakedTexture=maps[k];
                probe.transform.position=root.TransformPoint(eye[k]);
                probe.center=(high[k]+low[k])*.5f-eye[k];
                probe.size=high[k]-low[k];
                probe.boxProjection=true;
                probe.intensity=k==4?.74f:k>=7?.60f:.69f;
            }
            Shader.SetGlobalFloat("_CS_Brownout",0f);
        }


        static int BlockBytes(int n, bool alpha)
        {
            int b = Mathf.Max(1, (n + 3) >> 2);
            return b * b * (alpha ? 16 : 8);
        }

        static int PackedBytes(int n, bool alpha)
        {
            int count = 0;
            for (; n > 0; n >>= 1) count += BlockBytes(n, alpha);
            return count;
        }

        void Load()
        {
            string path = PacketName;
            using (var f = PacketIO.OpenPacket(path))
            using (var gz = new GZipStream(f, CompressionMode.Decompress))
            using (var d = new BinaryReader(gz))
            {
                if (d.ReadUInt32() != 0x32534d52 || d.ReadByte() != Families)
                    throw new InvalidDataException("Unexpected RMS2 material pack header.");
                for (int i = 0; i < Families; ++i)
                {
                    int family = d.ReadByte(), n = d.ReadUInt16();
                    if (family != i || n != (i == 0 ? 1024 : 512))
                        throw new InvalidDataException("Unexpected mall texture dimensions or index.");
                    for (int j = 0; j < Channels; ++j)
                    {
                        bool alpha = j != 0;
                        int count = d.ReadInt32();
                        if (count != PackedBytes(n, alpha))
                            throw new InvalidDataException("Wrong mall mip size.");
                        var bytes = d.ReadBytes(count);
                        if (bytes.Length != count)
                            throw new EndOfStreamException("Truncated mall texture.");
                        var format = alpha ? TextureFormat.DXT5 : TextureFormat.DXT1;
                        if (!SystemInfo.SupportsTextureFormat(format))
                        {
                            bytes = Decode(bytes, n, alpha);
                            format = TextureFormat.RGBA32;
                        }
                        var tile = new Texture2D(n, n, format, true, j != 0)
                        {
                            name = "RealMall / " + Labels[i] + (j == 0 ? " Albedo" : j == 1 ? " Relief" : " Finish"),
                            wrapMode = TextureWrapMode.Repeat,
                            filterMode = FilterMode.Trilinear,
                            anisoLevel = j == 0 ? 8 : 4
                        };
                        owned.Add(tile);
                        tile.LoadRawTextureData(bytes);
                        tile.Apply(false, true);
                        tiles[i, j] = tile;
                    }
                }
                LoadDecks(d);
                LoadRooms(d);
                if (gz.ReadByte() >= 0) throw new InvalidDataException("Trailing material-pack data.");
            }
        }

        // Used only on a device without desktop BC1 or BC3. Includes all
        // tiny mips and preserves the Unity DXT5nm A/G channel arrangement.
        static byte[] Decode(byte[] src, int side, bool alpha)
        {
            int length = 0, input = 0, output = 0;
            for (int n = side; n > 0; n >>= 1) length += n * n * 4;
            var dst = new byte[length];
            var rgba = new byte[16];
            var ap = new byte[8];
            for (int n = side; n > 0; n >>= 1)
            {
                int stride = Mathf.Max(1, (n + 3) >> 2);
                for (int by = 0; by < stride; ++by)
                for (int bx = 0; bx < stride; ++bx)
                {
                    ulong abits = 0;
                    if (alpha)
                    {
                        int a = src[input], b = src[input + 1];
                        ap[0] = (byte)a; ap[1] = (byte)b;
                        if (a > b)
                            for (int j = 1; j <= 6; ++j) ap[j + 1] = (byte)(((7 - j) * a + j * b) / 7);
                        else
                        {
                            for (int j = 1; j <= 4; ++j) ap[j + 1] = (byte)(((5 - j) * a + j * b) / 5);
                            ap[6] = 0; ap[7] = 255;
                        }
                        for (int j = 0; j < 6; ++j) abits |= (ulong)src[input + 2 + j] << (8 * j);
                        input += 8;
                    }
                    int one = src[input] | src[input + 1] << 8;
                    int two = src[input + 2] | src[input + 3] << 8;
                    int indices = src[input + 4] | src[input + 5] << 8 |
                                  src[input + 6] << 16 | src[input + 7] << 24;
                    input += 8;
                    Expand(one, rgba, 0);
                    Expand(two, rgba, 4);
                    for (int j = 0; j < 3; ++j)
                    {
                        rgba[8 + j] = (byte)((2 * rgba[j] + rgba[4 + j]) / 3);
                        rgba[12 + j] = (byte)((rgba[j] + 2 * rgba[4 + j]) / 3);
                    }
                    for (int y = 0; y < 4 && by * 4 + y < n; ++y)
                    for (int x = 0; x < 4 && bx * 4 + x < n; ++x)
                    {
                        int j = y * 4 + x;
                        int index = ((indices >> (2 * j)) & 3) * 4;
                        int p = output + ((by * 4 + y) * n + bx * 4 + x) * 4;
                        dst[p] = rgba[index]; dst[p + 1] = rgba[index + 1]; dst[p + 2] = rgba[index + 2];
                        dst[p + 3] = alpha ? ap[(int)((abits >> (3 * j)) & 7)] : (byte)255;
                    }
                }
                output += n * n * 4;
            }
            return dst;
        }

        static void Expand(int value, byte[] target, int offset)
        {
            int r = value >> 11, g = (value >> 5) & 63, b = value & 31;
            target[offset] = (byte)((r << 3) | (r >> 2));
            target[offset + 1] = (byte)((g << 2) | (g >> 4));
            target[offset + 2] = (byte)((b << 3) | (b >> 2));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int i = owned.Count - 1; i >= 0; --i)
                if (owned[i])
                {
                    if (Application.isPlaying) Object.Destroy(owned[i]);
                    else Object.DestroyImmediate(owned[i]);
                }
            owned.Clear();
        }
    }
}

