using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using static FICCT.Editor.FICCTObjetos;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    public static class CorreccionesSectorSurFICCT
    {
        internal sealed class Plan
        {
            public Transform[] pisos;
            public readonly List<Transform> sustituir = new List<Transform>();
            public readonly Dictionary<Transform, Vector3> mover = new Dictionary<Transform, Vector3>();
        }

        [MenuItem("FICCT/Heredado/Aplicar Correccion Sector Sur Ascensores (bloqueado)", priority = 7)]
        public static void Aplicar()
        {
            if (ReconstruccionDefinitivaFICCT.HerramientaHeredada()) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("FICCT", "Detenga Play antes de corregir.", "Aceptar"); return; }
            var raiz = ValidadorFICCT.BuscarRaiz();
            int grupo = -1;
            string respaldo = null;
            try
            {
                if (raiz == null || raiz.gameObject.scene.path != GeneradorFICCT.RutaEscena)
                    throw new InvalidOperationException("Abra y active Assets/Scenes/FICCT236.unity.");
                if (!ValidadorRevision2FICCT.EstaAplicada(raiz))
                    throw new InvalidOperationException("Se requiere la revision 2 previa de hall, oficinas y escaleras. No se regenerara la facultad.");
                var plan = Preparar(raiz);
                if (!EditorUtility.DisplayDialog("Sector sur de ascensores — correccion localizada",
                    "Se prolonga el edificio desde Z=-12 hacia -Z, junto a oficina B y al lado opuesto del corredor academico.\n\n" +
                    "P1: terraza abierta lateralmente (cubierta por P2). P2/P3: dos oficinas por piso con galeria propia. P4: salon auditorio con vestibulo desde el hall.\n\n" +
                    "Se retira el auditorio incorrecto de P4 y se restauran los dos modulos de apoyo. Los tres mastiles y banderas se desplazan juntos 10 m hacia -X en la explanada, conservando alineacion y separacion de 7 m. LAB 46, las 28 aulas, las ocho oficinas laterales, mamparas, ascensores, escaleras y marquesina de PB permanecen.\n\n" +
                    "En una repeticion se reemplaza el sector sur generado completo, incluidos cambios manuales en el mismo y en su auditorio. Se respaldan escena y recursos y se guardan los cambios actuales antes de aplicar. ¿Continuar?", "Respaldar y aplicar", "Cancelar")) return;
                respaldo = GeneradorFICCT.RespaldarGenerado();
                foreach (string carpeta in new[] { "Assets/Editor/FICCT", "Assets/Scripts/FICCT", "Tools" })
                    foreach (string archivo in Directory.GetFiles(carpeta, "*", SearchOption.AllDirectories))
                    {
                        string copia = Path.Combine(respaldo, archivo);
                        Directory.CreateDirectory(Path.GetDirectoryName(copia)); File.Copy(archivo, copia);
                    }
                if (!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar la escena antes de modificarla.");
                File.Copy(GeneradorFICCT.RutaEscena, Path.Combine(respaldo, "FICCT236_ConCambiosManuales.unity"));
                var protegidos = Capturar(raiz, plan);
                Fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (Fuente == null) throw new InvalidOperationException("Falta fuente institucional.");
                M = new GeneradorMateriales(); GeneradorMobiliario.Preparar();
                Undo.IncrementCurrentGroup(); grupo = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("FICCT sector sur: terraza, oficinas y salon auditorio");
                EditorUtility.DisplayProgressBar("FICCT", "Ampliando exclusivamente el sector sur de ascensores...", 0.4f);
                Construir(plan);
                foreach (var movimiento in plan.mover)
                    if (Vector3.Distance(movimiento.Key.localPosition, movimiento.Value) > 0.001f) throw new InvalidOperationException("No se completo el traslado conjunto de banderas.");
                foreach (var par in protegidos)
                    if (par.Key == null || Serializar(par.Key, plan) != par.Value)
                        throw new InvalidOperationException("Cambio de objeto protegido: " + (par.Key == null ? "objeto eliminado" : par.Key.name));
                Undo.FlushUndoRecordObjects(); Physics.SyncTransforms();
                if (!ValidadorFICCT.Validar(raiz)) throw new InvalidOperationException("La validacion fallo. Se revierte SOLO esta correccion; revise los errores con rutas y posiciones.");
                EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
                if (!EditorSceneManager.SaveScene(raiz.gameObject.scene)) throw new IOException("No se pudo guardar la ampliacion.");
                Undo.CollapseUndoOperations(grupo); grupo = -1;
                Debug.Log("FICCT: sector sur guardado. P1 terraza, P2/P3 oficinas, P4 salon auditorio. LAB 46 conservado. Respaldo: " + respaldo, raiz);
                if (raiz.GetComponent<NavMeshSurface>() != null)
                    Debug.LogWarning("FICCT: rehornee NavMesh despues de comprobar la ampliacion, el acceso desde hall y la evacuacion en Play.", raiz);
            }
            catch (Exception e)
            {
                if (grupo >= 0) { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); Physics.SyncTransforms(); }
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Sector sur interrumpido", e.Message + "\nRespaldo: " + respaldo, "Aceptar");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        internal static Plan Preparar(Transform raiz)
        {
            var niveles = raiz.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.Nivel).OrderBy(e => e.piso).ToArray();
            if (niveles.Length != 5 || !niveles.Select(e => e.piso).SequenceEqual(Enumerable.Range(0, 5))) throw new InvalidOperationException("Se requieren cinco niveles unicos.");
            C = niveles[0].configuracion;
            if (C == null) throw new InvalidOperationException("Falta configuracion.");
            C.Comprobar(); GeneradorZonaAscensores.ComprobarConfiguracion(C);
            if (Vector3.Distance(raiz.lossyScale, Vector3.one) > 0.001f) throw new InvalidOperationException("No se admite escala manual de la facultad.");
            var plan = new Plan { pisos = niveles.Select(e => e.transform).ToArray() };
            PrepararBanderas(raiz, plan);
            foreach (var n in niveles)
                if (n.configuracion != C || Vector3.Distance(n.transform.localPosition, new Vector3(0, n.piso * C.separacionPisos, 0)) > 0.01f || Quaternion.Angle(n.transform.localRotation, Quaternion.identity) > 0.01f || Vector3.Distance(n.transform.localScale, Vector3.one) > 0.001f)
                    throw new InvalidOperationException("Pose/configuracion no reconocida en P" + n.piso);
            for (int i = 1; i <= 4; i++)
            {
                var piso = plan.pisos[i];
                GeneradorHallAscensores.ComprobarEnvolvente(piso, C, i);
                if (piso.Cast<Transform>().Count(t => t.name == GeneradorSectorSurFICCT.Nombre) > 1) throw new InvalidOperationException("Sector sur duplicado en P" + i);
                var sector = piso.Find(GeneradorSectorSurFICCT.Nombre);
                if (sector != null && !GeneradorSectorSurFICCT.EstaAplicada(piso)) throw new InvalidOperationException("Sector sur ajeno; no se sobrescribe en P" + i);
                if (sector != null) plan.sustituir.Add(sector);
                var ventana = piso.Find("Losas_SinCerrarHuecoEscalera/VentanalSurCoreEste");
                if (sector != null && ventana != null) throw new InvalidOperationException("P" + i + ": sector sur y antiguo ventanal superpuestos.");
                if (ventana != null) plan.sustituir.Add(ventana);
            }
            var auds = plan.pisos[4].Cast<Transform>().Where(t => t.name == "Auditorio" || t.GetComponent<FICCTElemento>()?.tipo == TipoElementoFICCT.Auditorio).ToArray();
            if (auds.Length > 1) throw new InvalidOperationException("Auditorios duplicados en P4; no se eliminan automaticamente.");
            if (auds.Length == 1)
            {
                var aud = auds[0];
                bool antigua = Vector3.Distance(aud.localPosition, new Vector3(C.CentroAla, 0, (C.CentroModulo(2) + C.CentroModulo(3)) / 2)) < 0.01f && Quaternion.Angle(aud.localRotation, Quaternion.identity) < 0.01f;
                bool nueva = GeneradorSectorSurFICCT.EstaAplicada(plan.pisos[4]) && Vector3.Distance(aud.localPosition, new Vector3(GeneradorSectorSurFICCT.CentroX, 0, GeneradorSectorSurFICCT.FrenteAuditorio - GeneradorAuditorioPiso4.Fondo / 2)) < 0.01f && Quaternion.Angle(aud.localRotation, Quaternion.Euler(0, 180, 0)) < 0.01f;
                if ((!antigua && !nueva) || aud.GetComponentInChildren<FICCTAuditorio>(true) == null || Vector3.Distance(aud.localScale, Vector3.one) > 0.001f)
                    throw new InvalidOperationException("Auditorio con implantacion no reconocida: " + GeometriaMamparasFICCT.Ruta(aud));
                plan.sustituir.Add(aud);
            }
            Physics.SyncTransforms();
            for (int i = 1; i <= 4; i++)
            {
                var piso = plan.pisos[i];
                // No ignorar arboles, objetos externos ni geometria ajena al edificio.
                ComprobarVolumen(piso, new Vector3(GeneradorSectorSurFICCT.CentroX, C.alturaInterior / 2, (GeneradorSectorSurFICCT.Norte + GeneradorSectorSurFICCT.Sur) / 2),
                    new Vector3((GeneradorSectorSurFICCT.Este - GeneradorSectorSurFICCT.Oeste) / 2 - 0.15f, C.alturaInterior / 2 - 0.15f, (GeneradorSectorSurFICCT.Norte - GeneradorSectorSurFICCT.Sur) / 2 - 0.15f), plan, "P" + i + " ampliacion sur");
                ComprobarVolumen(piso, new Vector3((GeneradorSectorSurFICCT.PortalIzq + GeneradorSectorSurFICCT.PortalDer) / 2, 1.2f, -12),
                    new Vector3((GeneradorSectorSurFICCT.PortalDer - GeneradorSectorSurFICCT.PortalIzq) / 2 - 0.1f, 1.05f, 0.35f), plan, "P" + i + " portal desde hall");
            }
            for (int modulo = 2; modulo <= 3; modulo++)
                if (plan.pisos[4].Find("ApoyoLaboratorios_" + modulo) == null)
                    ComprobarVolumen(plan.pisos[4], new Vector3(C.CentroAla, C.alturaInterior / 2, C.CentroModulo(modulo)), new Vector3(C.anchoAula / 2 - 0.2f, C.alturaInterior / 2 - 0.2f, C.largoAula / 2 - 0.2f), plan, "P4 recuperacion apoyo " + modulo);
            return plan;
        }

        static void ComprobarVolumen(Transform piso, Vector3 centro, Vector3 mitad, Plan plan, string zona)
        {
            foreach (var col in Physics.OverlapBox(piso.TransformPoint(centro), mitad, piso.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (!plan.sustituir.Any(t => col.transform.IsChildOf(t)) && !plan.mover.Keys.Any(t => col.transform.IsChildOf(t)) && col.GetComponentInParent<ControladorPrimeraPersona>() == null)
                    throw new InvalidOperationException(zona + ": geometria ajena en " + GeometriaMamparasFICCT.Ruta(col.transform) + "; posicion=" + col.transform.position.ToString("F4") + "; centro=" + col.bounds.center.ToString("F4") + ". No se elimina ni se atraviesa.");
        }

        internal static void Construir(Plan plan)
        {
            foreach (var par in plan.mover)
            {
                Undo.RecordObject(par.Key, "Trasladar fila de mastiles y banderas en conjunto");
                par.Key.localPosition = par.Value;
            }
            foreach (var t in plan.sustituir) Undo.DestroyObjectImmediate(t.gameObject);
            for (int i = 1; i <= 4; i++) GeneradorSectorSurFICCT.Crear(plan.pisos[i], i, true);
            for (int modulo = 2; modulo <= 3; modulo++)
                if (plan.pisos[4].Find("ApoyoLaboratorios_" + modulo) == null) GeneradorEdificio.RestaurarApoyo(plan.pisos[4], modulo, true);
            GeneradorAuditorioPiso4.Crear(plan.pisos[4], true);
        }

        static Dictionary<Object, string> Capturar(Transform raiz, Plan plan)
        {
            var resultado = new Dictionary<Object, string>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true).Where(t => !plan.sustituir.Any(s => t.IsChildOf(s))))
            {
                resultado[t.gameObject] = Serializar(t.gameObject, plan);
                foreach (var c in t.GetComponents<Component>()) if (c != null) resultado[c] = Serializar(c, plan);
            }
            return resultado;
        }

        static string Serializar(Object objeto, Plan plan)
        {
            var t = objeto as Transform;
            if (t != null && plan.mover.ContainsKey(t))
                return t.localRotation.ToString("F6") + t.localScale.ToString("F6") + t.parent.GetHashCode();
            // Solo estas listas de hijos cambian; su pose, padre y componentes siguen protegidos.
            if (t != null && (plan.pisos.Contains(t) || plan.pisos.Skip(1).Any(p => t == p.Find("Losas_SinCerrarHuecoEscalera"))))
                return t.localPosition.ToString("F6") + t.localRotation.ToString("F6") + t.localScale.ToString("F6") + (t.parent != null ? t.parent.GetHashCode().ToString() : "0");
            return EditorJsonUtility.ToJson(objeto);
        }

        static void PrepararBanderas(Transform raiz, Plan plan)
        {
            var exterior = raiz.Find("Exteriores");
            if (exterior == null) throw new InvalidOperationException("No se reconoce la explanada.");
            var mastiles = exterior.Cast<Transform>().Where(t => t.name == "MastilBandera").OrderBy(t => t.localPosition.x).ToArray();
            if (mastiles.Length != 3) throw new InvalidOperationException("Se requieren los tres mastiles originales.");
            bool trasladados = Mathf.Abs(mastiles[0].localPosition.x + 17) < 0.01f;
            for (int i = 0; i < 3; i++)
            {
                float x = -7 + i * 7;
                var bandera = exterior.Find("BanderaDecorativa_" + i);
                var col = mastiles[i].GetComponent<BoxCollider>();
                if (bandera == null || col == null || Vector3.Distance(mastiles[i].localPosition, new Vector3(x - (trasladados ? 10 : 0), 2.6f, -28)) > 0.01f ||
                    Vector3.Distance(mastiles[i].localScale, new Vector3(0.06f, 6, 0.06f)) > 0.001f || Quaternion.Angle(mastiles[i].localRotation, Quaternion.identity) > 0.01f ||
                    Vector3.Distance(bandera.localPosition, new Vector3(x + 0.6f - (trasladados ? 10 : 0), 4.6f, -28)) > 0.01f)
                    throw new InvalidOperationException("Mastil/bandera " + i + " con pose no reconocida. No se cambia su apariencia.");
                plan.mover[mastiles[i]] = new Vector3(x - 10, 2.6f, -28);
                plan.mover[bandera] = new Vector3(x - 9.4f, 4.6f, -28);
            }
            Physics.SyncTransforms();
            foreach (var mastil in mastiles)
            {
                var destino = exterior.TransformPoint(plan.mover[mastil]) + exterior.right * 0.6f;
                foreach (var col in Physics.OverlapBox(destino, new Vector3(0.75f, 3, 0.15f), exterior.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (!mastiles.Any(t => col.transform.IsChildOf(t)) && col.name != "SueloExterior" && col.name != "Cesped" && col.GetComponentInParent<ControladorPrimeraPersona>() == null && col.bounds.max.y > exterior.TransformPoint(new Vector3(0, -0.35f, 0)).y)
                        throw new InvalidOperationException("Destino de banderas ocupado por " + GeometriaMamparasFICCT.Ruta(col.transform) + "; posicion=" + col.transform.position.ToString("F4"));
            }
        }
    }
}
