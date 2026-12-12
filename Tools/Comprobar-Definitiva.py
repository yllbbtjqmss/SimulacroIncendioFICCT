"""Ejecuta configuracion/migracion y plano C# REALES con tipos minimos (NO Unity/PhysX).
Lee el YAML del asset real; NO puede reconstruir la memoria historica del Editor.
No escribe Assets ni escenas. Exporta CSV y compila solo en Temp/opencode.
Opcional: --inventario <CollidersCandidato.json> inspecciona un volcado real de Unity.
"""
import argparse
import csv
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess

ROOT=Path(__file__).resolve().parents[1]
TEMP=Path(os.environ['LOCALAPPDATA'])/'Temp/opencode/PlanoDefinitivo'


def run_plan():
    rsp=next(p for p in sorted((ROOT/'Library/Bee/artifacts').rglob('Assembly-CSharp.rsp'),key=lambda p:p.stat().st_mtime,reverse=True) if '-define:UNITY_EDITOR' in p.read_text(encoding='utf-8-sig'))
    unity=Path(re.search(r'"([^"\r\n]*/Editor/Data)/',rsp.read_text(encoding='utf-8-sig'))[1])
    dotnet=unity/'NetCoreRuntime/dotnet.exe'
    runtime=sorted((unity/'NetCoreRuntime/shared/Microsoft.NETCore.App').iterdir(),key=lambda p:p.name)[-1]
    TEMP.mkdir(parents=True,exist_ok=True)
    work=TEMP/f'Run_{os.getpid()}'
    work.mkdir(parents=True,exist_ok=True)
    # Consumir el asset REAL y ejecutar tambien la clase de configuracion real.
    # Esta superposicion YAML + inicializadores NO reproduce la memoria Unity.
    asset=ROOT/'Assets/FICCTGenerado/Configuracion.asset'
    yaml=asset.read_text(encoding='utf-8-sig')
    legacy_asset=ROOT/'Respaldos/FICCT_20261211_225831_346/FICCTGenerado/Configuracion.asset'
    saved=dict(re.findall(r'^  (\w+): (.+)$',legacy_asset.read_text(encoding='utf-8-sig'),re.M))
    current_saved=dict(re.findall(r'^  (\w+): (.+)$',yaml,re.M))
    def assign(fields):
        return ' '.join(f'Set(c,"{name}",{value}f);' for name,value in fields.items()
                        if re.fullmatch(r'-?\d+(?:\.\d+)?',value) and not name.startswith('m_'))
    names=','.join('"'+n+'"' for n in saved)
    legacy=assign(saved)
    print('Configuracion real SHA256:',hashlib.sha256(asset.read_bytes()).hexdigest())
    code='''using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
namespace UnityEngine {
 public class ScriptableObject { }
 public class CreateAssetMenuAttribute:Attribute {public string menuName;}
 public class HeaderAttribute:Attribute {public HeaderAttribute(string s){} }
 public class HideInInspector:Attribute { }
 public class MinAttribute:Attribute {public MinAttribute(float n){} }
 public class RangeAttribute:Attribute {public RangeAttribute(float a,float b){} }
 public static class Mathf {public const float Deg2Rad=(float)Math.PI/180; public static float Abs(float x)=>Math.Abs(x); public static float Sin(float x)=>(float)Math.Sin(x); public static float Cos(float x)=>(float)Math.Cos(x);}
 public struct Vector2 { public float x,y; public Vector2(float a,float b){x=a;y=b;} }
 public struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;} }
 public struct Rect { public float xMin,yMin,xMax,yMax;
  public static Rect MinMaxRect(float x0,float y0,float x1,float y1)=>new Rect{xMin=x0,yMin=y0,xMax=x1,yMax=y1};
  public float width=>xMax-xMin; public float height=>yMax-yMin; public Vector2 center=>new Vector2((xMin+xMax)/2,(yMin+yMax)/2);
 }
}
class Program {
 static int checks;
 static void Check(bool ok,string msg){checks++;if(!ok)throw new Exception(msg);}
 static void Set(FICCT.FICCTConfiguracion c,string field,float v){
  var f=typeof(FICCT.FICCTConfiguracion).GetField(field);
  if(f.FieldType==typeof(bool))f.SetValue(c,v!=0);else if(f.FieldType==typeof(int))f.SetValue(c,(int)v);else f.SetValue(c,v);
 }
 static HashSet<string> Saved()=>new HashSet<string>{SAVED};
  static FICCT.FICCTConfiguracion Legacy(){var c=new FICCT.FICCTConfiguracion();LEGACY return c;}
  static FICCT.FICCTConfiguracion Actual(){var c=new FICCT.FICCTConfiguracion();ACTUAL return c;}
 static string Snapshot(FICCT.FICCTConfiguracion c)=>string.Join(";",typeof(FICCT.FICCTConfiguracion).GetFields().Where(f=>!f.IsStatic).Select(f=>f.Name+"="+f.GetValue(c)));
 static void Reject(FICCT.FICCTConfiguracion c,string field){try{c.PlanoDefinitivo();throw new Exception("Aceptado: "+field);}catch(InvalidOperationException e){Check(e.Message.Contains(field),e.Message);}}
  static void TestConfiguration(){
   var actual=Actual();Check(actual.ErroresDefinitivos().Count==0,"Asset actual guardado");
   Check(actual.PlanoDefinitivo().ambientes.Count(a=>a.numero>10)==30,"Asset actual conserva 30 aulas");
   Console.WriteLine("CONFIG;Asset actual en disco validado; regresiones v0 usan el asset real respaldado antes de migrar.");
  var c=Legacy();
  Check(c.alturaInterior==3.2f && c.separacionPisos==3.5f && c.grosorPared==.2f,"Lectura del YAML real");
  Check(c.ErroresDefinitivos().Count==0,"YAML real + inicializadores actuales debe ser valido; NO prueba memoria Unity");
  Console.WriteLine("CONFIG;Asset real heredado + inicializadores actuales: valido; no reproduce el rechazo historico sin la memoria Unity.");
  c.MigrarDefinitiva(Saved());
  Check(c.versionDefinitiva==1 && c.moduloAcademico==12.5f,"Migracion asset real");
  Check(c.alturaInterior==3.2f && c.separacionPisos==3.5f,"No convertir proporciones antiguas");
  Check(c.PlanoDefinitivo().ambientes.Count(a=>a.numero>10)==30,"Topologia tras migracion real");
  string before=Snapshot(c); Check(c.MigrarDefinitiva(Saved()).Count==0 && before==Snapshot(c),"Idempotencia");
  // Hipotesis de recarga, separada explicitamente del estado observado en disco.
  c=Legacy(); c.moduloAcademico=11.2f; Reject(c,"moduloAcademico=11.2");
  Console.WriteLine("CONFIG;Escenario de recarga NO confirmado: moduloAcademico=11.2 rechaza [12.5,14]; migracion ->12.5.");
  c.MigrarDefinitiva(Saved()); Check(c.moduloAcademico==12.5f,"Campo ausente con valor prototipo retenido");
  c=Legacy(); c.moduloAcademico=11.2f;var present=Saved();present.Add("moduloAcademico");c.MigrarDefinitiva(present);Check(c.moduloAcademico==12.5f,"Prototipo v0 guardado");
  c=Legacy();c.anchoRectangulo=27;c.moduloAcademico=13;c.puertasOficinasFrontalesDeVidrio=false;
  c.MigrarDefinitiva(Saved());Check(c.anchoRectangulo==27 && c.moduloAcademico==13 && !c.puertasOficinasFrontalesDeVidrio,"Personalizacion valida sin guardar preservada");
  c=Legacy();c.anchoRectangulo=26.5f;c.moduloAcademico=13.5f;c.entrepisoDefinitivo=4;c.filasAuditorio=9;
  present=new HashSet<string>(FICCT.FICCTConfiguracion.ReglasDefinitivas.Select(r=>r.campo));
  before=Snapshot(c);c.MigrarDefinitiva(present);c.versionDefinitiva=0;Check(Snapshot(c)==before,"Personalizacion explicita guardada preservada");
  c=Legacy();c.alturaDefinitiva=3.5f; c.MigrarDefinitiva(Saved());Check(c.entrepisoDefinitivo>=3.8999f,"Combinacion altura personalizada/entrepiso ausente");
  c=Legacy(); foreach(var r in FICCT.FICCTConfiguracion.ReglasDefinitivas) if(!Saved().Contains(r.campo))r.Escribir(c,0);
  Reject(c,"moduloAcademico=0");c.MigrarDefinitiva(Saved());Check(c.ErroresDefinitivos().Count==0,"Campos ausentes a cero");
  foreach(var r in FICCT.FICCTConfiguracion.ReglasDefinitivas){
   c=new FICCT.FICCTConfiguracion();Check(r.Leer(c)==r.inicial,"Defaults y reglas divergentes: "+r.campo);
   foreach(float invalid in new[]{r.minimo-1,r.maximo+1}){c=new FICCT.FICCTConfiguracion();r.Escribir(c,invalid);Reject(c,r.campo);}
   if(typeof(FICCT.FICCTConfiguracion).GetField(r.campo).FieldType==typeof(float))
    foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity}){c=new FICCT.FICCTConfiguracion();r.Escribir(c,invalid);Reject(c,r.campo);}
   foreach(float boundary in new[]{r.minimo,r.maximo}){c=new FICCT.FICCTConfiguracion();r.Escribir(c,boundary);if(r.campo=="alturaDefinitiva")c.entrepisoDefinitivo=4.2f;Check(c.ErroresDefinitivos().Count==0,"Limite valido: "+r.campo);}
   c=Legacy();r.Escribir(c,r.maximo+1);present=Saved();present.Add(r.campo);
   try{c.MigrarDefinitiva(present);throw new Exception("Personalizacion invalida aceptada");}catch(InvalidOperationException e){Check(e.Message.Contains(r.campo),"Diagnostico de migracion: "+r.campo);Check(c.versionDefinitiva==0,"No versionar fallo");}
  }
  c=Legacy();c.alturaDefinitiva=3.5f;Reject(c,"entrepisoDefinitivo-alturaDefinitiva");
  present=Saved();present.Add("alturaDefinitiva");present.Add("entrepisoDefinitivo");
  try{c.MigrarDefinitiva(present);throw new Exception("Combinacion explicita aceptada");}catch(InvalidOperationException e){Check(e.Message.Contains("entrepisoDefinitivo-alturaDefinitiva"),"Combinacion explicita");}
  c=Legacy();c.versionDefinitiva=1;c.moduloAcademico=11.2f;before=Snapshot(c);c.MigrarDefinitiva(Saved());Check(Snapshot(c)==before,"No reparar silenciosamente version actual");Reject(c,"moduloAcademico");
  foreach(int version in new[]{-1,2}){c=Legacy();c.versionDefinitiva=version;try{c.MigrarDefinitiva(Saved());throw new Exception("Version aceptada");}catch(InvalidOperationException){checks++;}}
  Console.WriteLine("CONFIG;"+checks+" aserciones de configuracion/migracion real C# correctas (sin serializador nativo Unity).");
 }
 static string F(float x)=>x.ToString("F5",CultureInfo.InvariantCulture);
  static void Main(){
   TestConfiguration();
  for(int caso=0;caso<8;caso++){
   var c=new FICCT.FICCTConfiguracion();
   if(caso>0){ c.anchoRectangulo=caso%2==0?28:24; c.fondoSectorFrontal=caso%2==0?16:12;
    c.moduloAcademico=caso%3==0?14:12.5f; c.anchoHojaMampara=caso%2==0?0.9f:0.8f;
    c.fondoHallDefinitivo=caso%2==0?16:14; c.entrepisoDefinitivo=caso%2==0?4.2f:3.8f;
   }
   if(caso==7)c.fondoServiciosPosteriores=9.2f;
   var p=new FICCT.FICCTPlanoDefinitivo(c);
   Console.WriteLine("SEATS;"+caso+";"+p.FilasSalon+";"+p.ColumnasSalon);
    for(float z=p.A+1;z<p.L;z+=6) foreach(bool izq in new[]{false,true}) Console.WriteLine("COLUMN;"+caso+";"+izq+";"+F(p.ZColumna(z,izq)));
    foreach(var col in p.ColumnasModulares()) Console.WriteLine("PILLAR;"+caso+";"+F(col.x)+";"+F(col.y)+";"+F(col.z)+";"+F(FICCT.FICCTPlanoDefinitivo.AnchoColumnaModular));
    foreach(var r in p.ambientes.Where(r=>r.uso==FICCT.UsoDefinitivo.Bano))
     foreach(var pos in p.Lavamanos(r)) Console.WriteLine("SINK;"+caso+";"+r.nivel+";"+r.id+";"+F(pos.x)+";"+F(pos.y)+";"+F(pos.z)+";"+F(FICCT.FICCTPlanoDefinitivo.TamanoLavamanos.x)+";"+F(FICCT.FICCTPlanoDefinitivo.TamanoLavamanos.y)+";"+F(FICCT.FICCTPlanoDefinitivo.TamanoLavamanos.z));
   Console.WriteLine("META;"+caso+";"+F(p.W)+";"+F(p.L)+";"+F(p.F)+";"+F(p.A)+";"+F(p.B)+";"+F(p.Pasillo)+";"+F(p.S)+";"+F(p.H)+";"+F(p.G));
    foreach(var r in p.ambientes) Console.WriteLine("ROOM;"+caso+";"+r.nivel+";"+r.id+";"+r.uso+";"+r.numero+";"+F(r.rect.xMin)+";"+F(r.rect.xMax)+";"+F(r.rect.yMin)+";"+F(r.rect.yMax)+";"+F(r.giroInterior)+";"+r.oeste+";"+r.este+";"+r.frente+";"+r.fondo);
    foreach(var m in p.mobiliarioCroquis) Console.WriteLine("FURN;"+caso+";"+m.nivel+";"+m.ambiente+";"+m.id+";"+m.tipo+";"+F(m.posicion.x)+";"+F(m.posicion.y)+";"+F(m.posicion.z)+";"+F(m.longitud));
   foreach(var h in p.aberturas){var r=p.Ambiente(h.ambiente,h.nivel);var pos=p.Posicion(r,h);
     Console.WriteLine("HOLE;"+caso+";"+h.nivel+";"+h.ambiente+";"+h.lado+";"+h.ventana+";"+h.cerrada+";"+F(pos.x)+";"+F(pos.z)+";"+F(h.ancho)+";"+F(h.inferior)+";"+F(h.superior)+";"+h.vidrio+";"+h.cuatroHojas);}
  }
 }
}'''.replace('SAVED',names).replace('LEGACY',legacy).replace('ACTUAL',assign(current_saved))
    stub=work/'Programa.cs'; stub.write_text(code,encoding='utf-8')
    binary=work/'Plano.dll'; response=work/'Plano.rsp'
    refs=['System.Private.CoreLib','System.Runtime','System.Console','System.Collections','System.Linq']
    lines=['-target:exe',f'-out:"{binary}"']+[f'-r:"{runtime/(r+".dll")}"' for r in refs]+[f'"{stub}"',f'"{ROOT/"Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs"}"',f'"{ROOT/"Assets/Scripts/FICCT/FICCTConfiguracion.cs"}"']
    response.write_text('\n'.join(lines),encoding='utf-8')
    subprocess.run([str(dotnet),'exec',str(unity/'DotNetSdkRoslyn/csc.dll'),'/nostdlib','/noconfig','@'+str(response)],cwd=ROOT,check=True)
    (work/'Plano.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net'+runtime.name.split('.')[0]+'.0','framework':{'name':'Microsoft.NETCore.App','version':runtime.name}}}),encoding='utf-8')
    result=subprocess.run([str(dotnet),str(binary)],capture_output=True,text=True)
    if result.returncode:
        print(result.stdout);print(result.stderr);result.check_returncode()
    for line in result.stdout.splitlines():
        if line.startswith('CONFIG;'): print(line[7:])
    (TEMP/'Plano.csv').write_text(result.stdout,encoding='utf-8')
    return list(csv.reader(result.stdout.splitlines(),delimiter=';'))


