"""Geometría independiente de la revisión 2, usando colliders preservados de la escena.
No ejecuta Unity/PhysX/Undo ni escribe escenas. Sin dependencias externas.
"""
import importlib.util
import math
from pathlib import Path
import re
import sys

sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("geometria", Path(__file__).with_name("Comprobar-GeometriaMamparas.py"))
g = importlib.util.module_from_spec(spec)
spec.loader.exec_module(g)
Box, add, sub, mul, dot, cross = g.Box, g.add, g.sub, g.mul, g.dot, g.cross


def normalize(v): return mul(v, 1/math.sqrt(dot(v,v)))


def look_box(name, a, b, width, height, lift=0):
    forward=normalize(sub(b,a)); right=normalize(cross((0,1,0),forward)); up=cross(forward,right)
    return Box(name,add(mul(add(a,b),.5),(0,lift,0)),(right,up,forward),(width/2,height/2,math.dist(a,b)/2))


def guard(a,b): return look_box("Baranda",a,b,.1,1.1,.55)


def ramp(a,b,width=2.2):
    # OBB conservadora del prisma de malla (espesor vertical real de 0.15 m).
    forward=normalize(sub(b,a)); right=normalize(cross((0,1,0),forward)); up=cross(forward,right)
    return Box("EnvolventeRampa",add(mul(add(a,b),.5),(0,-.075,0)),(right,up,forward),
               (width/2,.075*abs(up[1]),math.dist(a,b)/2+.075*abs(forward[1])))


def stair_boxes():
    result=[]; paths=[]
    for floor in range(5):
        y=floor*3.5
        if floor: result.append(Box.yaw("DescansoFrontal",(-2.3,y-.12,-7),(1.6,.24,10)))
        result.extend([Box.yaw("ParedExterior",(-9.7,y+1.6,-5),(.2,3.2,14)),Box.yaw("ParedFondo",(-5.6,y+1.6,-12),(8.2,3.2,.2))])
        for a,b in ((-11.9,-8.4),(-6,-4.9),(-2.5,-2)):
            result.append(guard((-3.1,y,a),(-3.1,y,b)))
        result.append(guard((-9.55,y,-2),(-3.1,y,-2)))
        if floor==4: result.append(guard((-3.1,y,-4.8),(-3.1,y,-2.6)))
        if floor==0: result.append(guard((-3.1,y,-8.3),(-3.1,y,-6.1)))
        if floor in (1,2,3):
            start=len(result)
            for z in (-8.6,-2.2): result.append(Box.yaw("GuiaReja",(-1.7,y+1.55,z),(.09,3.1,.07)))
            result.extend([Box.yaw("RejaLevantada",(-1.7,y+2.7,-5.4),(.025,.7,6.4)),
                           Box.yaw("RejaSur",(-1.7,y+1.15,-10.225),(.025,2.3,3.15)),
                           Box.yaw("RejaNorte",(-1.7,y+1.15,-.825),(.025,2.3,2.65)),
                           Box.yaw("PosteNorte",(-1.7,y+1.15,.5),(.06,2.3,.05))])
            for b in result[start:]:b.name=f'RejillaEscalera_P{floor}/'+b.name
            paths += [[(0,y,z),(-2.3,y,z)] for z in (-3.7,-7.2)]
        if floor==4: continue
        mid=y+1.75
        result.append(Box.yaw("DescansoIntermedio",(-8.85,mid-.1,-5.45),(1.5,.2,6.1)))
        result.append(guard((-9.55,mid,-8.45),(-9.55,mid,-2.45)))
        for z in (-8.45,-2.45): result.append(guard((-9.55,mid,z),(-8.1,mid,z)))
        result.append(guard((-8.1,mid,-6),(-8.1,mid,-4.9)))
        for z,a,b in ((-3.7,(-3.1,y),(-8.1,mid)),(-7.2,(-8.1,mid),(-3.1,y+3.5))):
            result.append(ramp((a[0],a[1],z),(b[0],b[1],z)))
            for side in (-1.08,1.08): result.append(guard((a[0],a[1],z+side),(b[0],b[1],z+side)))
            paths.append([(a[0],a[1],z),(b[0],b[1],z)])
        paths.append([(-8.1,mid,-3.7),(-8.85,mid,-3.7),(-8.85,mid,-7.2),(-8.1,mid,-7.2)])
    return result,paths


