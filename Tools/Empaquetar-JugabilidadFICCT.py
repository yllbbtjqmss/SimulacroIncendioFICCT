"""Empaqueta solo un player con evidencia aprobada y verifica CRC al extraerlo."""
import argparse
from datetime import datetime
import hashlib
import json
from pathlib import Path
import zipfile


def sha(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()


def main():
    ap=argparse.ArgumentParser();ap.add_argument('--informe',required=True,type=Path);args=ap.parse_args()
    report=json.loads(args.informe.read_text(encoding='utf-8-sig'))
    assert report['correcto'] and not report['errores'] and all(p['correcto'] for p in report['pasos']), 'Player no aprobado; no empaquetar como entrega.'
    proof=json.loads(Path(str(args.informe)+'.ejecucion.json').read_text(encoding='utf-8-sig'))
    game=Path('Builds/SimulacroIncendioFICCT');dll=game/'SimulacroIncendioFICCT_Data/Managed/Assembly-CSharp.dll'
    assert sha(game/'SimulacroIncendioFICCT.exe')==proof['sha256_exe'].lower()
    assert sha(dll)==proof['sha256_runtime'].lower(), 'Runtime distinto al probado.'
    assert all(p.stat().st_mtime<=dll.stat().st_mtime for p in Path('Assets/Scripts').rglob('*.cs')), 'Hay codigo runtime posterior al build; reconstruir y probar.'
    stamp=datetime.now().strftime('%Y%m%d_%H%M%S');dest=Path('Builds')/('EntregaFICCT_'+stamp+'.zip')
    files=[(p,Path('SimulacroIncendioFICCT')/p.relative_to(game)) for p in game.rglob('*') if p.is_file()]
    for name in ('README.md','GUION_VIDEO_FICCT.md','INFORME_FINAL_JUGABILIDAD_FICCT.md','PROGRESO_JUGABILIDAD_FICCT.md'):
        p=Path(name);assert p.exists(),name;files.append((p,Path('Documentacion')/name))
    files.append((args.informe,Path('Evidencia')/args.informe.name))
    files.append((Path(str(args.informe)+'.ejecucion.json'),Path('Evidencia')/(args.informe.name+'.ejecucion.json')))
    for name in ('Jugabilidad_AuditoriaFinal.json',):
        p=Path('Respaldos')/name;assert p.exists(),name;files.append((p,Path('Evidencia')/name))
    for p in Path('Evidencia').rglob('*'):
        if p.is_file():files.append((p,Path('Evidencia')/p.relative_to('Evidencia')))
    files=list({arc.as_posix():(p,arc) for p,arc in files}.values())
    manifest={str(arc).replace('\\','/'):sha(p) for p,arc in files}
    with zipfile.ZipFile(dest,'x',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for p,arc in files:z.write(p,arc)
        z.writestr('SHA256.json',json.dumps(manifest,ensure_ascii=False,indent=2))
    extract=Path('Builds')/('VerificacionZIP_'+stamp)
    with zipfile.ZipFile(dest) as z:
        assert z.testzip() is None,'CRC de ZIP incorrecto';z.extractall(extract)
    assert all(sha(extract/name)==value for name,value in manifest.items()),'Contenido extraido distinto.'
    print(json.dumps({'zip':str(dest.resolve()),'sha256':sha(dest),'archivos':len(files),'bytes':dest.stat().st_size,
                      'extraido_para_prueba':str((extract/'SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe').resolve())},indent=2))


if __name__=='__main__':main()