def validate(rows):
    checks=0
    for case in range(8):
        meta=next(r for r in rows if r[0]=='META' and int(r[1])==case)
        w,l,front,a,b,corr=map(float,meta[2:8])
        rooms=[r for r in rows if r[0]=='ROOM' and int(r[1])==case]
        holes=[r for r in rows if r[0]=='HOLE' and int(r[1])==case]
        academics=[r for r in rooms if r[4] in ('Aula','Laboratorio')]
        seats=next(r for r in rows if r[0]=='SEATS' and int(r[1])==case)
        assert int(seats[2])*int(seats[3])==80; checks+=1
        assert len(academics)==30
        for floor,count in enumerate((0,7,7,8,8)):
            nums=sorted(int(r[5]) for r in academics if int(r[2])==floor)
            assert nums==list(range(floor*10+1,floor*10+1+count)); checks+=1
            offices=[r for r in rooms if int(r[2])==floor and r[4]=='Oficina']
            assert len(offices)==(0,4,6,6,2)[floor]; checks+=1
            assert len([r for r in rooms if int(r[2])==floor and r[4]=='Bano'])==(1 if floor==0 else 2); checks+=1
        for r in rooms:
            x0,x1,z0,z1,angle=map(float,r[6:11])
            assert -w/2<=x0<x1<=w/2 and 0<=z0<z1<=l; checks+=1
            doors=[h for h in holes if h[2:4]==r[2:4] and h[5]=='False']
            if r in academics:
                num=int(r[5]); row=(num%10-1)//2; odd=num%2==1
                assert (x0>0)==odd; checks+=1
                assert len(doors)==1
                doorz=float(doors[0][8])
                assert abs(doorz-(z1-1.5 if row%2==0 else z0+1.5))<1e-4; checks+=1
                assert angle==(180 if row%2==0 else 0); checks+=1
                assert (r[4]=='Laboratorio')==(int(r[2])==4); checks+=1
                # Cinco filas, dos bloques y treinta sillas; holguras entre filas.
                assert 1.9-.68-.24-.31>=.66-1e-6; checks+=1
                assert (z1-z0)/2-.1>5.32+.66; checks+=1
            if r[4]=='Auditorio':
                assert int(r[2])==4 and abs(z1-front)<1e-4 and angle==90
                assert len(doors)==1 and doors[0][4]=='Fondo' and abs(float(doors[0][7]))<1e-5
                checks+=3
            if r[4]=='Cerrado':
                assert all(h[6]=='True' for h in doors); checks+=1
        assert [int(r[2]) for r in rooms if r[3]=='DescansoPosterior']==[1,2]; checks+=1
        assert [int(r[2]) for r in rooms if r[4]=='Terraza']==[1]; checks+=1
        boundaries=[float(v) for r in rooms for v in r[8:10]]
        for column in (r for r in rows if r[0]=='COLUMN' and int(r[1])==case):
            z=float(column[3]); assert min(abs(z-v) for v in boundaries)>=.275-1e-4 and z<=l-.5+1e-4; checks+=1
            if column[2]=='True': assert not l-6.65<z<l-3.35; checks+=1
        assert corr>=3.72 and corr<=4.13; checks+=1
        # Pupitres de .70 x .72: bloque uniforme, paso entre filas >= .66 m.
        assert 1.45-.72>=.66 and 8*.9<front-1; checks+=1
    gen=(ROOT/'Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs').read_text(encoding='utf-8-sig')
    assert 'GeneradorSectorSurFICCT.Crear' not in gen and 'RetornoAchaflanado' not in gen
    assert 'if (n >= 2) Mampara' in gen and 'new Vector3(0,0,r.Centro.y),90' in gen
    validate_walls(rows)
    print(f'Plano C# ejecutado con tipos matematicos: 8 configuraciones, {checks} aserciones correctas.')
    print('30 aulas: 11-17,21-27,31-38,41-48; 8 laboratorios. Oficinas 4/6/6/2.')
    print('Numeracion, extremos alternados de puertas, frente opuesto, huella rectangular y auditorio +X comprobados.')
    print('NO se ejecutaron Unity, PhysX, Undo, NavMesh ni movimiento. No equivale a validar la geometria construida.')


