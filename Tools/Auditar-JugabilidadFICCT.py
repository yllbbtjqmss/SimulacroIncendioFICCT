"""Audita preservacion de arquitectura y GUID frente al respaldo. NO es Play."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import re


def main():
    ap=argparse.ArgumentParser();ap.add_argument('--respaldo',type=Path,default=Path('Respaldos/Jugabilidad_Antes_20261212_045827'));ap.add_argument('--out',type=Path)
    args=ap.parse_args();root=Path.cwd();changed=[];missing=[]
    for r in csv.DictReader((args.respaldo/'SHA256_Antes.csv').open(encoding='utf-8-sig')):
        p=Path(r['Path'])
        if not p.exists():missing.append(str(p))
        elif hashlib.sha256(p.read_bytes()).hexdigest()!=r['Hash'].lower():changed.append(str(p.relative_to(root)))
    protected=['Assets/Scenes/FICCT236.unity','Assets/Scenes/Escenario.unity','Assets/Scripts/LimiteEscenario.cs']
    for name in protected:
        assert Path(name).read_bytes()==(args.respaldo/name).read_bytes(),('Protegido alterado',name)
    for p in Path('Assets/Editor/FICCT').glob('Generador*.cs'):
        assert p.read_bytes()==(args.respaldo/p).read_bytes(),('Generador arquitectonico alterado',p)
    guids={}
    for p in Path('Assets').rglob('*.meta'):
        m=re.search(r'(?m)^guid: ([0-9a-f]{32})\s*$',p.read_text(encoding='utf-8-sig'))
        assert m,('GUID invalido',p)
        assert m[1] not in guids,('GUID duplicado',p,guids.get(m[1]))
        guids[m[1]]=str(p)
    conocidos=set(guids)
    for p in Path('Library/PackageCache').rglob('*.meta'):
        m=re.search(r'(?m)^guid: ([0-9a-f]{32})\s*$',p.read_text(encoding='utf-8-sig',errors='replace'))
        if m:conocidos.add(m[1])
    pendientes=[]
    nuevos_sin_resolver=[]
    for parent in (Path('Assets'),Path('ProjectSettings')):
        for p in parent.rglob('*'):
            if not p.is_file() or p.suffix.lower() not in ('.unity','.prefab','.asset','.mat','.meta','.json','.inputactions'):continue
            if 'Build' in p.parts:continue
            refs=set(re.findall(r'\bguid:\s*([0-9a-f]{32})',p.read_text(encoding='utf-8-sig',errors='replace')))
            antes=args.respaldo/p
            refs_antes=set(re.findall(r'\bguid:\s*([0-9a-f]{32})',antes.read_text(encoding='utf-8-sig',errors='replace'))) if antes.exists() else set()
            for guid in refs:
                if guid not in conocidos and not guid.startswith('0000000000000000'):
                    pendientes.append({'archivo':str(p),'guid':guid,'preexistente':guid in refs_antes})
                    if guid not in refs_antes:nuevos_sin_resolver.append((str(p),guid))
    assert not missing,missing
    assert not nuevos_sin_resolver,('Referencias nuevas sin resolver',nuevos_sin_resolver)
    result={'arquitectura_y_escenas_originales_intactas':True,'generadores_arquitectonicos_intactos':True,
            'guid_validos_unicos':len(guids),'archivos_previos_con_diferencias':changed,
            'referencias_nuevas_sin_resolver':nuevos_sin_resolver,'referencias_preexistentes_sin_resolver':pendientes,
            'limite':'Auditoria de archivos/GUÍD, no de comportamiento Play.'}
    if args.out:
        args.out.parent.mkdir(parents=True,exist_ok=True);args.out.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False,indent=2))


if __name__=='__main__':main()
