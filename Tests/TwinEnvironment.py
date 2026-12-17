"""Read-only Twin Wings visual and compatibility checks. Python 3.9+, standard library."""
from pathlib import Path
import gzip, io, re, struct

ROOT = Path(__file__).resolve().parents[1]
RES = ROOT / "Assets/Resources"

def get(f, fmt):
    return struct.unpack("<"+fmt, f.read(struct.calcsize("<"+fmt)))

def png(b):
    assert b.startswith(b"\x89PNG\r\n\x1a\n") and b[12:16] == b"IHDR"
    return struct.unpack_from(">II", b, 16)

def plates():
    payload = gzip.decompress((RES / "MallCraft.bytes").read_bytes())
    assert 0 < len(payload) <= 5200000
    f = io.BytesIO(payload)
    assert f.read(4) == b"GSM1"
    for index in range(3):
        size, = get(f,"I")
        assert 32 <= size <= 1400000
        assert png(f.read(size)) == (1024,1024)
    n, = get(f,"B")
    assert 1 <= n <= 28
    high = low = 0
    labels = set()
    for idx in range(n):
        length, = get(f,"B")
        assert 1 <= length < 128
        label = f.read(length).decode("utf8")
        assert label not in labels
        labels.add(label)
        x, y, z, core, fine = get(f,"3bHH")
        assert 0 < core + fine <= 16249
        vertices = 0
        for facet in range(core + fine):
            code, = get(f,"B")
            assert bool(code & 128) == (facet >= core)
            corners = 3 if code & 64 else 4
            coords = [get(f,"3h") for c in range(corners)]
            vertices += corners
            for tri in range(1,corners-1):
                u,v,w = [a-b for a,b in zip(coords[tri],coords[0])]
                r,s,t = [a-b for a,b in zip(coords[tri+1],coords[0])]
                assert any((v*t-w*s,w*r-u*t,u*s-v*r)), (label,facet,tri)
                high += 1
                if facet < core: low += 1
        assert vertices <= 65535
    assert f.read(1) == b"" and 500 <= low < high <= 145000
    print("Fit-out:", n, "batches,", high, "high /",low,"low triangles")

def lights():
    f = io.BytesIO(gzip.decompress((ROOT / "Assets/StreamingAssets/RealMallSurfaces.bytes").read_bytes()))
    assert f.read(5) == b"RMS2\x09"
    for family in range(9):
        i, n = get(f,"BH")
        assert i == family and n == (1024 if family == 0 else 512)
        for j in range(3):
            top = n
            count = 0
            while top:
                count += max(1,top//4)**2 * (8 if j == 0 else 16)
                top //= 2
            assert get(f,"I")[0] == count and len(f.read(count)) == count
    for dims in ((1024,768),(512,448)):
        w,h,x,z,r,s = get(f,"HHffff")
        assert (w,h) == dims and 1 < r-x < 80 and 1 < s-z < 80
        assert len(f.read(w*h*4)) == w*h*4
    assert get(f,"B")[0] == 10
    faces = 0
    for k in range(10):
        idx,n = get(f,"BH")
        assert k == idx and n == (128 if idx < 7 else 64)
        origin, start, end = [get(f,"3f") for code in range(3)]
        assert all(a < x < b for a,x,b in zip(start,origin,end))
        while n:
            face = n*n*8
            for side in range(6):
                assert len(f.read(face)) == face
                faces += 1
            n //= 2
    assert faces == 462 and f.read(1) == b""
    assert png((RES / "ClosingTimeClouds.bytes").read_bytes()) == (1536,640)
    assert png((RES / "ArcadeWipe.png").read_bytes()) == (256,256)
    for name in ("ClosingTimeFloor","ClosingTimeSky","ArcadeGlazing"):
        code = (RES / (name+".shader")).read_text(encoding="utf-8-sig")
        assert "UniversalPipeline" in code and "HLSLPROGRAM" in code
    print("Lighting: 9 PBR sets, two contact fields, 10 HDR zones,",faces,"mip faces, sky and glass")

def compatible():
    builds = []
    for rel,key in (("Assets/Scripts/CoopNetClient.cs","RoomBuild"),
                    ("Cloudflare/public/lobby.js","lobbyBuild"),
                    ("Cloudflare/server/relay.js","ROOM_BUILD")):
        raw = (ROOT / rel).read_text(encoding="utf-8-sig")
        match = re.search(r"\b"+key+r"\s*=\s*(\d+);",raw)
        assert match,rel
        builds.append(int(match.group(1)))
    assert len(set(builds)) == 1 and builds[0] >= 10, builds
    print("Matching lobby, game and relay build:",builds[0])

if __name__=="__main__":
    if not __debug__:raise RuntimeError("Run without -O so the integrity checks stay active.")
    plates()
    lights()
    compatible()
    print("Environment data checks passed. Check the final WebGL player separately.")

