using System;
using UnityEditor;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorMamparas
    {
        // La hoja abierta 180° del aula 11 llega hasta Z=1.27: no situar aquí la mampara.
        public const float CentroZ = 0.65f;
        public const float CentroPerfil = 0.16f;
        public const float Holgura = 0.04f;
        public const float PerfilExterior = 0.06f;
        public static float Semiancho(float hoja) => CentroPerfil / 2 + 2 * hoja + 3 * Holgura + PerfilExterior;
        // Desplazar sólo el acceso ampliado al este evita el letrero existente de escalera.
        public static Vector3 Posicion(FICCTConfiguracion c) => new Vector3(
            Mathf.Max(0, Semiancho(c.anchoHojaMampara) - c.anchoPasillo / 2 - 0.06f), 0, CentroZ);

        public static void ComprobarConfiguracion(FICCTConfiguracion c)
        {
            if (c.anchoHojaMampara < 0.8f || c.anchoHojaMampara > 0.9f ||
                c.alturaHojaMampara < 2.1f || c.alturaHojaMampara > 2.2f ||
                c.anguloMampara < 85 || c.anguloMampara > 90 || c.alturaInterior < c.alturaHojaMampara + 0.3f)
                throw new InvalidOperationException("Mampara: hojas de 0.8–0.9 × 2.1–2.2 m, ángulo 85–90°. Revise Configuracion.asset.");
        }

        public static Transform Crear(Transform piso, int nivel, bool registrarUndo = false)
        {
            if (nivel == 0) return null;
            ComprobarConfiguracion(C);
            var t = Grupo("MamparaAccesoPasillo", piso, Posicion(C));
            try
            {
            Marca(t, TipoElementoFICCT.MamparaAcademica, nivel);
            float w = C.anchoHojaMampara, h = C.alturaHojaMampara;
            float s = Semiancho(w), alto = C.alturaInterior;
            var exterior = Grupo("MarcoExterior", t);
            foreach (float x in new[] { -s + PerfilExterior / 2, s - PerfilExterior / 2 })
                Caja("MontanteExterior", exterior, new Vector3(x, alto / 2, 0), new Vector3(PerfilExterior, alto, 0.09f), M["Metal"]);
            Caja("PerfilSuperior", exterior, new Vector3(0, alto - 0.03f, 0), new Vector3(2 * s, 0.06f, 0.09f), M["Metal"]);
            Caja("TravesanoSobrePuertas", exterior, new Vector3(0, h + 0.06f, 0), new Vector3(2 * s, 0.06f, 0.09f), M["Metal"]);
            var central = Grupo("MarcoCentral", t);
            Caja("MontanteCentral", central, new Vector3(0, alto / 2, 0), new Vector3(CentroPerfil, alto, 0.1f), M["Metal"]);
            var superiores = Grupo("VidriosSuperiores", t);
            float baseSuperior = h + 0.09f;
            float extremoSuperior = s - PerfilExterior;
            float divisionSuperior = (CentroPerfil / 2 + extremoSuperior) / 2;
            for (int i = 0; i < 4; i++)
            {
                float signo = i < 2 ? -1 : 1;
                bool panelExterior = i == 0 || i == 3;
                float inicio = panelExterior ? divisionSuperior + 0.02f : CentroPerfil / 2;
                float fin = panelExterior ? extremoSuperior : divisionSuperior - 0.02f;
                float x = signo * (inicio + fin) / 2;
                Caja("PanelFijoSuperior_" + (i + 1), superiores, new Vector3(x, (baseSuperior + alto - 0.06f) / 2, 0),
                    new Vector3(fin - inicio, alto - 0.06f - baseSuperior, 0.02f), M["VidrioAccesos"]);
                if (panelExterior)
                    Caja("DivisionVerticalSuperior_" + (i + 1), superiores, new Vector3(signo * divisionSuperior, (baseSuperior + alto) / 2, 0),
                        new Vector3(0.04f, alto - baseSuperior, 0.055f), M["Metal"]);
            }
            var izquierda = Grupo("ParIzquierdo", t);
            var derecha = Grupo("ParDerecho", t);
            float interior = CentroPerfil / 2 + Holgura;
            float extremo = interior + 2 * w + Holgura;
            var mampara = t.gameObject.AddComponent<FICCTMampara>();
            mampara.anguloApertura = C.anguloMampara;
            mampara.anchoHoja = w;
            mampara.alturaHoja = h;
            mampara.pivotes = new Transform[4];
            float[] bisagras = { -extremo, -interior, interior, extremo };
            for (int i = 0; i < 4; i++)
            {
                var pivote = CrearHoja(i < 2 ? izquierda : derecha, "PivotePuerta" + (i + 1),
                    new Vector3(bisagras[i], 0.02f, 0), w, h, i % 2 == 0);
                Marca(pivote, TipoElementoFICCT.HojaMampara, nivel, i + 1);
                mampara.pivotes[i] = pivote;
            }
            mampara.apertura = AperturaMampara.ParIzquierdoAbierto;
            mampara.AplicarApertura();
            // Ampliación ÚNICAMENTE entre la zona común y el inicio de las aulas (Z=2).
            var transicion = Grupo("ParedesTransicionAcceso", t);
            foreach (float signo in new[] { -1, 1 })
            {
                Vector3 a = new Vector3(signo * (s + C.grosorPared / 2), 0, 0);
                Vector3 b = new Vector3(signo * (C.anchoPasillo / 2 + C.grosorPared / 2) - t.localPosition.x, 0, 2 - CentroZ);
                if (signo < 0)
                {
                    // Retorno apartado de la manija de la puerta original, que también sobresale.
                    Vector3 codo = new Vector3(-C.anchoPasillo / 2 - C.grosorPared - t.localPosition.x, 0, 1.65f - CentroZ);
                    Retorno(transicion, a, codo, alto);
                    Retorno(transicion, codo, b, alto);
                }
                else Retorno(transicion, a, b, alto);
            }
            float limiteIzquierdo = Mathf.Min(t.localPosition.x - s - C.grosorPared, -C.anchoPasillo / 2 - 1.5f * C.grosorPared);
            if (limiteIzquierdo < -C.anchoPasillo / 2)
            {
                float extra = -C.anchoPasillo / 2 - limiteIzquierdo;
                Caja("TechoAmpliacionLocalIzquierda", transicion,
                    new Vector3((limiteIzquierdo - C.anchoPasillo / 2) / 2 - t.localPosition.x, alto + 0.05f, (2 - CentroZ) / 2),
                    new Vector3(extra, 0.1f, 2 - CentroZ), M["Pared"]);
            }
            // El ensanchamiento usa la losa existente; no modifica escaleras ni aulas.
            return t;
            }
            finally
            {
                if (registrarUndo) RegistrarJerarquiaCreada(t, "Crear mampara académica completa");
            }
        }

        static void Retorno(Transform padre, Vector3 a, Vector3 b, float alto)
        {
            var pared = Caja("ParedLateralDeTransicion", padre, (a + b) / 2 + Vector3.up * alto / 2,
                new Vector3(C.grosorPared, alto, Vector3.Distance(a, b)), M["Pared"]);
            pared.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        public static Transform CrearHoja(Transform padre, string nombre, Vector3 bisagra, float ancho, float alto, bool bisagraIzquierda)
        {
            var pivote = Grupo(nombre, padre, bisagra);
            float signo = bisagraIzquierda ? 1 : -1;
            var marco = Grupo("Marco", pivote);
            foreach (float x in new[] { 0.025f, ancho - 0.025f })
                Caja("PerfilVertical", marco, new Vector3(signo * x, alto / 2, 0), new Vector3(0.05f, alto, 0.045f), M["Metal"], false);
            foreach (float y in new[] { 0.025f, alto - 0.025f })
                Caja("PerfilHorizontal", marco, new Vector3(signo * ancho / 2, y, 0), new Vector3(ancho, 0.05f, 0.045f), M["Metal"], false);
            Caja("Vidrio", pivote, new Vector3(signo * ancho / 2, alto / 2, 0), new Vector3(ancho - 0.1f, alto - 0.1f, 0.015f), M["VidrioAccesos"], false);
            var manija = Grupo("Manija", pivote, new Vector3(signo * (ancho - 0.12f), 1.1f, -0.07f));
            Caja("TiradorVertical", manija, Vector3.zero, new Vector3(0.025f, 0.35f, 0.03f), M["Metal"], false);
            foreach (float y in new[] { -0.13f, 0.13f })
                Caja("SoporteTirador", manija, new Vector3(0, y, 0.025f), new Vector3(0.025f, 0.025f, 0.05f), M["Metal"], false);
            var colManija = manija.gameObject.AddComponent<BoxCollider>();
            colManija.center = new Vector3(0, 0, 0.0175f);
            colManija.size = new Vector3(0.025f, 0.35f, 0.065f);
            var col = Grupo("Collider", pivote).gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(signo * ancho / 2, alto / 2, 0);
            col.size = new Vector3(ancho, alto, 0.06f);
            foreach (var pieza in pivote.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(pieza.gameObject, 0);
            return pivote;
        }
    }
}