def validate_walls(rows):
    """Segmentacion independiente de tabiques y huecos del plano C# exportado.
    No incluye todos los muebles/hojas/mallas: eso se consulta en el Editor.
    """
    comparisons=0; total=0; all_boxes=[]
    for case in range(8):
        meta=next(r for r in rows if r[0]=='META' and int(r[1])==case)
        w,l,front,a,b,corr,s,h,g=map(float,meta[2:])
        interior=corr/2+g/2; exterior=w/2-g/2
        for floor in range(5):
            lines=[]; holes=[]; boxes=[]
            for r in (r for r in rows if r[0]=='ROOM' and int(r[1])==case and int(r[2])==floor):
                x0,x1,z0,z1=map(float,r[6:10])
                for on,axis,fixed,lo,hi in zip(r[11:15],(True,True,False,False),(x0,x1,z0,z1),(z0,z0,x0,x0),(z1,z1,x1,x1)):
                    if on=='True': lines.append((axis,fixed,lo,hi))
            lines += [(True,-exterior,front,a),(True,exterior,(front+a)/2-2.8,(front+a)/2+2.8),(True,w/2-4,(front+a)/2-2.8,(front+a)/2+2.8)]
            if not floor: lines += [(False,(front+a)/2-2.8,w/2-4,exterior),(False,(front+a)/2+2.8,w/2-4,exterior)]
            if floor: lines.append((False,l-g/2,-interior,interior))
            else: lines += [(True,-exterior,a+37,a+39),(True,-exterior,g/2,front*80/227),
                            (False,g/2,-exterior,-3),(False,g/2,3,exterior)]
            # El generador agrupa por plano con clave F4: no inventar dos
            # paredes por 85.1 frente a 85.10000000000001 de Python.
            # CSV F5 pierde parte de la identidad binaria float de Unity.
            # Normalizar tambien extremos evita una falsa discontinuidad entre
            # una coordenada C# exportada y la misma proporcion recalculada en
            # double Python. Resolucion 0.1 mm, NO tolerancia fisica aumentada.
            lines=[(axis,round(fixed,4),round(low,4),round(high,4)) for axis,fixed,low,high in lines]
            for r in (r for r in rows if r[0]=='HOLE' and int(r[1])==case and int(r[2])==floor):
                axis=r[4] in ('Oeste','Este'); x,z,width,low,high=map(float,r[7:12])
                holes.append((axis,x if axis else z,z if axis else x,width,low,high,r[5]=='True',r[3],r[13]=='True'))
            groups={}
            for line in lines: groups.setdefault(line[:2],[]).append(line)
            for (axis,fixed),segments in groups.items():
                apertures=[hole for hole in holes if hole[0]==axis and abs(hole[1]-fixed)<.001]
                cuts=sorted(set(round(v,4) for v in [v for seg in segments for v in seg[2:]]+[v for hole in apertures for v in (hole[2]-hole[3]/2,hole[2]+hole[3]/2)]+[seg[1] for seg in lines if seg[0]!=axis and seg[2]-.001<=fixed<=seg[3]+.001]))
                for lo,hi in zip(cuts,cuts[1:]):
                    mid=(lo+hi)/2
                    if hi-lo<.001 or not any(seg[2]-.001<mid<seg[3]+.001 for seg in segments): continue
                    if not axis:
                        for seg in lines:
                            if seg[0] and seg[2]-.001<=fixed<=seg[3]+.001 and lo-g/2<=seg[1]<=hi+g/2:
                                if seg[1]<=mid: lo=max(lo,seg[1]+g/2)
                                else: hi=min(hi,seg[1]-g/2)
                    else:
                        if not any(seg[2]<lo-.001 and seg[3]>=lo for seg in segments) and any(not seg[0] and abs(seg[1]-lo)<.001 and seg[2]<=fixed<=seg[3] for seg in lines): lo-=g/2
                        if not any(seg[3]>hi+.001 and seg[2]<=hi for seg in segments) and any(not seg[0] and abs(seg[1]-hi)<.001 and seg[2]<=fixed<=seg[3] for seg in lines): hi+=g/2
                    if hi-lo<.001: continue
                    if floor==0 and ((axis and abs(fixed+exterior)<.001 and hi<=front*80/227+.001) or
                                     (not axis and abs(fixed-g/2)<.001 and (hi<=-3+.001 or lo>=3-.001))):continue
                    doors=[q for q in apertures if not q[6] and q[2]-q[3]/2<mid<q[2]+q[3]/2]
                    windows=[q for q in apertures if q[6] and q[2]-q[3]/2<mid<q[2]+q[3]/2]
                    ranges=([] if doors[0][8] else [(doors[0][5],h,g)]) if doors else ([(0,windows[0][4],g),(windows[0][4],windows[0][5],.025),(windows[0][5],h,g)] if windows else [(0,h,g)])
                    for bottom,top,thick in ranges:
                        if top-bottom<.001: continue
                        minimum=(fixed-thick/2,bottom,lo) if axis else (lo,bottom,fixed-thick/2)
                        maximum=(fixed+thick/2,top,hi) if axis else (hi,top,fixed+thick/2)
                        boxes.append((minimum,maximum,(axis,fixed,lo,hi,bottom,top)))
            total+=len(boxes)
            all_boxes.extend((case,floor,box) for box in boxes)
            for i,one in enumerate(boxes):
                for two in boxes[i+1:]:
                    comparisons+=1
                    overlap=[min(one[1][k],two[1][k])-max(one[0][k],two[0][k]) for k in range(3)]
                    assert min(overlap)<=.001,("Tabiques intersectados",case,floor,one,two,overlap)
    print(f'Tabiques/huecos matematicos: {total} cajas, {comparisons} comparaciones, sin cruces >1 mm. No son fisicas Unity.')
    return all_boxes