def office_boxes(floor,number,width=3.2,depth=3.4,wall=.2):
    result=[]; y=floor*3.5
    sign=-1 if number==1 else 1
    office_z=-5-sign*(2.8+width/2)
    front_x=9.5+wall-depth
    lo,hi=(-5-(2-wall/2)+(2.8+width/2),width/2) if number==1 else (-width/2,-5-(-11.96)-(2.8+width/2))
    office=f'/FICCT236/Edificio/Piso_{floor}/ZonaAscensoresCorregida/FrenteComun/Oficina'+('Izquierda' if number==1 else 'Derecha')
    def box(name,p,size):
        b=Box.yaw(office+'/'+name,(front_x+p[2],y+p[1],office_z-p[0]),(size[2],size[1],size[0]))
        result.append(b)
    box('CeramicaOficina',((lo+hi)/2,.005,depth/2),(hi-lo,.02,depth))
    box('TechoBlanco',((lo+hi)/2,3.15,depth/2),(hi-lo,.1,depth))
    for side in (-1,1):
        end=-lo if side<0 else hi
        outer=side==sign
        finish=end-(.04 if outer else .12)
        box('FrenteVidriado/VidrioLateralFijo',(side*(.6+finish)/2,1.6,0),(finish-.6,2.96,.02))
        box('FrenteVidriado/MontanteAluminioExterior',(side*(end-(.02 if outer else .10)),1.56,0),(.04,3.08,.06))
        for height in (.08,2.23,3.08):
            box('FrenteVidriado/PerfilHorizontalLateral',(side*(.6+finish)/2,height,0),(finish-.6,.035,.06))
    return result


def reproduce_hall_errors():
    depths=[]
    for floor in range(1,5):
        for side in (-1,1):
            y=floor*3.5
            wall=look_box('RetornoAchaflanado',(6.3,y+1.575,-5-side*6),(5,y+1.575,-5-side*6.8),.14,3.15)
            post=Box.yaw('MontanteAluminioExterior',(6.3,y+1.6,-5-side*5.94),(.06,3.2,.04))
            depth=wall.penetration(post)
            assert .0045<depth<.0047,(floor,side,depth)
            recovered=Box.yaw('CuerpoEnSuperficieRecuperada',(5.75,y+1.325,-5-side*6.4),(.66,1.15,.66))
            assert recovered.penetration(wall)>.001,'La ruta de esquina debe detectar el antiguo chaflan'
            depths.append(depth)
    print('Regresion: 8 cruces retorno/montante reproducidos; profundidad SAT',round(depths[0],7),'m (Unity: 0.0046 m)')


def hall_boxes():
    result=[]; paths=[]
    for floor in range(1,5):
        y=floor*3.5
        result.extend(office_boxes(floor,1));result.extend(office_boxes(floor,2))
        for office_z in (-.6,-9.4):
            paths.append([(5.3,y+.015,office_z),(7.2,y+.015,office_z)])
        paths.append([(4.8,y,-3.7),(0,y,-3.7),(0,y,-1.2),(-.59,y,-1.2),(-.59,y,1.3),(0,y,2)])
        paths.append([(3,y,-1.2),(3,y,1.4),(5.75,y,1.4),(5.75,y,.6)])
        paths.append([(0,y,-3.7),(3,y,-3.7),(3,y,-11.4),(5.75,y,-11.4)])
        # Barrido ancho del hall antes de las mamparas, sin invadir las hojas
        # abiertas de oficinas (que se mantienen, no son paredes de relleno).
        for z in (-11.4,-10.5,-7,-5,-3.2,-1.2):
            paths.append([(-1,y,z),(5.75,y,z)])
    return result,paths


