"""Regresion sobre el inventario REAL, no sobre cajas nominales del plano.

Recupera todos los errores del Editor.log; usa centro, quaternion, escala y
BoxCollider.size locales exportados. Lee vertices/indices REALES de las mallas
YAML. SAT de poliedros convexos NO es PhysX/cooking/NavMesh. Las correcciones
modeladas aqui son una prediccion explicita, no una exportacion nueva de Unity.
"""
import argparse
import collections
import csv
import hashlib
import itertools
import json
import math
import os
from pathlib import Path
import re
import struct

ROOT=Path(__file__).resolve().parents[1]
TRIS=(0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5)
def vec(d): return tuple(d[k] for k in ('x','y','z'))
def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,s): return tuple(x*s for x in a)
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def norm(a): return math.sqrt(dot(a,a))
def unit(a): return mul(a,1/norm(a))
def rotate(q,v):
    t=mul(cross(q[:3],v),2)
    return add(v,add(mul(t,q[3]),cross(q[:3],t)))
def inv(q,v):return rotate(tuple(-x for x in q[:3])+(q[3],),v)
def yaw(a):return (0,math.sin(math.radians(a)/2),0,math.cos(math.radians(a)/2))
def qmul(a,b):return add(add(mul(b[:3],a[3]),mul(a[:3],b[3])),cross(a[:3],b[:3]))+(a[3]*b[3]-dot(a[:3],b[:3]),)
def directions(values):
    result={}
    for v in values:
        if norm(v)<1e-8:continue
        v=unit(v)
        if next(x for x in v if abs(x)>1e-8)<0:v=mul(v,-1)
        result[tuple(round(x,7) for x in v)]=v
    return list(result.values())

class Poly:
    def __init__(self,record,vertices,triangles=TRIS):
        self.record=record;self.path=record['ruta'];self.vertices=vertices
        self.triangles=triangles
        self.low=tuple(min(v[k] for v in vertices) for k in range(3))
        self.high=tuple(max(v[k] for v in vertices) for k in range(3))
        normals=[];edges=collections.defaultdict(list)
        for i in range(0,len(triangles),3):
            ids=triangles[i:i+3];a,b,c=(vertices[j] for j in ids)
            n=cross(sub(b,a),sub(c,a))
            if norm(n)<1e-8:continue
            n=unit(n);normals.append(n)
            for j,k in zip(ids,ids[1:]+ids[:1]):edges[tuple(sorted((j,k)))].append(n)
        self.normals=directions(normals)
        self.edges=directions(sub(vertices[j],vertices[i]) for (i,j),ns in edges.items() if len(ns)==1 or any(abs(dot(ns[0],n))<.999999 for n in ns[1:]))
    def penetration(self,other):
        if any(min(self.high[k],other.high[k])-max(self.low[k],other.low[k])<=.001 for k in range(3)):return 0
        depth=math.inf
        for axis in self.normals+other.normals+[cross(a,b) for a in self.edges for b in other.edges]:
            if norm(axis)<1e-8:continue
            axis=unit(axis);one=[dot(v,axis) for v in self.vertices];two=[dot(v,axis) for v in other.vertices]
            d=min(max(one)-min(two),max(two)-min(one))
            if d<=.001:return 0
            depth=min(depth,d)
        return depth

def box(record,center=None,size=None,q=None):
    center=center or vec(record['centro']);q=q or tuple(record['rotacion'][k] for k in ('x','y','z','w'))
    size=size or tuple(abs(a*b) for a,b in zip(vec(record['tamanoLocal']),vec(record['escala'])))
    vertices=[add(center,rotate(q,(x*size[0]/2,y*size[1]/2,z*size[2]/2))) for x,y,z in ((-1,-1,-1),(1,-1,-1),(-1,-1,1),(1,-1,1),(-1,1,-1),(1,1,-1),(-1,1,1),(1,1,1))]
    p=Poly(record,vertices);p.obb=(center,q,size);return p

