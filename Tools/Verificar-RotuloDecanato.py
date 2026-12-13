"""Compara la escena guardada con su respaldo: correccion solo de documentos visuales conocidos.
No inicia/controla Unity ni certifica importacion o aspecto renderizado en Play.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re

ROOT=Path(__file__).resolve().parents[1]

def documentos(texto):
    coincidencias=list(re.finditer(r'(?m)^--- !u!(\d+) &(\d+)(?: stripped)?\n',texto))
    resultado={}
    for i,m in enumerate(coincidencias):
        ident=int(m[2]); assert ident not in resultado, f'ID duplicado {ident}'
        resultado[ident]=(int(m[1]),texto[m.start():coincidencias[i+1].start() if i+1<len(coincidencias) else len(texto)])
    return resultado

def main():
    ap=argparse.ArgumentParser(description=__doc__); ap.add_argument('--antes',type=Path,required=True); args=ap.parse_args()
    escena=ROOT/'Assets/Scenes/FICCT236.unity'
    previo=args.antes.read_text(encoding='utf-8-sig'); actual=escena.read_text(encoding='utf-8-sig')
    antes=documentos(previo); despues=documentos(actual)
    borrados=set(antes)-set(despues); nuevos=set(despues)-set(antes)
    cambiados={i for i in set(antes)&set(despues) if antes[i]!=despues[i]}
    assert borrados=={481728659,481728660,481728661,481728662}, f'Borrados fuera de alcance: {borrados}'
    assert nuevos=={2032017000,2032017001,2032017002,2032017003}, f'Nuevos fuera de alcance: {nuevos}'
    assert cambiados=={583768134,583768135,1797271914}, f'Modificaciones fuera del rotulo: {cambiados}'
    assert all(despues[i][0] in (1,4,23,33) for i in nuevos), 'Componentes no visuales nuevos'
    assert 'PlacaEscritorio' not in actual and not re.search(r'OFICINA\s+DEL\s+DECANO',actual,re.I), 'Texto interior persistente'
    assert len(re.findall(r'^  m_text: DECANATO$',actual,re.M))==1, 'Debe existir un solo DECANATO'
    for ident in borrados:
        assert not re.search(r'\{fileID: '+str(ident)+r'(?:\}|,)',actual), f'Referencia colgante {ident}'
    assert 'm_fontSize: 1.05\n' in despues[583768135][1]
    assert 'm_AnchoredPosition: {x: 4.761, y: 2.46}' in despues[583768134][1]
    assert 'm_SizeDelta: {x: 0.75, y: 0.16}' in despues[583768134][1]
    assert 'm_LocalScale: {x: 0.85, y: 0.2, z: 0.012}' in despues[2032017001][1]
    assert 'm_Father: {fileID: 583768134}' in despues[2032017001][1]
    guid=re.search(r'^guid: ([a-f0-9]{32})$',(ROOT/'Assets/FICCTGenerado/Materiales/Azul.mat.meta').read_text(),re.M)[1]
    assert guid in despues[2032017003][1], 'No usa el material institucional azul original'
    # Comprueba que no aparecen referencias locales NUEVAS sin resolver.
    def faltantes(texto,ids):
        return {int(m[1]) for m in re.finditer(r'\{fileID: (\d+)\}',texto) if int(m[1])!=0 and int(m[1]) not in ids}
    assert not (faltantes(actual,despues)-faltantes(previo,antes)), 'Referencias locales nuevas sin resolver'
    informe={
        'correcto':True,'limites':__doc__,'respaldo':str(args.antes),'escena':str(escena.relative_to(ROOT)),
        'documentos_protegidos_identicos':len(set(antes)&set(despues))-len(cambiados),
        'documentos_borrados':sorted(borrados),'documentos_nuevos':sorted(nuevos),'documentos_modificados':sorted(cambiados),
        'texto':'DECANATO','placa_metros':[.85,.20,.012],'posicion_local_puerta':[0,2.46,-.111],
        'sha256_antes':hashlib.sha256(args.antes.read_bytes()).hexdigest(),'sha256_despues':hashlib.sha256(escena.read_bytes()).hexdigest()
    }
    carpeta=ROOT/'Evidencia/RotuloDecanato'; carpeta.mkdir(parents=True,exist_ok=True)
    (carpeta/'ValidacionEscena.json').write_text(json.dumps(informe,ensure_ascii=False,indent=2),encoding='utf-8')
    print('PASS: '+str(informe['documentos_protegidos_identicos'])+' documentos existentes identicos. Solo cambia senalizacion; sin colliders ni referencias nuevas sin resolver. Un unico DECANATO.')

if __name__=='__main__': main()
