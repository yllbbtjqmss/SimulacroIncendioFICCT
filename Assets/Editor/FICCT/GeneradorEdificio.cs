using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorEdificio
    {
        public static readonly int[] Cantidades = { 0, 7, 7, 8, 6 };

        public static Transform Crear(Transform raiz)
        {
            var edificio = Grupo("Edificio", raiz);
            for (int nivel = 0; nivel < 5; nivel++)
            {
                var piso = Grupo(nivel == 0 ? "PlantaBaja" : "Piso_" + nivel, edificio, new Vector3(0, nivel * C.separacionPisos, 0));
                Marca(piso, TipoElementoFICCT.Nivel, nivel);
                Losas(piso, nivel);
                Pasillo(piso, nivel);
                if (nivel == 0) PlantaBaja(piso);
                else
                {
                    for (int i = 0; i < Cantidades[nivel]; i++)
                        GeneradorAulas.Crear(piso, nivel, nivel * 10 + i + 1, i / 4, i % 4);
                    if (nivel == 1 || nivel == 2) Descanso(piso, nivel, 3);
                    if (nivel == 4)
                    {
                        Auxiliar(piso, "ApoyoLaboratorios_2", 1, 2);
                        Auxiliar(piso, "ApoyoLaboratorios_3", 1, 3);
                    }
                    GeneradorBanos.Crear(piso, nivel);
                }
            }
            GeneradorEscaleras.Crear(edificio);
            Ascensores(edificio);
            Fachada(edificio);
            for (int nivel = 1; nivel <= 4; nivel++)
            {
                var piso = edificio.Find("Piso_" + nivel);
                UnityEngine.Object.DestroyImmediate(piso.Find("Losas_SinCerrarHuecoEscalera/VentanalSurCoreEste").gameObject);
                GeneradorSectorSurFICCT.Crear(piso, nivel);
                if (nivel == 4) GeneradorAuditorioPiso4.Crear(piso);
            }
            // Auditorio integrado al cuarto piso; no crear otro recinto exterior en generaciones nuevas.
            return edificio;
        }

        static void Losas(Transform piso, int nivel)
        {
            float b = C.BordeEdificio;
            float p = C.anchoPasillo / 2;
            float fin = C.FinEdificio;
            var estructura = Grupo("Losas_SinCerrarHuecoEscalera", piso);
            // Tres rectángulos, no una losa completa que atraviese los tramos.
            Caja("LosaCuerpoPrincipal", estructura, new Vector3(0, -0.12f, (2 + fin) / 2), new Vector3(b * 2, 0.24f, fin - 2), M["Piso"]);
            Caja("LosaCoreEsteYPasillo", estructura, new Vector3((b - p) / 2, -0.12f, -5), new Vector3(b + p, 0.24f, 14), M["Piso"]);
            Caja("DescansoDePlanta", estructura, new Vector3((-b - p) / 2, -0.12f, 0), new Vector3(b - p, 0.24f, 4), M["Piso"]);
            if (nivel == 0)
                Caja("BaseEscaleraPB", estructura, new Vector3((-b - p) / 2, -0.12f, -7), new Vector3(b - p, 0.24f, 10), M["Piso"]);
            // El techo del corredor también está segmentado, fuera del núcleo de escalera.
            Caja("TechoPasillo", estructura, new Vector3(0, C.alturaInterior + 0.05f, (fin - 12) / 2), new Vector3(C.anchoPasillo, 0.1f, fin + 12), M["Pared"]);
            if (nivel > 0)
            {
                Caja("CierreExtremoSurConVentanal", estructura, new Vector3(0, 1.6f, -12), new Vector3(C.anchoPasillo, 3.2f, 0.05f), M["Vidrio"]);
                // El frente del núcleo este lo cierra GeneradorZonaAscensores, no un ventanal independiente.
                Caja("VentanalSurCoreEste", estructura, new Vector3((b + p) / 2, C.alturaInterior / 2, -12), new Vector3(b - p, C.alturaInterior, 0.08f), M["Vidrio"]);
                Caja("TechoCoreEste", estructura, new Vector3((b + p) / 2, C.alturaInterior, -5), new Vector3(b - p, 0.1f, 14), M["Pared"]);
                foreach (float x in new[] { -b, b })
                    Baranda(estructura, new Vector3(x, 0, C.FinAulas), new Vector3(x, 0, C.FinAulas + 2));
            }
        }

        static void Pasillo(Transform piso, int nivel)
        {
            var pasillo = Grupo("Pasillo", piso);
            float p = C.anchoPasillo / 2;
            for (int i = 0; i < 9; i++)
                Instancia(GeneradorMobiliario.Prefab("LuminariaLED"), pasillo,
                    new Vector3(0, C.alturaInterior - 0.04f, -6 + i * 6), "Fluorescente_" + i);
            for (int i = 0; i < 3; i++)
            {
                float z = 10 + i * 13;
                Caja("GabineteIncendios", pasillo, new Vector3(-p + 0.13f, 1.2f, z), new Vector3(0.17f, 0.85f, 0.65f), M["Rojo"], false);
                Caja("FrenteGabinete", pasillo, new Vector3(-p + 0.23f, 1.2f, z), new Vector3(0.025f, 0.58f, 0.45f), M["Vidrio"], false);
                Primitiva(PrimitiveType.Cylinder, "ExtintorDecorativo", pasillo, new Vector3(p - 0.12f, 0.7f, z + 1), new Vector3(0.16f, 0.3f, 0.16f), M["Rojo"], false);
                Caja("ManijaExtintor", pasillo, new Vector3(p - 0.12f, 1.02f, z + 1), new Vector3(0.14f, 0.06f, 0.08f), M["Negro"], false);
            }
            Barra(pasillo, "TuberiaRoja", new Vector3(-p + 0.1f, 3.02f, 3), new Vector3(-p + 0.1f, 3.02f, C.FinAulas), 0.055f, M["Rojo"]);
            if (nivel == 0)
                Letrero("SALIDA PRINCIPAL · RUTA VIRTUAL", pasillo, new Vector3(0, 2.65f, 0.6f), 2.8f, 180, M["Verde"]);
            if (nivel > 0)
                Letrero("BAÑOS →", pasillo, new Vector3(0, 2.6f, C.FinAulas + 1.6f), 2.5f);
            // Cierre del testero; en PB queda abierta la salida alternativa.
            float largo = C.FinEdificio;
            if (nivel > 0)
                Caja("CierreTestero", pasillo, new Vector3(0, C.alturaInterior / 2, largo), new Vector3(C.anchoPasillo, C.alturaInterior, 0.2f), M["Pared"]);
        }

        static void PlantaBaja(Transform piso)
        {
            var entrada = Grupo("Entrada", piso);
            Caja("MarquesinaCubierta", entrada, new Vector3(0, 3.2f, -14), new Vector3(13, 0.25f, 6), M["Pared"]);
            foreach (float x in new[] { -5.5f, 5.5f })
                Caja("ColumnaGrisAcceso", entrada, new Vector3(x, 1.55f, -15.7f), new Vector3(0.5f, 3.1f, 0.5f), M["Oscuro"]);
            Caja("CeramicaEntrada", entrada, new Vector3(0, -0.12f, -14.5f), new Vector3(13, 0.24f, 5), M["Piso"]);
            // Suelo exterior a -0.4, acceso a 0: rampa suave de cuatro metros.
            var rampa = Grupo("RampaVerdeTransitable", entrada, new Vector3(0, -0.4f, -21));
            var malla = GeneradorEscaleras.MallaRampa(4, 4, 0.4f);
            rampa.gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
            rampa.gameObject.AddComponent<MeshRenderer>().sharedMaterial = M["Verde"];
            rampa.gameObject.AddComponent<MeshCollider>().sharedMesh = malla;
            foreach (float x in new[] { -2.5f, 2.5f })
            {
                Caja("MamparaVidrio", entrada, new Vector3(x, 1.35f, -12), new Vector3(2, 2.7f, 0.05f), M["Vidrio"]);
                Caja("MarcoMampara", entrada, new Vector3(x, 2.75f, -12), new Vector3(2.05f, 0.06f, 0.09f), M["Metal"], false);
                Caja("PuertaVidrioAbierta", entrada, new Vector3(x < 0 ? -1.3f : 1.3f, 1.25f, -12.7f), new Vector3(0.05f, 2.5f, 1.35f), M["Vidrio"]);
            }
            var principal = Grupo("SalidaPrincipalVirtual", entrada, new Vector3(0, 0.1f, -12));
            Marca(principal, TipoElementoFICCT.SalidaVirtual, numero: 0, descripcion: "Adaptación virtual, no ruta oficial de la facultad");
            var alternativa = Grupo("SalidaEmergenciaVirtual", piso, new Vector3(0, 0.1f, C.FinEdificio));
            Marca(alternativa, TipoElementoFICCT.SalidaVirtual, numero: 1, descripcion: "Adaptación virtual, no ruta oficial de la facultad");
            Letrero("SALIDA ALTERNATIVA\nRuta virtual", alternativa, new Vector3(0, 2.3f, 0), 2.7f, 180, M["Verde"]);
            foreach (float lado in new[] { -1, 1 })
            {
                float ancho = C.BordeEdificio - 1.5f;
                Caja("TesteroPBConSalidaCentral", piso, new Vector3(lado * (1.5f + ancho / 2), 1.6f, C.FinEdificio),
                    new Vector3(ancho, 3.2f, 0.2f), M["Pared"]);
                Caja("MarcoSalidaAlternativa", piso, new Vector3(lado * 1.48f, 1.15f, C.FinEdificio), new Vector3(0.08f, 2.3f, 0.22f), M["Metal"]);
                Caja("HojaSalidaAbierta", piso, new Vector3(lado * 1.55f, 1.1f, C.FinEdificio - 0.65f), new Vector3(0.07f, 2.2f, 1.3f), M["Verde"]);
            }
            Caja("DintelSalidaAlternativa", piso, new Vector3(0, 2.8f, C.FinEdificio), new Vector3(3, 0.8f, 0.2f), M["Pared"]);
            var salidaRampa = Grupo("RampaSalidaAlternativa", piso, new Vector3(0, 0, C.FinEdificio));
            var r = GeneradorEscaleras.MallaRampa(3, 4, -0.4f);
            salidaRampa.gameObject.AddComponent<MeshFilter>().sharedMesh = r;
            salidaRampa.gameObject.AddComponent<MeshRenderer>().sharedMaterial = M["Verde"];
            salidaRampa.gameObject.AddComponent<MeshCollider>().sharedMesh = r;
            var oficinas = Grupo("Oficinas", piso);
            AmbientePB(oficinas, "Recepcion", 0, "RECEPCIÓN / ADMINISTRACIÓN");
            AmbientePB(oficinas, "OficinaAdministrativa", 1, "OFICINAS");
            var cpd = Grupo("CPD", piso);
            AmbientePB(cpd, "CentroProcesamientoDatos", 2, "CPD");
            for (int i = 0; i < 4; i++)
            {
                var rack = Grupo("RackServidor_" + i, cpd, new Vector3(-C.CentroAla - 2, 0, C.CentroModulo(2) - 2.5f + i * 1.4f));
                Caja("GabineteServidor", rack, new Vector3(0, 1, 0), new Vector3(0.8f, 2, 0.9f), M["Negro"]);
                for (int j = 0; j < 6; j++)
                    Caja("BandejaServidor", rack, new Vector3(0.41f, 0.3f + j * 0.26f, 0), new Vector3(0.02f, 0.12f, 0.7f), M["Metal"], false);
            }
            var comunes = Grupo("EspaciosComunes", piso);
            for (int i = 0; i < 4; i++) Galeria(comunes, i, 0);
            Galeria(comunes, 3, 1);
        }

        static void AmbientePB(Transform padre, string nombre, int modulo, string letrero)
        {
            var t = Grupo(nombre, padre, new Vector3(-C.CentroAla, 0, C.CentroModulo(modulo)));
            float a = C.anchoAula / 2;
            float z = C.largoAula / 2;
            foreach (float f in new[] { -z, z })
                Caja("Tabique", t, new Vector3(0, 1.6f, f), new Vector3(C.anchoAula, 3.2f, 0.2f), M["Pared"]);
            Caja("VentanalExterior", t, new Vector3(-a, 1.6f, 0), new Vector3(0.05f, 3.2f, C.largoAula), M["Vidrio"]);
            // Una abertura de 1.5 m hacia el corredor, en la parte posterior.
            Caja("FrenteOficina", t, new Vector3(a, 1.6f, 0.75f), new Vector3(0.15f, 3.2f, C.largoAula - 1.5f), M["Vidrio"]);
            Caja("TechoOficina", t, new Vector3(0, 3.2f, 0), new Vector3(C.anchoAula, 0.1f, C.largoAula), M["Pared"]);
            Instancia(GeneradorMobiliario.Prefab("MesaUniversitaria"), t, new Vector3(0, 0, 2), "MesaAdministrativa");
            Instancia(GeneradorMobiliario.Prefab("SillaUniversitaria"), t, new Vector3(0, 0, 1.4f), "SillaPersonal");
            Letrero(letrero, t, new Vector3(a + 0.12f, 2.5f, -3.5f), 2.1f, -90);
        }

        static void Descanso(Transform piso, int nivel, int modulo)
        {
            var descanso = Grupo("AreaDescanso", piso, new Vector3(C.CentroAla, 0, C.CentroModulo(modulo)), 180);
            Marca(descanso, TipoElementoFICCT.Descanso, nivel);
            GaleriaContenido(descanso, true);
        }

        static void Galeria(Transform padre, int modulo, int ala)
        {
            var t = Grupo("Galeria_" + ala + "_" + modulo, padre,
                new Vector3(ala == 0 ? C.CentroAla : -C.CentroAla, 0, C.CentroModulo(modulo)), ala == 0 ? 180 : 0);
            GaleriaContenido(t, false);
        }

        static void GaleriaContenido(Transform t, bool superior)
        {
            float a = C.anchoAula / 2;
            float z = C.largoAula / 2;
            Caja("TechoGaleria", t, new Vector3(0, C.alturaInterior, 0), new Vector3(C.anchoAula, 0.14f, C.largoAula), M["Pared"]);
            foreach (float pz in new[] { -z, z })
            {
                Caja("ColumnaBlanca", t, new Vector3(-a, C.alturaInterior / 2, pz), new Vector3(0.3f, C.alturaInterior, 0.3f), M["Pared"]);
                // Tabiques en los extremos, para separar aulas adyacentes y evitar dobles accesos.
                Caja("SeparacionAmbiente", t, new Vector3(0, C.alturaInterior / 2, pz), new Vector3(C.anchoAula, C.alturaInterior, 0.16f), M["Pared"]);
            }
            if (superior) Baranda(t, new Vector3(-a, 0, -z), new Vector3(-a, 0, z));
            else Baranda(t, new Vector3(-a, 0, -z), new Vector3(-a, 0, z));
            for (int i = 0; i < 2; i++)
                Instancia(GeneradorMobiliario.Prefab("Banca"), t, new Vector3(-2.7f, 0, -2.5f + i * 5), "BancaEstudiantes", 90);
            Instancia(GeneradorMobiliario.Prefab("MesaUniversitaria"), t, new Vector3(0, 0, 0), "MesaEstudio");
            GeneradorMobiliario.Pizarra(t, new Vector3(0.5f, 1.7f, z - 0.16f));
            Letrero("{ FICCT }\nalgoritmos · redes · software", t, new Vector3(0, 1.8f, -z + 0.15f), 3.8f, 180);
            foreach (string color in new[] { "Rojo", "Amarillo", "Azul" })
            {
                int i = color == "Rojo" ? 0 : color == "Amarillo" ? 1 : 2;
                Caja("Papelera_" + color, t, new Vector3(2.7f, 0.35f, 2 + i * 0.5f), new Vector3(0.35f, 0.7f, 0.35f), M[color]);
            }
        }

        static void Auxiliar(Transform piso, string nombre, int ala, int modulo)
        {
            var t = Grupo(nombre, piso, new Vector3(C.CentroAla, 0, C.CentroModulo(modulo)), 180);
            // Recinto cerrado por el exterior, no es un balcón de descanso ni un aula adicional.
            GaleriaContenido(t, false);
            Caja("CierreExteriorApoyo", t, new Vector3(-C.anchoAula / 2, C.alturaInterior / 2, 0),
                new Vector3(0.2f, C.alturaInterior, C.largoAula), M["Pared"]);
            Letrero("APOYO TÉCNICO / ALMACÉN", t, new Vector3(C.anchoAula / 2, 2.6f, 0), 2.5f, -90);
        }

        public static Transform RestaurarApoyo(Transform piso, int modulo, bool undo)
        {
            string nombre = "ApoyoLaboratorios_" + modulo;
            Auxiliar(piso, nombre, 1, modulo);
            var t = piso.Find(nombre);
            if (undo) RegistrarJerarquiaCreada(t, "Restaurar modulo de apoyo, no laboratorio");
            return t;
        }

        static void Ascensores(Transform edificio)
        {
            var grupo = GeneradorZonaAscensores.CrearRaicesAscensores(edificio);
            for (int nivel = 0; nivel < 5; nivel++)
            {
                var piso = edificio.Find(nivel == 0 ? "PlantaBaja" : "Piso_" + nivel);
                GeneradorZonaAscensores.CrearNivel(piso, nivel, grupo);
                if (nivel > 0) GeneradorMamparas.Crear(piso, nivel);
            }
        }

        static void Fachada(Transform edificio)
        {
            var fachada = Grupo("Fachada", edificio);
            float b = C.BordeEdificio;
            float fin = C.FinEdificio;
            for (int nivel = 0; nivel <= 5; nivel++)
            {
                float y = nivel * C.separacionPisos - 0.12f;
                foreach (float x in new[] { -b, b })
                    Caja("VigaBlanca_Nivel_" + nivel, fachada, new Vector3(x, y, (fin - 12) / 2), new Vector3(0.35f, 0.24f, fin + 12), M["Pared"]);
                foreach (float z in new[] { -12, fin })
                    Caja("VigaTestero", fachada, new Vector3(0, y, z), new Vector3(b * 2, 0.24f, 0.3f), M["Pared"]);
            }
            foreach (float x in new[] { -b, b })
            {
                for (int i = 0; i <= 4; i++)
                    Caja("ColumnaModular", fachada, new Vector3(x, C.separacionPisos * 2.5f, 1.8f + i * C.Modulo), new Vector3(0.32f, C.separacionPisos * 5, 0.3f), M["Pared"]);
                for (int nivel = 1; nivel < 5; nivel++)
                    for (int i = 0; i < 4; i++)
                    {
                        float z = C.CentroModulo(i);
                        // No montar AC sobre los balcones abiertos de P1/P2.
                        if (x > 0 && nivel < 3 && i == 3) continue;
                        Caja("UnidadExteriorAC", fachada, new Vector3(x + Mathf.Sign(x) * 0.25f, nivel * C.separacionPisos + 0.7f, z),
                            new Vector3(0.4f, 0.5f, 0.95f), M["Beige"], false);
                        for (int j = 0; j < 4; j++)
                            Caja("RejillaHorizontalAC", fachada, new Vector3(x + Mathf.Sign(x) * 0.46f, nivel * C.separacionPisos + 0.55f + j * 0.1f, z),
                                new Vector3(0.025f, 0.035f, 0.8f), M["Metal"], false);
                    }
            }
            Caja("TechoPlano", fachada, new Vector3(0, C.separacionPisos * 5, (fin - 12) / 2), new Vector3(b * 2 + 0.4f, 0.25f, fin + 12.4f), M["Pared"]);
            var cartel = Grupo("LetreroInstitucional", fachada, new Vector3(0, 4.3f, -12.25f));
            Caja("FondoAzul", cartel, Vector3.zero, new Vector3(7, 1.4f, 0.1f), M["Azul"], false);
            Texto("Institucion", "FICCT – UAGRM\nMÓDULO 236", cartel, new Vector3(0, 0, -0.06f), 6.8f, 1.3f, fuente: 6);
        }

        static void Auditorio(Transform edificio)
        {
            var t = Grupo("Auditorio", edificio, C.posicionAuditorio, C.giroAuditorio);
            Caja("Piso", t, new Vector3(0, -0.12f, 0), new Vector3(13, 0.24f, 16), M["Piso"]);
            Caja("Techo", t, new Vector3(0, 4, 0), new Vector3(13, 0.2f, 16), M["Pared"]);
            foreach (float x in new[] { -6.5f, 6.5f })
                Caja("Lateral", t, new Vector3(x, 2, 0), new Vector3(0.2f, 4, 16), M["Pared"]);
            Caja("Frente", t, new Vector3(0, 2, 8), new Vector3(13, 4, 0.2f), M["Pared"]);
            foreach (float x in new[] { -3.8f, 3.8f })
                Caja("AccesoAbierto", t, new Vector3(x, 2, -8), new Vector3(5.4f, 4, 0.2f), M["Pared"]);
            Caja("Escenario", t, new Vector3(0, 0.2f, 5.8f), new Vector3(10, 0.4f, 3), M["Madera"]);
            GeneradorMobiliario.Pizarra(t, new Vector3(0, 2.5f, 7.8f));
            for (int fila = 0; fila < 6; fila++)
                for (int silla = 0; silla < 10; silla++)
                {
                    float x = (silla - 4.5f) * 0.85f + (silla < 5 ? -0.7f : 0.7f);
                    Instancia(GeneradorMobiliario.Prefab("SillaUniversitaria"), t, new Vector3(x, 0, 3 - fila * 1.35f), $"Butaca_{fila}_{silla}");
                }
            Letrero("AUDITORIO · ubicación aproximada configurable", t, new Vector3(0, 3, -8.15f), 6);
            var r = Grupo("RampaAcceso", t, new Vector3(0, -0.4f, -12));
            var malla = GeneradorEscaleras.MallaRampa(2.2f, 4, 0.4f);
            r.gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
            r.gameObject.AddComponent<MeshRenderer>().sharedMaterial = M["Verde"];
            r.gameObject.AddComponent<MeshCollider>().sharedMesh = malla;
        }
    }
}
