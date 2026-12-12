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
    public static class CorreccionesArquitectonicasFICCT
    {
        public const string TextoVerdeIncorrecto = "PB / ESCALERAS ↓ · NO USAR ASCENSORES";
        public const string TextoRojoIncorrecto = "NO USAR EN INCENDIO";

        public static bool EsLetreroIncorrecto(string texto)
        {
            string normal = System.Text.RegularExpressions.Regex.Replace(texto ?? "", @"\s+", " ").Trim();
            return normal == TextoVerdeIncorrecto || normal == TextoRojoIncorrecto;
        }

        internal static Transform[] LetrerosIncorrectos(Transform raiz)
        {
            return raiz.GetComponentsInChildren<TMP_Text>(true).Where(t => EsLetreroIncorrecto(t.text))
                .Select(t => RaizLetrero(t.transform, raiz)).Distinct().ToArray();
        }

        static Transform RaizLetrero(Transform texto, Transform raiz)
        {
            for (var t = texto.parent; t != null && t != raiz; t = t.parent)
                if (t.name.StartsWith("Letrero_", StringComparison.Ordinal)) return t;
            // Sin una raíz conocida, se elimina sólo el texto, nunca un ambiente entero.
            return texto;
        }

        [MenuItem("FICCT/Heredado/Aplicar Correcciones Arquitectónicas (bloqueado)", priority = 5)]
        public static void Aplicar()
        {
            if (ReconstruccionDefinitivaFICCT.HerramientaHeredada()) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("FICCT", "Detenga Play para aplicar cambios permanentes.", "Aceptar");
                return;
            }
            var raiz = ValidadorFICCT.BuscarRaiz();
            if (raiz == null || raiz.gameObject.scene.path != GeneradorFICCT.RutaEscena)
            {
                EditorUtility.DisplayDialog("FICCT", "Abra y active Assets/Scenes/FICCT236.unity antes de aplicar las correcciones.", "Aceptar");
                return;
            }
            int grupoUndo = -1;
            string respaldo = null;
            try
            {
                var niveles = raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.Nivel).OrderBy(e => e.piso).ToArray();
                var ascensores = raiz.Find("Edificio/Ascensores");
                var residuos = BuscarResiduos(raiz);
                foreach (var residuo in residuos)
                    Debug.LogWarning("FICCT: residuo de corrección fallida, se retirará tras respaldo y confirmación: " + GeometriaMamparasFICCT.Ruta(residuo), residuo);
                ComprobarEscena(raiz, niveles, ascensores, residuos);
                C = niveles[0].configuracion;
                GeneradorZonaAscensores.ComprobarConfiguracion(C);
                if (!EditorUtility.DisplayDialog("Corrección localizada — conservar cambios propios",
                    "Se respaldarán escena, recursos y scripts ANTES de editar. Se guardarán también sus cambios actuales de esta escena.\n\n" +
                    "Se reemplazan únicamente los diez Frente_Piso_* de ascensores (incluidos cambios manuales dentro de ellos), " +
                    "VentanalCoreEste de pisos 1–4, los dos textos incorrectos y sus raíces Letrero_ con sus hijos. " +
                    "Si ya aplicó esta corrección, se reemplazan ZonaAscensoresCorregida y MamparaAccesoPasillo: sus ajustes manuales también quedan en el respaldo.\n\n" +
                    $"Restos reconocidos fuera de sus contenedores: {residuos.Length}. También se respaldarán y retirarán.\n\n" +
                    "Aulas, escaleras, balcones, oficinas administrativas de PB, entrada y exteriores se conservan. ¿Continuar?",
                    "Respaldar y aplicar", "Cancelar")) return;

                respaldo = RespaldarAntesDeAplicar();
                if (!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar el estado actual antes de corregir.");
                File.Copy(GeneradorFICCT.RutaEscena, Path.Combine(respaldo, "FICCT236_ConCambiosManuales.unity"));
                // Permite verificar que no se reconstruyó ni modificó contenido fuera del alcance anunciado.
                var protegidos = CapturarProtegidos(raiz, niveles);
                Fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (Fuente == null) throw new InvalidOperationException("No se encontró la fuente de señalización existente.");
                M = new GeneradorMateriales();
                GeneradorMobiliario.Preparar();
                Undo.IncrementCurrentGroup();
                grupoUndo = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Correcciones arquitectónicas FICCT");
                EditorUtility.DisplayProgressBar("FICCT", "Corrigiendo sólo el núcleo y los accesos académicos...", 0.4f);

                // Destruir primero señalización, luego contenedores: nunca dos veces el mismo objeto.
                foreach (var residuo in residuos) Undo.DestroyObjectImmediate(residuo.gameObject);
                foreach (var letrero in LetrerosIncorrectos(raiz)) Undo.DestroyObjectImmediate(letrero.gameObject);
                foreach (Transform ascensor in ascensores)
                    foreach (var frente in ascensor.Cast<Transform>().Where(t => EsFrenteConocido(t.name)).ToArray())
                        Undo.DestroyObjectImmediate(frente.gameObject);
                foreach (var nivel in niveles)
                {
                    var piso = nivel.transform;
                    foreach (var nombre in new[] { GeneradorZonaAscensores.NombreZona, "MamparaAccesoPasillo" })
                        foreach (var t in piso.Cast<Transform>().Where(t => t.name == nombre).ToArray()) Undo.DestroyObjectImmediate(t.gameObject);
                    if (nivel.piso > 0)
                    {
                        var losas = piso.Find("Losas_SinCerrarHuecoEscalera");
                        foreach (var t in losas.Cast<Transform>().Where(t => t.name == "VentanalCoreEste").ToArray())
                            Undo.DestroyObjectImmediate(t.gameObject);
                    }
                    GeneradorZonaAscensores.CrearNivel(piso, nivel.piso, ascensores, true);
                    if (nivel.piso > 0) GeneradorMamparas.Crear(piso, nivel.piso, true);
                }
                foreach (var gestor in raiz.GetComponentsInChildren<GestorEmergencia>(true))
                {
                    Undo.RecordObject(gestor, "Mantener incendio automático desactivado");
                    gestor.enabled = false;
                }
                foreach (var par in protegidos)
                    if (par.Key == null || EditorJsonUtility.ToJson(par.Key) != par.Value)
                        throw new InvalidOperationException("Se detectó una alteración fuera del alcance en: " + (par.Key != null ? par.Key.name : "objeto eliminado") + ". Se deshará la corrección.");
                if (BuscarResiduos(raiz).Length != 0) throw new InvalidOperationException("Quedaron restos de corrección fuera de su jerarquía. Se deshará la operación.");
                Undo.FlushUndoRecordObjects();
                Physics.SyncTransforms();
                if (!ValidadorFICCT.Validar(raiz)) throw new InvalidOperationException("La validación encontró incidencias; se deshará la corrección localizada.");
                EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
                if (!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar la corrección.");
                Undo.CollapseUndoOperations(grupoUndo);
                grupoUndo = -1;
                var superficie = raiz.GetComponent<NavMeshSurface>();
                if (superficie != null && superficie.navMeshData != null)
                    Debug.LogWarning("FICCT: el NavMesh existente quedó DESACTUALIZADO por oficinas, puertas y perfiles. Vuelva a hornear antes de comprobar rutas o usar agentes.", superficie);
                Debug.Log("Corrección localizada guardada. No es necesario regenerar toda la facultad. Respaldo: " + respaldo +
                    ". Revise en Play los nuevos accesos; la validación estructural no prueba jugabilidad.", raiz);
            }
            catch (Exception error)
            {
                if (grupoUndo >= 0)
                {
                    Undo.FlushUndoRecordObjects();
                    Undo.RevertAllDownToGroup(grupoUndo);
                    Physics.SyncTransforms();
                }
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Corrección interrumpida", error.Message + "\nRespaldo: " + respaldo +
                    "\nLos cambios de escena de la operación se deshacen. No se regeneró el edificio.", "Aceptar");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static bool EsFrenteConocido(string nombre) => Enumerable.Range(0, 5).Any(n => nombre == "Frente_Piso_" + n);

        static Transform[] BuscarResiduos(Transform raiz)
        {
            // Resources incluye objetos sin padre/ocultos que ya no están bajo FICCT236 tras un Undo fallido.
            // Exigir metadatos o la firma completa de geometría evita borrar objetos sólo por su nombre.
            return Resources.FindObjectsOfTypeAll<Transform>().Where(t =>
                t.gameObject.scene == raiz.gameObject.scene && (t.parent == null || t.IsChildOf(raiz)) &&
                (t.name == "BotoneraCentral_1" || t.name == "BotoneraCentral_2") && FirmaBotonera(t) &&
                !BajoZonaConocida(t, raiz)).Distinct().ToArray();
        }

        static bool FirmaBotonera(Transform t)
        {
            var marca = t.GetComponent<FICCTElemento>();
            if (marca != null && marca.tipo == TipoElementoFICCT.BotoneraAscensor && t.name == "BotoneraCentral_" + marca.numero) return true;
            // Undo antiguo puede haber perdido el componente, pero conserva los cuatro hijos reconocibles.
            return t.childCount == 4 && t.Find("PlacaMetalica") != null && t.Find("IndicadorVerdeDiscreto") != null &&
                t.Cast<Transform>().Count(h => h.name == "BotonLlamada") == 2;
        }

        static bool BajoZonaConocida(Transform t, Transform raiz)
        {
            for (var padre = t.parent; padre != null; padre = padre.parent)
                if (padre.name == GeneradorZonaAscensores.NombreZona && padre.IsChildOf(raiz)) return true;
            return false;
        }

        static void ComprobarEscena(Transform raiz, FICCTElemento[] niveles, Transform ascensores, Transform[] residuos)
        {
            if (niveles.Length != 5 || !niveles.Select(e => e.piso).SequenceEqual(Enumerable.Range(0, 5)) || niveles[0].configuracion == null)
                throw new InvalidOperationException("No se reconocen cinco niveles únicos y su configuración. No se editará la escena.");
            if (ascensores == null || ascensores.childCount != 2 || ascensores.Cast<Transform>().Any(t => t.GetComponent<FICCTElemento>()?.tipo != TipoElementoFICCT.Ascensor) ||
                !ascensores.Cast<Transform>().Select(t => t.GetComponent<FICCTElemento>().numero).OrderBy(n => n).SequenceEqual(new[] { 1, 2 }))
                throw new InvalidOperationException("Se requieren las dos raíces de ascensor existentes; no se crearán duplicados.");
            foreach (Transform ascensor in ascensores)
            {
                if (Vector3.Distance(ascensor.lossyScale, Vector3.one) > 0.001f)
                    throw new InvalidOperationException("Se detectó una escala manual en los ascensores. Revise ese cambio antes de aplicar automáticamente.");
                for (int n = 0; n < 5; n++)
                    if (ascensor.Cast<Transform>().Count(t => t.name == "Frente_Piso_" + n) != 1)
                        throw new InvalidOperationException("Falta un frente de ascensor o hay duplicados. No se intentará eliminar contenido desconocido.");
            }
            foreach (var nivel in niveles)
            {
                if (nivel.configuracion != niveles[0].configuracion ||
                    Vector3.Distance(nivel.transform.localPosition, new Vector3(0, nivel.piso * nivel.configuracion.separacionPisos, 0)) > 0.01f ||
                    Quaternion.Angle(nivel.transform.localRotation, Quaternion.identity) > 0.01f ||
                    Vector3.Distance(nivel.transform.lossyScale, Vector3.one) > 0.001f)
                    throw new InvalidOperationException("Los niveles o su configuración fueron movidos/escalados manualmente. No se adivinará una nueva distribución.");
                if (nivel.piso > 0 && nivel.transform.Find("Losas_SinCerrarHuecoEscalera") == null)
                    throw new InvalidOperationException("No se reconoce el núcleo de losas del piso " + nivel.piso);
                var losa = nivel.transform.Find("Losas_SinCerrarHuecoEscalera/LosaCoreEsteYPasillo");
                float b = nivel.configuracion.BordeEdificio, p = nivel.configuracion.anchoPasillo / 2;
                if (losa == null || Vector3.Distance(losa.localScale, new Vector3(b + p, 0.24f, 14)) > 0.01f ||
                    Vector3.Distance(losa.localPosition, new Vector3((b - p) / 2, -0.12f, -5)) > 0.01f)
                    throw new InvalidOperationException("Las medidas del núcleo existente no coinciden con Configuracion.asset. No se moverán paredes sobre un suelo desconocido.");
            }
            if (raiz.GetComponentsInChildren<FICCTElemento>(true).Count(e => e.tipo == TipoElementoFICCT.Aula) != 28)
                throw new InvalidOperationException("No se reconocen las 28 aulas originales; revise la escena antes de corregir.");
            Physics.SyncTransforms();
            foreach (var nivel in niveles)
            {
                var c = nivel.configuracion;
                float anchoFrente = GeneradorZonaAscensores.AnchoBloque + (nivel.piso > 0 ? 2 * c.anchoOficinaLateral : 0);
                var zonasAnteriores = nivel.transform.Cast<Transform>().Where(t => t.name == GeneradorZonaAscensores.NombreZona).ToArray();
                Vector3 centro = nivel.transform.TransformPoint(new Vector3(c.BordeEdificio - c.profundidadOficinaLateral / 2, c.alturaInterior / 2, GeneradorZonaAscensores.CentroZ));
                var ajenos = Physics.OverlapBox(centro, new Vector3(c.profundidadOficinaLateral / 2, c.alturaInterior / 2 - 0.06f, anchoFrente / 2),
                    nivel.transform.rotation, ~0, QueryTriggerInteraction.Ignore).Where(col => col.transform.IsChildOf(raiz) &&
                    !col.transform.IsChildOf(ascensores) && !zonasAnteriores.Any(z => col.transform.IsChildOf(z)) &&
                    !residuos.Any(r => col.transform.IsChildOf(r)) &&
                    col.GetComponentInParent<ControladorPrimeraPersona>() == null &&
                    col.transform != nivel.transform.Find("Losas_SinCerrarHuecoEscalera/VentanalCoreEste") &&
                    col.transform != nivel.transform.Find("Losas_SinCerrarHuecoEscalera/TechoCoreEste") &&
                    col.transform != nivel.transform.Find("Losas_SinCerrarHuecoEscalera/LosaCoreEsteYPasillo")).ToArray();
                if (ajenos.Length > 0)
                    throw new InvalidOperationException("Hay geometría ajena al generador en el frente a corregir del piso " + nivel.piso + ": " +
                        string.Join(", ", ajenos.Take(5).Select(col => col.name)) + ". No se eliminará; revise esa modificación manual antes de continuar.");
            }
        }

        static Dictionary<Object, string> CapturarProtegidos(Transform raiz, FICCTElemento[] niveles)
        {
            var padres = new List<Transform>();
            foreach (string ruta in new[] { "Edificio/PlantaBaja/Entrada", "Edificio/PlantaBaja/Oficinas", "Edificio/PlantaBaja/CPD", "Edificio/PlantaBaja/EspaciosComunes",
                "Edificio/Escaleras", "Edificio/Fachada", "Edificio/Auditorio", "Exteriores", "Jugador", "HUD" })
            {
                var t = raiz.Find(ruta);
                if (t != null) padres.Add(t);
            }
            padres.AddRange(niveles.SelectMany(n => n.GetComponentsInChildren<FICCTElemento>(true))
                .Where(e => e.tipo == TipoElementoFICCT.Aula || e.tipo == TipoElementoFICCT.Bano || e.tipo == TipoElementoFICCT.Descanso).Select(e => e.transform));
            var resultado = new Dictionary<Object, string>();
            foreach (var t in padres.SelectMany(p => p.GetComponentsInChildren<Transform>(true)).Distinct())
            {
                resultado[t.gameObject] = EditorJsonUtility.ToJson(t.gameObject);
                foreach (var c in t.GetComponents<Component>())
                    if (c != null) resultado[c] = EditorJsonUtility.ToJson(c);
            }
            return resultado;
        }

        static string RespaldarAntesDeAplicar()
        {
            string destino = GeneradorFICCT.RespaldarGenerado();
            foreach (string raiz in new[] { "Assets/Editor/FICCT", "Assets/Scripts/FICCT" })
                foreach (string archivo in Directory.GetFiles(raiz, "*", SearchOption.AllDirectories))
                {
                    string copia = Path.Combine(destino, archivo);
                    Directory.CreateDirectory(Path.GetDirectoryName(copia));
                    File.Copy(archivo, copia);
                }
            return destino;
        }
    }
}
