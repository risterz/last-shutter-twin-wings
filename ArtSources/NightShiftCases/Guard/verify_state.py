from pathlib import Path
import subprocess,json
root=Path.cwd();g=root/'tw17/guard'; pre=root/'last-shutter-expansion/quest/preflight';dot=pre/'runtime/dotnet';csc=pre/'tasks/netcore/bincore/csc.dll'
lib=pre/'runtime/shared/Microsoft.NETCore.App/8.0.12';dest=g/'proof/GuardReducer.dll'
args=['/nologo','/nostdlib+','/target:exe','/out:'+str(dest),*('/reference:'+str(i) for i in sorted(lib.glob('*.dll')) if i.stem in ('System.Private.CoreLib','System.Console','System.Runtime','System.Linq','netstandard')),str(g/'overlay/Assets/Scripts/GuardCase17.cs'),str(g/'tests/ReducerAudit.cs')]
subprocess.run([str(dot),str(csc),*args],check=True)
dest.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.12'}}}))
p=subprocess.run([str(dot),str(dest)],text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,check=True);print(p.stdout)
(g/'proof/reducer.log').write_text(p.stdout)