def auditorium_boxes():
    result=[]; furniture=[]
    def box(name,p,size):
        b=Box.yaw(name,add((5.6,14,33),p),size);result.append(b);return b
    box("PisoAuditorio",(0,.005,0),(8,.02,20.4))
    box("FrenteAuditorio",(0,1.6,10.2),(8,3.2,.2));box("FondoAuditorio",(0,1.6,-10.2),(8,3.2,.2))
    box("ExteriorAuditorio",(4,1.6,0),(.2,3.2,20.4))
    box("TabiqueLigeroPosterior",(-4,1.6,-9.775),(.08,3.2,.85))
    box("ParedPasillo",(-4,1.6,1.575),(.2,3.2,17.25))
    box("VidrioSuperior",(-4,2.73,-8.2),(.02,.94,2.25))
    for z in (-9.35,-7.05): box("Jamba",(-4,1.12,z),(.08,2.24,.05))
    for z in (-9.28,-7.12):
        box("PuertaVidrioAbierta",(-3.47,1.1,z),(1.06,2.16,.06))
    for row in range(10):
        for col in range(8):
            furniture.append(box(f"Pupitre_{row}_{col}",((col-3.5)*.78+.02,.5,4.8-row*1.05+.105),(.70,1,.72)))
    box("Tarima",(0,.09,8.45),(7.4,.18,2.9))
    result.append(ramp((2.8,14,39),(2.8,14.18,40),1.2))
    # Zona frontal: envolventes de cuerpos, no un bloque macizo bajo la mesa.
    furniture.append(box("MesaTablero",(1.9,.975,8.9),(2,.09,.75)))
    for x in (1.05,2.75):
        for z in (8.63,9.17): furniture.append(box("MesaPata",(x,.54,z),(.07,.72,.07)))
    for x in (1.3,2.5): furniture.append(box("SillaBlanca",(x,.64,9.55),(.45,.92,.48)))
    furniture.append(box("Podio",(-2.5,.76,8.8),(.8,1.18,.65)))
    paths=[[(1.15,14,24.8),(2.25,14,24.8),(3.6,14,24.8),(3.6,14,27.3),(2.1,14,27.3),(2.1,14,38.8)],
           [(3.6,14,24.8),(9.1,14,24.8),(9.1,14,38.8)],
           [(2.1,14,38.8),(2.8,14,39),(2.8,14.18,40),(2.8,14.18,40.6)]]
    return result,furniture,paths


