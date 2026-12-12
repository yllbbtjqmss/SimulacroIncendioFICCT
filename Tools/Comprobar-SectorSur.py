"""Regresion independiente del sector sur. Lee escena/prefabs; nunca escribe assets.
No ejecuta Unity, PhysX, NavMesh ni Undo. python Tools/Comprobar-SectorSur.py
"""
import importlib.util
import math
from pathlib import Path
import re
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[1]


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


r = load('revision2', 'Comprobar-Revision2.py')
g = r.g
Box, add, sub = g.Box, g.add, g.sub


def scene_level_frames():
    """TRS reales de niveles/padres en la escena guardada, sin usar sus Bounds."""
    text=(ROOT/'Assets/Scenes/FICCT236.unity').read_text(encoding='utf-8-sig')
    docs={int(i):(int(k),d) for k,i,d in re.findall(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
    names={i:re.search(r'^  m_Name: (.*)$',d,re.M)[1].strip('"') for i,(k,d) in docs.items() if k==1 and re.search(r'^  m_Name: (.*)$',d,re.M)}
    transforms={i:d for i,(k,d) in docs.items() if k==4 and 'm_LocalPosition:' in d}
    identity=((1,0,0,0),(0,1,0,0),(0,0,1,0),(0,0,0,1))
    cache={0:(identity,'')}
    def world(i):
        if i in cache: return cache[i]
        d=transforms[i]; parent,path=world(g.ref(d,'m_Father'))
        p,s=g.vec(d,'m_LocalPosition'),g.vec(d,'m_LocalScale',(1,1,1))
        rotation=g.rotation(g.vec(d,'m_LocalRotation',(0,0,0,1)))
        local=tuple(tuple(rotation[a][b]*s[b] for b in range(3))+(p[a],) for a in range(3))+((0,0,0,1),)
        cache[i]=(g.multiply(parent,local),path+'/'+names.get(g.ref(d,'m_GameObject'),'?'))
        return cache[i]
    frames={}
    for i in transforms:
        matrix,path=world(i)
        for n in range(1,5):
            if path==f'/FICCT236/Edificio/Piso_{n}':
                assert n not in frames, 'Nivel duplicado'
                frames[n]=matrix
    assert set(frames)=={1,2,3,4}
    for n,m in frames.items():
        expected=((1,0,0,0),(0,1,0,n*3.5),(0,0,1,0),(0,0,0,1))
        assert all(abs(m[a][b]-expected[a][b])<1e-5 for a in range(4) for b in range(4)), ('Pose/escala de padres fuera del fixture',n,m)
    return frames


def transformed_box(name, parents, position, scale, yaw=0, collider_size=(1,1,1), collider_center=(0,0,0)):
    """Caja unitaria de Unity + escalas locales + matrices de TODOS los padres."""
    angle=math.radians(yaw); c,s=math.cos(angle),math.sin(angle)
    rotation=((c,0,s),(0,1,0),(-s,0,c))
    local=tuple(tuple(rotation[a][b]*scale[b] for b in range(3))+(position[a],) for a in range(3))+((0,0,0,1),)
    m=g.multiply(parents,local)
    columns=[tuple(m[a][b] for a in range(3)) for b in range(3)]
    lengths=[math.sqrt(g.dot(v,v)) for v in columns]
    box=Box(name,g.transform(m,collider_center),tuple(g.mul(v,1/l) for v,l in zip(columns,lengths)),tuple(size*l/2 for size,l in zip(collider_size,lengths)))
    # Estos datos no se deducen de Bounds: detectan escalas compensadas y
    # colliders cuyo tamano local difiere de la caja visible.
    box.local_position,box.local_scale=position,scale
    box.collider_size,box.collider_center=collider_size,collider_center
    box.parent_matrix=parents
    return box


def finish_support(a,b,losa,acabado):
    """Mismo par exacto y misma geometria, independiente del orden de consulta."""
    if not ((a is losa and b is acabado) or (a is acabado and b is losa)): return False
    def matches(actual,expected):
        return math.dist(actual.center,expected.center)<.001 and math.dist(actual.half,expected.half)<.0005 and all(abs(g.dot(x,y))>1-1e-7 for x,y in zip(actual.axes,expected.axes))
    expected_slab=Box.yaw('LosaAmpliacion',(5.6,13.93,-23.7),(8.2,.14,23.4))
    expected_finish=Box.yaw('Piso',(5.6,14.005,-25.2),(8,.02,20.4))
    # CajaReconocida valida tamano/centro LOCALES, no solo volumen global:
    # una escala compensada no debe encubrir un BoxCollider alterado.
    for actual,position,scale in ((losa,(5.6,-.07,-23.7),(8.2,.14,23.4)),(acabado,(0,.005,0),(8,.02,20.4))):
        if hasattr(actual,'local_position') and (math.dist(actual.local_position,position)>=.001 or math.dist(actual.local_scale,scale)>=.001 or math.dist(actual.collider_size,(1,1,1))>=.001 or math.dist(actual.collider_center,(0,0,0))>=.001):
            return False
    return matches(losa,expected_slab) and matches(acabado,expected_finish)


def reproduce_slab_finish_regression(frames):
    level=frames[4]
    slab=transformed_box('LosaAmpliacion',level,(5.6,-.07,-23.7),(8.2,.14,23.4))
    angle=math.pi; c,s=math.cos(angle),math.sin(angle)
    aud_root=((c,0,s,5.6),(0,1,0,0),(-s,0,c,-25.2),(0,0,0,1))
    aud_world=g.multiply(level,aud_root)
    finish=transformed_box('Piso',aud_world,(0,.005,0),(8,.02,20.4))
    d=slab.penetration(finish)
    assert abs(d-.005)<1e-8 and abs(finish.penetration(slab)-d)<1e-8
    assert math.dist(slab.center,(5.6,13.93,-23.7))<1e-8
    assert math.dist(finish.center,(5.6,14.005,-25.2))<1e-8
    # Reproduce el clasificador anterior: falso al invertir A/B aunque SAT
    # encuentre exactamente los mismos 5 mm. No era un error del fixture OBB.
    legacy=lambda a,b: a.name=='Piso' and b.name=='LosaAmpliacion' and a.penetration(b)<=.006
    assert legacy(finish,slab) and not legacy(slab,finish)
    assert finish_support(slab,finish,slab,finish) and finish_support(finish,slab,slab,finish)
    double_parent=g.multiply(aud_world,((2,0,0,0),(0,1,0,0),(0,0,1,0),(0,0,0,1)))
    for changed in (
        transformed_box('Piso',aud_world,(0,-.005,0),(8,.02,20.4)), # 15 mm, no apoyo de 5 mm
        transformed_box('Piso',aud_world,(0,.005,0),(8,.04,20.4)), # collider visible mas grueso
        transformed_box('Piso',aud_world,(0,.005,0),(8,.02,20.4),collider_size=(1,2,1)),
        transformed_box('Piso',aud_world,(0,.005,0),(8,.02,20.4),collider_center=(0,-1,0)),
        transformed_box('Piso',aud_world,(0,.005,0),(8,.02,20.4),yaw=90),
        transformed_box('Piso',double_parent,(0,.005,0),(4,.02,20.4)), # padre x2, hijo /2: mismos Bounds
        transformed_box('Piso',aud_world,(0,.005,0),(4,.02,20.4),collider_size=(2,1,1)), # mismos Bounds, collider local incorrecto
    ):
        assert not finish_support(slab,changed,slab,changed)
        assert not finish_support(changed,slab,slab,changed)
    duplicate=transformed_box('Piso',aud_world,(0,.005,0),(8,.02,20.4))
    assert not finish_support(slab,duplicate,slab,finish), 'No admitir un homonimo ajeno'
    deeper=transformed_box('LosaAmpliacion',level,(5.6,-.06,-23.7),(8.2,.16,23.4))
    assert not finish_support(deeper,finish,deeper,finish) and not finish_support(finish,deeper,deeper,finish)
    for n in (1,2,3):
        other=transformed_box('LosaAmpliacion',frames[n],(5.6,-.07,-23.7),(8.2,.14,23.4))
        assert not finish_support(other,finish,other,finish)
    # Huella completamente contenida. Cota superior de losa 14 y de acabado
    # 14.015: continuidad de suelo sin recortes ni caidas entre ambos.
    for axis in (0,2):
        assert slab.center[axis]-slab.half[axis] <= finish.center[axis]-finish.half[axis]+1e-8
        assert slab.center[axis]+slab.half[axis] >= finish.center[axis]+finish.half[axis]-1e-8
    assert abs(slab.center[1]+slab.half[1]-14)<1e-8
    assert abs(finish.center[1]-finish.half[1]-13.995)<1e-8
    assert abs(finish.center[1]+finish.half[1]-14.015)<1e-8
    validator=(ROOT/'Assets/Editor/FICCT/ValidadorSectorSurFICCT.cs').read_text(encoding='utf-8-sig')
    assert '(a == losa && b == acabado) || (a == acabado && b == losa)' in validator
    assert 'acabadoSobreLosa && d <= 0.006f' in validator
    assert 'Physics.SyncTransforms();' in validator and 'nivel.lossyScale' in validator
    assert 'CajaReconocida(acabado.transform' in validator and 'Vector3.Distance(col.size, Vector3.one)' in validator
    print('Regresion Unity: LosaAmpliacion <-> Auditorio/Piso, SAT 0.005000 m; fallo anterior reproducido en sentido losa -> piso')
    print('Colliders unidad: losa 8.2 x 0.14 x 23.4, acabado 8 x 0.02 x 20.4; padres/nivel reales y giro 180 comprobados')


def proposed():
    boxes, paths, moving = [], [], []
    def box(name, p, size, floor, angle=0):
        b = Box.yaw(f'P{floor}/{name}', add(p, (0, floor*3.5, 0)), size, angle)
        boxes.append(b)
        return b
    for n in range(1, 5):
        box('LosaAmpliacion', (5.6, -.07, -23.7), (8.2, .14, 23.4), n)
        box('CierreNorteIzquierdo', (1.75, 1.575, -12), (.5, 3.15, .08), n)
        box('CierreOficinaB', (7.71, 1.575, -12), (3.82, 3.15, .08), n)
        box('DintelPortalHall', (3.9, 2.825, -12), (3.8, .65, .08), n)
        for x in (2, 5.8): box('PerfilPortal', (x, 1.25, -12), (.04, 2.5, .08), n)
        paths.append((n, [(3.9, -10.8), (3.9, -13.5)]))
        if n == 1:
            for x in (1.62, 9.58): box('Baranda', (x, .55, -23.7), (.1, 1.1, 23.16), n)
            box('Baranda', (5.6, .55, -35.28), (7.96, 1.1, .1), n)
        else:
            end = -14.92 if n == 4 else -35.3
            for x in (1.6, 9.6): box('CierreLateral', (x, 1.575, (-12+end)/2), (.16, 3.15, -12-end), n)
            roof_end = -15 if n == 4 else end
            box('CubiertaSector', (5.6, 3.2, (-12+roof_end)/2), (8.2, .1, -12-roof_end), n)
            if n < 4:
                box('TesteroSur', (5.6, 1.575, -35.3), (8, 3.15, .16), n)
                depth = (-17.8 - (-35.1) - .4)/2
                for i in range(2):
                    z = -17.8-depth/2-i*(depth+.4)
                    for endz in (-depth/2, depth/2): box('TabiqueOficina', (6.71, 1.575, z+endz), (5.62, 3.15, .12), n)
                    for sign in (-1, 1): box('FrenteVidrio', (3.9, 1.575, z+sign*(depth/2-.06+.65)/2), (.04, 3.15, depth/2-.06-.65), n)
                    box('VidrioSuperior', (3.9, 2.725, z), (.04, .85, 1.3), n)
                    for endz in (-.65, .65): box('MarcoOficina', (3.9, 1.15, z+endz), (.06, 2.3, .04), n)
                    moving.append(box(f'PuertaOficina{i}', (4.46, 1.1, z+.56), (1.12, 2.16, .06), n))
                    # Mesa/silla: envolventes conservadoras fuera del eje de entrada.
                    box('MesaOficina', (7.31, .4, z+2), (1.3, .8, .65), n)
                    box('SillaOficina', (7.31, .5, z+1.3), (.55, 1, .55), n)
                    paths.append((n, [(2.7, z), (5.3, z)]))
        if n < 4: paths.append((n, [(3.9, -13.5), (2.7, -13.5), (2.7, -34.4)]))
    # Auditorio: centro (5.6,14,-25.2), giro 180, frente hacia el sur.
    def aud(name, p, size):
        return box('Auditorio/'+name, (5.6-p[0], p[1], -25.2-p[2]), size, 4)
    aud('PisoAuditorio', (0, .005, 0), (8, .02, 20.4))
    aud('TechoAuditorio', (0, 3.2, 0), (8, .1, 20.4))
    aud('TesteroProyeccion', (0, 1.575, 10.12), (8, 3.15, .16))
    for x in (-4, 4): aud('ParedExterior', (x, 1.575, 0), (.16, 3.15, 20.4))
    aud('CierrePosteriorIzq', (-1.775, 1.575, -10.2), (4.45, 3.15, .16))
    aud('CierrePosteriorDer', (3.375, 1.575, -10.2), (1.25, 3.15, .16))
    aud('VidrioSuperiorAud', (1.6, 2.705, -10.2), (2.25, .89, .02))
    aud('PerfilSuperiorAud', (1.6, 2.23, -10.2), (2.35, .05, .08))
    for x in (.45, 2.75): aud('JambaAud', (x, 1.12, -10.2), (.05, 2.24, .08))
    for x in (.52, 2.68): moving.append(aud('PuertaAud', (x, 1.1, -9.67), (.06, 2.16, 1.06)))
    # Mismo mobiliario definido en revision 2, transformado al nuevo recinto.
    old, furniture, _ = r.auditorium_boxes()
    keep = set(id(b) for b in furniture)
    for b in old:
        if id(b) in keep or b.name == 'Tarima':
            p = sub(b.center, (5.6, 14, 33))
            axes = tuple((-a[0], a[1], -a[2]) for a in b.axes)
            boxes.append(Box('P4/Auditorio/'+b.name, (5.6-p[0], 14+p[1], -25.2-p[2]), axes, b.half))
    # La nueva cuna no tiene espesor enterrado; caja conservadora de la cuña.
    aud('RampaTarima', (-2.8, .09, 6.5), (1.2, .18, 1))
    entrance = [(4, -13.5), (4, -16.5), (4, -17), (7.6, -17), (7.6, -19.5), (9.1, -19.5), (9.1, -31)]
    paths.append((4, entrance))
    paths.append((4, [(7.6, -17), (2.1, -17), (2.1, -31)]))
    paths.append((4, [(9.1, 0, -31), (8.4, 0, -31.2), (8.4, .18, -32.2), (8.4, .18, -32.8)]))
    # Apoyos recuperados: separaciones originales y cierre este, no aulas nuevas.
    for center in (27.8, 38.2):
        for z in (center-5, center+5): box('Apoyo/Separacion', (5.6, 1.6, z), (8, 3.2, .16), 4)
        box('Apoyo/Techo', (5.6, 3.2, center), (8, .14, 10), 4)
        box('Apoyo/Cierre', (9.6, 1.6, center), (.2, 3.2, 10), 4)
    return boxes, paths, moving


def main():
    r.reproduce_hall_errors()
    reproduce_slab_finish_regression(scene_level_frames())
    source=(ROOT/'Assets/Editor/FICCT/GeneradorAuditorioPiso4.cs').read_text(encoding='utf-8-sig')
    assert 'public const float Fondo = 20.4f' in source
    assert 'GeneradorSectorSurFICCT.FrenteAuditorio - Fondo / 2), 180)' in source
    assert 'ParedPasilloPosterior' not in source and 'C.CentroModulo(2)' not in source
    assert 'MallaTarima(alto)' in source and 'GeneradorEscaleras.MallaRampa(1.2f' not in source
    assert 'Caja("Piso", t, new Vector3(0, 0.005f, 0), new Vector3(w, 0.02f, l)' in source
    slab_source=(ROOT/'Assets/Editor/FICCT/GeneradorSectorSurFICCT.cs').read_text(encoding='utf-8-sig')
    assert 'Caja("LosaAmpliacion", t, new Vector3(CentroX, -0.07f, (Norte + Sur) / 2), new Vector3(ancho, 0.14f, fondo)' in slab_source
    saved, objects = g.scene_boxes()
    assert sum(name.startswith('Aula_') for name in objects.values()) == 28
    lab = [b for b in saved if '/Piso_4/Aula_46/' in b.name]
    assert lab, 'LAB 46 debe seguir presente'
    removed = ('/Piso_4/Auditorio/', '/SectorSurAscensores/', '/VentanalSurCoreEste')
    preserved = [b for b in saved if not any(s in b.name for s in removed)]
    # Traslado de los tres mastiles, sin cambiar alturas ni distancias relativas.
    poles = sorted((b for b in preserved if b.name.endswith('/MastilBandera')), key=lambda b:b.center[0])
    assert len(poles) == 3
    offset = -10 if abs(poles[0].center[0]+7)<.01 else 0
    for b in poles: b.center=add(b.center, (offset, 0, 0))
    assert [round(b.center[0], 3) for b in poles] == [-17, -10, -3]
    boxes, paths, doors = proposed()
    slab=next(b for b in boxes if b.name=='P4/LosaAmpliacion')
    finish=next(b for b in boxes if b.name=='P4/Auditorio/PisoAuditorio')
    all_boxes = preserved+boxes
    extent = {id(b):tuple(sum(abs(a[k])*h for a,h in zip(b.axes,b.half)) for k in range(3)) for b in all_boxes}
    def depth(a, b):
        ea=tuple(sum(abs(axis[k])*h for axis,h in zip(a.axes,a.half)) for k in range(3))
        if any(abs(a.center[k]-b.center[k]) >= ea[k]+extent[id(b)][k] for k in range(3)): return 0
        return a.penetration(b)
    def supported(foot, ob):
        if ob.name.endswith('/RampaTarima'):
            return 7.8<=foot[0]<=9 and -32.2<=foot[2]<=-31.2 and abs(foot[1]-(14+(-31.2-foot[2])*.18))<.05
        origin=add(foot,(0,.3,0)); relative=sub(origin,ob.center)
        low,high=0,.5
        for axis,h in zip(ob.axes,ob.half):
            p=g.dot(relative,axis); direction=-axis[1]
            if abs(direction)<1e-8:
                if abs(p)>h+1e-6: return False
                continue
            a,b=sorted(((-h-p)/direction,(h-p)/direction))
            low=max(low,a); high=min(high,b)
            if low>high+1e-6: return False
        return abs(.3-low)<.05
    failures=[]; checks=0; supports=0
    for n, path in paths:
        points=[(p[0], n*3.5+(p[1] if len(p)==3 else 0), p[2] if len(p)==3 else p[1]) for p in path]
        for a,b in zip(points,points[1:]):
            count=max(1, math.ceil(math.dist(a,b)/.3))
            for i in range(count+1):
                foot=add(a,g.mul(sub(b,a),i/count)); supports+=1
                support = any(supported(foot,f) for f in all_boxes if abs(foot[0]-f.center[0])<=extent[id(f)][0]+.001 and abs(foot[2]-f.center[2])<=extent[id(f)][2]+.001)
                if not support: failures.append(('Sin apoyo',foot))
                probe=Box.yaw('Cuerpo', add(foot,(0,1.325,0)),(.66,1.15,.66))
                for ob in all_boxes:
                    checks+=1
                    d=depth(probe,ob)
                    if d>.001: failures.append(('Paso',foot,ob.name,round(d,5)))
    for a in boxes:
        if '/Apoyo/' in a.name: continue # Se ensayan separadamente, no son ampliacion.
        for b in preserved:
            checks+=1; d=depth(a,b)
            structural = a.name.endswith('/LosaAmpliacion') and b.name.endswith('/VigaTestero') and d<=.141
            if d>.001 and not structural: failures.append(('Nuevo/preservado',a.name,b.name,round(d,5)))
    for aud_piece in [b for b in boxes if '/Auditorio/' in b.name]:
        for sector_piece in [b for b in boxes if b.name.startswith('P4/') and '/Auditorio/' not in b.name and '/Apoyo/' not in b.name]:
            # Unity consulta desde el sector Y desde el auditorio. Comprobar
            # ambos sentidos y la clasificacion, no solo la profundidad SAT.
            for a,b in ((aud_piece,sector_piece),(sector_piece,aud_piece)):
                checks+=1; d=depth(a,b)
                structural=finish_support(a,b,slab,finish) and d<=.006
                if d>.001 and not structural: failures.append(('Auditorio/vestibulo',a.name,b.name,round(d,5)))
    for a in [b for b in boxes if '/Apoyo/' in b.name]:
        for b in lab:
            checks+=1; d=depth(a,b)
            if d>.001: failures.append(('Apoyo/LAB46',a.name,b.name,round(d,5)))
    seats=[b for b in boxes if '/Pupitre_' in b.name]
    assert len(seats)==80
    for a in doors+seats:
        for b in boxes:
            if a is b or (a in seats and b.name.endswith('/PisoAuditorio')): continue
            checks+=1; d=depth(a,b)
            if d>.001: failures.append(('Puerta/asiento',a.name,b.name,round(d,5)))
    # Reproducir la causa antigua y exigir la nueva implantacion, no solo asientos.
    old_access=(1.6,14,24.8); new_access=(4,14,-15)
    assert old_access[2]>2 and new_access[2]<-12
    assert max(b.center[2]+extent[id(b)][2] for b in boxes if b.name.startswith('P4/') and '/Apoyo/' not in b.name)<=-11.96+1e-6
    for b in poles:
        for ob in preserved+boxes:
            if ob is b or ob.center[1]+extent[id(ob)][1]<-.35: continue
            checks+=1; d=depth(b,ob)
            if d>.001: failures.append(('Destino mastil',b.center,ob.name,round(d,5)))
    print('Sector: X=1.5..9.7, Z=-35.4..-12; 191.88 m2/nivel, vestibulo de 3 m')
    print('P1 terraza; P2/P3 dos oficinas y galeria 2.2 m; P4 auditorio 8 x 20.4 m, 80 asientos')
    print('LAB 46 y 28 aulas preservados; acceso nuevo',new_access,'fuera del corredor academico')
    print('Mastiles trasladados en conjunto a X=-17/-10/-3, Z=-28; marquesina preservada')
    print('Comparaciones OBB:',checks,'Puntos de apoyo:',supports,'Incidencias:',len(failures))
    for failure in failures[:30]: print(failure)
    assert not failures, 'Revisar geometria antes de aplicar en Unity'
    print('NO ejecuta Unity/PhysX/importacion/Undo/NavMesh. Escena sin modificar.')


if __name__=='__main__': main()
