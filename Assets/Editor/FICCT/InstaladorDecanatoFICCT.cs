using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FICCT.Jugabilidad;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    public static class InstaladorDecanatoFICCT
    {
        const string Nombre="DecanatoPB_FICCT";
        const string Recursos="Assets/FICCTJugabilidad/ModelosNPC";
        static Transform Nodo(string nombre,Transform padre)
        {
            var g=new GameObject(nombre); SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene);
            g.transform.SetParent(padre,false); return g.transform;
        }
        static Material Material(string nombre,Color color)
        {
            if(!AssetDatabase.IsValidFolder(Recursos)) { Directory.CreateDirectory(Recursos); AssetDatabase.Refresh(); }
            var m=AssetDatabase.LoadAssetAtPath<Material>(Recursos+"/"+nombre+".mat");
            if(m==null)
            {
                m=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=nombre };
                m.SetColor("_BaseColor",color); AssetDatabase.CreateAsset(m,Recursos+"/"+nombre+".mat");
            }
            return m;
        }
        static void Caja(string nombre,Transform padre,Vector3 local,Vector3 tamano,Material mat)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=nombre; SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene);
            g.transform.SetParent(padre,false); g.transform.localPosition=local; g.transform.localScale=tamano;
            Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial=mat;
        }
        static TMP_Text Rotulo(string nombre,string texto,Transform padre,Vector3 mundo,Quaternion rotacion,float ancho,float alto,float fuente=2)
        {
            var t=Nodo(nombre,padre); t.position=mundo; t.rotation=rotacion;
            var tmp=t.gameObject.AddComponent<TextMeshPro>();
            tmp.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if(tmp.font==null) throw new InvalidOperationException("Falta fuente TMP original.");
            tmp.text=texto; tmp.fontSize=fuente; tmp.alignment=TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta=new Vector2(ancho,alto); tmp.color=Color.white; return tmp;
        }
        static void Categorias(PartidaFICCT p,bool undo)
        {
            foreach(var n in p.personas)
                if(n.GetComponent<DatosPersonaFICCT>()==null)
                { if(undo) Undo.AddComponent<DatosPersonaFICCT>(n.gameObject); else n.gameObject.AddComponent<DatosPersonaFICCT>(); }
            var datos=p.personas.Select(n=>n.GetComponent<DatosPersonaFICCT>()).ToArray();
            if(datos.All(d=>d.categoria==CategoriaPersonaFICCT.Estudiante))
            {
                // Se conservan los 20 normales, tres heridos y un desorientado.
                var decano=p.personas.Single(n=>n.tipo==TipoPersonaFICCT.Desorientada).GetComponent<DatosPersonaFICCT>();
                var docentes=p.personas.Where(n=>n.tipo==TipoPersonaFICCT.Normal).OrderBy(n=>n.indice).Take(2).Select(n=>n.GetComponent<DatosPersonaFICCT>()).ToArray();
                foreach(var d in new[]{decano}.Concat(docentes)) if(undo) Undo.RecordObject(d,"Categoria institucional");
                decano.categoria=CategoriaPersonaFICCT.Decano; decano.nombreVisible="Decano";
                for(int i=0;i<docentes.Length;i++) { docentes[i].categoria=CategoriaPersonaFICCT.Docente; docentes[i].nombreVisible="Docente "+(i+1); }
            }
            if(datos.Count(d=>d.categoria==CategoriaPersonaFICCT.Decano)!=1 || datos.Count(d=>d.categoria==CategoriaPersonaFICCT.Docente)!=2 || datos.Count(d=>d.categoria==CategoriaPersonaFICCT.Estudiante)!=21)
                throw new InvalidOperationException("Categorias existentes incoherentes: se requieren 1 Decano, 2 Docentes y 21 Estudiantes. Se conserva la personalizacion, no se reasignan silenciosamente.");
            foreach(var n in p.personas) ModelosNPCFICCT.Asegurar(n,undo);
            var especial=p.personas.Single(n=>n.GetComponent<DatosPersonaFICCT>().categoria==CategoriaPersonaFICCT.Decano);
            if(especial.rotulo!=null)
            {
                if(undo) Undo.RecordObject(especial.rotulo,"Rotulo Decano");
                especial.rotulo.text="DECANO · 100 PUNTOS\nPUNTUA SOLO EN ZONA SEGURA";
            }
        }
        static void HUD(PartidaFICCT p,bool undo)
        {
            var h=p.hud; var t=h.transform.Find("PuntajeInstitucional");
            if(t==null)
            {
                var go=new GameObject("PuntajeInstitucional",typeof(RectTransform)); SceneManager.MoveGameObjectToScene(go,h.gameObject.scene);
                var r=(RectTransform)go.transform; r.SetParent(h.transform,false);
                r.anchorMin=r.anchorMax=r.pivot=new Vector2(1,1); r.anchoredPosition=new Vector2(-30,-160); r.sizeDelta=new Vector2(400,135);
                var texto=go.AddComponent<TextMeshProUGUI>(); texto.font=h.reloj.font; texto.fontSize=23; texto.alignment=TextAlignmentOptions.TopRight;
                texto.color=new Color(.98f,.86f,.44f); texto.raycastTarget=false; texto.text="PUNTAJE: 0 / 1310\nDecano: No · Docentes: 0/2\nEstudiantes: 0/21";
                t=r; if(undo) Undo.RegisterCreatedObjectUndo(go,"HUD puntaje");
            }
            if(undo) Undo.RecordObject(h,"Referencia HUD puntaje"); h.puntaje=t.GetComponent<TMP_Text>();
            if(h.puntaje==null) throw new InvalidOperationException("PuntajeInstitucional existente no es texto TMP.");
            if(undo) Undo.RecordObject(h.resumen,"Espacio para resumen de puntaje");
            h.resumen.enableAutoSizing=true; h.resumen.fontSizeMin=19; h.resumen.fontSizeMax=27;
        }
        static bool Dentro(FICCTAmbienteDefinitivo sala,Vector3 mundo,float margen=.4f)
        {
            var v=sala.transform.InverseTransformPoint(mundo); var r=sala.planta;
            return v.x>r.xMin+margen && v.x<r.xMax-margen && v.z>r.yMin+margen && v.z<r.yMax-margen;
        }
        static Vector3 PuntoLibre(PartidaFICCT p,FICCTAmbienteDefinitivo sala,Vector3 deseado)
        {
            foreach(var offset in new[]{Vector3.zero,Vector3.right*.7f,Vector3.left*.7f,Vector3.forward*.8f,Vector3.back*.8f})
            {
                var q=deseado+offset;
                if(!NavMesh.SamplePosition(q,out var hit,.4f,NavMesh.AllAreas) || Mathf.Abs(hit.position.y-q.y)>.2f || !Dentro(sala,hit.position)) continue;
                bool ocupado=Physics.OverlapCapsule(hit.position+Vector3.up*.36f,hit.position+Vector3.up*1.5f,.28f,~0,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(p.transform));
                if(ocupado || !p.RutaCompleta(hit.position,p.pasoPlantaBaja.position) || !p.RutaCompleta(p.pasoPlantaBaja.position,p.salidas[0].interior.position) || !p.RutaCompleta(p.pasoPlantaBaja.position,p.salidas[1].interior.position)) continue;
                return hit.position;
            }
            throw new InvalidOperationException("No hay posicion libre y navegable en SalaDocentes. No se mueve arquitectura ni se hornea NavMesh; revisar sala/puerta manualmente.");
        }
        static Transform Prefab(string nombre,string ruta,Transform padre,Vector3 posicion,Quaternion rotacion)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(ruta); if(asset==null) throw new FileNotFoundException(ruta);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(asset,padre); g.name=nombre; g.transform.position=posicion; g.transform.rotation=rotacion; return g.transform;
        }
        static void Oficina(PartidaFICCT p,bool undo)
        {
            if(p.transform.Find(Nombre)!=null) return;
            var sala=p.transform.root.Find("Edificio/PlantaBaja/SalaDocentes")?.GetComponent<FICCTAmbienteDefinitivo>();
            if(sala==null || sala.nivel!=0) throw new InvalidOperationException("No se identifica SalaDocentes PB. Se cancela, sin reconstruir.");
            var mesa=sala.transform.Find("MesaAdministrativa"); var silla=sala.transform.Find("SillaAdministrativa");
            var puerta=sala.GetComponentsInChildren<FICCTPuertaInteractiva>(true).FirstOrDefault(d=>!d.bloqueada);
            if(mesa==null || silla==null || puerta==null) throw new InvalidOperationException("Faltan mesa/silla/puerta originales de SalaDocentes. No se reemplazan objetos desconocidos.");
            Physics.SyncTransforms();
            var posicion=PuntoLibre(p,sala,mesa.position-mesa.right*1.6f-mesa.forward*.6f);
            var root=Nodo(Nombre,p.transform); var oficina=root.gameObject.AddComponent<OficinaDecanoFICCT>();
            if(undo) Undo.RegisterCreatedObjectUndo(root.gameObject,"Sector Decanato PB");
            oficina.salaDocentes=sala.transform; oficina.puertaExistente=puerta.transform; oficina.escritorioExistente=mesa; oficina.sillaDecanoExistente=silla;
            oficina.decano=p.personas.Single(n=>n.GetComponent<DatosPersonaFICCT>().categoria==CategoriaPersonaFICCT.Decano);
            oficina.posicionInicialDecano=posicion;
            // Sector funcional sin tabiques nuevos. Mesa, silla y puerta existentes quedan INTACTAS.
            root.position=mesa.position-mesa.forward*.25f; root.rotation=mesa.rotation;
            Caja("AlfombraSectorDecanato",root,new Vector3(0,.008f,0),new Vector3(3.8f,.008f,3.4f),Material("AlfombraDecanato",new Color(.16f,.22f,.29f)));
            RotuloDecanatoFICCT.CrearPlaca(oficina,undo);
            Prefab("ComputadoraDecanato","Assets/FICCTGenerado/Prefabs/Computadora.prefab",root,mesa.position+Vector3.up*.86f+mesa.right*.65f,mesa.rotation);
            // Una visita, apartada del paso; se usa collider del prefab + Carve local, nunca rebake.
            Vector3 visita=Vector3.zero; bool encontrada=false;
            foreach(var offset in new[]{new Vector3(1.7f,0,1.3f),new Vector3(-1.7f,0,1.3f),new Vector3(1.8f,0,-1.1f)})
            {
                var candidato=mesa.TransformPoint(offset);
                if(Dentro(sala,candidato,.7f) && !Physics.CheckBox(candidato+Vector3.up*.55f,new Vector3(.36f,.4f,.36f),mesa.rotation,~0,QueryTriggerInteraction.Ignore) && Vector3.Distance(candidato,posicion)>1.2f)
                { visita=candidato; encontrada=true; break; }
            }
            if(!encontrada) throw new InvalidOperationException("No hay espacio seguro para silla de visita; se cancela sin mover mobiliario original.");
            oficina.sillaVisita=Prefab("SillaVisitaDecanato","Assets/FICCTGenerado/Prefabs/SillaUniversitaria.prefab",root,visita,mesa.rotation*Quaternion.Euler(0,180,0));
            var obstacle=oficina.sillaVisita.gameObject.AddComponent<NavMeshObstacle>(); obstacle.shape=NavMeshObstacleShape.Box; obstacle.center=Vector3.up*.45f; obstacle.size=new Vector3(.8f,.9f,.8f); obstacle.carving=true;
            if(undo) Undo.RecordObject(oficina.decano.transform,"Ubicar Decano PB");
            oficina.decano.transform.position=posicion;
            var docente=p.personas.First(n=>n.GetComponent<DatosPersonaFICCT>().categoria==CategoriaPersonaFICCT.Docente);
            var cerca=PuntoLibre(p,sala,mesa.position+mesa.right*1.6f-mesa.forward*.9f);
            if(undo) Undo.RecordObject(docente.transform,"Ubicar Docente PB"); docente.transform.position=cerca;
        }
        public static void Asegurar(PartidaFICCT p,bool undo=false)
        {
            if(p==null || p.personas==null || p.personas.Length!=24) throw new InvalidOperationException("Se requieren los 24 NPC originales instalados.");
            Categorias(p,undo); HUD(p,undo); Oficina(p,undo);
        }
        [MenuItem("FICCT/Instalar puntaje y Decanato (local)",priority=9)]
        public static void InstalarMenu()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play antes de instalar.");
            var escena=SceneManager.GetActiveScene();
            var p=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PartidaFICCT>(true)).Single();
            string carpeta="Respaldos/Decanato_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"); Directory.CreateDirectory(carpeta);
            if(!EditorSceneManager.SaveScene(escena,carpeta+"/AntesDecanato.unity",true)) throw new IOException("No se pudo respaldar el estado abierto.");
            string firma=InstaladorJugabilidadFICCT.FirmaArquitectura(p.transform.root);
            Undo.IncrementCurrentGroup(); int grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Puntaje y Decanato local");
            Undo.RegisterFullObjectHierarchyUndo(p.transform.root.gameObject,"Respaldo reversible Decanato");
            try
            {
                Asegurar(p,true);
                if(firma!=InstaladorJugabilidadFICCT.FirmaArquitectura(p.transform.root)) throw new InvalidOperationException("Cambios no permitidos en arquitectura original.");
                var errores=Validar(p); if(errores.Count>0) throw new InvalidOperationException(string.Join("\n",errores));
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(escena); Undo.CollapseUndoOperations(grupo);
                Debug.Log("Decanato y puntaje instalados: 1 Decano/2 Docentes/21 Estudiantes. Maximo 1310. Guarde con Ctrl+S. Respaldo: "+carpeta);
            }
            catch { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); throw; }
        }
        public static List<string> Validar(PartidaFICCT p)
        {
            var errors=new List<string>();
            if(p==null || p.personas==null) { errors.Add("Falta partida/personas."); return errors; }
            var datos=p.personas.Where(n=>n!=null).Select(n=>n.GetComponent<DatosPersonaFICCT>()).ToArray();
            if(datos.Length!=24 || datos.Any(d=>d==null)) { errors.Add("Faltan datos institucionales en los 24 NPC."); return errors; }
            if(datos.Count(d=>d.categoria==CategoriaPersonaFICCT.Decano && d.Puntaje==100)!=1 || datos.Count(d=>d.categoria==CategoriaPersonaFICCT.Docente && d.Puntaje==80)!=2 || datos.Count(d=>d.categoria==CategoriaPersonaFICCT.Estudiante && d.Puntaje==50)!=21) errors.Add("Categorias/puntajes invalidos.");
            if(p.PuntajeMaximo!=1310) errors.Add("Maximo distinto de 1310.");
            if(p.hud==null || p.hud.puntaje==null) errors.Add("Falta texto de puntaje HUD.");
            var oficinas=p.GetComponentsInChildren<OficinaDecanoFICCT>(true);
            if(oficinas.Length!=1 || oficinas.Any(o=>o.decano==null || o.puertaExistente==null || o.escritorioExistente==null || o.sillaDecanoExistente==null || o.sillaVisita==null)) errors.Add("Oficina unica o referencias incompletas.");
            foreach(var n in p.personas)
                if(n.GetComponents<DatosPersonaFICCT>().Length!=1 || n.agente==null || n.original==null) errors.Add("NPC duplicado/incompleto: "+n.name);
            return errors;
        }
    }
}