def main():
    # La implantacion antigua se conserva solo como fixture de regresion.
    # Al cambiar el generador, no validar otra vez un auditorio junto a LAB 46.
    source=(Path(__file__).resolve().parents[1]/'Assets/Editor/FICCT/GeneradorAuditorioPiso4.cs').read_text(encoding='utf-8-sig')
    if 'GeneradorSectorSurFICCT.CentroX' in source:
        spec=importlib.util.spec_from_file_location('sector_sur',Path(__file__).with_name('Comprobar-SectorSur.py'))
        sector=importlib.util.module_from_spec(spec);spec.loader.exec_module(sector)
        sector.main()
        return
    reproduce_hall_errors()
    generator=(Path(__file__).resolve().parents[1]/'Assets/Editor/FICCT/GeneradorHallAscensores.cs').read_text(encoding='utf-8-sig')
    assert 'Caja("RetornoAchaflanado"' not in generator
    assert 'AmpliarOficinaRecta' in generator and 'limites.y - limites.x' in generator
    assert re.search(r'LimiteNorte\(FICCTConfiguracion c\) => 2 - c.grosorPared / 2',generator)
    assert 'LimiteSur = -12 + 0.04f' in generator and 'altoFrente = h - 0.1f' in generator
    saved,_=g.scene_boxes()
    preserved=[b for b in saved if not any(s in b.name for s in (
        "/Edificio/Escaleras/","/Piso_4/ApoyoLaboratorios_2/","/Piso_4/ApoyoLaboratorios_3/","FrenteBlancoConAbertura",
        "/FrenteVidriado/","/HallAscensoresAjustado/","/Piso_4/Auditorio/")) and not (
            '/ZonaAscensoresCorregida/FrenteComun/Oficina' in b.name and b.name.rsplit('/',1)[-1] in ('ParedLateralBlanca','CeramicaOficina','TechoBlanco'))]
    stairs,sp=stair_boxes(); halls,hp=hall_boxes(); aud,muebles,ap=auditorium_boxes()
    all_boxes=preserved+stairs+halls+aud
    extents={id(b):tuple(sum(abs(a[k])*h for a,h in zip(b.axes,b.half)) for k in range(3)) for b in all_boxes}
    def penetration(a,b):
        ea=tuple(sum(abs(axis[k])*h for axis,h in zip(a.axes,a.half)) for k in range(3));eb=extents[id(b)]
        if any(abs(a.center[k]-b.center[k]) >= ea[k]+eb[k] for k in range(3)):return 0
        return a.penetration(b)
    def support(foot,box):
        origin=add(foot,(0,.3,0)); relative=sub(origin,box.center)
        tmin,tmax=0,.65
        for axis,h in zip(box.axes,box.half):
            p=dot(relative,axis); direction=-axis[1]
            if abs(direction)<1e-8:
                if abs(p)>h+1e-6:return False
                continue
            a,b=sorted(((-h-p)/direction,(h-p)/direction))
            tmin=max(tmin,a);tmax=min(tmax,b)
            if tmin>tmax+1e-6:return False
        return abs(.3-tmin)<.12
    failures=[];checks=0;supports=0
    for path in [*sp,*hp,*ap]:
        for a,b in zip(path,path[1:]):
            count=max(1,math.ceil(math.dist(a,b)/.35))
            for i in range(count+1):
                foot=add(a,mul(sub(b,a),i/count))
                probe=Box.yaw("CuerpoCabeza",add(foot,(0,1.325,0)),(.66,1.15,.66))
                candidates=[ob for ob in all_boxes if all(abs(foot[k]-ob.center[k])<=extents[id(ob)][k]+.001 for k in (0,2))
                            and abs(foot[1]-ob.center[1])<=extents[id(ob)][1]+.65]
                supports+=1
                if not any(support(foot,ob) for ob in candidates):failures.append((foot,"Sin apoyo OBB",0))
                for ob in all_boxes:
                    checks+=1
                    d=penetration(probe,ob)
                    if d>.001: failures.append((foot,ob.name,round(d,4)))
    for seat in [b for b in muebles if b.name.startswith("Pupitre")]:
        for ob in all_boxes:
            if ob is seat or ob.name=="PisoAuditorio":continue
            checks+=1
            d=penetration(seat,ob)
            if d>.001:failures.append((seat.name,ob.name,round(d,4)))
    for door in [b for b in aud if b.name=="PuertaVidrioAbierta"]:
        for fixed in aud:
            if fixed is door:continue
            checks+=1
            d=penetration(door,fixed)
            if d>.001:failures.append((door.name,fixed.name,round(d,4)))
    # La manija decorativa original del laboratorio 46 NO se desplaza ni se incrusta en el tabique nuevo.
    handle=Box.yaw("ManijaLab46",(1.495,15.02,22.95),(.08,.04,.15))
    thin=next(b for b in aud if b.name=="TabiqueLigeroPosterior")
    assert handle.penetration(thin)==0
    # TODOS los paños y perfiles contra el entorno antiguo Y nuevo. No omitir
    # montantes ni comparar solo contra la escena anterior (causa del hueco en
    # la cobertura de la prueba que paso antes del fallo real en Unity).
    pieces=[b for b in stairs+halls+aud if '/FrenteVidriado/' in b.name or b.name.startswith(('RejillaEscalera_P','PuertaVidrioAbierta'))]
    for ob in pieces:
        for fixed in all_boxes:
            if ob is fixed:continue
            if '/FrenteVidriado/' in ob.name and '/FrenteVidriado/' in fixed.name and ob.name.split('/FrenteVidriado/')[0]==fixed.name.split('/FrenteVidriado/')[0]:continue
            # Uniones internas de la MISMA reja: paño alojado en su guia/remate.
            # No omitir otras rejas, barandas ni ninguna pieza de las oficinas.
            if ob.name.startswith('RejillaEscalera_P') and ob.name.split('/')[0]==fixed.name.split('/')[0]:continue
            checks+=1
            d=penetration(ob,fixed)
            if d>.001:failures.append((ob.name,fixed.name,round(d,4)))
    for floor in range(1,5):
        for name,edge in (('Izquierda',1.9),('Derecha',-11.96)):
            prefix=f'/Piso_{floor}/ZonaAscensoresCorregida/FrenteComun/Oficina{name}/'
            finish=next(b for b in halls if prefix in b.name and b.name.endswith('/CeramicaOficina'))
            outer=finish.center[2]+finish.half[2]*(1 if name=='Izquierda' else -1)
            assert abs(outer-edge)<1e-6,(prefix,outer,edge)
        assert not any('RetornoAchaflanado' in b.name or 'RetornoHall' in b.name for b in halls)
    # La ampliacion solo puede alojarse en los cierres/losas/vigas/columna
    # estructural existentes. Cualquier otro collider preservado dentro del
    # bolsillo seria un objeto enterrado por el nuevo piso/techo de oficina.
    estructural=('/Fachada/ColumnaModular','/CierreExteriorNucleoEste','/TechoCoreEste',
                 '/LosaCoreEsteYPasillo','/ParedFrontal_SinPuerta','/VentanalSurCoreEste',
                 '/Fachada/VigaBlanca_Nivel_','/Fachada/VigaTestero')
    for floor in range(1,5):
        y=floor*3.5
        for z0,z1 in ((1.0,1.9),(-11.96,-11.0)):
            for height,thick in ((.005,.02),(3.15,.1)):
                ext=Box.yaw('AmpliacionOficina',(8.0,y+height,(z0+z1)/2),(3.4,thick,z1-z0))
                for fixed in preserved:
                    checks+=1
                    d=penetration(ext,fixed)
                    if d>.001 and not any(a in fixed.name for a in estructural):
                        failures.append(('AmpliacionOficina',fixed.name,round(d,4)))
    # Cotas de oficina robustas en los extremos configurables; los ocho muebles
    # y las puertas no cambian de lugar cuando se incorpora el bolsillo lateral.
    for width in (2.8,3.2,3.4):
        for depth in (3,3.4,3.6):
            for wall in (.15,.2,.25):
                for number in (1,2):
                    trial=office_boxes(1,number,width,depth,wall)
                    floor=trial[0]
                    outer=floor.center[2]+floor.half[2]*(1 if number==1 else -1)
                    assert abs(outer-((2-wall/2) if number==1 else -11.96))<1e-6
    print("Comprobaciones OBB contra colliders preservados:",checks)
    print("Puntos de apoyo comprobados:",supports,"(incluye envolventes conservadoras de rampas)")
    print("Asientos: 10 filas x 8 columnas; intervalos regulares 0.78/1.05 m, sin división central")
    print("Escaleras: 4 conexiones, 8 tramos de 5 m, ancho 2.2 m, pendiente",round(math.degrees(math.atan(1.75/5)),2),"grados")
    print("Rejillas: pisos 1/2/3, abertura inferior 2.35 m, sin paño sobre el paso")
    print('Hall: sin chaflanes; fachadas rectas hasta Z=1.90/-11.96; franja nominal 7.8 m antes de estrechamientos de mampara y hojas abiertas')
    print("Intersecciones detectadas:",len(failures))
    for failure in failures[:20]:print(failure)
    assert not failures,"Hay obstáculos reales: revisar antes de ejecutar en Unity"
    print("No se ejecutaron Unity, físicas de malla, Undo ni movimiento real. Escena intacta.")


if __name__=="__main__":main()
