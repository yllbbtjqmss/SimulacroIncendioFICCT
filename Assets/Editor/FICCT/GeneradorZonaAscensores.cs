using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorZonaAscensores
    {
        public const string NombreZona = "ZonaAscensoresCorregida";
        public const float AnchoBloque = 5.6f;
        public const float CentroZ = -5;
        public const float SeparacionCentros = 2.6f;

        public static Vector3 PosicionFrente(FICCTConfiguracion c) => new Vector3(c.BordeEdificio - c.profundidadOficinaLateral, 0, CentroZ);

        public static void ComprobarConfiguracion(FICCTConfiguracion c)
        {
            GeneradorMamparas.ComprobarConfiguracion(c);
            if (c.profundidadOficinaLateral < 3 || c.profundidadOficinaLateral > 3.6f ||
                c.anchoOficinaLateral < 2.8f || c.anchoOficinaLateral > 3.4f ||
                AnchoBloque + 2 * c.anchoOficinaLateral > 13 ||
                PosicionFrente(c).x - c.anchoPasillo / 2 < 3)
                throw new InvalidOperationException("Las oficinas deben caber en el núcleo este con al menos 3 m de circulación delante del frente.");
        }

        public static Transform CrearRaicesAscensores(Transform edificio)
        {
            var grupo = Grupo("Ascensores", edificio);
            for (int i = 1; i <= 2; i++)
            {
                var ascensor = Grupo("Ascensor_" + i, grupo);
                Marca(ascensor, TipoElementoFICCT.Ascensor, numero: i, descripcion: "Decorativo; cinco frentes alineados verticalmente.");
            }
            return grupo;
        }

        public static void CrearNivel(Transform piso, int nivel, Transform ascensores, bool registrarUndo = false)
        {
            ComprobarConfiguracion(C);
            var zona = Grupo(NombreZona, piso);
            try
            {
            // Frente sobre el antiguo sector VentanalCoreEste, mirando -X hacia el área común.
            // Reservar profundidad D hacia +X mantiene oficinas y respaldo dentro de la losa existente.
            var frente = Grupo("FrenteComun", zona, PosicionFrente(C), 90);
            float h = C.alturaInterior, d = C.profundidadOficinaLateral;
            var gris = Caja("ParedGrisContinua", frente, new Vector3(0, h / 2, 0.14f),
                new Vector3(AnchoBloque, h, 0.28f), M["Oscuro"]);
            Marca(gris.transform, TipoElementoFICCT.ParedAscensores, nivel);
            foreach (float x in new[] { -AnchoBloque / 2, AnchoBloque / 2 })
                Caja("LateralBlancoBloque", frente, new Vector3(x, h / 2, d / 2), new Vector3(0.15f, h, d), M["Pared"]);
            Caja("TechoBlancoBloque", frente, new Vector3(0, h - 0.05f, d / 2), new Vector3(AnchoBloque, 0.1f, d), M["Pared"]);
            if (nivel == 0)
            {
                Caja("RespaldoBlancoBloquePB", frente, new Vector3(0, h / 2, d - 0.08f), new Vector3(AnchoBloque, h, 0.16f), M["Pared"]);
                // Sin oficinas nuevas, sin mampara académica, sin modificar entrada/oficinas administrativas.
            }
            else
            {
                // Sustituye sólo el cerramiento exterior del núcleo; balcones de P1/P2 están muy lejos (Z>33).
                Caja("CierreExteriorNucleoEste", zona, new Vector3(C.BordeEdificio, h / 2, CentroZ), new Vector3(0.16f, h, 14), M["Pared"]);
                Oficina(frente, nivel, true);
                Oficina(frente, nivel, false);
                GeneradorHallAscensores.Hall(frente, nivel);
            }
            var raices = ascensores.Cast<Transform>().Where(t => t.GetComponent<FICCTElemento>()?.tipo == TipoElementoFICCT.Ascensor)
                .OrderBy(t => t.GetComponent<FICCTElemento>().numero).ToArray();
            if (raices.Length != 2) throw new InvalidOperationException("Se requieren exactamente dos raíces de ascensor existentes.");
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1 : 1) * SeparacionCentros / 2;
                var parada = Grupo("Frente_Piso_" + nivel, raices[i]);
                try
                {
                parada.SetPositionAndRotation(frente.TransformPoint(new Vector3(x, 0, 0)), frente.rotation);
                Marca(parada, TipoElementoFICCT.FrenteAscensor, nivel, i + 1);
                foreach (float lateral in new[] { -0.87f, 0.87f })
                    Caja("JambaMetalica", parada, new Vector3(lateral, 1.13f, -0.055f), new Vector3(0.06f, 2.26f, 0.08f), M["Metal"]);
                Caja("MarcoSuperior", parada, new Vector3(0, 2.29f, -0.055f), new Vector3(1.8f, 0.06f, 0.08f), M["Metal"]);
                foreach (float hojaX in new[] { -0.415f, 0.415f })
                    Caja("HojaDeslizanteBeige", parada, new Vector3(hojaX, 1.13f, -0.04f), new Vector3(0.82f, 2.24f, 0.04f), M["Beige"]);
                Letrero(nivel == 0 ? "PB" : nivel.ToString(), parada, new Vector3(0, 2.53f, -0.08f), 0.5f);
                Botonera(frente, nivel, i + 1, i == 0 ? -0.17f : 0.17f);
                }
                finally
                {
                    if (registrarUndo) RegistrarJerarquiaCreada(parada, "Reubicar frente completo de ascensor");
                }
            }
            }
            finally
            {
                // Incluye AMBAS botoneras y todos los hijos/componentes de oficinas y cerramientos.
                if (registrarUndo) RegistrarJerarquiaCreada(zona, "Crear zona completa de ascensores");
            }
        }

        static void Botonera(Transform frente, int nivel, int numero, float x)
        {
            var t = Grupo("BotoneraCentral_" + numero, frente, new Vector3(x, 1.2f, -0.05f));
            Marca(t, TipoElementoFICCT.BotoneraAscensor, nivel, numero);
            Caja("PlacaMetalica", t, Vector3.zero, new Vector3(0.13f, 0.27f, 0.04f), M["Metal"], false);
            foreach (float y in new[] { -0.065f, 0.04f })
                Caja("BotonLlamada", t, new Vector3(0, y, -0.026f), new Vector3(0.045f, 0.045f, 0.014f), M["Oscuro"], false);
            Caja("IndicadorVerdeDiscreto", t, new Vector3(0, 0.105f, -0.026f), new Vector3(0.035f, 0.012f, 0.008f), M["IndicadorBotonera"], false);
        }

        static void Oficina(Transform frente, int nivel, bool izquierda)
        {
            float w = C.anchoOficinaLateral, d = C.profundidadOficinaLateral, h = C.alturaInterior;
            float signo = izquierda ? -1 : 1;
            var oficina = Grupo(izquierda ? "OficinaIzquierda" : "OficinaDerecha", frente,
                new Vector3(signo * (AnchoBloque / 2 + w / 2), 0, 0));
            Marca(oficina, TipoElementoFICCT.OficinaLateral, nivel, izquierda ? 1 : 2);
            Caja("CeramicaOficina", oficina, new Vector3(0, 0.005f, d / 2), new Vector3(w, 0.02f, d), M["Piso"]);
            Caja("TechoBlanco", oficina, new Vector3(0, h - 0.05f, d / 2), new Vector3(w, 0.1f, d), M["Pared"]);
            // Interior: LateralBlancoBloque. Exterior: cierre norte/sur existente.
            // Absorber los bolsillos laterales en la oficina, no tapiar el hall.
            GeneradorHallAscensores.AmpliarOficinaRecta(oficina.GetComponent<FICCTElemento>(), false);
            // El respaldo es el cierre exterior continuo del núcleo; no hay vacío al exterior.
            const float hueco = 1.15f;
            GeneradorHallAscensores.FrenteOficina(oficina, nivel);
            foreach (float x in new[] { -hueco / 2, hueco / 2 })
                Caja("MarcoAluminioVertical", oficina, new Vector3(x, h / 2, -0.02f), new Vector3(0.045f, h, 0.08f), M["Metal"]);
            Caja("TravesanoPuerta", oficina, new Vector3(0, 2.23f, -0.02f), new Vector3(hueco, 0.05f, 0.08f), M["Metal"]);
            Caja("MarcoSuperiorOficina", oficina, new Vector3(0, h - 0.035f, -0.02f), new Vector3(hueco, 0.05f, 0.08f), M["Metal"]);
            Caja("PanelSuperiorFijoVidrio", oficina, new Vector3(0, (2.26f + h - 0.06f) / 2, -0.02f), new Vector3(hueco - 0.05f, h - 0.06f - 2.26f, 0.02f), M["VidrioAccesos"]);
            var puerta = GeneradorMamparas.CrearHoja(oficina, "PuertaVidrio", new Vector3(-0.53f, 0.02f, -0.09f), 1.06f, 2.16f, true);
            Marca(puerta, TipoElementoFICCT.PuertaVidrioOficina, nivel, izquierda ? 1 : 2);
            puerta.localRotation = Quaternion.Euler(0, 90, 0);
            Letrero(izquierda ? "OFICINA A" : "OFICINA B", oficina, new Vector3(0.95f, 2.5f, -0.1f), 0.7f);
            // Mesa detrás de la puerta; el pasillo central de la oficina queda libre.
            Instancia(GeneradorMobiliario.Prefab("MesaUniversitaria"), oficina, new Vector3(0, 0.015f, d - 0.65f), "EscritorioAdministrativo");
            Instancia(GeneradorMobiliario.Prefab("SillaUniversitaria"), oficina, new Vector3(0, 0.015f, d - 1.25f), "SillaAdministrativa");
            Instancia(GeneradorMobiliario.Prefab("Computadora"), oficina, new Vector3(0, 0.815f, d - 0.65f), "ComputadoraOficina");
            // No se marca como equipamiento de laboratorio: no cambia el conteo académico.
            Caja("Archivador", oficina, new Vector3(w / 2 - 0.4f, 0.8f, 0.8f), new Vector3(0.5f, 1.6f, 0.55f), M["Beige"]);
            for (int i = 0; i < 3; i++)
                Caja("TiradorArchivador", oficina, new Vector3(w / 2 - 0.4f, 0.4f + i * 0.45f, 0.51f), new Vector3(0.18f, 0.025f, 0.02f), M["Metal"], false);
        }
    }
}
