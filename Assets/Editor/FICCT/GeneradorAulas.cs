using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorAulas
    {
        public static Transform Crear(Transform piso, int nivel, int numero, int ala, int modulo)
        {
            var aula = Grupo("Aula_" + numero, piso,
                new Vector3(ala == 0 ? -C.CentroAla : C.CentroAla, 0, C.CentroModulo(modulo)), ala == 0 ? 0 : 180);
            bool laboratorio = nivel == 4;
            Marca(aula, TipoElementoFICCT.Aula, nivel, numero, laboratorio);
            var estructura = Grupo("Estructura", aula);
            var ventanas = Grupo("Ventanas", aula);
            var puerta = Grupo("Puerta", aula, new Vector3(C.anchoAula / 2, 0, -4.1f));
            Marca(puerta, TipoElementoFICCT.PuertaAula, nivel, numero);
            var docente = Grupo("MobiliarioDocente", aula);
            var estudiantes = Grupo("MobiliarioEstudiantes", aula);
            var pc = laboratorio ? Grupo("Computadoras", aula) : null;
            var luces = Grupo("Iluminacion", aula);
            var decoracion = Grupo("Decoracion", aula);

            float x = C.anchoAula / 2;
            float z = C.largoAula / 2;
            float h = C.alturaInterior;
            float g = C.grosorPared;
            Caja("ParedFrontal_SinPuerta", estructura, new Vector3(0, h / 2, z), new Vector3(C.anchoAula + g, h, g), M["Pared"]);
            Caja("ParedPosterior", estructura, new Vector3(0, h / 2, -z), new Vector3(C.anchoAula + g, h, g), M["Pared"]);
            Caja("TechoBlanco", estructura, new Vector3(0, h + 0.05f, 0), new Vector3(C.anchoAula, 0.1f, C.largoAula), M["Pared"]);
            // Abertura lateral REAL, desde -4.1 - ancho/2 hasta -4.1 + ancho/2.
            float inicio = -4.1f - C.anchoPuerta / 2;
            float fin = -4.1f + C.anchoPuerta / 2;
            Caja("ParedDerecha_Posterior", estructura, new Vector3(x, h / 2, (-z + inicio) / 2), new Vector3(g, h, inicio + z), M["Pared"]);
            Caja("ParedDerecha_BandaInferior", estructura, new Vector3(x, 1.225f, (fin + z) / 2), new Vector3(g, 2.45f, z - fin), M["Pared"]);
            Caja("ParedDerecha_BandaSuperior", estructura, new Vector3(x, (2.95f + h) / 2, (fin + z) / 2), new Vector3(g, h - 2.95f, z - fin), M["Pared"]);
            Caja("DintelPuerta", estructura, new Vector3(x, (h + C.altoPuerta) / 2, -4.1f), new Vector3(g, h - C.altoPuerta, C.anchoPuerta), M["Pared"]);
            // Tragaluces superiores con aberturas reales, sin pared opaca detrás del vidrio.
            float bordeAnterior = fin;
            for (int i = 0; i < 3; i++)
            {
                float centro = -2 + i * 2.3f;
                float borde = centro - 0.75f;
                Caja("MachonTragaluz", estructura, new Vector3(x, 2.7f, (bordeAnterior + borde) / 2), new Vector3(g, 0.5f, borde - bordeAnterior), M["Pared"]);
                foreach (float y in new[] { 2.48f, 2.92f })
                    Caja("MarcoTragaluzHorizontal", ventanas, new Vector3(x, y, centro), new Vector3(g, 0.06f, 1.5f), M["Metal"], false);
                foreach (float dz in new[] { -0.73f, 0.73f })
                    Caja("MarcoTragaluzVertical", ventanas, new Vector3(x, 2.7f, centro + dz), new Vector3(g, 0.5f, 0.04f), M["Metal"], false);
                Caja("CristalTragaluz", ventanas, new Vector3(x, 2.7f, centro), new Vector3(0.035f, 0.5f, 1.5f), M["Vidrio"]);
                bordeAnterior = centro + 0.75f;
            }
            Caja("MachonTragaluzFinal", estructura, new Vector3(x, 2.7f, (bordeAnterior + z) / 2), new Vector3(g, 0.5f, z - bordeAnterior), M["Pared"]);
            ParedVentanas(estructura, ventanas, -x, z, h, g);
            PuertaAbierta(puerta);
            Letrero("AULA " + numero + (laboratorio ? " · LAB" : ""), aula,
                new Vector3(x + g / 2 + 0.05f, 2.48f, -4.1f), 1.65f, -90);
            GeneradorMobiliario.Pizarra(aula, new Vector3(1.15f, 1.85f, z - g / 2 - 0.08f), marcar: true);
            Instancia(GeneradorMobiliario.Prefab("MesaUniversitaria"), docente, new Vector3(-2.5f, 0, 3.7f), "EscritorioDocente");
            Instancia(GeneradorMobiliario.Prefab("SillaUniversitaria"), docente, new Vector3(-2.5f, 0, 4.45f), "SillaDocente", 180);
            GeneradorMobiliario.MesasEstudiantes(estudiantes, pc, laboratorio);
            if (laboratorio)
            {
                var equipo = Instancia(GeneradorMobiliario.Prefab("Computadora"), pc, new Vector3(-2.5f, 0.8f, 3.7f), "PC_Docente", 180);
                Marca(equipo, TipoElementoFICCT.Computadora, laboratorio: true);
            }
            foreach (float lx in new[] { -2.2f, 2.2f })
                foreach (float lz in new[] { -2, 1.5f })
                    Instancia(GeneradorMobiliario.Prefab("LuminariaLED"), luces, new Vector3(lx, h - 0.05f, lz), "PanelLED");
            Instancia(GeneradorMobiliario.Prefab("Ventilador"), decoracion, new Vector3(-1, h, 0), "VentiladorTecho");
            var proyector = Grupo("ProyectorHaciaFrente", decoracion, new Vector3(0.6f, h - 0.35f, -0.7f));
            Caja("CuerpoBlanco", proyector, Vector3.zero, new Vector3(0.36f, 0.16f, 0.3f), M["Blanco"], false);
            Caja("LenteFrontal", proyector, new Vector3(0.08f, 0, 0.16f), new Vector3(0.09f, 0.09f, 0.035f), M["Negro"], false);
            Caja("SoporteTecho", proyector, new Vector3(0, 0.18f, 0), new Vector3(0.04f, 0.3f, 0.04f), M["Metal"], false);
            Caja("AireAcondicionado", decoracion, new Vector3(-1.8f, 2.65f, z - 0.24f), new Vector3(1.05f, 0.3f, 0.25f), M["Blanco"], false);
            Caja("RejillaAC", decoracion, new Vector3(-1.8f, 2.58f, z - 0.38f), new Vector3(0.9f, 0.06f, 0.02f), M["Metal"], false);
            Caja("Interruptor", decoracion, new Vector3(x - 0.13f, 1.2f, -3.3f), new Vector3(0.035f, 0.12f, 0.08f), M["Blanco"], false);
            for (int i = 0; i < 3; i++)
                Caja("Enchufe", decoracion, new Vector3(-x + 0.13f, 0.35f, -2 + i * 2), new Vector3(0.035f, 0.1f, 0.14f), M["Blanco"], false);
            return aula;
        }

        static void PuertaAbierta(Transform puerta)
        {
            float a = C.anchoPuerta;
            foreach (float lado in new[] { -1, 1 })
                Caja("Jamba", puerta, new Vector3(0, C.altoPuerta / 2, lado * (a / 2 + 0.025f)), new Vector3(0.23f, C.altoPuerta, 0.05f), M["Metal"]);
            Caja("MarcoSuperior", puerta, new Vector3(0, C.altoPuerta + 0.025f, 0), new Vector3(0.23f, 0.05f, a + 0.1f), M["Metal"], false);
            // Abierta 180° hacia el corredor, pegada a la pared. No cruza el mobiliario.
            var hoja = Instancia(GeneradorMobiliario.Prefab("PuertaMadera"), puerta,
                new Vector3(C.grosorPared / 2 + 0.075f, 0, -a / 2), "HojaAbierta_180", 180);
            hoja.localScale = new Vector3(1, C.altoPuerta / 2.15f, a / 1.1f);
        }

        static void ParedVentanas(Transform estructura, Transform ventanas, float x, float z, float h, float g)
        {
            Caja("AntepechoIzquierdo", estructura, new Vector3(x, 0.52f, 0), new Vector3(g, 1.04f, z * 2), M["Pared"]);
            Caja("DintelVentanales", estructura, new Vector3(x, (2.65f + h) / 2, 0), new Vector3(g, h - 2.65f, z * 2), M["Pared"]);
            foreach (float extremo in new[] { -1, 1 })
                Caja("MachonVentana", estructura, new Vector3(x, 1.85f, extremo * (z - 0.4f)), new Vector3(g, 1.6f, 0.8f), M["Pared"]);
            float largo = z * 2 - 1.6f;
            for (int panel = 0; panel < 4; panel++)
            {
                float pz = -largo / 2 + (panel + 0.5f) * largo / 4;
                var v = Grupo("Ventanal_" + panel, ventanas, new Vector3(x, 1.85f, pz));
                Caja("Cristal", v, Vector3.zero, new Vector3(0.03f, 1.55f, largo / 4), M["Vidrio"]);
                foreach (float y in new[] { -0.8f, 0, 0.8f })
                    Caja("MarcoHorizontal", v, new Vector3(0, y, 0), new Vector3(0.1f, 0.045f, largo / 4), M["Metal"], false);
                Caja("MontanteVertical", v, new Vector3(0, 0, -largo / 8), new Vector3(0.1f, 1.6f, 0.05f), M["Metal"], false);
                if (panel == 1)
                    for (int rejilla = 0; rejilla < 4; rejilla++)
                        Caja("RejillaExteriorHorizontal", v, new Vector3(-0.09f, -0.45f + rejilla * 0.26f, 0),
                            new Vector3(0.06f, 0.035f, largo / 4), M["Metal"], false);
                for (int pliegue = 0; pliegue < 4; pliegue++)
                    Primitiva(PrimitiveType.Cylinder, "PliegueCortinaAzul", v,
                        new Vector3(0.18f + (pliegue % 2) * 0.025f, 0, -largo / 8 + 0.1f + pliegue * 0.075f),
                        new Vector3(0.09f, 0.81f, 0.09f), M["Cortina"], false);
            }
        }
    }
}
