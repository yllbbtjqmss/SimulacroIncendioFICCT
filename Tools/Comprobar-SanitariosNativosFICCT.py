"""Regresion independiente sobre DOS exportaciones reales, sin recolocar objetos.

Contrasta todos los colliders y muestras antes/despues; SAT sobre cajas/mallas
exportadas NO equivale a PhysX. Las capsulas se cuentan, no se convierten en cajas.
El exito nativo se obtiene exclusivamente de los informes producidos por Unity.
"""
import argparse
from collections import Counter, defaultdict
import importlib.util
import json
from pathlib import Path


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--antes',type=Path,required=True)
    ap.add_argument('--despues',type=Path,required=True)
    args=ap.parse_args()
    spec=importlib.util.spec_from_file_location('geometria',Path(__file__).with_name('Analizar-CandidatoFICCT.py'))
    geo=importlib.util.module_from_spec(spec);spec.loader.exec_module(geo)
    before=read(args.antes/'CollidersCandidato.json')['piezas']
    after=read(args.despues/'CollidersCandidato.json')['piezas']
    assert len(before)==len(after)==3219
    def index(items):
        counts=defaultdict(int);result={}
        for item in items:
            key=(item['ruta'],counts[item['ruta']]);counts[item['ruta']]+=1
            result[key]=item
        return result
    old,new=index(before),index(after)
    assert old.keys()==new.keys()
    fields=('tipo','clase','malla','centro','tamano','escala','tamanoLocal','centroLocal','posicion','rotacion','convexa','trigger','habilitado','vertices','triangulos','radio','altura','direccion')
    changed=[]
    for key,item in new.items():
        differences=[f for f in fields if old[key].get(f)!=item.get(f)]
        if differences:
            assert key[0].endswith('/Lavamanos') and key[1]==2 and differences==['centro','posicion'],(key,differences)
            for f in differences:
                assert old[key][f]['x']==item[f]['x'] and old[key][f]['y']==item[f]['y']
                assert abs(old[key][f]['z']-83.8)<.0001 and abs(item[f]['z']-84.1)<.0001
            changed.append(key)
    assert len(changed)==8
    checks=0;findings=[]
    for folder,items,expected in ((args.antes,before,8),(args.despues,after,0)):
        polys=[geo.box(r) if r['tipo']=='BoxCollider' else geo.mesh(r,folder) for r in items
               if r['habilitado'] and not r['trigger'] and r['tipo'] in ('BoxCollider','MeshCollider')]
        overlaps=list(geo.pairs(polys))
        assert len(overlaps)==expected,[(a.path,b.path,d) for a,b,d in overlaps]
        sinks=[p for p in polys if p.path.endswith('/Lavamanos')]
        toilets=[p for p in polys if p.path.endswith('/InodoroAproximado')]
        columns=[p for p in polys if p.path.endswith('/ColumnaModularAlineada')]
        assert (len(sinks),len(toilets),len(columns))==(25,27,100)
        for sink in sinks:
            for col in columns:
                if sink.path.split('/')[2]!=col.path.split('/')[2]:continue
                gap=max(max(col.low[k]-sink.high[k],sink.low[k]-col.high[k]) for k in (0,2));checks+=1
                if folder==args.despues:assert gap>=.05-.0001
        report=read(folder/'InformeValidacion.json')
        assert report['errores']==expected
        findings.append({'carpeta':str(folder),'colliders':dict(Counter(r['tipo'] for r in items)),
                         'incidencias_unity':report['errores'],'solapamientos_sat':len(overlaps),
                         'lavamanos':len(sinks),'inodoros':len(toilets),'columnas':len(columns)})
    samples=read(args.despues/'MuestrasCirculacion.json')['muestras']
    assert samples==read(args.antes/'MuestrasCirculacion.json')['muestras']
    assert len(samples)==7545 and len({s['zona'] for s in samples})==149
    # Solo cajas reales en este control externo de capsulas. Mallas y apoyos
    # ya se comprobaron NATIVAMENTE; no se afirma haberlos simulado aqui.
    boxes=[geo.box(r) for r in after if r['tipo']=='BoxCollider' and r['habilitado'] and not r['trigger']]
    grid=geo.Grid(boxes);capsule_checks=0
    for s in samples:
        foot=geo.vec(s['pie']);radius=s['radio'];height=s['altura']
        lo=(foot[0]-radius,foot[1]+.05,foot[2]-radius)
        hi=(foot[0]+radius,foot[1]+.05+height,foot[2]+radius)
        for poly in grid.query(lo,hi):
            assert geo.capsule_distance(poly,foot,radius,height)>=radius-.001,(s['zona'],foot,poly.path)
            capsule_checks+=1
    routes=read(args.despues/'RutasNavMesh.json')['rutas']
    assert len(routes)==57 and all(r['completa'] and r['estado']=='PathComplete' and len(r['esquinas'])>=2 for r in routes)
    result={'exportaciones':findings,'colliders_desplazados':len(changed),'comparaciones_sanitarios_columnas':checks,
            'muestras_sin_cambios':len(samples),'zonas':149,'capsula_caja_externa':capsule_checks,
            'rutas_nativas_completas':len(routes),
            'limite':'SAT/capsula externa no es PhysX; capsulas de la escena no modeladas; no prueba movimiento/Undo/guardado.'}
    (args.despues/'RegresionInventarioReal.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False,indent=2))


if __name__=='__main__':main()
