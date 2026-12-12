using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unity.AI.Navigation;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    // Cirugia sobre objetos existentes: no regenerar niveles ni sistemas.
    internal static class CorreccionEntradaTerrazaFICCT
    {
        internal sealed class Cambio
        {
            public readonly Dictionary<Object,string> protegidos=new Dictionary<Object,string>();
            public float frente,anterior,posterior;
            public int paredes,muebles;
            public void Verificar()
            {
                foreach(var par in protegidos)
                    if(par.Key==null || EditorJsonUtility.ToJson(par.Key)!=par.Value)
                        throw new InvalidOperationException("Cambio fuera del alcance autorizado: "+par.Key);
            }
        }
        static bool Cerca(float a,float b) => Mathf.Abs(a-b)<0.001f;
        static void Registrar(Object o,bool undo) { if(undo) Undo.RecordObject(o,"Entrada abierta y terraza P1"); }

        internal static void AjustarBarandas(Transform terraza,float frente,bool undo)
        {
            var grupos=terraza.Cast<Transform>().Where(t=>t.name=="Baranda").ToArray();
            if(grupos.Length!=3) throw new InvalidOperationException("Se requieren las tres barandas existentes de la terraza.");
            foreach(var grupo in grupos)
            {
                var barrera=grupo.Find("BarreraBaranda");
                if(barrera==null) throw new InvalidOperationException("Falta collider de baranda.");
                bool frontal=Mathf.Abs(barrera.localPosition.x)<0.001f;
                float a=frontal?barrera.localPosition.z:barrera.localPosition.z-barrera.localScale.z/2;
                float b=frontal?a:barrera.localPosition.z+barrera.localScale.z/2;
                float nuevo=frente+(frontal?0.15f:0.19f);
                if(Cerca(a,nuevo)) continue;
                if(!frontal && b<=nuevo) throw new InvalidOperationException("Baranda lateral degenerada.");
                float factor=frontal?1:(b-nuevo)/(b-a);
                foreach(Transform pieza in grupo)
                {
                    Registrar(pieza,undo);
                    var pos=pieza.localPosition;
                    pos.z=frontal?pos.z+nuevo-a:nuevo+(pos.z-a)*factor;
                    pieza.localPosition=pos;
                    var escala=pieza.localScale;
                    if(!frontal && pieza.name=="BarreraBaranda") escala.z*=factor;
                    if(!frontal && (pieza.name=="BarraHorizontal" || pieza.name=="PasamanosMadera")) escala.z*=factor;
                    pieza.localScale=escala;
                }
            }
        }

        internal static Cambio Aplicar(Transform raiz,bool undo,string salida)
        {
            Physics.SyncTransforms();
            if(raiz.position.sqrMagnitude>0.000001f || Quaternion.Angle(raiz.rotation,Quaternion.identity)>0.01f || Vector3.Distance(raiz.lossyScale,Vector3.one)>0.001f)
                throw new InvalidOperationException("Se requiere la raiz sin giro/escala global; no se desplazara la facultad.");
            var edificio=raiz.Find("Edificio");
            var marca=edificio!=null?edificio.GetComponent<FICCTEdificioDefinitivo>():null;
            if(marca==null || marca.version!=2) throw new InvalidOperationException("La correccion requiere la arquitectura definitiva v2 existente.");
            var p=marca.configuracion.PlanoDefinitivo();
            var pb=edificio.Find("PlantaBaja"); var p1=edificio.Find("Piso_1");
            var paredes=pb.Find("ParedesCompartidas");
            var docentes=pb.Find("SalaDocentes").GetComponent<FICCTAmbienteDefinitivo>();
            // Medir el muro REAL; no deducir el corte de una distancia nueva.
            var frenteDocente=paredes.GetComponentsInChildren<BoxCollider>().Where(c=>Cerca(c.bounds.center.z,docentes.planta.yMin) &&
                c.bounds.size.x>docentes.planta.width-0.5f && c.bounds.center.x< -3 && c.bounds.size.z<0.3f).ToArray();
            if(frenteDocente.Length!=1) throw new InvalidOperationException("No se identifica sin ambiguedad la pared frontal REAL de Docentes.");
            float frente=frenteDocente[0].bounds.center.z;
            if(!Cerca(frente,p.FrenteTerraza)) throw new InvalidOperationException("La pared real de Docentes difiere del plano. Se conserva la edicion manual; no se adivinara un recorte.");
            var terraza=p1.Find("TerrazaFrontal"); var ambiente=terraza.GetComponent<FICCTAmbienteDefinitivo>();
            var cambio=new Cambio { frente=frente,anterior=ambiente.planta.yMin,posterior=ambiente.planta.yMax };
            var eliminar=paredes.GetComponentsInChildren<BoxCollider>().Where(c=>
                (Cerca(c.bounds.center.z,p.G/2) && c.bounds.size.x>8 && c.bounds.size.z<0.3f) ||
                (Cerca(c.bounds.center.x,-p.Exterior) && c.bounds.max.z<=frente+0.001f && c.bounds.min.z<0.01f)).ToArray();
            if(eliminar.Length!=3 && eliminar.Length!=0) throw new InvalidOperationException("Se esperaban exactamente tres paredes sobrantes, o ninguna si ya se corrigio. No se borraran otros objetos.");
            var losa=p1.Find("Estructura").GetComponentsInChildren<BoxCollider>().Single(c=>c.name=="Losa" && Cerca(c.bounds.max.z,p.F) && Cerca(c.bounds.size.x,p.W));
            var intrados=pb.Find("Estructura").GetComponentsInChildren<BoxCollider>().Single(c=>c.name=="Techo" && Cerca(c.bounds.max.z,p.F) && Cerca(c.bounds.size.x,p.W));
            var muebles=p.mobiliarioCroquis.Where(m=>m.nivel==1 && m.ambiente=="TerrazaFrontal" && m.tipo!=MuebleCroquis.Pizarra).ToArray();
            var permitidos=new HashSet<Object> { paredes,ambiente,losa.transform,losa.GetComponent<MeshFilter>(),intrados.transform };
            var superficie=raiz.GetComponent<NavMeshSurface>(); if(superficie!=null) permitidos.Add(superficie);
            foreach(var pared in eliminar) foreach(var c in pared.GetComponents<Component>()) permitidos.Add(c);
            foreach(Transform grupo in terraza)
                if(grupo.name=="Baranda") foreach(var t in grupo.GetComponentsInChildren<Transform>()) permitidos.Add(t);
            foreach(var m in muebles)
            {
                var t=terraza.Find(m.id); if(t==null) throw new InvalidOperationException("Falta mueble existente: "+m.id);
                permitidos.Add(t);
            }
            foreach(Transform t in terraza) if(t.name=="LuminariaCuadrada") permitidos.Add(t);
            var puntoTerraza=raiz.Find("PuntosNavegacion/PuntosDefinitivos/Interior_Terraza");
            if(puntoTerraza!=null) permitidos.Add(puntoTerraza);
            foreach(var c in raiz.GetComponentsInChildren<Component>(true))
                if(c!=null && !permitidos.Contains(c)) cambio.protegidos.Add(c,EditorJsonUtility.ToJson(c));
            var acciones=new List<string> { "Muro real Docentes Z="+frente.ToString("F6"),"Terraza: frente anterior="+cambio.anterior.ToString("F6")+"; nuevo="+frente.ToString("F6")+"; fondo conservado="+cambio.posterior.ToString("F6") };
            foreach(var pared in eliminar)
            {
                acciones.Add("Eliminar pared COMPLETA + collider: "+pared.bounds);
                if(undo) Undo.DestroyObjectImmediate(pared.gameObject); else Object.DestroyImmediate(pared.gameObject);
                cambio.paredes++;
            }
            foreach(var c in new[]{losa,intrados})
            {
                var t=c.transform; Registrar(t,undo);
                var pos=t.localPosition; pos.z=(frente+p.F)/2; t.localPosition=pos;
                var escala=t.localScale; escala.z=p.F-frente; t.localScale=escala;
            }
            var filtro=losa.GetComponent<MeshFilter>(); Registrar(filtro,undo);
            filtro.sharedMesh=FICCTObjetos.MallaBaldosas(filtro.sharedMesh,losa.transform.localScale);
            Registrar(ambiente,undo); var rect=ambiente.planta; rect.yMin=frente; ambiente.planta=rect;
            AjustarBarandas(terraza,frente,undo);
            foreach(var m in muebles)
            {
                var t=terraza.Find(m.id); var pos=t.localPosition;
                if(!Cerca(pos.z,m.posicion.z))
                {
                    acciones.Add("Reacomodar "+m.id+": Z="+pos.z.ToString("F6")+" -> "+m.posicion.z.ToString("F6"));
                    Registrar(t,undo); pos.z=m.posicion.z; t.localPosition=pos; cambio.muebles++;
                }
            }
            foreach(Transform t in terraza)
                if(t.name=="LuminariaCuadrada" && t.localPosition.z<frente+0.3f)
                { Registrar(t,undo); var pos=t.localPosition; pos.z=frente+0.3f; t.localPosition=pos; }
            if(puntoTerraza!=null) { Registrar(puntoTerraza,undo); var pos=puntoTerraza.position; pos.z=ambiente.planta.center.y; puntoTerraza.position=pos; }
            if(undo) foreach(var c in permitidos.OfType<Component>().Where(c=>c!=null))
                if(PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            Physics.SyncTransforms(); cambio.Verificar();
            if(salida!=null) File.WriteAllText(Path.Combine(salida,"CorreccionLocal.txt"),string.Join("\n",acciones)+
                "\nComponentes fuera del alcance comparados sin diferencias="+cambio.protegidos.Count+"\nP2/P3/P4, Docentes, columnas, exteriores y sistemas no regenerados.");
            return cambio;
        }
    }
}
