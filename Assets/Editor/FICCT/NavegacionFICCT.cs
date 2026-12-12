using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace FICCT.Editor
{
    public static class NavegacionFICCT
    {
        [MenuItem("FICCT/Hornear NavMesh de la facultad", priority = 30)]
        public static void HornearMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var raiz = ValidadorFICCT.BuscarRaiz();
            if (raiz == null || raiz.gameObject.scene.path != GeneradorFICCT.RutaEscena)
            {
                Debug.LogError("Abra primero la escena guardada Assets/Scenes/FICCT236.unity.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Hornear navegación", "Se respaldará la escena y se guardará su estado actual antes de hornear. Esto puede tardar. No es una prueba de jugabilidad.", "Respaldar y hornear", "Cancelar")) return;
            GeneradorFICCT.RespaldarGenerado();
            EditorSceneManager.SaveScene(raiz.gameObject.scene);
            Hornear(raiz.GetComponent<NavMeshSurface>());
        }

        internal static void Hornear(NavMeshSurface superficie)
        {
            try
            {
                EditorUtility.DisplayProgressBar("FICCT", "Horneando NavMesh con colliders y rampas...", 0.8f);
                var datosPrevios = superficie.navMeshData;
                superficie.BuildNavMesh();
                if (superficie.navMeshData == null || superficie.navMeshData == datosPrevios)
                    throw new InvalidOperationException("Unity no produjo datos nuevos de navegación.");
                if (!AssetDatabase.IsValidFolder(FICCTObjetos.Carpeta + "/Navegacion")) AssetDatabase.CreateFolder(FICCTObjetos.Carpeta, "Navegacion");
                string ruta = FICCTObjetos.Carpeta + "/Navegacion/NavMeshFICCT.asset";
                var anterior = AssetDatabase.LoadAssetAtPath<NavMeshData>(ruta);
                if (anterior != null)
                {
                    var nuevos = superficie.navMeshData;
                    superficie.RemoveData();
                    EditorUtility.CopySerialized(nuevos, anterior);
                    superficie.navMeshData = anterior;
                    superficie.AddData();
                    UnityEngine.Object.DestroyImmediate(nuevos);
                    EditorUtility.SetDirty(anterior);
                }
                else AssetDatabase.CreateAsset(superficie.navMeshData, ruta);
                EditorUtility.SetDirty(superficie);
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(superficie.gameObject.scene);
                Debug.Log("NavMesh guardado. Use FICCT > Comprobar rutas NavMesh y después recorra en Play.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("FICCT/Comprobar rutas NavMesh", priority = 31)]
        public static void ComprobarRutas()
        {
            var raiz = ValidadorFICCT.BuscarRaiz();
            if (raiz == null) return;
            var superficie = raiz.GetComponent<NavMeshSurface>();
            if (superficie == null || superficie.navMeshData == null) { Debug.LogWarning("Primero hornee NavMesh. No se comprobaron rutas."); return; }
            Physics.SyncTransforms();
            var puntos = raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.Punto).ToArray();
            var encuentro = puntos.Single(e => e.name == "PuntoEncuentroVirtual");
            var filtro = new NavMeshQueryFilter { agentTypeID = superficie.agentTypeID, areaMask = NavMesh.AllAreas };
            if (!Muestra(encuentro.transform.position, filtro, out var fin)) { Debug.LogError("Punto de encuentro fuera del NavMesh."); return; }
            int correctas = 0, fallos = 0;
            var origenes = puntos.Where(p => p.name.StartsWith("Interior_") || p.name.StartsWith("AccesoEscalera_") || p.name == "InicioJugador")
                .Concat(raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.SalidaVirtual));
            foreach (var punto in origenes)
            {
                var ruta = new NavMeshPath();
                bool bien = Muestra(punto.transform.position, filtro, out var inicio) &&
                    NavMesh.CalculatePath(inicio.position, fin.position, filtro, ruta) && ruta.status == NavMeshPathStatus.PathComplete;
                if (bien) correctas++;
                else { fallos++; Debug.LogWarning("Ruta NavMesh incompleta: " + punto.name, punto); }
            }
            Debug.Log($"Navegación: {correctas} rutas completas y {fallos} incompletas. Esto NO prueba movimiento del jugador, puertas ni comportamiento de agentes.");
        }

        static bool Muestra(Vector3 p, NavMeshQueryFilter filtro, out NavMeshHit hit)
        {
            return NavMesh.SamplePosition(p, out hit, 0.6f, filtro) && Mathf.Abs(hit.position.y - p.y) < 0.45f;
        }
    }
}
