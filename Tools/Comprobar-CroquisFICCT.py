"""Contrasta el plano C# real con los croquis corregidos, sin ejecutar Unity.
Genera plantas SVG de revision; comprueba mobiliario explicito contra tabiques.
Los PNG/SVG originales NO estan a escala. No simula prefabs, PhysX ni NavMesh.
"""
from pathlib import Path
import hashlib
import importlib.util
import itertools
import json
import os
import xml.etree.ElementTree as ET
from html import escape

ROOT=Path(__file__).resolve().parents[1]
OUT=Path(os.environ['LOCALAPPDATA'])/'Temp/opencode/RevisionCroquisFICCT'


def load(name,file):
    spec=importlib.util.spec_from_file_location(name,ROOT/'Tools'/file)
    module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module);return module


def main():
    original_hashes={p:hashlib.sha256(p.read_bytes()).hexdigest() for p in (ROOT/'Assets/Scenes').glob('*.unity')}
    plan=load('plano','Comprobar-Definitiva.py')
    geometry=load('colliders','Analizar-CandidatoFICCT.py')
    rows=plan.run_plan();walls=plan.validate_walls(rows);checks=0
    OUT.mkdir(parents=True,exist_ok=True)
    input_hashes={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (ROOT/'Croquis_Digitales_FICCT').glob('*') if p.is_file()}
    # Corroborar los elementos fuente del SVG, no solo las expectativas C#.
    for n in range(1,5):
        svg=ET.parse(ROOT/f'Croquis_Digitales_FICCT/0{n}_Piso_{n}.svg').getroot()
        text=' '.join(svg.itertext())
        expected=list(range(n*10+1,n*10+(8 if n<=2 else 9)))
        assert all(str(number) in text for number in expected);checks+=len(expected)
        assert ('SIN MAMPARA' in text)==(n==1);checks+=1
        if n==1:
            rects=[e for e in svg if e.tag.endswith('rect')]
            assert sum(e.get('x')=='246' and float(e.get('y','0'))>1156 for e in rects)==3;checks+=1
            assert sum(e.get('x')=='700' and float(e.get('y','0'))>1156 for e in rects)==5;checks+=1
    for case in range(8):
        rooms=[r for r in rows if r[0]=='ROOM' and int(r[1])==case]
        holes=[r for r in rows if r[0]=='HOLE' and int(r[1])==case]
        furniture=[r for r in rows if r[0]=='FURN' and int(r[1])==case]
        meta=next(r for r in rows if r[0]=='META' and int(r[1])==case)
        W,L,F,A,B,corr,S,H,G=map(float,meta[2:])
        def room(n,name):return next(r for r in rooms if int(r[2])==n and r[3]==name)
        def door(n,name):return next(r for r in holes if int(r[2])==n and r[3]==name and r[5]=='False')
        def fixtures(n,name):return [f for f in furniture if int(f[2])==n and f[3]==name]
        doc=room(0,'SalaDocentes');bank=next(f for f in furniture if f[4]=='BancoFrontalIzquierdoDocentes')
        assert abs(float(doc[8])-F*80/227)<.0001 and float(bank[8])+.3<float(doc[8])-G/2;checks+=1
        assert float(doc[6])<float(bank[6])<float(doc[7]);checks+=1
        assert len([f for f in furniture if f[2]=='0' and f[4].startswith('BancoEntrada_')])==4;checks+=1
        assert room(0,'GaleriaDescansoPB')[8:10]==room(0,'Caja')[8:10];checks+=1
        assert room(0,'MesasComer')[8]==room(0,'DescansoPosteriorIzquierdoPB')[9];checks+=1
        assert door(0,'AmbienteDesconocidoPB')[4]=='Este' and door(0,'BanosDocentes')[4]=='Oeste';checks+=2
        for n in range(1,5):
            assert door(n,'BanoHombres')[4]==door(n,'BanoMujeres')[4]=='Frente';checks+=2
            assert door(n,'AmbientePosteriorCerrado')[4]=='Oeste';checks+=1
            if n<=2:
                assert float(room(n,'EspacioCerradoDerecho')[6])>float(door(n,'BanoMujeres')[7])+float(door(n,'BanoMujeres')[9])/2;checks+=1
                fs=fixtures(n,'DescansoPosterior');assert sum(f[5]=='Mesa' for f in fs)==2 and sum(f[5]=='Banco' for f in fs)==3;checks+=2
                assert len([h for h in holes if h[2]==str(n) and h[3]=='DescansoPosterior' and h[5]=='True'])==2;checks+=1
        terraza=fixtures(1,'TerrazaFrontal')
        assert abs(float(room(1,'TerrazaFrontal')[8])-float(doc[8]))<.0001;checks+=1
        for f in terraza:
            if f[5]=='Pizarra':continue
            depth=.85 if f[5]=='Mesa' else .6
            assert float(f[8])-depth/2>=float(doc[8])+.255-.0001;checks+=1
        assert sum(f[5]=='Banco' for f in terraza)==7 and sum(f[5]=='Mesa' for f in terraza)==1 and sum(f[5]=='Pizarra' for f in terraza)==2;checks+=3
        assert sum(f[4].startswith('BancoIzquierdo') for f in terraza)==3;checks+=1
        assert sum(f[4].startswith('BancoDerecho') for f in terraza)==2;checks+=1
        assert door(1,'TerrazaFrontal')[13]=='True' and door(4,'SalonAuditorio')[13]=='True';checks+=2
        boxes=[];static=[]
        for c,n,(lo,hi,_) in walls:
            if c==case:
                static.append((n,geometry.box({'ruta':'Tabique'},tuple((lo[k]+hi[k])/2 for k in range(3)),tuple(hi[k]-lo[k] for k in range(3)),(0,0,0,1))))
        for f in furniture:
            n=int(f[2]);x,y,z,length=map(float,f[6:10]);height,depth=(.52,.6) if f[5]=='Banco' else (.84,.85) if f[5]=='Mesa' else (1.35,.18)
            cy=y+height/2 if f[5]!='Pizarra' else y
            lo=(x-length/2,cy-height/2,z-depth/2);hi=(x+length/2,cy+height/2,z+depth/2)
            assert lo[0]>=-W/2 and hi[0]<=W/2 and lo[2]>=0 and hi[2]<=L,(case,f);checks+=1
            for c,floor,(low,high,_) in walls:
                if c==case and floor==n:
                    assert min(min(hi[k],high[k])-max(lo[k],low[k]) for k in range(3))<=.001,('Mueble contra tabique',case,f,low,high)
            boxes.append((n,f[4],lo,hi))
            static.append((n,geometry.box({'ruta':f[4]},(x,cy,z),(length,height,depth),(0,0,0,1))))
        for (n,name,lo,hi),(m,other,low,high) in itertools.combinations(boxes,2):
            if n==m:assert min(min(hi[k],high[k])-max(lo[k],low[k]) for k in range(3))<=.001,('Muebles cruzados',case,name,other)
        # Todos los sanitarios y columnas compartidos por el generador REAL.
        # Se agregan tambien a los obstaculos del barrido de puertas.
        sinks=[r for r in rows if r[0]=='SINK' and int(r[1])==case]
        pillars=[r for r in rows if r[0]=='PILLAR' and int(r[1])==case]
        assert len(sinks)==25;checks+=1
        for n in range(5):
            for col in pillars:
                x,y,z,size=map(float,col[2:]);static.append((n,geometry.box({'ruta':'ColumnaModular'},(x,y,z),(size,H,size),(0,0,0,1))))
        for r in rooms:
            if r[4]!='Bano':continue
            n=int(r[2]);x0,x1,z0,z1=map(float,r[6:10]);previous=None
            group=[s for s in sinks if s[2:4]==r[2:4]]
            assert len(group)==(1 if n==0 else 3);checks+=1
            for i in range(3):
                static.append((n,geometry.box({'ruta':'Inodoro'},(x0+1+i*1.5,.35,z1-1),(.5,.7,.7),(0,0,0,1))))
            for sink in group:
                x,y,z,sx,sy,sz=map(float,sink[4:]);obj=geometry.box({'ruta':'Lavamanos'},(x,y,z),(sx,sy,sz),(0,0,0,1))
                assert x0+G/2<=x-sx/2<x+sx/2<=x1-G/2 and z0+G/2<=z-sz/2<z+sz/2<=z1-G/2;checks+=1
                if previous is not None:assert z-previous>=1.1-.0001;checks+=1
                previous=z
                for floor,other in static:
                    if floor==n:
                        assert obj.penetration(other)<=.001,('Sanitario contra objeto',case,n,r[3],other.path)
                        if other.path=='ColumnaModular':
                            gap=max(max(other.low[k]-obj.high[k],obj.low[k]-other.high[k]) for k in (0,2))
                            assert gap>=.05-.0001,('Holgura sanitaria',case,n,r[3],gap)
                        checks+=1
                static.append((n,obj))
        # Hojas con espesores, pivotes y rotaciones del generador actual. No
        # reduce puertas a una linea ni supone la escala de un cubo igual a 1.
        for h in holes:
            if h[5]=='True':continue
            n=int(h[2]);name=h[3];xx,zz,width=map(float,h[7:10]);root=(xx,0,zz)
            q=geometry.yaw({'Oeste':90,'Este':-90,'Frente':0,'Fondo':180}[h[4]])
            glass=h[12]=='True';four=h[13]=='True';count=4 if four else 2 if width>2 else 1
            leaf_width=(corr-.52)/4 if four else (width-.2)/count
            if four:
                extreme=.16+2*leaf_width;hinges=(-extreme,-.12,.12,extreme)
            else:hinges=(-width/2+.1,width/2-.1)
            frames=[]
            def at(local,size,label):return geometry.box({'ruta':label},geometry.add(root,geometry.rotate(q,local)),size,q)
            for sign in (-1,1):
                frames.append(at((sign*(width/2-(.03 if four else .025)),H/2 if four else 1.125,0),(.06,H,.09) if four else (.05,2.25,.1),'Jamba'))
            if four:frames.append(at((0,H/2,0),(.16,H,.1),'Montante central'))
            for i in range(count):
                left=i%2==0 if four else (i==0 if glass else not(name=='BanoMujeres' and n>=3))
                sign=1 if left else -1
                hinge=hinges[i] if four else hinges[0 if left else 1]
                pivot=(hinge,.02,0 if glass else -G/2-.065)
                angle=(90 if left else -90) if four else (-90 if left else 90) if glass else (180 if left else -180)
                for fraction in ((0,) if h[6]=='True' else (0,1/6,2/6,3/6,4/6,5/6,1)):
                    rotation=geometry.yaw(angle*fraction)
                    center=geometry.add(root,geometry.rotate(q,geometry.add(pivot,geometry.rotate(rotation,(sign*leaf_width/2,1.1,0)))))
                    leaf=geometry.box({'ruta':name},center,(leaf_width,2.2,.06 if glass else .055),geometry.qmul(q,rotation))
                    for floor,other in static+[(n,frame) for frame in frames]:
                        if floor==n:assert leaf.penetration(other)<=.001,('Hoja contra objeto',case,n,name,i,fraction,other.path,leaf.penetration(other))
                    checks+=1
        if case==0:
            for n in range(5):
                parts=[f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W+10} {L+14}"><rect width="100%" height="100%" fill="white"/>',
                       f'<text x="1" y="2" font-size="1">P{n}: plano C# derivado — NO captura Unity / NO a escala real</text>',
                       f'<text x="1" y="4" font-size=".8">PLAZA izquierda | FONDO arriba | PARQUEO derecha</text>']
                for r in rooms:
                    if int(r[2])!=n:continue
                    x0,x1,z0,z1=map(float,r[6:10]);xx=x0+W/2+5;yy=L-z1+6
                    parts.append(f'<rect x="{xx}" y="{yy}" width="{x1-x0}" height="{z1-z0}" fill="#e1eef2" stroke="#263746" stroke-width=".1"/>')
                    parts.append(f'<text x="{xx+.3}" y="{yy+1}" font-size=".65">{escape(r[3])}</text>')
                for h in holes:
                    if int(h[2])!=n:continue
                    x,z,width=map(float,h[7:10]);xx=x+W/2+5;yy=L-z+6;dx,dz=(0,width/2) if h[4] in ('Este','Oeste') else (width/2,0)
                    color='#c82135' if h[5]=='True' else '#f3912d' if h[12]=='True' else '#9223c4'
                    parts.append(f'<line x1="{xx-dx}" y1="{yy-dz}" x2="{xx+dx}" y2="{yy+dz}" stroke="{color}" stroke-width=".22"/>')
                for f in furniture:
                    if int(f[2])!=n:continue
                    x,_,z,length=map(float,f[6:10]);depth=.18 if f[5]=='Pizarra' else .6 if f[5]=='Banco' else .85
                    parts.append(f'<rect x="{x-length/2+W/2+5}" y="{L-z+6-depth/2}" width="{length}" height="{depth}" fill="'+('#178e65' if f[5]=='Pizarra' else '#d5ba87')+'"/>')
                parts.append('</svg>');(OUT/f'P{n}_PlanoGenerado.svg').write_text('\n'.join(parts),encoding='utf-8')
    (OUT/'ResultadoCroquis.json').write_text(json.dumps({'aserciones':checks,'fuentes_sha256':input_hashes,'nota':'No ejecuta Unity/PhysX ni equivale a revisar fotos reales.'},indent=2),encoding='utf-8')
    assert all(hashlib.sha256(p.read_bytes()).hexdigest()==h for p,h in original_hashes.items())
    print(f'Croquis: {checks} aserciones; 8 configuraciones; mobiliario sin cruces entre si ni con tabiques modelados.')
    print('Plantas SVG de revision externa:',OUT)
    print('Pendientes: colliders/prefabs reales, PhysX, NavMesh, revision visual y movimiento en Unity.')


if __name__=='__main__':main()