def mesh(record,backup):
    q=tuple(record['rotacion'][k] for k in ('x','y','z','w'));scale=vec(record['escala'])
    if record.get('vertices'):
        vertices=[vec(v) for v in record['vertices']];indices=record['triangulos'];origin=vec(record['posicion'])
    else:
        path=backup/record['malla'].replace('Assets/','',1)
        if not path.exists():path=ROOT/record['malla']
        yaml=path.read_text(encoding='utf-8-sig')
        count=int(re.search(r'm_VertexCount: (\d+)',yaml)[1]);data=bytes.fromhex(re.search(r'_typelessdata: (\w+)',yaml)[1]);stride=len(data)//count
        vertices=[struct.unpack_from('<fff',data,i*stride) for i in range(count)]
        raw=bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',yaml)[1]);indices=list(struct.unpack('<'+'H'*(len(raw)//2),raw))
        mid=tuple((min(v[k] for v in vertices)+max(v[k] for v in vertices))/2 for k in range(3))
        origin=sub(vec(record['centro']),rotate(q,tuple(a*b for a,b in zip(mid,scale))))
    return Poly(record,[add(origin,rotate(q,tuple(a*b for a,b in zip(v,scale)))) for v in vertices],indices)

def owner(p):
    if p.record.get('ensamble'):return p.record['ensamble']
    path=p.path
    if '/MamparaAcademica/Hoja_' in path:return path.split('/MamparaAcademica/Hoja_')[0]+'/MamparaAcademica/Hoja_'+path.split('/MamparaAcademica/Hoja_')[1].split('/')[0]
    if '/HojaVidrio_' in path:return path.split('/HojaVidrio_')[0]+'/HojaVidrio_'+path.split('/HojaVidrio_')[1].split('/')[0]
    if '/HojaMadera/' in path:return path.split('/HojaMadera/')[0]+'/HojaMadera'
    for name in ('AtrilIzquierdo','MesaUnicaDerecha','MesaDescanso','MesaEstudioTerraza','VehiculoEstacionado','Moto','EstanteriaLibros'):
        if '/'+name+'/' in path:return path.split('/'+name+'/')[0]+'/'+name
    return path if p.record.get('clase')=='Mueble' else None

def pairs(polys):
    active=[]
    for b in sorted(polys,key=lambda p:p.low[0]):
        active=[a for a in active if a.high[0]>b.low[0]+.001]
        for a in active:
            if any(min(a.high[k],b.high[k])-max(a.low[k],b.low[k])<=.001 for k in (1,2)):continue
            if owner(a) is not None and owner(a)==owner(b):continue
            d=a.penetration(b)
            if d>.001:yield a,b,d
        active.append(b)

def corrected(polys,fraction=1):
    """Modelo explicito de los cambios del generador; resto proviene del JSON."""
    result=[];jambs=collections.defaultdict(list)
    for p in polys:
        if p.path.endswith('/Jamba'):jambs[p.path.rsplit('/',1)[0]].append(p)
    for p in polys:
        path=p.path;r=p.record
        leaf=re.search(r'/(HojaVidrio_([01])|HojaMadera)/',path)
        if leaf:
            access=path[:leaf.start()];js=jambs[access]
            q=tuple(js[0].record['rotacion'][k] for k in ('x','y','z','w'))
            center=mul(add(vec(js[0].record['centro']),vec(js[1].record['centro'])),.5)
            center=(center[0],min(v[1] for v in js[0].vertices),center[2])
            width=norm(sub(vec(js[0].record['centro']),vec(js[1].record['centro'])))+.05
            glass=leaf[2] is not None;count=2 if width>2 else 1;w=(width-.20)/count
            left=int(leaf[2])==0 if glass else not ('/BanoMujeres/' in path and re.search(r'/Piso_[34]/',path))
            sign=1 if left else -1;hinge=(-sign*(width/2-.10),.02,0 if glass else -.165)
            angle=(-90 if left else 90) if glass else (180 if left else -180)
            rot=yaw(angle*fraction)
            if glass and path.endswith('/Manija'):
                local=(sign*(w-.12),1.1,-.0525);size=(.025,.35,.065)
            elif glass:local=(sign*w/2,1.1,0);size=(w,2.2,.06)
            else:local=(sign*w/2,1.1,0);size=(w,2.2,.055)
            result.append(box(r,add(center,rotate(q,add(hinge,rotate(rot,local)))),size,qmul(q,rot)));continue
        if '/Escaleras/' in path and '/BarreraBaranda' in path and ('/Subida/' in path or '/Retorno/' in path):
            # Mantener las aristas inferiores de la caja original, pero sus
            # terminales ahora verticales. Origen/puntos son los del generador.
            n=int(re.search(r'Conexion_(\d)',path)[1]);up='/Subida/' in path
            z=sum(v[2] for v in p.vertices)/len(p.vertices)
            x0=-4.3 if up else -10.4;x1=-10.4 if up else -4.3;y0=n*3.8+(0 if up else 1.9);y1=y0+1.9
            vertices=[(x,y,z+side*.04) for x,y in ((x0,y0),(x1,y1),(x0,y0+1.1),(x1,y1+1.1)) for side in (-1,1)]
            # Reordenar para el mismo esquema hexaedrico de TRIS.
            vertices=[vertices[i] for i in (0,1,2,3,4,5,6,7)]
            result.append(Poly(r,vertices));continue
        if '/TerrazaFrontal/Baranda/BarreraBaranda' in path and p.high[2]-p.low[2]>1:
            q=tuple(r['rotacion'][k] for k in ('x','y','z','w'));size=tuple(abs(a*b) for a,b in zip(vec(r['tamanoLocal']),vec(r['escala'])))
            result.append(box(r,add(vec(r['centro']),(0,0,.02)),(size[0],size[1],size[2]-.04),q));continue
        result.append(p)
    return result

