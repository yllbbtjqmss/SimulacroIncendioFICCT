using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FICCT.Jugabilidad;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    public static class InstaladorJugabilidadFICCT
    {
        public const string Escena="Assets/Scenes/FICCT236.unity";
        public const string Recursos="Assets/FICCTJugabilidad";
        static TMP_FontAsset fuente;
        static Material rojo,negro,blanco;
        static void Referencia(Object c,string campo,Object valor)
        { var so=new SerializedObject(c); var p=so.FindProperty(campo); if(p==null) throw new InvalidOperationException("Falta campo "+campo); p.objectReferenceValue=valor; so.ApplyModifiedPropertiesWithoutUndo(); }
        static void Valor(Object c,string campo,Action<SerializedProperty> escribir)
        { var so=new SerializedObject(c); var p=so.FindProperty(campo); if(p==null) throw new InvalidOperationException("Falta campo "+campo); escribir(p); so.ApplyModifiedPropertiesWithoutUndo(); }
        static Transform Grupo(string nombre,Transform padre,Vector3 local=default)
        {
            var g=new GameObject(nombre);
            if(padre!=null && g.scene!=padre.gameObject.scene) SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene);
            g.transform.SetParent(padre,false); g.transform.localPosition=local; return g.transform;
        }
        static GameObject Modelo(PrimitiveType tipo,string nombre,Transform padre,Vector3 posicion,Vector3 escala,Material material)
        {
            var g=GameObject.CreatePrimitive(tipo); g.name=nombre;
            if(g.scene!=padre.gameObject.scene) SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene);
            g.transform.SetParent(padre,false); g.transform.localPosition=posicion; g.transform.localScale=escala;
            g.GetComponent<Renderer>().sharedMaterial=material; Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
        }
        static T Agregar<T>(GameObject g,bool undo) where T:Component => undo?Undo.AddComponent<T>(g):g.AddComponent<T>();
        static Transform Instancia(string ruta,Transform padre,string nombre)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if(prefab==null) throw new FileNotFoundException("Recurso obligatorio ausente: "+ruta);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,padre); g.name=nombre; g.transform.localPosition=Vector3.zero; g.transform.localRotation=Quaternion.identity; return g.transform;
        }
        static Material MaterialPropio(string nombre,Color color)
        {
            string path=Recursos+"/"+nombre+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m!=null) return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=nombre }; m.SetColor("_BaseColor",color);
            AssetDatabase.CreateAsset(m,path); return m;
        }
        static InputActionReference Accion(string nombre)
        {
            string path=Recursos+"/Accion_"+nombre+".asset"; var r=AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
            if(r!=null) return r;
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if(asset==null) throw new InvalidOperationException("Falta Input Actions original.");
            r=InputActionReference.Create(asset.FindAction("Player/"+nombre,true)); AssetDatabase.CreateAsset(r,path); return r;
        }
        static void PrepararRecursos()
        {
            Directory.CreateDirectory(Recursos); AssetDatabase.Refresh();
            fuente=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if(fuente==null) throw new InvalidOperationException("Falta fuente original TMP.");
            rojo=MaterialPropio("ExtintorRojo",new Color(0.8f,0.025f,0.025f)); negro=MaterialPropio("GomaNegra",new Color(.025f,.03f,.04f)); blanco=MaterialPropio("Rotulos",Color.white);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Recursos+"/SenalEvacuacion.shadergraph");
            if(shader==null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Shader Graph ausente o con errores; revisar importacion antes de instalar.");
            if(AssetDatabase.LoadAssetAtPath<Material>(Recursos+"/SenalEvacuacion.mat")==null)
                AssetDatabase.CreateAsset(new Material(shader) { name="SenalEvacuacion" },Recursos+"/SenalEvacuacion.mat");
            if(AssetDatabase.LoadAssetAtPath<Material>(Recursos+"/Espuma.mat")==null)
            {
                var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Humo.mat");
                var m=new Material(original) { name="Espuma" }; m.SetColor("_BaseColor",Color.white); AssetDatabase.CreateAsset(m,Recursos+"/Espuma.mat");
            }
            // Recurso de control conocido: referencia explicita para que el
            // stripping del build no elimine el shader de la prueba GPU.
            Directory.CreateDirectory(Recursos+"/Resources"); AssetDatabase.Refresh();
            if(AssetDatabase.LoadAssetAtPath<Material>(Recursos+"/Resources/ControlGPU.mat")==null)
            {
                var control=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name="ControlGPU" };
                control.SetColor("_BaseColor",Color.cyan); AssetDatabase.CreateAsset(control,Recursos+"/Resources/ControlGPU.mat");
            }
            CrearExtintorPrefab();
        }
        static void CrearExtintorPrefab()
        {
            string path=Recursos+"/ExtintorRecogible.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path)!=null) return;
            var root=Grupo("ExtintorRecogible",null);
            try
            {
                var objetivo=root.gameObject.AddComponent<ObjetivoFICCT>(); objetivo.tipo=TipoObjetivoFICCT.Extintor;
                var modelo=Grupo("Modelo",root); objetivo.modelo=modelo;
                Modelo(PrimitiveType.Cylinder,"CilindroRojo",modelo,new Vector3(0,.4f,0),new Vector3(.24f,.3f,.24f),rojo);
                Modelo(PrimitiveType.Cylinder,"Base",modelo,new Vector3(0,.08f,0),new Vector3(.26f,.04f,.26f),negro);
                Modelo(PrimitiveType.Sphere,"ParteSuperior",modelo,new Vector3(0,.71f,0),new Vector3(.23f,.13f,.23f),rojo);
                Modelo(PrimitiveType.Cube,"Asa",modelo,new Vector3(0,.82f,0),new Vector3(.25f,.045f,.06f),negro);
                Modelo(PrimitiveType.Cube,"MangueraVertical",modelo,new Vector3(.17f,.46f,0),new Vector3(.035f,.55f,.035f),negro);
                Modelo(PrimitiveType.Cube,"MangueraSuperior",modelo,new Vector3(.08f,.72f,0),new Vector3(.19f,.035f,.035f),negro);
                Modelo(PrimitiveType.Cube,"Boquilla",modelo,new Vector3(.17f,.22f,.06f),new Vector3(.065f,.065f,.19f),negro);
                Modelo(PrimitiveType.Cube,"Etiqueta",modelo,new Vector3(0,.43f,-.122f),new Vector3(.15f,.22f,.006f),blanco);
                var col=root.gameObject.AddComponent<BoxCollider>(); col.isTrigger=true; col.center=new Vector3(.03f,.44f,0); col.size=new Vector3(.43f,.88f,.4f);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject,path);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
        static TMP_Text Rotulo(string nombre,string texto,Transform padre,Vector3 posicion,float tamano=2)
        {
            var t=Grupo(nombre,padre,posicion); var tmp=t.gameObject.AddComponent<TextMeshPro>(); tmp.font=fuente; tmp.text=texto; tmp.fontSize=tamano;
            tmp.alignment=TextAlignmentOptions.Center; tmp.rectTransform.sizeDelta=new Vector2(3,1); tmp.color=Color.white; return tmp;
        }
        static Vector3 Muestrear(Vector3 punto)
        {
            var filtro=new NavMeshQueryFilter { agentTypeID=0,areaMask=NavMesh.AllAreas };
            if(!NavMesh.SamplePosition(punto,out var hit,1.5f,filtro) || Mathf.Abs(hit.position.y-punto.y)>.35f)
                throw new InvalidOperationException("Posicion no navegable en piso correcto: "+punto.ToString("F3"));
            return hit.position;
        }
        public static string FirmaArquitectura(Transform raiz)
        {
            var texto=new StringBuilder();
            foreach(string nombre in new[]{"Edificio","Exteriores"})
                foreach(var c in raiz.Find(nombre).GetComponentsInChildren<Component>(true))
                    if(c!=null) texto.Append(c.GetEntityId().ToString()).Append(EditorJsonUtility.ToJson(c));
            using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(texto.ToString()))).Replace("-","");
        }
        [MenuItem("FICCT/Instalar Jugabilidad Completa",priority=2)]
        public static void Instalar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play antes de instalar.");
            var escena=SceneManager.GetActiveScene();
            if(escena.path!=Escena || SceneManager.sceneCount!=1) throw new InvalidOperationException("Abra FICCT236 como unica escena. No se abrira ni reemplazara automaticamente.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var root=escena.GetRootGameObjects().Single(g=>g.name=="FICCT236").transform;
            string backup=GeneradorFICCT.RespaldarGenerado();
            if(!EditorSceneManager.SaveScene(escena,Path.Combine(backup,"AntesJugabilidad_Abierta.unity"),true)) throw new IOException("No se pudo respaldar escena abierta.");
            Undo.IncrementCurrentGroup(); int grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Instalar Jugabilidad Completa FICCT");
            try
            {
                Undo.RegisterFullObjectHierarchyUndo(root.gameObject,"Integracion docente sin reconstruccion");
                var p=InstalarEn(root,true);
                var errores=Validar(p); if(errores.Count>0) throw new InvalidOperationException(string.Join("\n",errores));
                ConfigurarEscenasBuild();
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.SaveScene(escena)) throw new IOException("No se pudo guardar instalacion.");
                Undo.CollapseUndoOperations(grupo);
                File.WriteAllText(Path.Combine(backup,"JugabilidadInstalada.txt"),"Instalacion validada, sin cambios de arquitectura. Prueba de partida real separada de validacion estatica.");
                Debug.Log("Jugabilidad FICCT instalada y referencias validadas. Respaldo: "+backup,p);
            }
            catch(Exception e) { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); File.WriteAllText(Path.Combine(backup,"FalloJugabilidad.txt"),e.ToString()); throw; }
        }
        public static void ConfigurarEscenasBuild()
        {
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Escena,true),new EditorBuildSettingsScene("Assets/Scenes/Escenario.unity",true)};
        }
        public static PartidaFICCT InstalarEn(Transform raiz,bool undo=false)
        {
            var anterior=raiz.Find("JugabilidadFICCT");
            if(anterior!=null)
            {
                var existente=anterior.GetComponent<PartidaFICCT>();
                if(existente==null) throw new InvalidOperationException("Jerarquia existente sin coordinador; se conserva para diagnostico.");
                foreach(var persona in existente.personas) ModelosNPCFICCT.Asegurar(persona,undo);
                InstaladorDecanatoFICCT.Asegurar(existente,undo);
                return existente;
            }
            string firma=FirmaArquitectura(raiz);
            var surface=raiz.GetComponent<NavMeshSurface>();
            if(surface==null || surface.navMeshData==null) throw new InvalidOperationException("Se necesita el NavMesh ya existente. No se horneara ni regenerara arquitectura.");
            PrepararRecursos();
            var grupo=Grupo("JugabilidadFICCT",raiz);
            if(undo) Undo.RegisterCreatedObjectUndo(grupo.gameObject,"Jugabilidad FICCT");
            var p=grupo.gameObject.AddComponent<PartidaFICCT>();
            p.jugador=raiz.GetComponentInChildren<ControladorPrimeraPersona>(true); p.salud=p.jugador.GetComponent<SaludJugador>();
            p.camara=p.jugador.GetComponentInChildren<Camera>(true);
            p.emergencia=raiz.GetComponentInChildren<GestorEmergencia>(true); p.humo=p.emergencia.GetComponent<HumoAmbiente>();
            p.luces=p.emergencia.GetComponent<LucesAlarma>(); p.sirena=p.emergencia.GetComponent<AudioSource>();
            p.encuentro=raiz.Find("PuntosNavegacion/PuntoEncuentroVirtual");
            p.pasoPlantaBaja=Grupo("PasoNavegablePlantaBaja",grupo);
            p.pasoPlantaBaja.position=Muestrear(raiz.TransformPoint(new Vector3(0,0,12)));
            p.puertas=raiz.GetComponentsInChildren<FICCTPuertaInteractiva>(true); p.mamparas=raiz.GetComponentsInChildren<FICCTMampara>(true);
            if(p.jugador.GetComponent<InteraccionFICCT>()!=null) throw new InvalidOperationException("Interaccion preexistente fuera de instalacion; no se duplicara.");
            p.interaccion=Agregar<InteraccionFICCT>(p.jugador.gameObject,undo); p.interaccion.partida=p;
            p.interaccion.accionInteractuar=Accion("Interact"); p.interaccion.accionDescargar=Accion("Attack");
            p.interaccion.materialEspuma=AssetDatabase.LoadAssetAtPath<Material>(Recursos+"/Espuma.mat");
            Referencia(p.jugador,"accionAgacharse",Accion("Crouch"));
            Valor(p.humo,"densidadMaxima",v=>v.floatValue=.012f); Valor(p.humo,"segundosHastaMaximo",v=>v.floatValue=90);
            p.emergencia.enabled=true; Valor(p.emergencia,"inicioAutomatico",v=>v.boolValue=false);
            Valor(p.emergencia,"alIniciarEmergencia",v=>v.FindPropertyRelative("m_PersistentCalls.m_Calls").arraySize=0);
            var so=new SerializedObject(p.emergencia); var eventos=so.FindProperty("alIniciarEmergencia");
            // Public UnityEvent API via SerializedProperty: crear listeners persistentes sin Reflection.
            eventos.FindPropertyRelative("m_PersistentCalls.m_Calls").arraySize=2;
            ConfigurarListener(eventos,0,p.luces,"Activar"); ConfigurarListener(eventos,1,p.sirena,"Play"); so.ApplyModifiedPropertiesWithoutUndo();
            var normales=raiz.Find("Iluminacion").GetComponentsInChildren<Light>(true).Where(l=>l.type!=LightType.Directional).ToArray();
            var respaldo=new List<Light>();
            for(int n=0;n<5;n++)
            {
                var l=Grupo("LuzSeguridad_P"+n,grupo,new Vector3(0,n*3.8f+2.7f,21)).gameObject.AddComponent<Light>();
                l.type=LightType.Point; l.range=20; l.intensity=2; l.color=new Color(.75f,.83f,1); l.shadows=LightShadows.None; l.enabled=false; respaldo.Add(l);
            }
            AsignarArray(p.luces,"lucesNormales",normales); AsignarArray(p.luces,"respaldoEmergencia",respaldo.ToArray());
            var emisivos=raiz.Find("Edificio").GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterials.Any(m=>m!=null && m.name=="LED")).ToArray();
            AsignarArray(p.luces,"luminariasNormales",emisivos); Valor(p.luces,"conservarLuzNatural",v=>v.boolValue=true);
            Valor(p.luces,"intensidadCieloEmergencia",v=>v.floatValue=.65f);
            CrearSalidas(p,grupo,raiz);
            CrearFocos(p,grupo,raiz,undo);
            CrearObjetos(p,grupo,raiz);
            CrearPersonas(p,grupo,raiz);
            CrearEncuentro(p,grupo);
            CrearHUD(p,raiz.Find("HUD"));
            InstaladorDecanatoFICCT.Asegurar(p,undo);
            if(Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).All(e=>e.gameObject.scene!=raiz.gameObject.scene))
            {
                var es=Grupo("EventSystem",grupo).gameObject; es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            if(FirmaArquitectura(raiz)!=firma) throw new InvalidOperationException("Instalador cambio arquitectura: operacion rechazada.");
            var errors=Validar(p); if(errors.Count>0) throw new InvalidOperationException(string.Join("\n",errors));
            return p;
        }
        static void ConfigurarListener(SerializedProperty evento,int indice,Object target,string metodo)
        {
            var c=evento.FindPropertyRelative("m_PersistentCalls.m_Calls").GetArrayElementAtIndex(indice);
            c.FindPropertyRelative("m_Target").objectReferenceValue=target;
            c.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue=target.GetType().AssemblyQualifiedName;
            c.FindPropertyRelative("m_MethodName").stringValue=metodo; c.FindPropertyRelative("m_Mode").enumValueIndex=1;
            c.FindPropertyRelative("m_CallState").enumValueIndex=2;
        }
        static void AsignarArray<T>(Object c,string campo,T[] values) where T:Object
        {
            Valor(c,campo,p=>{p.arraySize=values.Length;for(int i=0;i<values.Length;i++) p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];});
        }
        static void CrearSalidas(PartidaFICCT p,Transform grupo,Transform raiz)
        {
            var plan=raiz.Find("Edificio").GetComponent<FICCTEdificioDefinitivo>().configuracion.PlanoDefinitivo();
            var rutas=Grupo("SistemaEvacuacion",grupo); var salidaLista=new List<SalidaFICCT>(); var senales=new List<SenalFICCT>();
            for(int i=0;i<2;i++)
            {
                var root=Grupo(i==0?"SalidaPrincipal":"SalidaEmergenciaPlaza",rutas);
                var salida=root.gameObject.AddComponent<SalidaFICCT>(); salida.identificador=i==0?"principal":"emergencia"; salida.emergencia=i==1;
                var dentro=i==0?new Vector3(0,0,4):new Vector3(-plan.W/2+1,0,plan.L-5);
                var fuera=i==0?new Vector3(0,-.35f,-4):new Vector3(-plan.W/2-4,-.35f,plan.L-5);
                salida.interior=Grupo("Interior",root); salida.interior.position=Muestrear(raiz.TransformPoint(dentro));
                salida.exterior=Grupo("Exterior",root); salida.exterior.position=Muestrear(raiz.TransformPoint(fuera));
                var trigger=Grupo("CruceSalida",root); trigger.position=(salida.interior.position+salida.exterior.position)/2+Vector3.up;
                // El trigger vive en el mismo objeto que el componente para recibir eventos.
                root.position=trigger.position; salida.interior.position=Muestrear(raiz.TransformPoint(dentro)); salida.exterior.position=Muestrear(raiz.TransformPoint(fuera)); Object.DestroyImmediate(trigger.gameObject);
                var box=root.gameObject.AddComponent<BoxCollider>(); box.isTrigger=true; box.size=i==0?new Vector3(5,2.5f,1):new Vector3(1,2.5f,2.4f);
                var rb=root.gameObject.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
                salidaLista.Add(salida);
                var soporte=Instancia("Assets/Prefabs/Marcador_Salida.prefab",root,"SenalShaderGraph"); soporte.localPosition=new Vector3(0,1.5f,0); soporte.localScale=Vector3.one*2;
                foreach(var c in soporte.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var render=soporte.GetComponent<Renderer>(); render.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Recursos+"/SenalEvacuacion.mat");
                var senal=soporte.gameObject.AddComponent<SenalFICCT>(); senal.partida=p; senal.salida=salida; senal.soporte=render; senales.Add(senal);
                Rotulo("TextoSalida",i==0?"SALIDA PRINCIPAL":"SALIDA DE EMERGENCIA\nHACIA LA PLAZA",root,new Vector3(0,1.2f,-.15f),1.6f);
            }
            p.salidas=salidaLista.ToArray(); p.senales=senales.ToArray();
            foreach(var salida in p.salidas)
                if(!p.RutaCompleta(salida.interior.position,salida.exterior.position) || !p.RutaCompleta(salida.exterior.position,p.encuentro.position))
                    throw new InvalidOperationException("Salida inicial no navegable: "+salida.identificador);
        }
        static void CrearFocos(PartidaFICCT p,Transform grupo,Transform raiz,bool undo)
        {
            var root=Grupo("FocosIncendio",grupo); var lista=new List<FocoIncendioFICCT>();
            var plan=raiz.Find("Edificio").GetComponent<FICCTEdificioDefinitivo>().configuracion.PlanoDefinitivo();
            Vector3[] propuestas={new Vector3(3,0,13),new Vector3(plan.W/2-2,0,48),new Vector3(.9f,plan.S,plan.A+6),new Vector3(-1,2*plan.S,plan.A+10),new Vector3(1,4*plan.S,plan.A+18)};
            for(int i=0;i<6;i++)
            {
                var t=i==0?raiz.Find("Emergencia/FocoPreparado_Inactivo"):Instancia("Assets/Prefabs/Fuego.prefab",root,"Foco_"+i);
                if(t==null) throw new InvalidOperationException("Falta foco docente inicial.");
                t.position=i==5?raiz.TransformPoint(new Vector3(0,-.35f,-.5f)):Muestrear(raiz.TransformPoint(propuestas[i]));
                var f=Agregar<FocoIncendioFICCT>(t.gameObject,i==0 && undo); f.fuego=t.GetComponent<Fuego>(); f.obstaculo=t.GetComponent<NavMeshObstacle>();
                f.grande=i==2 || i==4 || i==5; f.esBloqueo=i==5; f.anchoBloqueo=i==5?plan.W+4:0;
                f.obstaculo.enabled=false; f.obstaculo.carving=true; t.gameObject.SetActive(false); lista.Add(f);
            }
            p.focos=lista.ToArray();
        }
        static void CrearObjetos(PartidaFICCT p,Transform grupo,Transform raiz)
        {
            var extintores=Grupo("Extintores",grupo); var pulsadores=Grupo("Pulsadores",grupo);
            var plan=raiz.Find("Edificio").GetComponent<FICCTEdificioDefinitivo>().configuracion.PlanoDefinitivo();
            for(int n=0;n<5;n++)
            {
                var t=Instancia(Recursos+"/ExtintorRecogible.prefab",extintores,"Extintor_P"+n);
                t.position=Muestrear(raiz.TransformPoint(new Vector3(1.2f,n*plan.S,n==0?7:plan.CentroHall-1)));
                var paredes=raiz.Find("Edificio/"+(n==0?"PlantaBaja":"Piso_"+n)+"/ParedesCompartidas");
                var muro=paredes.GetComponentsInChildren<BoxCollider>().First(c=>c.bounds.size.y>2 && c.bounds.size.x<.3f &&
                    c.bounds.center.x>raiz.position.x+7 && c.bounds.min.z<raiz.position.z+plan.CentroHall && c.bounds.max.z>raiz.position.z+plan.CentroHall);
                var pulsador=Grupo("Pulsador_P"+n,pulsadores); pulsador.position=new Vector3(muro.bounds.min.x-.08f,raiz.position.y+n*plan.S+1.4f,raiz.position.z+plan.CentroHall+.9f);
                pulsador.rotation=Quaternion.Euler(0,90,0);
                var objetivo=pulsador.gameObject.AddComponent<ObjetivoFICCT>(); objetivo.tipo=TipoObjetivoFICCT.Pulsador;
                var modelo=Instancia("Assets/Prefabs/Marcador_Alarma.prefab",pulsador,"Modelo"); modelo.localScale=Vector3.one*.75f; objetivo.modelo=modelo;
                foreach(var c in modelo.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var box=pulsador.gameObject.AddComponent<BoxCollider>(); CorreccionPulsadoresFICCT.Configurar(box);
                Rotulo("Etiqueta","ALARMA\n[E]",pulsador,new Vector3(0,.5f,-.1f),1.1f);
            }
        }
        static void CrearPersonas(PartidaFICCT p,Transform grupo,Transform raiz)
        {
            var normales=Grupo("Personas",grupo); var heridos=Grupo("PersonasRescatables",grupo); var desorientado=Grupo("PersonaDesorientada",grupo);
            var puntos=raiz.Find("PuntosNavegacion/PuntosDefinitivos").GetComponentsInChildren<FICCTElemento>().Select(e=>e.transform).ToArray();
            var plan=raiz.Find("Edificio").GetComponent<FICCTEdificioDefinitivo>().configuracion.PlanoDefinitivo();
            var lista=new List<PersonaSimulacroFICCT>(); var usados=new List<Vector3>();
            for(int i=0;i<24;i++)
            {
                int piso=i<20?i/4:i==20?0:i==21?1:i==22?2:3;
                var candidates=puntos.Where(t=>Mathf.Abs(t.position.y-raiz.position.y-piso*plan.S)<.2f && (t.name.StartsWith("Interior_") || t.name.StartsWith("AccesoEscalera"))).ToArray();
                Vector3 propuesta;
                if(piso==0) propuesta=raiz.TransformPoint(new Vector3(plan.W/2-2,0,plan.A+4+(i%4)*11));
                else propuesta=candidates[(i*3)%candidates.Length].position;
                if(i==20) propuesta=raiz.TransformPoint(new Vector3(plan.W/2-2,0,plan.A+18));
                if(i==21 || i==22) propuesta=raiz.Find("PuntosNavegacion/PuntosDefinitivos/Interior_Aula_"+(piso*10+1)).position;
                var posicion=Muestrear(propuesta);
                if(usados.Any(v=>Vector3.Distance(v,posicion)<.8f)) posicion=Muestrear(propuesta+Vector3.forward*1.2f);
                usados.Add(posicion);
                var parent=i<20?normales:i<23?heridos:desorientado;
                var t=Instancia("Assets/Prefabs/Persona.prefab",parent,"Persona_"+i.ToString("00")); t.position=posicion;
                var n=t.gameObject.AddComponent<PersonaSimulacroFICCT>(); n.indice=i; n.identificador="FICCT-NPC-"+i.ToString("00");
                n.tipo=i<20?TipoPersonaFICCT.Normal:i<23?TipoPersonaFICCT.Rescatable:TipoPersonaFICCT.Desorientada;
                n.agente=t.GetComponent<NavMeshAgent>(); n.original=t.GetComponent<PersonaEvacuando>(); Referencia(n.original,"puntoEncuentro",p.encuentro);
                n.velocidadEvacuacion=Mathf.Lerp(1.8f,3.4f,(i%17)/16f); n.actividad=candidates;
                n.agente.speed=n.velocidadEvacuacion; n.agente.radius=.27f; n.agente.autoRepath=true;
                n.agente.enabled=false; // Se habilita al iniciar, despues del NavMeshSurface.
                foreach(var col in t.GetComponentsInChildren<Collider>()) col.isTrigger=true;
                ModelosNPCFICCT.Asegurar(n);
                n.rotulo=Rotulo("Identificador",i==23?"PERSONA DESORIENTADA":"PERSONA HERIDA\nNECESITA AYUDA",t,new Vector3(0,2.3f,0),1.3f);
                n.rotulo.color=i==23?Color.yellow:new Color(1,.5f,.25f); n.rotulo.gameObject.SetActive(false);
                if(!p.RutaCompleta(posicion,p.encuentro.position)) throw new InvalidOperationException("NPC sin ruta inicial segura: "+n.identificador);
                lista.Add(n);
            }
            p.personas=lista.ToArray();
        }
        static void CrearEncuentro(PartidaFICCT p,Transform grupo)
        {
            var t=Grupo("PuntoEncuentro",grupo); t.position=p.encuentro.position+Vector3.up*1.1f;
            var box=t.gameObject.AddComponent<BoxCollider>(); box.isTrigger=true; box.size=new Vector3(11,3,11);
            var rb=t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
            var zona=t.gameObject.AddComponent<ZonaEncuentroFICCT>(); zona.partida=p; zona.zona=box;
            Rotulo("RotuloEncuentro","PUNTO DE ENCUENTRO",t,new Vector3(0,1.5f,0),2.7f);
        }
        static RectTransform RectUI(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));
            if(go.scene!=parent.gameObject.scene) SceneManager.MoveGameObjectToScene(go,parent.gameObject.scene);
            var r=(RectTransform)go.transform; r.SetParent(parent,false); r.anchorMin=r.anchorMax=anchor; r.pivot=anchor; r.anchoredPosition=pos; r.sizeDelta=size; return r;
        }
        static TMP_Text TextoUI(string name,Transform parent,string text,Vector2 anchor,Vector2 pos,Vector2 size,int font=23)
        {
            var r=RectUI(name,parent,anchor,pos,size); var t=r.gameObject.AddComponent<TextMeshProUGUI>(); t.font=fuente; t.text=text; t.fontSize=font; t.color=Color.white;
            t.raycastTarget=false; t.textWrappingMode=TextWrappingModes.Normal; return t;
        }
        static void CrearHUD(PartidaFICCT p,Transform canvas)
        {
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var root=RectUI("HUDSimulacro",canvas,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1920,1080));
            var h=root.gameObject.AddComponent<HUDFICCT>(); h.partida=p; p.hud=h;
            h.reloj=TextoUI("Cronometro",root,"00:00",new Vector2(1,1),new Vector2(-30,-25),new Vector2(230,55),36);
            h.estado=TextoUI("Estado",root,"NORMAL",new Vector2(1,1),new Vector2(-30,-85),new Vector2(370,60),23);
            h.rescates=TextoUI("Rescates",root,"",new Vector2(0,1),new Vector2(28,-95),new Vector2(450,40));
            h.evacuados=TextoUI("Evacuados",root,"",new Vector2(0,1),new Vector2(28,-140),new Vector2(450,40));
            h.alarma=TextoUI("AlarmaYMision",root,"",new Vector2(0,1),new Vector2(28,-185),new Vector2(450,80));
            h.objetivo=TextoUI("Objetivo",root,"",new Vector2(0,0),new Vector2(30,30),new Vector2(920,80));
            h.extintor=TextoUI("CargaExtintor",root,"",new Vector2(1,0),new Vector2(-35,35),new Vector2(330,60));
            h.contexto=TextoUI("InteraccionContextual",root,"",new Vector2(.5f,.5f),new Vector2(0,-100),new Vector2(830,90),25); h.contexto.alignment=TextAlignmentOptions.Center;
            h.notificacion=TextoUI("Notificacion",root,"",new Vector2(.5f,1),new Vector2(0,-100),new Vector2(1000,190),27); h.notificacion.alignment=TextAlignmentOptions.Center;
            var mira=TextoUI("Mira",root,"·",new Vector2(.5f,.5f),Vector2.zero,new Vector2(30,35),32); mira.alignment=TextAlignmentOptions.Center;
            var panel=RectUI("Resultados",root,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1050,750)); panel.gameObject.AddComponent<Image>().color=new Color(.025f,.055f,.13f,.97f); h.panelResultados=panel.gameObject;
            h.titulo=TextoUI("TituloResultados",panel,"",new Vector2(.5f,1),new Vector2(0,-35),new Vector2(970,75),43); h.titulo.alignment=TextAlignmentOptions.Center;
            h.resumen=TextoUI("ResumenResultados",panel,"",new Vector2(.5f,1),new Vector2(0,-145),new Vector2(900,420),28); h.resumen.alignment=TextAlignmentOptions.Center;
            Boton(panel,"REINICIAR SIMULACRO",new Vector2(-220,45),p.Reiniciar); Boton(panel,"SALIR DEL JUEGO",new Vector2(220,45),p.Salir);
            panel.gameObject.SetActive(false);
        }
        static void Boton(Transform padre,string texto,Vector2 pos,UnityAction accion)
        {
            var r=RectUI(texto,padre,new Vector2(.5f,0),pos,new Vector2(390,65)); r.gameObject.AddComponent<Image>().color=new Color(.08f,.28f,.55f);
            var b=r.gameObject.AddComponent<Button>(); UnityEventTools.AddPersistentListener(b.onClick,accion);
            var t=TextoUI("Texto",r,texto,new Vector2(.5f,.5f),Vector2.zero,new Vector2(380,60),25); t.alignment=TextAlignmentOptions.Center;
        }
        [MenuItem("FICCT/Validar Jugabilidad Completa",priority=3)]
        public static void ValidarMenu()
        {
            var p=Object.FindAnyObjectByType<PartidaFICCT>(); var errors=Validar(p);
            if(errors.Count>0) Debug.LogError("Jugabilidad incompleta:\n"+string.Join("\n",errors));
            else Debug.Log("Referencias de jugabilidad completas. Esta validacion NO sustituye pruebas en Play/build.",p);
        }
        public static List<string> Validar(PartidaFICCT p)
        {
            var errors=new List<string>(); void Exigir(bool ok,string m) { if(!ok) errors.Add(m); }
            if(p==null) { errors.Add("Falta instalar JugabilidadFICCT."); return errors; }
            Exigir(p.jugador!=null && p.salud!=null && p.camara!=null && p.interaccion!=null,"Jugador/salud/camara/interaccion incompletos.");
            Exigir(p.emergencia!=null && p.humo!=null && p.luces!=null && p.sirena!=null,"Sistemas docentes de emergencia incompletos.");
            Exigir(p.hud!=null && p.encuentro!=null && p.pasoPlantaBaja!=null,"HUD, encuentro o paso de navegacion ausente.");
            if(errors.Count>0) return errors;
            if(p.personas==null || p.focos==null || p.salidas==null || p.senales==null)
            { errors.Add("Arrays de configuracion ausentes."); return errors; }
            Exigir(p.personas.Length==24 && p.personas.Count(n=>n!=null && n.tipo==TipoPersonaFICCT.Normal)==20 && p.personas.Count(n=>n!=null && n.tipo==TipoPersonaFICCT.Rescatable)==3 && p.personas.Count(n=>n!=null && n.tipo==TipoPersonaFICCT.Desorientada)==1,"Se requieren 20 normales + 3 rescatables + 1 desorientado.");
            Exigir(p.personas.All(n=>n!=null && n.agente!=null && n.original!=null && n.gameObject.activeSelf),"NPC o componentes de navegacion inactivos/incompletos.");
            Exigir(p.personas.Where(n=>n!=null).Select(n=>n.identificador).Distinct().Count()==24,"Identificadores NPC repetidos o ausentes.");
            errors.AddRange(ModelosNPCFICCT.Validar(p.personas));
            errors.AddRange(InstaladorDecanatoFICCT.Validar(p));
            Exigir(p.salidas.Length==2 && p.salidas.All(s=>s!=null && s.interior!=null && s.exterior!=null),"Dos salidas no configuradas.");
            Exigir(p.senales.Length>=2 && p.senales.All(s=>s!=null && s.soporte!=null && s.soporte.sharedMaterial!=null && s.soporte.sharedMaterial.shader!=null && s.soporte.sharedMaterial.shader.name.Contains("SenalEvacuacion")),"Senales no usan Shader Graph del simulacro.");
            Exigir(p.focos.Length>=4 && p.focos.All(f=>f!=null && f.fuego!=null && f.obstaculo!=null) && p.focos.Any(f=>!f.grande) && p.focos.Any(f=>f.grande && f.esBloqueo),"Focos pequenos/grandes/bloqueo incompletos.");
            Exigir(p.GetComponentsInChildren<ObjetivoFICCT>(true).Count(o=>o.tipo==TipoObjetivoFICCT.Extintor)>=5,"Faltan extintores recogibles.");
            Exigir(p.GetComponentsInChildren<ObjetivoFICCT>(true).Count(o=>o.tipo==TipoObjetivoFICCT.Pulsador)>=5,"Faltan pulsadores.");
            Exigir(p.transform.root.GetComponentsInChildren<PartidaFICCT>(true).Length==1,"Coordinador duplicado.");
            Exigir(p.jugador.GetComponents<SaludJugador>().Length==1 && p.jugador.GetComponents<ControladorPrimeraPersona>().Length==1,"Salud o movimiento duplicado.");
            Exigir(p.interaccion.accionInteractuar!=null && p.interaccion.accionDescargar!=null,"Input Actions ausentes.");
            Exigir(p.transform.root.GetComponent<NavMeshSurface>()?.navMeshData!=null,"NavMesh existente sin datos.");
            foreach(var campo in new[]{"controlador","barraVida","pantallaRoja","llamasEnVista","sonidoQuemadura","mensajeFinal"})
                Exigir(new SerializedObject(p.salud).FindProperty(campo)?.objectReferenceValue!=null,"Referencia original de salud ausente: "+campo);
            Exigir(p.hud.panelResultados!=null && p.hud.panelResultados.GetComponentsInChildren<Button>(true).Length==2,"Panel final o botones incompletos.");
            foreach(var c in p.GetComponentsInChildren<Transform>(true)) Exigir(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(c.gameObject)==0,"Missing Script: "+c.name);
            return errors;
        }
    }
}
