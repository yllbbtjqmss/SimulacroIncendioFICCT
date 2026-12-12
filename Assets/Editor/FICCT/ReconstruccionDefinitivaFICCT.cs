using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static FICCT.Editor.FICCTObjetos;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    [InitializeOnLoad]
    public static class ReconstruccionDefinitivaFICCT
    {
        static ReconstruccionDefinitivaFICCT() { Undo.undoRedoPerformed += SincronizarUndo; }
        static void SincronizarUndo()
        {
            Physics.SyncTransforms();
            var raiz=ValidadorFICCT.BuscarRaiz();
            var s=raiz!=null?raiz.GetComponent<NavMeshSurface>():null;
            if(s!=null) { s.RemoveData(); if(s.navMeshData!=null) s.AddData(); }
        }

        internal static bool HerramientaHeredada()
        {
            EditorUtility.DisplayDialog("Herramienta heredada — no aplicar", "Esta herramienta corresponde a croquis anteriores (28 aulas/anexo sur). Use FICCT > Reconstruir Facultad Completa Definitiva. Los respaldos siguen disponibles en Respaldos.", "Aceptar");
            return true;
        }

        [MenuItem("FICCT/Reconstruir Facultad Completa Definitiva", priority = 0)]
        public static void Reconstruir() => Ejecutar(false);

        [MenuItem("FICCT/Probar candidato definitivo sin sustituir", priority = 14)]
        public static void ProbarCandidato() => Ejecutar(true);

        [MenuItem("FICCT/Probar candidato en escena fisica aislada", priority = 15)]
        public static void ProbarAisladoMenu() => Debug.Log(ProbarAislado());

        [MenuItem("FICCT/Probar correccion localizada Entrada y Terraza P1", priority = 16)]
        public static void ProbarEntradaMenu() => Debug.Log(ProbarAislado(true));

        [MenuItem("FICCT/Corregir solo Entrada PB y Terraza P1", priority = 1)]
        public static void CorregirEntrada()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1)
            { EditorUtility.DisplayDialog("FICCT","Detenga Play y mantenga solo la escena actual para validar su NavMesh.","Aceptar"); return; }
            var raiz=ValidadorFICCT.BuscarRaiz();
            if(!ValidadorDefinitivoFICCT.EsDefinitiva(raiz))
            { EditorUtility.DisplayDialog("FICCT","Se requiere la facultad definitiva existente. No se regenerara la estructura.","Aceptar"); return; }
            if(!EditorUtility.DisplayDialog("Correccion localizada — conservar P2/P3/P4",
                "Se respaldara la escena actual. Solo se eliminaran las tres paredes sobrantes PB y se recortara la terraza P1 al muro REAL de Docentes, ajustando su losa/intrados, barandas y muebles necesarios. No se regeneran pisos ni sistemas. Se validara PhysX y se horneara NavMesh, con Undo y rollback. ¿Aplicar?","Respaldar y corregir","Cancelar")) return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string respaldo=null; int grupo=-1; NavMeshData nuevos=null;
            var superficie=raiz.GetComponent<NavMeshSurface>();
            var erroresNativos=new List<string>();
            Application.LogCallback captura=(mensaje,pila,tipo)=>
            {
                if(tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert) erroresNativos.Add(mensaje);
                if(respaldo!=null) File.AppendAllText(Path.Combine(respaldo,"EjecucionUnity.log"),"["+tipo+"] "+mensaje+"\n"+pila+"\n");
            };
            Application.logMessageReceived+=captura;
            try
            {
                if(superficie==null) throw new InvalidOperationException("Falta NavMeshSurface original.");
                respaldo=GeneradorFICCT.RespaldarGenerado();
                if(!EditorSceneManager.SaveScene(raiz.gameObject.scene,Path.Combine(respaldo,"EscenaActual_AntesCorreccion.unity"),true))
                    throw new IOException("No se pudo respaldar el estado actual. Se cancela antes de modificar objetos.");
                foreach(string dir in new[]{"Assets/Editor/FICCT","Assets/Scripts/FICCT","Tools"}) Copiar(dir,Path.Combine(respaldo,dir));
                Undo.IncrementCurrentGroup(); grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("FICCT solo Entrada PB y Terraza P1");
                var cambio=CorreccionEntradaTerrazaFICCT.Aplicar(raiz,true,respaldo);
                Undo.FlushUndoRecordObjects();
                if(!ValidadorDefinitivoFICCT.Validar(raiz,Path.Combine(respaldo,"CollidersCandidato.json")))
                    throw new InvalidOperationException("Correccion local no supera PhysX/distribucion/circulacion. Ver InformeValidacion.");
                cambio.Verificar();
                Undo.RecordObject(superficie,"NavMesh de entrada abierta y terraza recortada");
                superficie.RemoveData(); superficie.navMeshData=null;
                superficie.BuildNavMesh(); nuevos=superficie.navMeshData;
                if(nuevos==null) throw new InvalidOperationException("NavMesh no produjo datos.");
                var p=raiz.Find("Edificio").GetComponent<FICCTEdificioDefinitivo>().configuracion.PlanoDefinitivo();
                var errores=ComprobarNavegacion(raiz,superficie,p,default,Path.Combine(respaldo,"RutasNavMesh.json"));
                File.WriteAllText(Path.Combine(respaldo,"InformeNavMesh.txt"),errores.Count==0?"Bake real y todas las rutas completas.":string.Join("\n",errores));
                if(errores.Count>0) throw new InvalidOperationException(string.Join("\n",errores));
                cambio.Verificar();
                if(erroresNativos.Count>0) throw new InvalidOperationException("Errores nativos: "+string.Join("\n",erroresNativos));
                string carpeta=Carpeta+"/Navegacion";
                if(!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder(Carpeta,"Navegacion");
                AssetDatabase.CreateAsset(nuevos,AssetDatabase.GenerateUniqueAssetPath(carpeta+"/EntradaTerrazaP1.asset"));
                AssetDatabase.SaveAssetIfDirty(nuevos);
                if(!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar la correccion local.");
                Undo.CollapseUndoOperations(grupo); grupo=-1;
                File.WriteAllText(Path.Combine(respaldo,"ResultadoCandidato.txt"),"Correccion LOCAL guardada; P2/P3/P4 y componentes protegidos sin diferencias. Movimiento y Undo/Redo manual pendientes.");
                Debug.Log("FICCT: correccion LOCAL aplicada, sin regenerar P2/P3/P4. Respaldo/Undo: "+respaldo,raiz);
            }
            catch(Exception e)
            {
                if(grupo>=0) { superficie?.RemoveData(); Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); SincronizarUndo(); }
                if(respaldo!=null) File.WriteAllText(Path.Combine(respaldo,"FalloCorreccionLocal.txt"),e.ToString());
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Correccion cancelada y revertida",e.Message+"\nRespaldo: "+respaldo,"Aceptar");
            }
            finally { Application.logMessageReceived-=captura; if(nuevos!=null && !AssetDatabase.Contains(nuevos)) Object.DestroyImmediate(nuevos); }
        }

        // Sin SaveScene, Undo, adaptacion del jugador ni desactivacion del edificio abierto.
        // La navegacion se registra a +1000 X para que la malla anterior no pueda
        // completar artificialmente rutas de este candidato.
        public static string ProbarAislado(bool correccionLocal=false)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Prueba aislada requiere Editor fuera de Play y compilacion.");
            var original=SceneManager.GetActiveScene();
            var escenas=Enumerable.Range(0,SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
            var sucias=escenas.Select(s=>s.isDirty).ToArray();
            var objetos=escenas.SelectMany(s=>s.GetRootGameObjects()).SelectMany(g=>g.GetComponentsInChildren<Component>(true))
                .Where(c=>c!=null).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
            var seleccion=Selection.objects;
            var cAntes=C; var mAntes=M; var fuenteAntes=Fuente;
            Scene temporal=default, auxiliar=default;
            FICCTConfiguracion copia=null;
            NavMeshData datos=null; NavMeshDataInstance instancia=default;
            var errores=new List<string>();
            int referencias=0;
            string salida=Path.Combine("Respaldos","PruebaNativaAislada_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            Directory.CreateDirectory(salida);
            Application.LogCallback log=(mensaje,pila,tipo)=>
            {
                File.AppendAllText(Path.Combine(salida,"EjecucionUnity.log"),"["+tipo+"] "+mensaje+"\n"+pila+"\n");
                if((tipo==LogType.Error || tipo==LogType.Assert || tipo==LogType.Exception) && !mensaje.StartsWith("[FICCT DEFINITIVA]",StringComparison.Ordinal)) errores.Add(mensaje);
            };
            Application.logMessageReceived+=log;
            try
            {
                var raizOriginal=ValidadorFICCT.BuscarRaiz();
                if(raizOriginal==null || raizOriginal.GetComponentsInChildren<ControladorPrimeraPersona>(true).Length!=1 || raizOriginal.Find("HUD")==null || raizOriginal.Find("Emergencia")==null)
                    throw new InvalidOperationException("No se reconoce jugador/HUD/emergencia originales.");
                ValidadorDefinitivoFICCT.ReferenciasJugador(raizOriginal,(ok,mensaje,obj)=>{referencias++;if(!ok) errores.Add(mensaje);});
                VerificarYRespaldarCroquis(salida);
                var cargada=AssetDatabase.LoadAssetAtPath<FICCTConfiguracion>(Carpeta+"/Configuracion.asset");
                if(cargada==null) throw new InvalidOperationException("Falta configuracion real.");
                copia=Object.Instantiate(cargada); copia.name=cargada.name;
                copia.MigrarDefinitiva(CamposGuardados(Carpeta+"/Configuracion.asset"));
                C=copia;
                var plan=C.PlanoDefinitivo();
                File.WriteAllText(Path.Combine(salida,"Configuracion_Candidata.json"),EditorJsonUtility.ToJson(C,true));
                // CreateScene(LocalPhysicsMode) solo funciona en Play. Las preview
                // scenes del Editor SI poseen PhysX propio; no pueden ser activas.
                // Una escena vacia auxiliar recibe las creaciones transitorias.
                auxiliar=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                SceneManager.SetActiveScene(auxiliar);
                temporal=EditorSceneManager.NewPreviewScene();
                Fuente=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if(Fuente==null) throw new InvalidOperationException("Falta fuente TMP.");
                M=new GeneradorMateriales(); GeneradorMobiliario.Preparar();
                var candidato=Grupo("FICCT236",null); candidato.gameObject.SetActive(false);
                SceneManager.MoveGameObjectToScene(candidato.gameObject,temporal);
                CorreccionEntradaTerrazaFICCT.Cambio cambio=null;
                Transform puntos;
                if(correccionLocal)
                {
                    foreach(string nombre in new[]{"Edificio","Exteriores","PuntosNavegacion"})
                    {
                        var existente=raizOriginal.Find(nombre);
                        if(existente==null) throw new InvalidOperationException("Falta jerarquia existente: "+nombre);
                        var clon=Object.Instantiate(existente,candidato,false); clon.name=nombre;
                    }
                    candidato.gameObject.SetActive(true); Physics.SyncTransforms();
                    ValidadorDefinitivoFICCT.Exportar(candidato,Path.Combine(salida,"CollidersAntesCorreccion.json"));
                    cambio=CorreccionEntradaTerrazaFICCT.Aplicar(candidato,false,salida);
                    var primera=candidato.GetComponentsInChildren<Component>(true).Where(c=>c!=null).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
                    var repeticion=CorreccionEntradaTerrazaFICCT.Aplicar(candidato,false,null);
                    if(repeticion.paredes!=0 || repeticion.muebles!=0 || primera.Any(par=>par.Key==null || EditorJsonUtility.ToJson(par.Key)!=par.Value))
                        throw new InvalidOperationException("La segunda aplicacion local no fue idempotente.");
                    File.WriteAllText(Path.Combine(salida,"IdempotenciaLocal.txt"),"Segunda aplicacion: cero paredes eliminadas, cero muebles desplazados; "+primera.Count+" componentes comparados sin cambios.");
                    puntos=candidato.Find("PuntosNavegacion/PuntosDefinitivos");
                }
                else
                {
                    new GeneradorDefinitivoFICCT(plan).Crear(candidato);
                    puntos=Grupo("PuntosDefinitivos",Grupo("PuntosNavegacion",candidato));
                    CrearPuntosDefinitivos(puntos,candidato,plan);
                }
                var superficie=candidato.gameObject.AddComponent<NavMeshSurface>(); superficie.enabled=false;
                var anterior=escenas.SelectMany(s=>s.GetRootGameObjects()).SelectMany(g=>g.GetComponentsInChildren<NavMeshSurface>(true)).FirstOrDefault();
                if(anterior==null) throw new InvalidOperationException("Falta superficie original: no se adivinaran ajustes de navegacion.");
                superficie.agentTypeID=anterior.agentTypeID; superficie.layerMask=anterior.layerMask; superficie.defaultArea=anterior.defaultArea;
                superficie.overrideTileSize=anterior.overrideTileSize; superficie.tileSize=anterior.tileSize;
                superficie.overrideVoxelSize=anterior.overrideVoxelSize; superficie.voxelSize=anterior.voxelSize;
                superficie.minRegionArea=anterior.minRegionArea; superficie.buildHeightMesh=anterior.buildHeightMesh;
                superficie.collectObjects=CollectObjects.Children; superficie.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                superficie.ignoreNavMeshAgent=true; superficie.ignoreNavMeshObstacle=true;
                candidato.gameObject.SetActive(true); Physics.SyncTransforms();
                if(temporal.GetPhysicsScene()==original.GetPhysicsScene()) throw new InvalidOperationException("No se aislo PhysX.");
                if(!ValidadorDefinitivoFICCT.Validar(candidato,Path.Combine(salida,"CollidersCandidato.json")))
                    errores.Add("Geometria/distribucion/circulacion: ver InformeValidacion.");
                if(cambio!=null) cambio.Verificar();
                superficie.BuildNavMesh(); datos=superficie.navMeshData;
                var desplazamiento=Vector3.right*1000;
                if(datos==null) errores.Add("NavMesh no produjo datos.");
                else
                {
                    var filtro=new NavMeshQueryFilter { agentTypeID=superficie.agentTypeID,areaMask=NavMesh.AllAreas };
                    var consultas=puntos.GetComponentsInChildren<FICCTElemento>().Select(e=>e.transform.position)
                        .Concat(new[]{plan.Encuentro+Vector3.down*0.35f}).ToArray();
                    if(consultas.Any(pos=>NavMesh.SamplePosition(pos+desplazamiento,out _,0.6f,filtro)))
                        throw new InvalidOperationException("Ya existe navegacion en la zona aislada; prueba contaminada, no se declarara exito.");
                    instancia=NavMesh.AddNavMeshData(datos,desplazamiento,Quaternion.identity);
                    if(!instancia.valid) errores.Add("No se registro NavMesh aislado.");
                    var navegacion=ComprobarNavegacion(candidato,superficie,plan,desplazamiento,Path.Combine(salida,"RutasNavMesh.json"));
                    errores.AddRange(navegacion);
                    var agente=NavMesh.GetSettingsByID(superficie.agentTypeID);
                    File.WriteAllText(Path.Combine(salida,"InformeNavMesh.txt"),
                        "Agente="+superficie.agentTypeID+"; radio="+agente.agentRadius+"; altura="+agente.agentHeight+
                        "; pendiente="+agente.agentSlope+"; escalon="+agente.agentClimb+"; voxel="+superficie.voxelSize+
                        "; registro aislado +1000 X; puntos="+puntos.GetComponentsInChildren<FICCTElemento>().Length+
                        "; control negativo sin datos="+consultas.Length+" consultas sin malla previa\n"+
                        (navegacion.Count==0?"Bake REAL y todas las rutas completas. No sustituye movimiento real.":string.Join("\n",navegacion)));
                }
            }
            catch(Exception e) { errores.Add(e.ToString()); }
            finally
            {
                if(instancia.valid) instancia.Remove();
                if(temporal.IsValid()) EditorSceneManager.ClosePreviewScene(temporal);
                if(auxiliar.IsValid()) EditorSceneManager.CloseScene(auxiliar,true);
                if(datos!=null && !AssetDatabase.Contains(datos)) Object.DestroyImmediate(datos);
                if(copia!=null) Object.DestroyImmediate(copia);
                C=cAntes; M=mAntes; Fuente=fuenteAntes;
                SceneManager.SetActiveScene(original); Selection.objects=seleccion; Physics.SyncTransforms();
                Application.logMessageReceived-=log;
            }
            foreach(var par in objetos)
                if(par.Key==null || EditorJsonUtility.ToJson(par.Key)!=par.Value) errores.Add("Componente original alterado: "+par.Key);
            for(int i=0;i<escenas.Length;i++)
                if(!escenas[i].IsValid() || escenas[i].isDirty!=sucias[i]) errores.Add("Cambio de escena/dirty: "+escenas[i].path);
            if(SceneManager.sceneCount!=escenas.Length) errores.Add("Cambio en cantidad de escenas abiertas.");
            File.WriteAllText(Path.Combine(salida,"InformePreservacion.txt"),"Escenas originales="+escenas.Length+
                "; componentes serializados comparados="+objetos.Count+"; referencias jugador/salud/HUD comprobadas="+referencias+
                "\nEscena activa="+SceneManager.GetActiveScene().path+"; dirty="+SceneManager.GetActiveScene().isDirty+
                "\n"+(errores.Any(e=>e.StartsWith("Componente original alterado") || e.StartsWith("Cambio de escena") || e.StartsWith("Cambio en cantidad"))?
                    "FALLO de preservacion, consulte ResultadoCandidato.":"Sin diferencias en componentes/escenas originales. No se guardo ni se uso Undo."));
            string resultado=(errores.Count==0?"EXITO NATIVO AISLADO":"FALLO NATIVO AISLADO")+"\n"+string.Join("\n",errores)+
                "\nEscena original y componentes comparados; no se probo movimiento, guardado/reapertura ni Undo/Redo.\nInformes: "+salida;
            File.WriteAllText(Path.Combine(salida,"ResultadoCandidato.txt"),resultado);
            return resultado;
        }

        // Misma construccion/PhysX/NavMesh para ensayo y reconstruccion. El
        // ensayo siempre revierte el grupo; no guarda arquitectura candidata.
        static void Ejecutar(bool soloPrueba)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("FICCT","Detenga Play antes de reconstruir.","Aceptar"); return; }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var escena=SceneManager.GetSceneByPath(GeneradorFICCT.RutaEscena);
            if(!escena.IsValid() || !escena.isLoaded || SceneManager.sceneCount!=1) escena=EditorSceneManager.OpenScene(GeneradorFICCT.RutaEscena,OpenSceneMode.Single);
            SceneManager.SetActiveScene(escena);
            var raiz=ValidadorFICCT.BuscarRaiz();
            int grupo=-1; string respaldo=null; Transform candidato=null; NavMeshSurface superficie=null;
            bool registrado=false;
            FICCTConfiguracion configuracionCandidata=null;
            string configuracionAntes=null, rutaConfiguracion=Carpeta+"/Configuracion.asset";
            byte[] archivoConfiguracionAntes=null;
            bool configuracionEraSucia=false;
            Application.LogCallback captura=null;
            var erroresNativos=new List<string>();
            NavMeshData datosCandidato=null;
            try
            {
                if(raiz==null) throw new InvalidOperationException("No existe FICCT236 con jugador/HUD. Se conserva la escena; no se copiara ni reemplazara el sistema docente.");
                if(raiz.position.sqrMagnitude>0.000001f || Quaternion.Angle(raiz.rotation,Quaternion.identity)>0.01f || Vector3.Distance(raiz.lossyScale,Vector3.one)>0.001f)
                    throw new InvalidOperationException("La raiz debe conservar ejes locales +X derecha, +Z fondo, sin escala/rotacion global manual. No se invertira la facultad.");
                var jugadores=raiz.GetComponentsInChildren<ControladorPrimeraPersona>(true);
                if(jugadores.Length!=1 || jugadores[0].GetComponent<SaludJugador>()==null || raiz.Find("HUD")==null || raiz.Find("Emergencia")==null)
                    throw new InvalidOperationException("No se reconoce jugador, salud, HUD y emergencia existentes. No se eliminaran ni se intentara sustituirlos.");
                C=AssetDatabase.LoadAssetAtPath<FICCTConfiguracion>(Carpeta+"/Configuracion.asset");
                if(C==null) throw new InvalidOperationException("Falta la configuracion unica Assets/FICCTGenerado/Configuracion.asset.");
                if(!EditorUtility.DisplayDialog(soloPrueba?"Ensayo completo — se revierte al terminar":"Reconstruccion definitiva integral — 30 aulas",
                    "Se reconstruyen Edificio y Exteriores dentro de UN rectangulo. 5 niveles; aulas 11-17,21-27,31-38,41-48. Plaza izquierda (-X), parqueo derecha (+X). Terraza P1; oficinas frontales P2/P3; auditorio frontal P4 mirando al estacionamiento.\n\n"+
                    "Se preservan las instancias del jugador/HUD/emergencia. Se posiciona al jugador en la entrada y se desactiva el inicio automatico del incendio. Se hornea NavMesh con sus parametros actuales.\n\n"+
                    "Se respaldan escena, recursos y codigo. La arquitectura anterior se conserva inactiva durante la validacion y se recupera por Undo ante cualquier fallo. Las ediciones arquitectonicas anteriores quedan en el respaldo. ¿Continuar?","Respaldar y reconstruir","Cancelar")) return;
                InspeccionDefinitivaFICCT.Restaurar();
                respaldo=GeneradorFICCT.RespaldarGenerado();
                captura=(mensaje,pila,tipo)=>
                {
                    if((tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert) && !mensaje.StartsWith("[FICCT DEFINITIVA]",StringComparison.Ordinal))
                        erroresNativos.Add(mensaje+"\n"+pila);
                    // La consola puede limpiar mensajes al recompilar/revertir.
                    // Conservar incluso errores nativos y sus stacks en disco.
                    try { File.AppendAllText(Path.Combine(respaldo,"EjecucionUnity.log"),DateTime.Now.ToString("O")+" ["+tipo+"] "+mensaje+"\n"+pila+"\n"); }
                    catch { /* No generar recursivamente otro log desde el callback. */ }
                };
                Application.logMessageReceived+=captura;
                VerificarYRespaldarCroquis(respaldo);
                // El respaldo precede a CUALQUIER validacion/mutacion de parametros.
                configuracionAntes=EditorJsonUtility.ToJson(C,true);
                configuracionEraSucia=EditorUtility.IsDirty(C);
                archivoConfiguracionAntes=File.ReadAllBytes(rutaConfiguracion);
                File.WriteAllText(Path.Combine(respaldo,"Configuracion_Cargada_Antes.json"),configuracionAntes);
                var campos=CamposGuardados(rutaConfiguracion);
                File.WriteAllText(Path.Combine(respaldo,"DiagnosticoConfiguracion.txt"),DiagnosticoConfiguracion(C,campos));
                Debug.Log("[FICCT configuracion ANTES] "+DiagnosticoConfiguracion(C,campos)+"\nRespaldo: "+respaldo,C);
                configuracionCandidata=Object.Instantiate(C);
                configuracionCandidata.name=C.name;
                var migracion=configuracionCandidata.MigrarDefinitiva(campos);
                var plan=configuracionCandidata.PlanoDefinitivo();
                File.WriteAllText(Path.Combine(respaldo,"MigracionConfiguracion.txt"),
                    (migracion.Count==0?"Sin migracion: version actual.":string.Join("\n",migracion))+"\n\n"+
                    DiagnosticoConfiguracion(configuracionCandidata,campos));
                File.WriteAllText(Path.Combine(respaldo,"Configuracion_Candidata.json"),EditorJsonUtility.ToJson(configuracionCandidata,true));
                foreach(string dir in new[]{"Assets/Editor/FICCT","Assets/Scripts","Tools"}) Copiar(dir,Path.Combine(respaldo,dir));
                if(!EditorSceneManager.SaveScene(escena)) throw new IOException("No se pudo guardar el estado manual previo.");
                File.Copy(GeneradorFICCT.RutaEscena,Path.Combine(respaldo,"FICCT236_ConCambiosManuales.unity"));
                Fuente=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if(Fuente==null) throw new InvalidOperationException("No se encontro la fuente TMP institucional.");
                M=new GeneradorMateriales(); GeneradorMobiliario.Preparar();
                Undo.IncrementCurrentGroup(); grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("FICCT reconstruccion completa definitiva");
                if(migracion.Count>0)
                {
                    Undo.RegisterCompleteObjectUndo(C,"Migrar configuracion definitiva v1");
                    EditorUtility.CopySerialized(configuracionCandidata,C);
                    EditorUtility.SetDirty(C);
                    Debug.Log("[FICCT migracion] "+string.Join("\n",migracion),C);
                }
                // El generador y validador comparten el asset original y su GUID.
                plan=C.PlanoDefinitivo();
                candidato=Grupo("FICCT236_CandidatoDefinitivo",null); candidato.gameObject.SetActive(false);
                try
                {
                    EditorUtility.DisplayProgressBar("FICCT definitiva","Construyendo candidato editable sin destruir la facultad anterior...",0.15f);
                    new GeneradorDefinitivoFICCT(plan).Crear(candidato);
                }
                finally { RegistrarJerarquiaCreada(candidato,"Candidato definitivo completo"); registrado=true; }
                var antiguos=raiz.Cast<Transform>().Where(t=>t.name=="Edificio" || t.name=="Exteriores" || t.name.StartsWith("Letrero_")).ToArray();
                var protegidos=Capturar(jugadores[0],raiz.Find("HUD"));
                foreach(var t in antiguos)
                { Undo.RecordObject(t.gameObject,"Reservar arquitectura anterior"); t.gameObject.SetActive(false); t.name="__Anterior_"+t.name; }
                foreach(var t in candidato.Cast<Transform>().ToArray()) Undo.SetTransformParent(t,raiz,"Instalar arquitectura candidata");
                AdaptarSistemas(raiz,jugadores[0],plan);
                Undo.FlushUndoRecordObjects(); Physics.SyncTransforms();
                ValidadorDefinitivoFICCT.Exportar(raiz,Path.Combine(respaldo,"CollidersCandidato.json"));
                EditorUtility.DisplayProgressBar("FICCT definitiva","Validando distribucion, aberturas, muebles, escaleras y estados A-D...",0.55f);
                bool geometriaValida=ValidadorDefinitivoFICCT.Validar(raiz,Path.Combine(respaldo,"CollidersCandidato.json"));
                var incidenciasFinales=new List<string>();
                if(!geometriaValida) incidenciasFinales.Add("Geometria/distribucion/circulacion: consulte InformeValidacion.txt y .json.");
                foreach(var par in protegidos)
                    if(par.Key==null || EditorJsonUtility.ToJson(par.Key)!=par.Value) incidenciasFinales.Add("Cambio inesperado en controlador/camara/salud/HUD: "+par.Key);
                superficie=raiz.GetComponent<NavMeshSurface>();
                if(superficie==null) superficie=Undo.AddComponent<NavMeshSurface>(raiz.gameObject);
                Undo.RecordObject(superficie,"NavMesh definitivo conservando parametros de agente");
                superficie.RemoveData(); superficie.navMeshData=null;
                superficie.collectObjects=CollectObjects.Children; superficie.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                superficie.ignoreNavMeshAgent=true; superficie.ignoreNavMeshObstacle=true;
                EditorUtility.DisplayProgressBar("FICCT definitiva","Horneando navegacion del candidato; no se sobrescribe el NavMesh anterior...",0.82f);
                var navegacion=new List<string>();
                try
                {
                    superficie.BuildNavMesh();
                    datosCandidato=superficie.navMeshData;
                    if(superficie.navMeshData==null) navegacion.Add("NavMesh no produjo datos.");
                    else navegacion.AddRange(ComprobarNavegacion(raiz,superficie,plan,default,Path.Combine(respaldo,"RutasNavMesh.json")));
                }
                catch(Exception falloNavMesh) { navegacion.Add(falloNavMesh.ToString()); }
                var agente=NavMesh.GetSettingsByID(superficie.agentTypeID);
                string ajustesAgente="Agente="+superficie.agentTypeID+"; radio="+agente.agentRadius+"; altura="+agente.agentHeight+
                    "; pendiente="+agente.agentSlope+"; escalon="+agente.agentClimb+"; overrideVoxel="+superficie.overrideVoxelSize+"; voxel="+superficie.voxelSize+"\n";
                File.WriteAllText(Path.Combine(respaldo,"InformeNavMesh.txt"),ajustesAgente+
                    (navegacion.Count==0?"NavMesh construido y TODAS las rutas consultadas completas. No sustituye movimiento real.":string.Join("\n",navegacion)));
                incidenciasFinales.AddRange(navegacion);
                incidenciasFinales.AddRange(erroresNativos);
                File.WriteAllText(Path.Combine(respaldo,"ResultadoCandidato.txt"),incidenciasFinales.Count==0?
                    "Candidato completo supera validaciones del Editor.":string.Join("\n",incidenciasFinales));
                if(incidenciasFinales.Count>0)
                    throw new InvalidOperationException("El candidato no supero la revision integral. Se revierte sin sustituir la arquitectura.\n"+
                        string.Join("\n",incidenciasFinales)+"\nInformes completos conservados en: "+respaldo);
                if(soloPrueba)
                {
                    superficie.RemoveData();
                    Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); grupo=-1;
                    if(!File.ReadAllBytes(rutaConfiguracion).SequenceEqual(archivoConfiguracionAntes))
                    {
                        File.WriteAllBytes(rutaConfiguracion,archivoConfiguracionAntes);
                        AssetDatabase.ImportAsset(rutaConfiguracion,ImportAssetOptions.ForceUpdate);
                    }
                    EditorJsonUtility.FromJsonOverwrite(configuracionAntes,C);
                    if(configuracionEraSucia) EditorUtility.SetDirty(C); else EditorUtility.ClearDirty(C);
                    SincronizarUndo();
                    Debug.Log("ENSAYO FICCT completo correcto. Candidato revertido deliberadamente; arquitectura no sustituida. Informes: "+respaldo,raiz);
                    return;
                }
                string navdir=Carpeta+"/Navegacion";
                if(!AssetDatabase.IsValidFolder(navdir)) AssetDatabase.CreateFolder(Carpeta,"Navegacion");
                AssetDatabase.CreateAsset(superficie.navMeshData,AssetDatabase.GenerateUniqueAssetPath(navdir+"/Definitiva.asset"));
                foreach(var t in antiguos) Undo.DestroyObjectImmediate(t.gameObject);
                Undo.DestroyObjectImmediate(candidato.gameObject); candidato=null;
                EditorUtility.SetDirty(superficie); AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(escena);
                if(!EditorSceneManager.SaveScene(escena)) throw new IOException("No se pudo guardar la escena definitiva.");
                Undo.CollapseUndoOperations(grupo); grupo=-1;
                Selection.activeTransform=raiz.Find("Edificio");
                InspeccionDefinitivaFICCT.VistaGeneral();
                Debug.Log("FICCT DEFINITIVA guardada en "+GeneradorFICCT.RutaEscena+". Respaldo: "+respaldo+". NavMesh construido y rutas consultadas por esta ejecucion. Falta inspeccion visual, recorrido real y Undo/Redo.",raiz);
            }
            catch(Exception e)
            {
                try
                {
                    if(superficie!=null) superficie.RemoveData();
                    if(grupo>=0) { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); }
                }
                catch(Exception falloUndo) { e=new AggregateException("Fallo de reconstruccion y de Undo; conservar respaldo para recuperar.",e,falloUndo); }
                try
                {
                    if(configuracionAntes!=null && C!=null)
                    {
                        // Tambien recuperar el archivo si algun SaveAssets llego
                        // a ejecutarse pero luego fallo la operacion. EN Unity.
                        if(!File.ReadAllBytes(rutaConfiguracion).SequenceEqual(archivoConfiguracionAntes))
                        {
                            File.WriteAllBytes(rutaConfiguracion,archivoConfiguracionAntes);
                            AssetDatabase.ImportAsset(rutaConfiguracion,ImportAssetOptions.ForceUpdate);
                        }
                        EditorJsonUtility.FromJsonOverwrite(configuracionAntes,C);
                        if(configuracionEraSucia) EditorUtility.SetDirty(C); else EditorUtility.ClearDirty(C);
                    }
                }
                catch(Exception falloConfiguracion) { e=new AggregateException("Fallo de reconstruccion y de restauracion de configuracion; conservar respaldo.",e,falloConfiguracion); }
                if(!registrado && candidato!=null) Object.DestroyImmediate(candidato.gameObject);
                SincronizarUndo(); Debug.LogException(e);
                if(respaldo!=null) File.WriteAllText(Path.Combine(respaldo,"FalloReconstruccion.txt"),e.ToString());
                EditorUtility.DisplayDialog("Reconstruccion cancelada — diagnostico y respaldo",e.Message+"\nRespaldo: "+
                    (respaldo??"No creado: fallo de precondiciones o del respaldo, antes de modificar la configuracion/arquitectura."),"Aceptar");
            }
            finally
            {
                if(captura!=null) Application.logMessageReceived-=captura;
                if(datosCandidato!=null && !AssetDatabase.Contains(datosCandidato)) Object.DestroyImmediate(datosCandidato);
                if(configuracionCandidata!=null) Object.DestroyImmediate(configuracionCandidata);
                EditorUtility.ClearProgressBar();
            }
        }

        static HashSet<string> CamposGuardados(string ruta)
        {
            string yaml=File.ReadAllText(ruta);
            if(!yaml.StartsWith("%YAML",StringComparison.Ordinal))
                throw new InvalidOperationException("La configuracion no es YAML legible; no se adivinara que campos faltan. El respaldo ya esta creado.");
            return new HashSet<string>(Regex.Matches(yaml,@"(?m)^  ([A-Za-z_]\w*):").Cast<Match>().Select(m=>m.Groups[1].Value));
        }
        static void VerificarYRespaldarCroquis(string respaldo)
        {
            string[] nombres={"00_Planta_Baja.png","01_Piso_1.png","02_Piso_2.png","03_Piso_3.png","04_Piso_4.png"};
            string[] hashes={"1839d1c468cb18630e24eb5693708b8d6da79ae982f2aa8749d1cbc9b9706036","9c33ad218cd7e6beb8dcbb63e3858e5777b231e2c365f5adf6bc9ea87eaf0a0c","7288e216e55dcf85851fcb07ae45edb2604ed81df471ef99de582428e41ecf5a","fe23373aa7cc8c81220e48f01ccc2db7b91e20bb4ab965b3e8ebad0e95416390","57e9cd067460170f63676af629802d5631b5f46c152e54f7c2918319016b1a32"};
            var informe=new StringBuilder(FICCTPlanoDefinitivo.ReferenciaCroquis+"\nOrientacion: -X plaza, +X parqueo, +Z fondo. No a escala.\n");
            using(var sha=SHA256.Create())
                for(int i=0;i<nombres.Length;i++)
                {
                    string ruta=Path.Combine("Croquis_Digitales_FICCT",nombres[i]);
                    if(!File.Exists(ruta)) throw new FileNotFoundException("Falta el croquis corregido usado como fuente: "+ruta);
                    string hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(ruta))).Replace("-","").ToLowerInvariant();
                    if(hash!=hashes[i]) throw new InvalidOperationException("El croquis cambio: "+ruta+". No se aplicara un trazado de otra revision silenciosamente.");
                    informe.AppendLine(nombres[i]+" SHA256="+hash);
                }
            Copiar("Croquis_Digitales_FICCT",Path.Combine(respaldo,"Croquis_Digitales_FICCT"));
            File.WriteAllText(Path.Combine(respaldo,"FuenteCroquis.txt"),informe.ToString());
        }
        static string DiagnosticoConfiguracion(FICCTConfiguracion c,ISet<string> campos)
        {
            var texto=new StringBuilder("Asset: "+Carpeta+"/Configuracion.asset; version cargada="+c.versionDefinitiva+"\n");
            foreach(var regla in FICCTConfiguracion.ReglasDefinitivas)
                texto.AppendLine(regla.campo+"="+regla.Leer(c).ToString("R",System.Globalization.CultureInfo.InvariantCulture)+
                    (campos.Contains(regla.campo)?" [presente en disco]":" [ausente en disco; valor de memoria/default/recarga]"));
            var errores=c.ErroresDefinitivos();
            texto.AppendLine(errores.Count==0?"Dominio: valido.":"Rechazos EXACTOS antes de migrar:\n"+string.Join("\n",errores));
            return texto.ToString();
        }

        static Dictionary<Object,string> Capturar(ControladorPrimeraPersona jugador,Transform hud)
        {
            var datos=new Dictionary<Object,string>();
            // Se permite SOLO pose del jugador y bounds del limite. No cambiar
            // referencias/parametros de movimiento, carrera, salud o HUD/camara.
            foreach(var componente in jugador.GetComponentsInChildren<Component>(true).Concat(hud.GetComponentsInChildren<Component>(true)))
                if(componente!=null && componente!=jugador.transform && !(componente is LimiteEscenario)) datos[componente]=EditorJsonUtility.ToJson(componente);
            return datos;
        }

        static void AdaptarSistemas(Transform raiz,ControladorPrimeraPersona jugador,FICCTPlanoDefinitivo p)
        {
            var cc=jugador.GetComponent<CharacterController>();
            Undo.RecordObject(jugador.transform,"Inicio en entrada definitiva");
            bool activo=cc.enabled; cc.enabled=false; jugador.transform.position=p.InicioJugador; jugador.transform.rotation=Quaternion.identity; cc.enabled=activo;
            var limite=jugador.GetComponent<LimiteEscenario>();
            if(limite!=null)
            {
                Undo.RecordObject(limite,"Limites del rectangulo y exteriores"); var so=new SerializedObject(limite);
                so.FindProperty("limites").boundsValue=new Bounds(new Vector3(0,2*p.S,p.L/2-3),new Vector3(p.W+44,5*p.S+8,p.L+32)); so.ApplyModifiedProperties();
            }
            foreach(var gestor in raiz.GetComponentsInChildren<GestorEmergencia>(true)) { Undo.RecordObject(gestor,"Mantener incendio automatico desactivado"); gestor.enabled=false; }
            var emergencia=raiz.Find("Emergencia");
            foreach(var foco in emergencia.GetComponentsInChildren<Fuego>(true))
            { Undo.RecordObject(foco.gameObject,"Foco inicialmente inactivo"); foco.gameObject.SetActive(false); Undo.RecordObject(foco.transform,"Foco preparado en laboratorio"); foco.transform.position=new Vector3(-p.Interior-2,4*p.S,p.A+4); }
            foreach(var luz in emergencia.GetComponentsInChildren<Light>(true))
            {
                int n=NivelSufijo(luz.name); if(n<0) continue;
                Undo.RecordObject(luz.transform,"Baliza ajustada a nuevos niveles"); luz.transform.position=new Vector3(0,n*p.S+2.7f,p.CentroHall);
            }
            var puntos=raiz.Find("PuntosNavegacion");
            if(puntos==null) { puntos=Grupo("PuntosNavegacion",raiz); RegistrarJerarquiaCreada(puntos,"Puntos navegacion"); }
            var encontro=puntos.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name=="PuntoEncuentroVirtual");
            if(encontro==null) throw new InvalidOperationException("No se encontro punto de encuentro referenciado por los sistemas existentes.");
            foreach(var t in puntos.GetComponentsInChildren<FICCTElemento>(true))
                if(t.name!="PuntoEncuentroVirtual" && !t.name.StartsWith("Heredado_")) { Undo.RecordObject(t.gameObject,"Retirar puntos de croquis heredado"); t.name="Heredado_"+t.name; }
            Undo.RecordObject(encontro,"Encuentro virtual en plaza izquierda"); encontro.position=p.Encuentro+Vector3.down*0.35f;
            var anteriores=puntos.Find("PuntosDefinitivos"); if(anteriores!=null) Undo.DestroyObjectImmediate(anteriores.gameObject);
            var nuevos=Grupo("PuntosDefinitivos",puntos);
            try
            {
                CrearPuntosDefinitivos(nuevos,raiz,p);
            }
            finally { RegistrarJerarquiaCreada(nuevos,"Puntos de plano definitivo completos"); }
            var luzGeneral=raiz.Find("Iluminacion");
            if(luzGeneral!=null)
                foreach(var luz in luzGeneral.GetComponentsInChildren<Light>())
                    if(luz.type==LightType.Point)
                    {
                        int n=NivelSufijo(luz.name); if(n<0) continue;
                        Undo.RecordObject(luz.transform,"Relleno de pasillo definitivo"); luz.transform.position=new Vector3(0,n*p.S+2.8f,(p.A+p.B)/2);
                    }
        }
        static void CrearPuntosDefinitivos(Transform nuevos,Transform raiz,FICCTPlanoDefinitivo p)
        {
                Punto(nuevos,"InicioJugador",p.InicioJugador);
                foreach(var a in p.ambientes.Where(a=>a.uso==UsoDefinitivo.Aula || a.uso==UsoDefinitivo.Laboratorio))
                    Punto(nuevos,"Interior_Aula_"+a.numero,new Vector3(a.Centro.x,a.nivel*p.S+0.03f,a.Centro.y));
                foreach(var a in p.ambientes.Where(a=>a.uso==UsoDefinitivo.Oficina || a.uso==UsoDefinitivo.Biblioteca))
                {
                    var entrada=p.aberturas.First(h=>h.nivel==a.nivel && h.ambiente==a.id && !h.ventana);
                    var dentro=Quaternion.Euler(0,p.GiroAcceso(entrada.lado),0)*Vector3.forward;
                    Punto(nuevos,"Interior_"+a.id+"_P"+a.nivel,p.Posicion(a,entrada)+dentro*1.1f+Vector3.up*(a.nivel*p.S+0.03f));
                }
                var terraza=p.ambientes.Single(a=>a.uso==UsoDefinitivo.Terraza);
                Punto(nuevos,"Interior_Terraza",new Vector3(0,p.S+0.03f,terraza.Centro.y));
                var salon=raiz.Find("Edificio").GetComponentInChildren<FICCTAuditorio>();
                Punto(nuevos,"Interior_SalonAuditorio",salon.transform.TransformPoint(new Vector3(0,0.03f,salon.primeraFila-(salon.filas-1)*salon.pasoFilas-1.2f)));
                for(int n=0;n<5;n++) Punto(nuevos,"AccesoEscalera_P"+n,new Vector3(-3.2f,n*p.S+0.03f,p.ZSubida));
        }
        static int NivelSufijo(string nombre)
        {
            int indice=nombre.LastIndexOf('_');
            return indice>=0 && int.TryParse(nombre.Substring(indice+1).TrimStart('P'),out int n) && n>=0 && n<=4?n:-1;
        }
        static void Punto(Transform padre,string nombre,Vector3 pos) { var t=Grupo(nombre,padre,pos); Marca(t,TipoElementoFICCT.Punto); }

        [Serializable] sealed class RutaNativa { public string objeto,estado; public Vector3 consulta,inicio,fin; public bool inicioEncontrado,completa; public Vector3[] esquinas; }
        [Serializable] sealed class RutasNativas { public List<RutaNativa> rutas=new List<RutaNativa>(); }
        static List<string> ComprobarNavegacion(Transform raiz,NavMeshSurface superficie,FICCTPlanoDefinitivo p,Vector3 desplazamiento=default,string informe=null)
        {
            var errores=new List<string>();
            var registro=new RutasNativas();
            var ajustes=NavMesh.GetSettingsByID(superficie.agentTypeID);
            if(ajustes.agentHeight>p.H) errores.Add("Altura del agente "+ajustes.agentHeight+" mayor que altura interior "+p.H);
            if(2*ajustes.agentRadius>=2.2f) errores.Add("Diametro del agente incompatible con tramos de escalera de 2.2 m.");
            float pendiente=Mathf.Atan((p.S/2)/p.LargoTramo)*Mathf.Rad2Deg;
            if(ajustes.agentSlope<pendiente) errores.Add("Pendiente maxima del agente "+ajustes.agentSlope+" menor que pendiente de escalera "+pendiente);
            var filtro=new NavMeshQueryFilter { agentTypeID=superficie.agentTypeID, areaMask=NavMesh.AllAreas };
            bool hayFin=NavMesh.SamplePosition(p.Encuentro+Vector3.down*0.35f+desplazamiento,out var fin,0.6f,filtro);
            if(!hayFin) errores.Add("Punto de encuentro fuera del NavMesh definitivo.");
            var puntos=raiz.Find("PuntosNavegacion/PuntosDefinitivos").GetComponentsInChildren<FICCTElemento>();
            foreach(var punto in puntos)
            {
                var ruta=new NavMeshPath();
                bool encontrado=NavMesh.SamplePosition(punto.transform.position+desplazamiento,out var inicio,0.6f,filtro);
                bool completa=encontrado && Mathf.Abs(inicio.position.y-punto.transform.position.y-desplazamiento.y)<=0.3f &&
                    hayFin && NavMesh.CalculatePath(inicio.position,fin.position,filtro,ruta) && ruta.status==NavMeshPathStatus.PathComplete;
                registro.rutas.Add(new RutaNativa { objeto=GeometriaMamparasFICCT.Ruta(punto.transform),consulta=punto.transform.position+desplazamiento,
                    inicioEncontrado=encontrado,inicio=inicio.position,fin=fin.position,estado=ruta.status.ToString(),completa=completa,esquinas=ruta.corners });
                if(!completa)
                    errores.Add("Ruta NavMesh incompleta desde "+GeometriaMamparasFICCT.Ruta(punto.transform)+" posicion="+punto.transform.position.ToString("F4")+"; estado="+ruta.status+". No es prueba de movimiento real.");
            }
            if(informe!=null) File.WriteAllText(informe,JsonUtility.ToJson(registro,true));
            return errores;
        }
        static void Copiar(string origen,string destino)
        {
            Directory.CreateDirectory(destino); foreach(var f in Directory.GetFiles(origen)) File.Copy(f,Path.Combine(destino,Path.GetFileName(f)));
            foreach(var dir in Directory.GetDirectories(origen)) Copiar(dir,Path.Combine(destino,Path.GetFileName(dir)));
        }
    }
}
