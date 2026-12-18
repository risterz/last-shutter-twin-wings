from pathlib import Path
P=Path(__file__).resolve().parent
f=P.parent/'overlay/Assets/Scripts/CarParkB2Art.cs';s=f.read_text()
s=s.replace('static Material slab,finish,hot,cold;','static Material slab,finish,hot,cold;\n        static Cubemap ambient;')
s=s.replace('slab=finish=hot=cold=null;','slab=finish=hot=cold=null;ambient=null;')
s=s.replace('        static Light Pool(','''        static void ArchitectureReflections(Transform root)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            if(!ambient){
                var cube=Track(new Cubemap(64,TextureFormat.RGBA32,true){name="B2 / offline six-face architectural radiance",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp});
                using(var ms=new MemoryStream(Bytes("AmbientCube"),false))
                using(var gz=new GZipStream(ms,CompressionMode.Decompress))
                using(var r=new BinaryReader(gz))
                {
                    for(int face=0;face<6;face++)for(int mip=0;mip<7;mip++){
                        int side=64>>mip;int size=side*side*4;var rgba=r.ReadBytes(size);
                        if(rgba.Length!=size)throw new EndOfStreamException("Truncated B2 room radiance");
                        cube.SetPixelData(rgba,mip,(CubemapFace)face);
                    }
                    if(gz.ReadByte()!=-1)throw new InvalidDataException("B2 room radiance trailer");
                }
                cube.Apply(false,true);ambient=cube;
            }
            var go=new GameObject("B2 / box-projected architecture"){layer=root.gameObject.layer};
            go.transform.SetParent(root,false);go.transform.localPosition=new Vector3(0,1.48f,0);
            var probe=go.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Custom;
            probe.customBakedTexture=ambient;probe.center=new Vector3(0,.195f,0);probe.size=new Vector3(24f,3.35f,25f);
            probe.boxProjection=true;probe.intensity=.87f;probe.importance=3;
        }
        static Light Pool(''')
s=s.replace('art.Apply(0,0);return art;','ArchitectureReflections(root.transform);art.Apply(0,0);return art;')
f.write_text(s)
f=P/'verify.py';s=f.read_text().replace("if f.stem not in ('High','Low')","if f.stem not in ('High','Low','AmbientCube')").replace("assert sum(f.stat().st_size","assert len(gzip.decompress((D/'AmbientCube.bytes').read_bytes()))==131064\nassert sum(f.stat().st_size");f.write_text(s)

