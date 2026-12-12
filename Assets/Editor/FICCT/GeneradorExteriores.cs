using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorExteriores
    {
        public static void Crear(Transform raiz)
        {
            var exterior = Grupo("Exteriores", raiz);
            Caja("TerrenoBase", exterior, new Vector3(0, -0.65f, 20), new Vector3(110, 0.5f, 115), M["Cesped"]);
            var plazuela = Grupo("Plazuela", exterior);
            Marca(plazuela, TipoElementoFICCT.Plazuela, descripcion: "Inspirada en Jenecherú; proporciones aproximadas");
            // Superficies con textura repetida: no un GameObject por adoquín.
            Caja("CaminoLargoAdoquinesRojos", plazuela, new Vector3(18, -0.45f, 19), new Vector3(6, 0.1f, 76), M["Adoquin"]);
            Caja("PlazaDeIngreso", plazuela, new Vector3(0, -0.45f, -24), new Vector3(40, 0.1f, 12), M["Adoquin"]);
            Caja("ConexionNorteSalidaAlternativa", plazuela, new Vector3(8, -0.45f, C.FinEdificio + 5), new Vector3(25, 0.1f, 4), M["Adoquin"]);
            Caja("CaminoAuditorio", plazuela, new Vector3(-22, -0.45f, 20), new Vector3(4, 0.1f, 26), M["Adoquin"]);
            Caja("ConexionOeste", plazuela, new Vector3(-19, -0.45f, -8), new Vector3(5, 0.1f, 24), M["Adoquin"]);
            var arboles = Grupo("Arboles", exterior);
            var jardineras = Grupo("Jardineras", exterior);
            var bancas = Grupo("Bancas", exterior);
            var faroles = Grupo("Faroles", exterior);
            for (int i = 0; i < 6; i++)
            {
                float z = -8 + i * 11;
                Jardin(jardineras, new Vector3(27, -0.4f, z), 5, 6);
                Instancia(GeneradorMobiliario.Prefab("ArbolTropical"), arboles, new Vector3(27, -0.4f, z), "ArbolPlazuela_" + i);
                Instancia(GeneradorMobiliario.Prefab("Banca"), bancas, new Vector3(22, -0.4f, z), "BancaPlazuela_" + i, 90);
                Farol(faroles, new Vector3(14, -0.4f, z));
                Caja("Drenaje", plazuela, new Vector3(15.3f, -0.393f, z), new Vector3(0.3f, 0.015f, 0.8f), M["Oscuro"], false);
                for (int j = 0; j < 5; j++)
                    Caja("RejillaDrenaje", plazuela, new Vector3(15.3f, -0.38f, z - 0.3f + j * 0.15f), new Vector3(0.3f, 0.01f, 0.025f), M["Metal"], false);
                if (i % 2 == 0) MesaAjedrez(plazuela, new Vector3(32, -0.4f, z));
            }
            for (int i = 0; i < 3; i++)
            {
                // Explanada de entrada: fila completa fuera de la ampliacion sur.
                float x = -17 + i * 7;
                Caja("MastilBandera", exterior, new Vector3(x, 2.6f, -28), new Vector3(0.06f, 6, 0.06f), M["Metal"]);
                var bandera = Grupo("BanderaDecorativa_" + i, exterior, new Vector3(x + 0.6f, 4.6f, -28));
                string[] colores = i == 0 ? new[] { "Rojo", "Amarillo", "Verde" } : i == 1 ? new[] { "Verde", "Blanco", "Verde" } : new[] { "Azul", "Blanco", "Azul" };
                for (int j = 0; j < 3; j++)
                    Caja("Franja", bandera, new Vector3(0, 0.3f - j * 0.3f, 0), new Vector3(1.2f, 0.3f, 0.025f), M[colores[j]], false);
            }
            Cancha(exterior);
            Estacionamiento(exterior);
            foreach (float x in new[] { -54.5f, 54.5f })
                Limite(exterior, new Vector3(x, 1.5f, 20), new Vector3(0.4f, 4, 115));
            foreach (float z in new[] { -37, 77 })
                Limite(exterior, new Vector3(0, 1.5f, z), new Vector3(110, 4, 0.4f));
        }

        static void Limite(Transform padre, Vector3 p, Vector3 tamano)
        {
            var objeto = Caja("LimiteExteriorInvisible", padre, p, tamano, M["Pared"]);
            objeto.GetComponent<Renderer>().enabled = false;
        }

        static void Jardin(Transform padre, Vector3 posicion, float ancho, float largo)
        {
            var t = Grupo("Jardinera", padre, posicion);
            Caja("Cesped", t, new Vector3(0, 0.04f, 0), new Vector3(ancho, 0.08f, largo), M["Cesped"]);
            foreach (float x in new[] { -ancho / 2, ancho / 2 })
                Caja("BordeConcreto", t, new Vector3(x, 0.12f, 0), new Vector3(0.16f, 0.24f, largo), M["Pared"]);
            foreach (float z in new[] { -largo / 2, largo / 2 })
                Caja("BordeConcreto", t, new Vector3(0, 0.12f, z), new Vector3(ancho, 0.24f, 0.16f), M["Pared"]);
        }

        static void MesaAjedrez(Transform padre, Vector3 posicion)
        {
            var t = Grupo("MesaAjedrez", padre, posicion);
            Caja("Pedestal", t, new Vector3(0, 0.4f, 0), new Vector3(1.4f, 0.8f, 0.7f), M["Adoquin"]);
            Caja("TableroConcreto", t, new Vector3(0, 0.85f, 0), new Vector3(2.1f, 0.15f, 1.1f), M["Pared"]);
            // Sólo 64 casillas por mesa, no miles de baldosas en el suelo.
            for (int x = 0; x < 8; x++)
                for (int z = 0; z < 8; z++)
                    Caja("Casilla", t, new Vector3((x - 3.5f) * 0.105f, 0.93f, (z - 3.5f) * 0.105f),
                        new Vector3(0.105f, 0.008f, 0.105f), M[(x + z) % 2 == 0 ? "Blanco" : "Negro"], false);
            foreach (float z in new[] { -1.1f, 1.1f })
                Instancia(GeneradorMobiliario.Prefab("Banca"), t, new Vector3(0, 0, z), "BancaAjedrez", z < 0 ? 180 : 0);
        }

        static void Farol(Transform padre, Vector3 posicion)
        {
            var t = Grupo("FarolNegro", padre, posicion);
            Primitiva(PrimitiveType.Cylinder, "Poste", t, new Vector3(0, 1.8f, 0), new Vector3(0.1f, 1.8f, 0.1f), M["Negro"]);
            Caja("Cabezal", t, new Vector3(0, 3.65f, 0), new Vector3(0.5f, 0.2f, 0.5f), M["Negro"], false);
            Caja("Difusor", t, new Vector3(0, 3.52f, 0), new Vector3(0.4f, 0.08f, 0.4f), M["LED"], false);
            Caja("Papelera", t, new Vector3(0.7f, 0.35f, 0), new Vector3(0.45f, 0.7f, 0.45f), M["Azul"]);
        }

        static void Cancha(Transform exterior)
        {
            var cancha = Grupo("Cancha", exterior, new Vector3(41, -0.4f, 29));
            Caja("SuperficieDeportivaVerde", cancha, new Vector3(0, -0.04f, 0), new Vector3(20, 0.08f, 30), M["Verde"]);
            foreach (float x in new[] { -9, 9 })
                Caja("LineaLateralBlanca", cancha, new Vector3(x, 0.008f, 0), new Vector3(0.08f, 0.01f, 28), M["Blanco"], false);
            foreach (float z in new[] { -14, 0, 14 })
                Caja("LineaBlanca", cancha, new Vector3(0, 0.008f, z), new Vector3(18, 0.01f, 0.08f), M["Blanco"], false);
            foreach (float z in new[] { -14, 14 })
            {
                foreach (float x in new[] { -2, 2 })
                    Caja("PostePorteria", cancha, new Vector3(x, 1, z), new Vector3(0.08f, 2, 0.08f), M["Blanco"]);
                Caja("TravesanoPorteria", cancha, new Vector3(0, 2, z), new Vector3(4, 0.08f, 0.08f), M["Blanco"]);
            }
            // Malla reconocible con barras finas, barrera física simplificada.
            foreach (float x in new[] { -10, 10 })
            {
                for (int i = 0; i <= 15; i++)
                    Caja("PosteCercado", cancha, new Vector3(x, 1.7f, -15 + i * 2), new Vector3(0.04f, 3.4f, 0.04f), M["Metal"], false);
                for (int i = 1; i < 9; i++)
                    Caja("AlambreHorizontal", cancha, new Vector3(x, i * 0.38f, 0), new Vector3(0.015f, 0.015f, 30), M["Metal"], false);
                var barrera = Caja("ColisionCercado", cancha, new Vector3(x, 1.7f, 0), new Vector3(0.1f, 3.4f, 30), M["Metal"]);
                barrera.GetComponent<Renderer>().enabled = false;
            }
            foreach (float z in new[] { -15, 15 })
            {
                for (int i = 0; i <= 10; i++)
                    Caja("PosteTestero", cancha, new Vector3(-10 + i * 2, 1.7f, z), new Vector3(0.04f, 3.4f, 0.04f), M["Metal"], false);
                foreach (float x in new[] { -5.5f, 5.5f })
                {
                    for (int i = 1; i < 9; i++)
                        Caja("AlambreTestero", cancha, new Vector3(x, i * 0.38f, z), new Vector3(9, 0.015f, 0.015f), M["Metal"], false);
                    var barrera = Caja("ColisionTestero_AccesoCentral", cancha, new Vector3(x, 1.7f, z), new Vector3(9, 3.4f, 0.1f), M["Metal"]);
                    barrera.GetComponent<Renderer>().enabled = false;
                }
            }
        }

        static void Estacionamiento(Transform exterior)
        {
            var t = Grupo("Estacionamiento", exterior, new Vector3(-35, -0.4f, -8));
            Caja("Asfalto", t, new Vector3(0, -0.04f, 0), new Vector3(24, 0.08f, 24), M["Oscuro"]);
            for (int i = 0; i < 6; i++)
            {
                Caja("LineaPlaza", t, new Vector3(-10 + i * 3.5f, 0.008f, 5), new Vector3(0.08f, 0.01f, 6), M["Blanco"], false);
                if (i % 2 != 0) continue;
                var auto = Grupo("AutoSencillo_" + i, t, new Vector3(-8.2f + i * 3.5f, 0, 5));
                Caja("Carroceria", auto, new Vector3(0, 0.55f, 0), new Vector3(1.7f, 0.65f, 4), M[i == 0 ? "Rojo" : "Beige"]);
                Caja("Cabina", auto, new Vector3(0, 1.05f, -0.1f), new Vector3(1.5f, 0.6f, 2), M["Vidrio"]);
                foreach (float x in new[] { -0.83f, 0.83f })
                    foreach (float z in new[] { -1.2f, 1.2f })
                    {
                        var rueda = Primitiva(PrimitiveType.Cylinder, "Rueda", auto, new Vector3(x, 0.3f, z), new Vector3(0.6f, 0.1f, 0.6f), M["Negro"], false);
                        rueda.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    }
            }
        }
    }
}
