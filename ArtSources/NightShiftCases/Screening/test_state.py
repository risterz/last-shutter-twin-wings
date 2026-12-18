from pathlib import Path as P
import subprocess,json
d=P(__file__).resolve().parent;repo=d.parents[2];sdk=repo/'last-shutter-expansion/quest/preflight';out=d.parent/'proof'
dot=sdk/'runtime/dotnet';csc=sdk/'tasks/netcore/bincore/csc.dll'
ref=sorted((sdk/'runtime/shared/Microsoft.NETCore.App/8.0.12').glob('*.dll'))
files=[d.parent/'overlay/Assets/Scripts/Screening17State.cs',d/'ScreeningProof.cs']
rsp=out/'rules.rsp';dll=out/'ScreeningProof.dll'
rsp.write_text('\n'.join(['/nologo','/langversion:9','/target:exe','/deterministic+','/nostdlib+','/warnaserror+','/out:'+str(dll),*['/reference:'+str(f) for f in ref],*map(str,files)]))
subprocess.run([str(dot),str(csc),'@'+str(rsp)],check=True)
(out/'ScreeningProof.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.12'}}}))
r=subprocess.run([str(dot),str(dll)],check=True,stdout=subprocess.PIPE,text=True);print(r.stdout);(out/'reducer.log').write_text(r.stdout)