def mamparas(polys,mask,angle):
    bodies={p.path:p for p in polys if re.search(r'/MamparaAcademica/Hoja_\d/Collider$',p.path)};result=[]
    for p in polys:
        m=re.search(r'/MamparaAcademica/Hoja_(\d)/',p.path)
        if not m:result.append(p);continue
        i=int(m[1])-1;body=bodies[p.path[:m.end()]+'Collider'];old=tuple(body.record['rotacion'][k] for k in ('x','y','z','w'))
        pivot=sub(vec(body.record['centro']),rotate(old,vec(body.record['centroLocal'])))
        sign=1 if i%2==0 else -1;new=qmul(old,yaw(sign*((angle if mask&(1<<(i//2)) else 0)-90)))
        local=inv(old,sub(vec(p.record['centro']),pivot));size=tuple(abs(a*b) for a,b in zip(vec(p.record['tamanoLocal']),vec(p.record['escala'])))
        result.append(box(p.record,add(pivot,rotate(new,local)),size,new))
    return result

def log_errors(log):
    text=log.read_text(encoding='utf-8-sig',errors='replace')
    starts=[m.start() for m in re.finditer(r'\[FICCT configuracion ANTES\]',text)]
    for start in reversed(starts):
        section=text[start:]
        if 'FICCT_20261211_225831_346' in section:
            end=section.find('FICCT definitiva:')
            if end>=0:
                section=section[:section.find('\n',end)+1];break
    else:raise AssertionError('No se encontro la ejecucion solicitada en el log')
    errors=re.findall(r'\[FICCT DEFINITIVA\] (.*?)(?=\nUnityEngine\.|\n\(Filename:|\Z)',section,re.S)
    return section,errors

def point_triangle(p,a,b,c):
    ab=sub(b,a);ac=sub(c,a);ap=sub(p,a);d1=dot(ab,ap);d2=dot(ac,ap)
    if d1<=0 and d2<=0:return dot(ap,ap)
    bp=sub(p,b);d3=dot(ab,bp);d4=dot(ac,bp)
    if d3>=0 and d4<=d3:return dot(bp,bp)
    vc=d1*d4-d3*d2
    if vc<=0 and d1>=0 and d3<=0:q=add(a,mul(ab,d1/(d1-d3)));return dot(sub(p,q),sub(p,q))
    cp=sub(p,c);d5=dot(ab,cp);d6=dot(ac,cp)
    if d6>=0 and d5<=d6:return dot(cp,cp)
    vb=d5*d2-d1*d6
    if vb<=0 and d2>=0 and d6<=0:q=add(a,mul(ac,d2/(d2-d6)));return dot(sub(p,q),sub(p,q))
    va=d3*d6-d5*d4
    if va<=0 and d4-d3>=0 and d5-d6>=0:q=add(b,mul(sub(c,b),(d4-d3)/((d4-d3)+(d5-d6))));return dot(sub(p,q),sub(p,q))
    total=va+vb+vc
    if abs(total)<1e-16:return math.inf
    q=add(a,add(mul(ab,vb/total),mul(ac,vc/total)));return dot(sub(p,q),sub(p,q))

def capsule_distance(poly,foot,radius=.33,height=1.8):
    lo=foot[1]+.05+radius;hi=foot[1]+.05+height-radius
    if hasattr(poly,'obb'):
        center,q,size=poly.obb
        def squared(y):
            pt=inv(q,sub((foot[0],y,foot[2]),center))
            return sum(max(0,abs(pt[k])-size[k]/2)**2 for k in range(3))
    else:
        center=mul(tuple(sum(v[k] for v in poly.vertices) for k in range(3)),1/len(poly.vertices))
        triangles=[tuple(poly.vertices[i] for i in TRIS[j:j+3]) for j in range(0,len(TRIS),3)]
        def squared(y):
            pt=(foot[0],y,foot[2]);inside=True;ds=[]
            for a,b,c in triangles:
                n=cross(sub(b,a),sub(c,a))
                if norm(n)<1e-8:continue
                if dot(n,sub(center,a))>0:n=mul(n,-1)
                if dot(n,sub(pt,a))>1e-8:inside=False
                ds.append(point_triangle(pt,a,b,c))
            return 0 if inside else min(ds)
    for _ in range(32):
        a=(2*lo+hi)/3;b=(lo+2*hi)/3
        if squared(a)<squared(b):hi=b
        else:lo=a
    return math.sqrt(squared((lo+hi)/2))

class Grid:
    def __init__(self,polys):
        self.cells=collections.defaultdict(list)
        for p in polys:
            for cell in self.keys(p.low,p.high):self.cells[cell].append(p)
    @staticmethod
    def keys(lo,hi):return itertools.product(*(range(math.floor(lo[k]/3),math.floor(hi[k]/3)+1) for k in range(3)))
    def query(self,lo,hi):
        seen=set()
        for cell in self.keys(lo,hi):
            for p in self.cells.get(cell,[]):
                if id(p) in seen:continue
                seen.add(id(p))
                if all(lo[k]<p.high[k] and hi[k]>p.low[k] for k in range(3)):yield p

def route_points(csv_path):
    rows=list(csv.reader(csv_path.read_text(encoding='utf-8-sig').splitlines(),delimiter=';'))
    meta=next(r for r in rows if r[0]=='META' and r[1]=='0');W,L,F,A,B,corr,S,H,G=map(float,meta[2:])
    rooms=[r for r in rows if r[0]=='ROOM' and r[1]=='0'];holes=[r for r in rows if r[0]=='HOLE' and r[1]=='0'];routes=[]
    def route(name,*pts):routes.append((name,pts))
    for n in range(1,5):
        y=n*S;par=-(corr/2+.08)/2
        route(f'P{n} hall -> corredor',(0,y,(F+A)/2),(par,y,A-2),(par,y,A+2),(0,y,A+3),(0,y,B+4.4))
        for r in rooms:
            if int(r[2])!=n or r[4] not in ('Aula','Laboratorio','Oficina','Bano','Auditorio','Terraza'):continue
            h=next(h for h in holes if h[2:4]==r[2:4] and h[5]=='False')
            yaw_angle={'Oeste':90,'Este':-90,'Frente':0,'Fondo':180}[h[4]];direction=rotate(yaw(yaw_angle),(0,0,1));center=(float(h[7]),y,float(h[8]))
            route(f'P{n} acceso {r[3]}',sub(center,mul(direction,.55)),add(center,mul(direction,.65)))
            if r[4] in ('Aula','Laboratorio'):
                x0,x1,z0,z1,angle=map(float,r[6:11]);origin=((x0+x1)/2,y,(z0+z1)/2);q=yaw(angle)
                def pos(x,z):return add(origin,rotate(q,(x,0,z)))
                start=add(center,mul(direction,.65));ix=inv(q,sub(start,origin))[0];back=-(z1-z0-G)/2+.4
                route(f'P{n} circulacion posterior {r[3]}',start,pos(ix,back),pos(0,back),pos(0,3.7))
                for f in range(4):
                    lateral=(x1-x0-G)/2-.9;z=3.2-f*1.9-1.255
                    route(f'P{n} entre filas {r[3]}',pos(-lateral,z),pos(lateral,z))
    zup=(F+A)/2-2.7;zreturn=(F+A)/2+2.1;end=-W/2+2
    for n in range(4):
        y=n*S;mid=y+S/2;x=end-.9
        route(f'Escalera {n}',(-3.2,y,zup),(-4.3,y,zup),(end,mid,zup),(x,mid,zup),(x,mid,zreturn),(end,mid,zreturn),(-4.3,y+S,zreturn),(-3.2,y+S,zreturn))
    route('Entrada principal',(0,-.35,-6),(0,-.35,-5),(0,0,0),(0,0,(F+A)/2))
    gallery=W/2-G/2-2
    route('Galeria PB / salida plaza',(0,0,A-1),(gallery,0,A-1),(gallery,0,L-6),(-4,0,L-6),(-4,0,L-5),(-W/2,0,L-5),(-W/2-5,-.35,L-5))
    salon=next(r for r in rooms if r[4]=='Auditorio');x0,x1,z0,z1=map(float,salon[6:10]);width=z1-z0-G;length=x1-x0-G;first=length/2-5.6;back=first-9*1.45-1.1
    def pos(x,z):return add((0,4*S,(z0+z1)/2),rotate(yaw(90),(x,0,z)))
    route('Auditorio perimetro norte',(0,4*S,F+1),pos(-width/2+2.1,0),pos(-width/2+2.1,back),pos(width/2-1,back),pos(width/2-1,first+1.1))
    for f in range(9):route(f'Auditorio entre filas {f}',pos(-3.8,first-(f+.5)*1.45+.105),pos(3.8,first-(f+.5)*1.45+.105))
    return routes

def test_routes(polys,routes):
    grid=Grid(polys);failures=[];samples=0;supports=0
    for name,points in routes:
        for a,b in zip(points,points[1:]):
            count=max(1,math.ceil(norm(sub(b,a))/.3))
            for i in range(count+1):
                p=add(a,mul(sub(b,a),i/count));samples+=1
                lo=add(p,(-.33,.05,-.33));hi=add(p,(.33,1.85,.33))
                for poly in grid.query(lo,hi):
                    d=capsule_distance(poly,p)
                    if d<.329:failures.append({'zona':name,'pie':p,'objeto':poly.path,'penetracion':.33-d})
                highest=-math.inf
                for poly in grid.query(add(p,(-.00001,-.35,-.00001)),add(p,(.00001,.3,.00001))):
                    for j in range(0,len(poly.triangles),3):
                        tri_a,tri_b,tri_c=(poly.vertices[k] for k in poly.triangles[j:j+3]);v0=sub(tri_b,tri_a);v1=sub(tri_c,tri_a);v2=sub(p,tri_a)
                        det=v0[0]*v1[2]-v1[0]*v0[2]
                        if abs(det)<1e-10:continue
                        u=(v2[0]*v1[2]-v1[0]*v2[2])/det;v=(v0[0]*v2[2]-v2[0]*v0[2])/det
                        if u>=-1e-7 and v>=-1e-7 and u+v<=1+1e-7:
                            yy=tri_a[1]+u*v0[1]+v*v1[1]
                            if p[1]-.35-1e-7<=yy<=p[1]+.3+1e-7:highest=max(highest,yy)
                if abs(highest-p[1])>.08:failures.append({'zona':name,'pie':p,'objeto':'APOYO','altura_impacto':highest})
                else:supports+=1
    return samples,failures,supports

def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--respaldo',type=Path,required=True);ap.add_argument('--log',type=Path,required=True)
    ap.add_argument('--plano',type=Path,default=Path(os.environ['LOCALAPPDATA'])/'Temp/opencode/PlanoDefinitivo/Plano.csv')
    args=ap.parse_args();folder=args.respaldo
    section,errors=log_errors(args.log)
    (folder/'Editor_Ejecucion_225831.log').write_text(section,encoding='utf-8')
    (folder/'Incidencias_Ejecucion_225831.json').write_text(json.dumps({'total':len(errors),'errores':errors},ensure_ascii=False,indent=2),encoding='utf-8')
    (folder/'Incidencias_Ejecucion_225831.txt').write_text('\n\n'.join(f'#{i+1}\n{e}' for i,e in enumerate(errors)),encoding='utf-8')
    data=json.loads((folder/'CollidersCandidato.json').read_text(encoding='utf-8-sig'))['piezas']
    polys=[];unsupported=collections.Counter();bounds_checks=0
    for r in data:
        if r['tipo']=='BoxCollider':p=box(r)
        elif r['tipo']=='MeshCollider':p=mesh(r,folder)
        else:unsupported[r['tipo']]+=1;continue
        # Corroborar la reconstruccion de la transformacion con Bounds Unity.
        low=sub(vec(r['centro']),mul(vec(r['tamano']),.5));high=add(vec(r['centro']),mul(vec(r['tamano']),.5))
        assert max(abs(a-b) for a,b in zip(p.low+p.high,low+high))<.0001,(p.path,p.low,p.high,low,high)
        bounds_checks+=1;polys.append(p)
    original=list(pairs(polys));fixed=corrected(polys);remaining=list(pairs(fixed))
    sweeps=[]
    for fraction in (0,1/6,2/6,3/6,4/6,5/6):
        found=list(pairs(corrected(polys,fraction)))
        sweeps.extend({'fraccion':fraction,'a':a.path,'b':b.path,'profundidad':d} for a,b,d in found)
    mampara_checks=0;mampara_errors=[]
    for angle in (0,15,30,45,60,75,85,90):
        for mask in (0,1,2,3) if angle in (85,90) else (3,):
            state=mamparas(fixed,mask,angle);found=list(pairs(state))
            mampara_errors.extend({'angulo':angle,'estado':mask,'a':a.path,'b':b.path,'profundidad':d} for a,b,d in found)
            mampara_checks+=1
    reproduced=0
    for error in errors:
        if ': paso obstruido, pie=' not in error:continue
        p=tuple(map(float,re.search(r'pie=\(([^)]+)\)',error)[1].split(',')))
        probe=box({'ruta':'sonda original'},add(p,(0,1.32,0)),(.66,1.15,.66),(0,0,0,1))
        path=error.split('); ',1)[1].split('; pos=',1)[0];expected=float(re.search(r'profundidad=([\d.]+)',error)[1])
        matches=[probe.penetration(poly) for poly in polys if poly.path==path]
        assert any(abs(d-expected)<.00015 for d in matches),(error,matches)
        reproduced+=1
    samples,route_failures,supports=test_routes(fixed,route_points(args.plano))
    print('Errores nativos registrados:',len(errors),'| colliders:',len(data),'| transforms/Bounds fieles:',bounds_checks)
    print('Tipos no simulados en SAT:',dict(unsupported))
    print('SAT original:',len(original),'pares; modelo corregido:',len(remaining),'pares >1 mm')
    print('Recorridos originales reproducidos:',reproduced,'| nuevos barridos de puertas:',len(sweeps),'incidencias')
    print('Mamparas: estados y angulos:',mampara_checks,'| incidencias:',len(mampara_errors))
    print('Capsula completa .33 x 1.8:',samples,'muestras,',supports,'apoyos,',len(route_failures),'incidencias predictivas')
    report={'advertencia':'Regresion externa SAT, no PhysX. Estado corregido modelado, NO exportado por Unity.',
            'sha256_inventario':hashlib.sha256((folder/'CollidersCandidato.json').read_bytes()).hexdigest(),
            'errores_unity':len(errors),'bounds_comprobados':bounds_checks,'tipos_no_simulados':dict(unsupported),
            'original':[{'a':a.path,'b':b.path,'profundidad':d} for a,b,d in original],
            'corregido':[{'a':a.path,'b':b.path,'profundidad':d} for a,b,d in remaining],
            'barridos':sweeps,'mamparas_estados':mampara_checks,'incidencias_mamparas':mampara_errors,
            'recorridos_originales_reproducidos':reproduced,'muestras_capsula':samples,'apoyos':supports,'incidencias_capsula':route_failures}
    (folder/'RegresionSAT.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    for a,b,d in remaining:print(f'PENDIENTE {d:.6f}',a.path,' / ',b.path)
    for e in sweeps[:30]:print('BARRIDO PENDIENTE',e)
    for e in mampara_errors[:30]:print('MAMPARA PENDIENTE',e)
    for e in route_failures[:30]:print('RUTA PENDIENTE',e)
    assert len(errors)==118,'La ejecucion ya no coincide con el informe de 118 incidencias.'
    assert len(original)==46,'SAT no reproduce todos los pares de la fase general; investigar antes de declarar regresion.'
    original_native=[]
    for e in errors:
        if e.startswith('Interpenetracion'):
            original_native.append(tuple(sorted((re.search(r'A: (.*?); pos=',e)[1],re.search(r'B: (.*?); pos=',e)[1]))))
    assert collections.Counter(original_native)==collections.Counter(tuple(sorted((a.path,b.path))) for a,b,d in original),'Pares SAT diferentes de los pares nativos.'
    assert not remaining,'Quedan interpenetraciones en el modelo de correcciones.'
    assert not sweeps,'Quedan interpenetraciones en barridos de puertas.'
    assert not mampara_errors,'Quedan interpenetraciones en mamparas.'
    assert not route_failures,'Quedan interpenetraciones en recorridos con capsula completa.'
    print('Sin afirmar exito nativo: falta reconstruir/exportar y ejecutar PhysX/NavMesh en Unity.')

if __name__=='__main__':main()
