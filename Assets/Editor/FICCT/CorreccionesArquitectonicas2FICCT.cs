using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    public static class CorreccionesArquitectonicas2FICCT
    {
        [MenuItem("FICCT/Heredado/Aplicar Correcciones Arquitectónicas 2 (bloqueado)", priority = 6)]
        public static void Aplicar()
        {
            if (ReconstruccionDefinitivaFICCT.HerramientaHeredada()) return;
            var actual = ValidadorFICCT.BuscarRaiz();
            if (actual != null && ValidadorRevision2FICCT.EstaAplicada(actual))
            {
                CorreccionesSectorSurFICCT.Aplicar();
                return; // Nunca volver a amueblar el auditorio incorrecto junto a LAB 46.
            }
            if (actual != null && actual.GetComponentsInChildren<FICCTElemento>(true).Any(e => e.tipo == TipoElementoFICCT.SectorSurAscensores))
            {
                EditorUtility.DisplayDialog("FICCT", "El sector sur ya tiene la nueva distribucion. Use FICCT > Aplicar Correccion Sector Sur Ascensores. La revision 2 no debe reinstalar el auditorio junto a LAB 46.", "Aceptar");
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("FICCT", "Detenga Play antes de corregir.", "Aceptar"); return; }
            var raiz = ValidadorFICCT.BuscarRaiz();
            if (raiz == null || raiz.gameObject.scene.path != GeneradorFICCT.RutaEscena)
            { EditorUtility.DisplayDialog("FICCT", "Abra y active Assets/Scenes/FICCT236.unity.", "Aceptar"); return; }
            int grupo = -1;
            string respaldo = null;
            try
            {
                var niveles = raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.Nivel).OrderBy(e => e.piso).ToArray();
                if (niveles.Length != 5 || !niveles.Select(n => n.piso).SequenceEqual(Enumerable.Range(0, 5)))
                    throw new InvalidOperationException("No se reconocen los cinco niveles únicos.");
                C = niveles[0].configuracion;
                if (C == null) throw new InvalidOperationException("Falta configuración.");
                C.Comprobar();
                var oficinas = raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.OficinaLateral).ToArray();
                if (oficinas.Length != 8 || oficinas.Any(e => e.piso < 1 || e.piso > 4))
                    throw new InvalidOperationException("Primero deben existir las ocho oficinas de la corrección anterior. No se alterará planta baja.");
                foreach (var piso in niveles)
                    if (piso.configuracion != C || Vector3.Distance(piso.transform.localPosition, new Vector3(0, piso.piso * C.separacionPisos, 0)) > 0.01f ||
                        Vector3.Distance(piso.transform.lossyScale, Vector3.one) > 0.001f || Quaternion.Angle(piso.transform.localRotation, Quaternion.identity) > 0.01f)
                        throw new InvalidOperationException("Se detectaron escalas/posiciones manuales de niveles incompatibles con la corrección localizada.");
                foreach (var nivel in niveles)
                {
                    var losa = nivel.transform.Find("Losas_SinCerrarHuecoEscalera/LosaCoreEsteYPasillo");
                    if (losa == null || Vector3.Distance(losa.localScale, new Vector3(C.BordeEdificio + C.anchoPasillo / 2, 0.24f, 14)) > 0.01f)
                        throw new InvalidOperationException("La losa actual no coincide con la configuración. No se construirá sobre un núcleo desconocido.");
                }
                GeneradorZonaAscensores.ComprobarConfiguracion(C);
                foreach (var nivel in niveles.Where(n => n.piso > 0)) GeneradorHallAscensores.ComprobarEnvolvente(nivel.transform, C, nivel.piso);
                foreach (var oficina in oficinas) GeneradorHallAscensores.ComprobarOficina(oficina, C);
                var edificio = raiz.Find("Edificio");
                var escaleras = edificio != null ? edificio.Find("Escaleras") : null;
                if (escaleras == null) throw new InvalidOperationException("No se reconoce el núcleo de escaleras.");
                var planSector = CorreccionesSectorSurFICCT.Preparar(raiz);

                if (!EditorUtility.DisplayDialog("Correcciones arquitectónicas 2 — alcance localizado",
                    "Se respaldan escena, scripts y recursos, y se guardan sus cambios actuales.\n\n" +
                    "Se amplian las 8 oficinas hasta los cierres norte/sur existentes, retirando su tabique lateral corto y prolongando piso, techo y frente de vidrio. " +
                    "Puertas, letreros y mobiliario quedan. Se retiran todos los chaflanes de HallAscensoresAjustado para liberar el paso, " +
                    "y la jerarquía Edificio/Escaleras completa, incluidos cambios manuales dentro de ella.\n\n" +
                    "Se incluye la nueva ampliacion SUR: P1 terraza, P2/P3 oficinas, P4 auditorio desde vestibulo. Se restauran los apoyos junto al LAB 46; los tres mastiles/banderas se desplazan juntos 10 m hacia -X.\n\n" +
                    "No se cambian aulas, laboratorios, baños, ascensores, mamparas academicas ni marquesina. ¿Continuar?", "Respaldar y aplicar", "Cancelar")) return;

                respaldo = Respaldar();
                if (!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar la escena antes de corregir.");
                File.Copy(GeneradorFICCT.RutaEscena, Path.Combine(respaldo, "FICCT236_ConCambiosManuales.unity"));
                var protegidos = CapturarProtegidos(raiz, niveles, oficinas, planSector);
                Fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (Fuente == null) throw new InvalidOperationException("Falta la fuente institucional.");
                M = new GeneradorMateriales();
                GeneradorMobiliario.Preparar();
                Undo.IncrementCurrentGroup(); grupo = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("FICCT correcciones localizadas 2");
                EditorUtility.DisplayProgressBar("FICCT", "Oficinas, hall, auditorio y núcleo frontal...", 0.3f);
                foreach (var oficina in oficinas)
                {
                    GeneradorHallAscensores.AmpliarOficinaRecta(oficina, true);
                    foreach (var t in oficina.transform.Cast<Transform>().Where(t => t.name == "FrenteBlancoConAbertura" || t.name == GeneradorHallAscensores.NombreFrente).ToArray())
                        Undo.DestroyObjectImmediate(t.gameObject);
                    GeneradorHallAscensores.FrenteOficina(oficina.transform, oficina.piso, true);
                }
                foreach (var nivel in niveles.Where(n => n.piso > 0))
                {
                    var frente = nivel.transform.Find(GeneradorZonaAscensores.NombreZona + "/FrenteComun");
                    if (frente == null) throw new InvalidOperationException("Falta frente de ascensores del piso " + nivel.piso);
                    foreach (var t in frente.Cast<Transform>().Where(t => t.name == GeneradorHallAscensores.NombreHall).ToArray()) Undo.DestroyObjectImmediate(t.gameObject);
                    GeneradorHallAscensores.Hall(frente, nivel.piso, true);
                }
                Undo.DestroyObjectImmediate(escaleras.gameObject);
                GeneradorEscaleras.Crear(edificio, true);
                CorreccionesSectorSurFICCT.Construir(planSector);
                foreach (var p in protegidos)
                    if (p.Key == null || EditorJsonUtility.ToJson(p.Key) != p.Value)
                        throw new InvalidOperationException("Cambió contenido protegido: " + (p.Key != null ? p.Key.name : "objeto eliminado") + ". Se revierte la operación.");
                Undo.FlushUndoRecordObjects();
                Physics.SyncTransforms();
                if (!ValidadorFICCT.Validar(raiz)) throw new InvalidOperationException("La validación encontró incidencias. Se revierte sólo esta operación; revise los mensajes detallados.");
                EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
                if (!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar la revisión 2.");
                Undo.CollapseUndoOperations(grupo); grupo = -1;
                Debug.Log("FICCT: revisión 2 guardada sin regenerar el edificio. Respaldo: " + respaldo + ". Compruebe el recorrido real en Play.", raiz);
                if (raiz.GetComponent<NavMeshSurface>()?.navMeshData != null)
                    Debug.LogWarning("NavMesh existente conservado, pero desactualizado: vuelva a hornear después de revisar escaleras, rejillas y auditorio.", raiz);
            }
            catch (Exception error)
            {
                if (grupo >= 0) { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); Physics.SyncTransforms(); }
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Revisión 2 interrumpida", error.Message + "\nRespaldo: " + respaldo + "\nNo se regeneró toda la facultad.", "Aceptar");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static Dictionary<Object, string> CapturarProtegidos(Transform raiz, FICCTElemento[] niveles, FICCTElemento[] oficinas, CorreccionesSectorSurFICCT.Plan plan)
        {
            var padres = new List<Transform>();
            foreach (string ruta in new[] { "Edificio/PlantaBaja", "Edificio/Ascensores", "Edificio/Fachada", "Edificio/Auditorio", "Exteriores", "Jugador", "HUD", "Emergencia", "PuntosNavegacion" })
                if (raiz.Find(ruta) != null) padres.Add(raiz.Find(ruta));
            padres.AddRange(raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.Aula || e.tipo == TipoElementoFICCT.Bano ||
                e.tipo == TipoElementoFICCT.Descanso || e.tipo == TipoElementoFICCT.MamparaAcademica).Select(e => e.transform));
            foreach (var oficina in oficinas)
                padres.AddRange(oficina.transform.Cast<Transform>().Where(t => t.name != "FrenteBlancoConAbertura" && t.name != GeneradorHallAscensores.NombreFrente &&
                    t.name != "ParedLateralBlanca" && t.name != "CeramicaOficina" && t.name != "TechoBlanco"));
            foreach (var nivel in niveles.Where(n => n.piso > 0))
            {
                var frente = nivel.transform.Find(GeneradorZonaAscensores.NombreZona + "/FrenteComun");
                if (frente != null) padres.AddRange(frente.Cast<Transform>().Where(t => t.GetComponent<FICCTElemento>()?.tipo == TipoElementoFICCT.ParedAscensores ||
                    t.GetComponent<FICCTElemento>()?.tipo == TipoElementoFICCT.BotoneraAscensor));
                if (nivel.transform.Find("Losas_SinCerrarHuecoEscalera") != null) padres.Add(nivel.transform.Find("Losas_SinCerrarHuecoEscalera"));
            }
            var resultado = new Dictionary<Object, string>();
            foreach (var t in padres.SelectMany(p => p.GetComponentsInChildren<Transform>(true)).Distinct().Where(t => !plan.sustituir.Any(s => t.IsChildOf(s))))
            {
                resultado[t.gameObject] = EditorJsonUtility.ToJson(t.gameObject);
                foreach (var c in t.GetComponents<Component>())
                    if (c != null && !(c is Transform && (plan.mover.ContainsKey(t) || niveles.Skip(1).Any(n => t == n.transform.Find("Losas_SinCerrarHuecoEscalera")))))
                        resultado[c] = EditorJsonUtility.ToJson(c);
            }
            var superficie = raiz.GetComponent<NavMeshSurface>();
            if (superficie != null) resultado[superficie] = EditorJsonUtility.ToJson(superficie);
            // En piso/techo de oficina solo se permite cambiar el Transform;
            // materiales, meshes, colliders y otros componentes siguen protegidos.
            foreach (var oficina in oficinas)
                foreach (string nombre in new[] { "CeramicaOficina", "TechoBlanco" })
                {
                    var acabado = oficina.transform.Find(nombre);
                    resultado[acabado.gameObject] = EditorJsonUtility.ToJson(acabado.gameObject);
                    foreach (var componente in acabado.GetComponents<Component>())
                        if (componente != null && !(componente is Transform)) resultado[componente] = EditorJsonUtility.ToJson(componente);
                }
            return resultado;
        }

        static string Respaldar()
        {
            string destino = GeneradorFICCT.RespaldarGenerado();
            foreach (string carpeta in new[] { "Assets/Editor/FICCT", "Assets/Scripts/FICCT" })
                foreach (string archivo in Directory.GetFiles(carpeta, "*", SearchOption.AllDirectories))
                {
                    string copia = Path.Combine(destino, archivo);
                    Directory.CreateDirectory(Path.GetDirectoryName(copia)); File.Copy(archivo, copia);
                }
            return destino;
        }
    }
}
