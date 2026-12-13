"""Compilacion C# completa Runtime/Editor desde disco con rsp de Unity.

Incluye explicitamente scripts nuevos aun no importados. NO inicia, controla ni
elude permisos del Editor. NO certifica importacion, escena, PhysX ni Play.
Los rsp originales/Library/Assets no se modifican. Salida solo en Temp/opencode.
"""
import json
import os
from pathlib import Path
import re
import subprocess

ROOT=Path(__file__).resolve().parents[1]

def main():
    rsps=sorted((ROOT/'Library/Bee/artifacts').rglob('Assembly-CSharp.rsp'),key=lambda p:p.stat().st_mtime,reverse=True)
    rsp=next(p for p in rsps if '-define:UNITY_EDITOR' in p.read_text(encoding='utf-8-sig') and (p.parent/'Assembly-CSharp-Editor.rsp').exists())
    unity=Path(re.search(r'"([^"\r\n]*/Editor/Data)/',rsp.read_text(encoding='utf-8-sig'))[1])
    work=Path(os.environ['LOCALAPPDATA'])/'Temp/opencode/CompilacionPuntaje'/str(os.getpid()); work.mkdir(parents=True,exist_ok=True)
    reporte={'limites':__doc__,'ensamblados':[]}
    for nombre,carpetas in [('Assembly-CSharp',['Assets/Scripts']),('Assembly-CSharp-Editor',['Assets/Editor/FICCT'])]:
        original=rsp.parent/(nombre+'.rsp'); lineas=original.read_text(encoding='utf-8-sig').splitlines()
        if Path(str(original)+'2').exists(): lineas+=Path(str(original)+'2').read_text(encoding='utf-8-sig').splitlines()
        agregados=[]
        for carpeta in carpetas:
            for fuente in (ROOT/carpeta).rglob('*.cs'):
                relativa=fuente.relative_to(ROOT).as_posix()
                if '"'+relativa+'"' not in lineas:
                    lineas.append('"'+relativa+'"'); agregados.append(relativa)
                meta=Path(str(fuente)+'.meta')
                if not meta.exists() or not re.search(r'^guid: [0-9a-f]{32}$',meta.read_text(),re.M): raise RuntimeError('Meta invalido: '+str(meta))
        nuevas=[]
        for linea in lineas:
            if re.match(r'^[-/]out:',linea): linea='-out:"'+str(work/(nombre+'.dll'))+'"'
            elif re.match(r'^[-/]refout:',linea): linea='-refout:"'+str(work/(nombre+'.ref.dll'))+'"'
            elif re.match(r'^[-/]generatedfilesout:',linea): linea='-generatedfilesout:"'+str(work)+'"'
            elif re.match(r'^[-/]errorlog:',linea): linea='-errorlog:"'+str(work/(nombre+'.sarif'))+'"'
            elif nombre.endswith('-Editor') and re.match(r'^[-/]r:"[^"\r\n]*[/\\]Assembly-CSharp(?:\.ref)?\.dll"$',linea): linea='-r:"'+str(work/'Assembly-CSharp.ref.dll')+'"'
            nuevas.append(linea)
        archivo=work/(nombre+'.rsp'); archivo.write_text('\n'.join(nuevas),encoding='utf-8-sig')
        resultado=subprocess.run([str(unity/'NetCoreRuntime/dotnet.exe'),'exec',str(unity/'DotNetSdkRoslyn/csc.dll'),'/nostdlib','/noconfig','@'+str(archivo)],cwd=ROOT,text=True,capture_output=True)
        reporte['ensamblados'].append({'nombre':nombre,'rspBase':str(original.relative_to(ROOT)),'fuentesAgregadasExplicitas':agregados,'exitCode':resultado.returncode,'salida':resultado.stdout+resultado.stderr})
        print(nombre+': exitCode='+str(resultado.returncode)); print(resultado.stdout+resultado.stderr,end='')
        if resultado.returncode: break
    evidence=ROOT/'Evidencia/Puntaje'; evidence.mkdir(parents=True,exist_ok=True)
    (evidence/'CompilacionDesdeDisco.json').write_text(json.dumps(reporte,ensure_ascii=False,indent=2),encoding='utf-8')
    if len(reporte['ensamblados'])!=2 or any(r['exitCode'] for r in reporte['ensamblados']): raise SystemExit(1)
    print('Runtime/Editor compilados separados con referencias Unity y fuentes desde disco. No es prueba nativa de Unity.')

if __name__=='__main__': main()
