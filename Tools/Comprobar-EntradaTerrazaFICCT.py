"""Contrasta los inventarios nativos de la cirugia local. No simula PhysX."""
import argparse
from collections import Counter
import json
from pathlib import Path


def read(path):return json.loads(path.read_text(encoding='utf-8-sig'))


def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('carpeta',type=Path)
    folder=ap.parse_args().carpeta
    before=read(folder/'CollidersAntesCorreccion.json')['piezas']
    after=read(folder/'CollidersCandidato.json')['piezas']
    old={p['id']:p for p in before};new={p['id']:p for p in after}
    deleted=old.keys()-new.keys();assert len(deleted)==3 and not new.keys()-old.keys()
    assert all('/PlantaBaja/ParedesCompartidas/' in old[i]['ruta'] for i in deleted)
    upper={}
    for n in (2,3,4):
        pieces=[p for p in before if f'/Piso_{n}/' in p['ruta']]
        assert pieces and all(p==new[p['id']] for p in pieces)
        upper[n]=len(pieces)
    allowed=('/Piso_1/TerrazaFrontal/','/Piso_1/Estructura/Losa','/PlantaBaja/Estructura/Techo')
    changed=[]
    for key in old.keys()&new.keys():
        fields=[f for f in old[key] if f not in ('rutaUnica','ensamble') and old[key][f]!=new[key][f]]
        if fields:
            assert any(s in old[key]['ruta'] for s in allowed),(old[key]['ruta'],fields)
            changed.append(old[key]['ruta'])
    assert read(folder/'InformeValidacion.json')['errores']==0
    routes=read(folder/'RutasNavMesh.json')['rutas'];assert len(routes)==57 and all(r['completa'] for r in routes)
    slab=next(p for p in after if p['ruta'].endswith('/Piso_1/Estructura/Losa') and abs(p['centro']['z']+p['tamano']['z']/2-14)<.001)
    front=slab['centro']['z']-slab['tamano']['z']/2
    assert abs(front-14*80/227)<.001
    rails=[p for p in after if '/Piso_1/TerrazaFrontal/Baranda/' in p['ruta']]
    assert len(rails)==3 and all(p['centro']['z']-p['tamano']['z']/2>=front-.001 for p in rails)
    result={'colliders_antes':len(before),'colliders_despues':len(after),'paredes_eliminadas':3,
            'colliders_P2_P3_P4_identicos':upper,'colliders_modificados_solo_en_alcance':len(changed),
            'nuevo_frente_medido':front,'reduccion_profundidad_terraza':front-.1,
            'rutas_nativas_completas':len(routes),'incidencias_nativas':0,
            'nota':'Compara datos nativos reales; no equivale a movimiento/Undo/guardado.'}
    (folder/'RegresionEntradaTerraza.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False,indent=2))


if __name__=='__main__':main()
