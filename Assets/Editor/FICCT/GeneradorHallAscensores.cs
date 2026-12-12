using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorHallAscensores
    {
        public const string NombreFrente = "FrenteVidriado";
        public const string NombreHall = "HallAscensoresAjustado";

        // Planos interiores del muro existente de las aulas del ala este y del
        // ventanal sur (0.08 m). No se mueve ni duplica ninguno de esos cierres.
        public static float LimiteNorte(FICCTConfiguracion c) => 2 - c.grosorPared / 2;
        public const float LimiteSur = -12 + 0.04f;

        public static Vector2 LimitesOficina(FICCTConfiguracion c, int numero)
        {
            float a = c.anchoOficinaLateral / 2;
            float centro = GeneradorZonaAscensores.AnchoBloque / 2 + a;
            if (numero == 1) return new Vector2(GeneradorZonaAscensores.CentroZ - LimiteNorte(c) + centro, a);
            if (numero == 2) return new Vector2(-a, GeneradorZonaAscensores.CentroZ - LimiteSur - centro);
            throw new InvalidOperationException("Se requiere oficina lateral 1 o 2 para reconocer sus limites rectos.");
        }

        public static void ComprobarEnvolvente(Transform piso, FICCTConfiguracion c, int numeroPiso)
        {
            var norte = piso.Find("Aula_" + (numeroPiso * 10 + 5) + "/Estructura/ParedFrontal_SinPuerta")?.GetComponent<BoxCollider>();
            if (GeneradorSectorSurFICCT.EstaAplicada(piso))
            {
                if (!PlanoReconocido(norte, piso, new Vector3(c.CentroAla, c.alturaInterior / 2, 2),
                    new Vector3(c.anchoAula + c.grosorPared, c.alturaInterior, c.grosorPared)))
                    throw new InvalidOperationException("P" + numeroPiso + ": cierre norte de oficina no reconocido.");
                return; // El cierre sur se comprueba como portal a la ampliacion, no como ventanal ciego.
            }
            var sur = piso.Find("Losas_SinCerrarHuecoEscalera/VentanalSurCoreEste")?.GetComponent<BoxCollider>();
            if (!PlanoReconocido(norte, piso, new Vector3(c.CentroAla, c.alturaInterior / 2, 2),
                    new Vector3(c.anchoAula + c.grosorPared, c.alturaInterior, c.grosorPared)) ||
                !PlanoReconocido(sur, piso, new Vector3((c.BordeEdificio + c.anchoPasillo / 2) / 2, c.alturaInterior / 2, -12),
                    new Vector3(c.BordeEdificio - c.anchoPasillo / 2, c.alturaInterior, 0.08f)))
                throw new InvalidOperationException("P" + numeroPiso + ": no se reconocen los cierres norte/sur del hall. No se ampliaran oficinas sobre una envolvente desconocida.");
        }

        static bool PlanoReconocido(BoxCollider col, Transform piso, Vector3 centro, Vector3 tamano)
        {
            if (col == null || !col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy) return false;
            Vector3 min = Vector3.one * float.PositiveInfinity, max = Vector3.one * float.NegativeInfinity;
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                    foreach (float z in new[] { -1f, 1f })
                    {
                        Vector3 p = piso.InverseTransformPoint(col.transform.TransformPoint(col.center + Vector3.Scale(col.size / 2, new Vector3(x, y, z))));
                        min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                    }
            return Vector3.Distance((min + max) / 2, centro) < 0.01f && Vector3.Distance(max - min, tamano) < 0.01f;
        }

        public static void ComprobarOficina(FICCTElemento oficina, FICCTConfiguracion c)
        {
            var limites = LimitesOficina(c, oficina.numero);
            float signo = oficina.numero == 1 ? -1 : 1;
            if (oficina.piso < 1 || oficina.piso > 4 || Vector3.Distance(oficina.transform.localPosition,
                    new Vector3(signo * (GeneradorZonaAscensores.AnchoBloque / 2 + c.anchoOficinaLateral / 2), 0, 0)) > 0.01f ||
                Quaternion.Angle(oficina.transform.localRotation, Quaternion.identity) > 0.01f || Vector3.Distance(oficina.transform.localScale, Vector3.one) > 0.001f)
                throw new InvalidOperationException("Oficina con pose no reconocida: " + GeometriaMamparasFICCT.Ruta(oficina.transform));
            foreach (string nombre in new[] { "CeramicaOficina", "TechoBlanco" })
            {
                var t = oficina.transform.Find(nombre);
                float y = nombre == "CeramicaOficina" ? 0.005f : c.alturaInterior - 0.05f;
                float grosor = nombre == "CeramicaOficina" ? 0.02f : 0.1f;
                bool antigua = t != null && Vector3.Distance(t.localPosition, new Vector3(0, y, c.profundidadOficinaLateral / 2)) < 0.01f &&
                    Vector3.Distance(t.localScale, new Vector3(c.anchoOficinaLateral, grosor, c.profundidadOficinaLateral)) < 0.01f;
                bool recta = t != null && Vector3.Distance(t.localPosition, new Vector3((limites.x + limites.y) / 2, y, c.profundidadOficinaLateral / 2)) < 0.01f &&
                    Vector3.Distance(t.localScale, new Vector3(limites.y - limites.x, grosor, c.profundidadOficinaLateral)) < 0.01f;
                var col = t != null ? t.GetComponent<BoxCollider>() : null;
                if ((!antigua && !recta) || col == null || Vector3.Distance(col.size, Vector3.one) > 0.001f || col.center.sqrMagnitude > 0.000001f ||
                    Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.01f || oficina.transform.Cast<Transform>().Count(hijo => hijo.name == nombre) != 1)
                    throw new InvalidOperationException("Acabado de oficina no reconocido, no se sobrescribe: " + nombre + " P" + oficina.piso);
            }
            var lateral = oficina.transform.Find("ParedLateralBlanca");
            if (oficina.transform.Cast<Transform>().Count(hijo => hijo.name == "ParedLateralBlanca") > 1)
                throw new InvalidOperationException("Tabiques laterales duplicados en " + GeometriaMamparasFICCT.Ruta(oficina.transform));
            if (lateral != null && (lateral.GetComponent<BoxCollider>() == null ||
                lateral.childCount != 0 || Vector3.Distance(lateral.GetComponent<BoxCollider>().size, Vector3.one) > 0.001f ||
                lateral.GetComponent<BoxCollider>().center.sqrMagnitude > 0.000001f ||
                Vector3.Distance(lateral.localPosition, new Vector3(signo * c.anchoOficinaLateral / 2, c.alturaInterior / 2, c.profundidadOficinaLateral / 2)) > 0.01f ||
                Vector3.Distance(lateral.localScale, new Vector3(0.14f, c.alturaInterior, c.profundidadOficinaLateral)) > 0.01f ||
                Quaternion.Angle(lateral.localRotation, Quaternion.identity) > 0.01f))
                throw new InvalidOperationException("Tabique lateral de oficina modificado manualmente; no se eliminara sin adaptar la geometria.");
        }

        public static void AmpliarOficinaRecta(FICCTElemento oficina, bool undo)
        {
            var limites = LimitesOficina(C, oficina.numero);
            var lateral = oficina.transform.Find("ParedLateralBlanca");
            if (lateral != null)
            {
                if (undo) Undo.DestroyObjectImmediate(lateral.gameObject);
                else UnityEngine.Object.DestroyImmediate(lateral.gameObject);
            }
            foreach (string nombre in new[] { "CeramicaOficina", "TechoBlanco" })
            {
                var t = oficina.transform.Find(nombre);
                if (undo) Undo.RecordObject(t, "Ampliar acabado de oficina hasta el cierre existente");
                t.localPosition = new Vector3((limites.x + limites.y) / 2, t.localPosition.y, t.localPosition.z);
                t.localScale = new Vector3(limites.y - limites.x, t.localScale.y, t.localScale.z);
            }
        }

        public static Transform FrenteOficina(Transform oficina, int piso, bool undo = false)
        {
            var t = Grupo(NombreFrente, oficina);
            try
            {
                Marca(t, TipoElementoFICCT.OficinaVidriada, piso);
                int numero = oficina.GetComponent<FICCTElemento>().numero;
                var limites = LimitesOficina(C, numero);
                float h = C.alturaInterior, altoFrente = h - 0.1f;
                // Se conserva la puerta existente y su hueco de 1.15 m. Sólo cambia el cerramiento lateral.
                foreach (float lado in new[] { -1, 1 })
                {
                    float extremo = lado < 0 ? -limites.x : limites.y;
                    bool exterior = lado == (numero == 1 ? -1 : 1);
                    float inicio = 0.60f, fin = extremo - (exterior ? 0.04f : 0.12f);
                    Caja("VidrioLateralFijo", t, new Vector3(lado * (inicio + fin) / 2, h / 2, 0),
                        new Vector3(fin - inicio, h - 0.24f, 0.02f), M["VidrioAccesos"]);
                    Caja("MontanteAluminioExterior", t, new Vector3(lado * (extremo - (exterior ? 0.02f : 0.10f)), (0.02f + altoFrente) / 2, 0),
                        new Vector3(0.04f, altoFrente - 0.02f, 0.06f), M["Metal"]);
                    foreach (float y in new[] { 0.08f, 2.23f, altoFrente - 0.02f })
                        Caja("PerfilHorizontalLateral", t, new Vector3(lado * (inicio + fin) / 2, y, 0),
                            new Vector3(fin - inicio, 0.035f, 0.06f), M["Metal"]);
                }
                return t;
            }
            finally { if (undo) RegistrarJerarquiaCreada(t, "Frente ligero de oficina completo"); }
        }

        public static Transform Hall(Transform frente, int piso, bool undo = false)
        {
            if (piso == 0) return null;
            var t = Grupo(NombreHall, frente);
            try
            {
                // Marcador sin Renderer/Collider: la ampliacion libera superficie,
                // no la rellena. Las fachadas rectas llegan a los cierres existentes.
                Marca(t, TipoElementoFICCT.HallRedistribuido, piso, descripcion:
                    "Hall recto sin chaflanes. Oficinas ampliadas hasta muro norte y ventanal sur existentes; mampara y aulas intactas.");
                return t;
            }
            finally { if (undo) RegistrarJerarquiaCreada(t, "Ordenar extremos del hall"); }
        }
    }
}
