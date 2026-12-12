using System;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    public static class GeneradorFICCT
    {
        public const string RutaEscena = "Assets/Scenes/FICCT236.unity";

        [MenuItem("FICCT/Heredado/Generar Facultad Completa (bloqueado)", priority = 0)]
        public static void Generar()
        {
            if (ReconstruccionDefinitivaFICCT.HerramientaHeredada()) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("FICCT", "Salga de Play antes de generar el escenario.", "Aceptar");
                return;
            }
            if (File.Exists(RutaEscena) && !EditorUtility.DisplayDialog("Reemplazar facultad generada",
                "Se guardará un respaldo de FICCT236 y sus recursos generados en Respaldos. Se reemplazará únicamente la escena FICCT236; la escena del docente no se toca. Las ediciones manuales de la escena generada quedarán en el respaldo.", "Respaldar y generar", "Cancelar")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var anterior = EditorSceneManager.GetSceneManagerSetup();
            string respaldo = null;
            try
            {
                respaldo = RespaldarGenerado();
                PrepararConfiguracion();
                C.Comprobar();
                Fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (Fuente == null) throw new InvalidOperationException("Falta la fuente TMP original LiberationSans SDF.");
                M = new GeneradorMateriales();
                GeneradorMobiliario.Preparar();
                var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var raiz = Grupo("FICCT236", null);
                EditorUtility.DisplayProgressBar("FICCT", "Construyendo cinco niveles, aulas y escaleras...", 0.2f);
                GeneradorEdificio.Crear(raiz);
                EditorUtility.DisplayProgressBar("FICCT", "Construyendo plazuela y recuperando jugador/HUD del docente...", 0.65f);
                GeneradorExteriores.Crear(raiz);
                var sol = GeneradorIluminacion.Crear(raiz);
                var jugador = GeneradorIntegracion.CopiarJugadorYHUD(raiz);
                var encuentro = GeneradorIntegracion.Puntos(raiz, jugador);
                GeneradorIntegracion.Emergencia(raiz, sol, encuentro);
                var superficie = raiz.gameObject.AddComponent<NavMeshSurface>();
                superficie.collectObjects = CollectObjects.Children;
                superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                superficie.agentTypeID = 0;
                superficie.ignoreNavMeshAgent = true;
                superficie.ignoreNavMeshObstacle = true;
                superficie.overrideVoxelSize = true;
                superficie.voxelSize = 0.075f;
                if (!ValidadorFICCT.Validar(raiz))
                    throw new InvalidOperationException("La estructura generada no pasó la validación. No se reemplazó la escena guardada.");
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(escena, RutaEscena)) throw new IOException("Unity no pudo guardar " + RutaEscena);
                if (C.hornearNavMeshAlGenerar) NavegacionFICCT.Hornear(superficie);
                Selection.activeGameObject = raiz.gameObject;
                if (SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.LookAt(new Vector3(0, 6, 17), Quaternion.Euler(25, -35, 0), 65);
                Debug.Log("FICCT: escena editable guardada en " + RutaEscena + ". Respaldo: " + respaldo +
                    ". Emergencia automática DESACTIVADA. Falta comprobar visualmente y recorrer en Play.", raiz);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (anterior.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(anterior);
                EditorUtility.DisplayDialog("Generación interrumpida", error.Message + "\nRespaldo: " + respaldo + "\nRevise la consola; la escena del docente se conserva.", "Aceptar");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("FICCT/Configurar dimensiones y generación", priority = 20)]
        public static void Configurar()
        {
            PrepararConfiguracion();
            Selection.activeObject = C;
            EditorGUIUtility.PingObject(C);
        }

        static void PrepararConfiguracion()
        {
            Directory.CreateDirectory(Carpeta);
            AssetDatabase.Refresh();
            string ruta = Carpeta + "/Configuracion.asset";
            C = AssetDatabase.LoadAssetAtPath<FICCTConfiguracion>(ruta);
            if (C == null)
            {
                C = ScriptableObject.CreateInstance<FICCTConfiguracion>();
                AssetDatabase.CreateAsset(C, ruta);
                AssetDatabase.SaveAssets();
            }
        }

        public static string RespaldarGenerado()
        {
            string carpeta = Path.Combine("Respaldos", "FICCT_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            Directory.CreateDirectory(carpeta);
            foreach (string ruta in new[] { RutaEscena, RutaEscena + ".meta" })
                if (File.Exists(ruta)) File.Copy(ruta, Path.Combine(carpeta, Path.GetFileName(ruta)));
            if (Directory.Exists(Carpeta)) CopiarCarpeta(Carpeta, Path.Combine(carpeta, "FICCTGenerado"));
            File.WriteAllText(Path.Combine(carpeta, "LEEME.txt"),
                "Respaldo de recursos FICCT antes de generar/hornear. No restaurar mientras Unity guarda archivos. " +
                "Conservar los .meta junto a cada archivo para mantener referencias. Los originales del docente no se modifican.");
            return Path.GetFullPath(carpeta);
        }

        static void CopiarCarpeta(string origen, string destino)
        {
            Directory.CreateDirectory(destino);
            foreach (var archivo in Directory.GetFiles(origen)) File.Copy(archivo, Path.Combine(destino, Path.GetFileName(archivo)));
            foreach (var subcarpeta in Directory.GetDirectories(origen)) CopiarCarpeta(subcarpeta, Path.Combine(destino, Path.GetFileName(subcarpeta)));
        }
    }
}
