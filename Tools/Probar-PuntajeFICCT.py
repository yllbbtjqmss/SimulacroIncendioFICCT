"""Compila y ejecuta el nucleo C# REAL, sin Unity, sin red y sin modificar Assets/Library."""
import json
import os
from pathlib import Path
import re
import subprocess

ROOT=Path(__file__).resolve().parents[1]

def main():
    rsps=sorted((ROOT/'Library/Bee/artifacts').rglob('Assembly-CSharp.rsp'),key=lambda p:p.stat().st_mtime,reverse=True)
    rsp=next(p for p in rsps if '-define:UNITY_EDITOR' in p.read_text(encoding='utf-8-sig'))
    unity=Path(re.search(r'"([^"\r\n]*/Editor/Data)/',rsp.read_text(encoding='utf-8-sig'))[1])
    dotnet=unity/'NetCoreRuntime/dotnet.exe'
    runtime=max((unity/'NetCoreRuntime/shared/Microsoft.NETCore.App').iterdir(),key=lambda p:tuple(map(int,p.name.split('.'))))
    work=Path(os.environ['LOCALAPPDATA'])/'Temp/opencode/PuntajeFICCT'/str(os.getpid())
    work.mkdir(parents=True,exist_ok=True)
    output=work/'PruebasPuntaje.dll'
    sources=[ROOT/'Assets/Scripts/FICCT/Jugabilidad/MarcadorPuntajeFICCT.cs',ROOT/'Tools/PruebasNucleoPuntajeFICCT.cs.txt']
    args=['-nologo','-target:exe','-nostdlib','-out:"'+str(output)+'"']
    args+=['-r:"'+str(runtime/n)+'"' for n in ('System.Private.CoreLib.dll','System.Runtime.dll','System.Console.dll','System.Collections.dll')]
    args+=['"'+str(p)+'"' for p in sources]
    (work/'Pruebas.rsp').write_text('\n'.join(args),encoding='utf-8-sig')
    subprocess.run([str(dotnet),'exec',str(unity/'DotNetSdkRoslyn/csc.dll'),'@'+str(work/'Pruebas.rsp')],check=True,cwd=ROOT)
    output.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net'+'.'.join(runtime.name.split('.')[:2]),'framework':{'name':'Microsoft.NETCore.App','version':runtime.name}}}),encoding='utf-8')
    result=subprocess.run([str(dotnet),str(output)],check=True,cwd=ROOT,text=True,capture_output=True)
    evidence=ROOT/'Evidencia/Puntaje'; evidence.mkdir(parents=True,exist_ok=True)
    (evidence/'NucleoPuntaje.txt').write_text(result.stdout,encoding='utf-8')
    print(result.stdout,end='')

if __name__=='__main__': main()