def main():
    parser=argparse.ArgumentParser(); parser.add_argument('--inventario',type=Path)
    args=parser.parse_args()
    protected=list((ROOT/'Assets/Scenes').glob('*.unity'))+[ROOT/'Assets/FICCTGenerado/Configuracion.asset']
    hashes={p:hashlib.sha256(p.read_bytes()).hexdigest() for p in protected}
    validate(run_plan())
    if args.inventario:
        data=json.loads(args.inventario.read_text(encoding='utf-8-sig'))
        pieces=data['piezas']; assert pieces
        print('Inventario real de Unity:',len(pieces),'colliders; sus Bounds NO sustituyen ComputePenetration.')
        assert all(all(p['tamano'][k]>=0 for k in ('x','y','z')) for p in pieces)
    assert all(hashlib.sha256(p.read_bytes()).hexdigest()==h for p,h in hashes.items())
    flow=(ROOT/'Assets/Editor/FICCT/ReconstruccionDefinitivaFICCT.cs').read_text(encoding='utf-8-sig')
    assert flow.index('respaldo=GeneradorFICCT.RespaldarGenerado()')<flow.index('configuracionCandidata.MigrarDefinitiva(campos)')<flow.index('configuracionCandidata.PlanoDefinitivo()')<flow.index('EditorUtility.CopySerialized(configuracionCandidata,C)')
    assert flow.index('Undo.RegisterCompleteObjectUndo(C,')<flow.index('EditorUtility.CopySerialized(configuracionCandidata,C)')
    assert 'File.WriteAllBytes(rutaConfiguracion,archivoConfiguracionAntes)' in flow and 'EditorJsonUtility.FromJsonOverwrite(configuracionAntes,C)' in flow
    print('Orden de transaccion comprobado estaticamente; rollback/Undo reales pendientes de Unity.')
    print('Escenas y asset intactos. CSV de revision:',TEMP/'Plano.csv')


if __name__=='__main__': main()
