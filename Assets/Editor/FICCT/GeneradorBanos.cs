using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorBanos
    {
        public static void Crear(Transform piso, int nivel)
        {
            // Caminando hacia +Z: hombres a -X (izquierda), mujeres a +X (derecha).
            for (int lado = 0; lado < 2; lado++)
            {
                float signo = lado == 0 ? -1 : 1;
                float ancho = C.BordeEdificio - 0.35f;
                var bano = Grupo(lado == 0 ? "BanoHombres" : "BanoMujeres", piso,
                    new Vector3(signo * (ancho / 2 + 0.1f), 0, C.FinAulas + 5));
                Marca(bano, TipoElementoFICCT.Bano, nivel, lado, descripcion: lado == 0 ? "Hombres, izquierda mirando +Z" : "Mujeres, derecha mirando +Z");
                float h = C.alturaInterior;
                float a = ancho / 2;
                Caja("ParedPosterior", bano, new Vector3(0, h / 2, 3), new Vector3(ancho, h, 0.2f), M["Pared"]);
                foreach (float x in new[] { -a, a })
                    Caja("ParedLateral", bano, new Vector3(x, h / 2, 0), new Vector3(0.2f, h, 6), M["Pared"]);
                foreach (float x in new[] { -(a + 0.65f) / 2, (a + 0.65f) / 2 })
                    Caja("FrenteConAbertura", bano, new Vector3(x, h / 2, -3), new Vector3(a - 0.65f, h, 0.2f), M["Pared"]);
                Caja("Dintel", bano, new Vector3(0, 2.7f, -3), new Vector3(1.3f, 1, 0.2f), M["Pared"]);
                var hoja = Instancia(GeneradorMobiliario.Prefab("PuertaMadera"), bano, new Vector3(-0.7f, 0, -3.15f), "PuertaAbierta", 180);
                hoja.localScale = new Vector3(1, 1, 1.15f);
                Letrero(lado == 0 ? "HOMBRES" : "MUJERES", bano, new Vector3(0, 2.5f, -3.13f), 1.8f);
                Caja("Techo", bano, new Vector3(0, h, 0), new Vector3(ancho, 0.12f, 6), M["Pared"]);
                for (int i = 0; i < 3; i++)
                {
                    float x = -2.4f + i * 1.65f;
                    var wc = Grupo("Cubiculo_" + (i + 1), bano, new Vector3(x, 0, 1.7f));
                    Primitiva(PrimitiveType.Sphere, "TazaInodoro", wc, new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.5f, 0.7f), M["Blanco"]);
                    Caja("Cisterna", wc, new Vector3(0, 0.6f, 0.35f), new Vector3(0.5f, 0.65f, 0.2f), M["Blanco"]);
                    Caja("Division", wc, new Vector3(-0.72f, 1, 0), new Vector3(0.06f, 2, 2.1f), M["Beige"]);
                    Caja("PuertaCubiculo", wc, new Vector3(0, 1.1f, -1), new Vector3(1.2f, 1.8f, 0.05f), M["Beige"]);
                }
                for (int i = 0; i < 2; i++)
                {
                    float x = -a + 0.45f;
                    float z = -1.8f + i * 1.2f;
                    Caja("Lavamanos", bano, new Vector3(x, 0.85f, z), new Vector3(0.7f, 0.16f, 0.8f), M["Blanco"]);
                    Caja("Pileta", bano, new Vector3(x, 0.94f, z), new Vector3(0.44f, 0.025f, 0.53f), M["Metal"], false);
                    Caja("Grifo", bano, new Vector3(x - 0.2f, 1.02f, z), new Vector3(0.04f, 0.18f, 0.04f), M["Metal"], false);
                    Caja("EspejoRepresentado", bano, new Vector3(-a + 0.12f, 1.6f, z), new Vector3(0.025f, 0.8f, 0.75f), M["Metal"], false);
                }
                Instancia(GeneradorMobiliario.Prefab("LuminariaLED"), bano, new Vector3(0, h - 0.08f, 0), "LED_Bano");
            }
        }
    }
}
