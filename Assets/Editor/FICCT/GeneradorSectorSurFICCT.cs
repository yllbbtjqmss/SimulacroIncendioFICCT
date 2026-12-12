using System;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    // Coordenadas locales del nivel: sur = -Z. No ocupa ningun modulo academico.
    internal static class GeneradorSectorSurFICCT
    {
        public const string Nombre = "SectorSurAscensores";
        public const float Norte = -12;
        public const float FrenteAuditorio = -15;
        public static float Sur => FrenteAuditorio - GeneradorAuditorioPiso4.Fondo;
        public static float Oeste => C.anchoPasillo / 2;
        public static float Este => C.BordeEdificio;
        public static float CentroX => (Oeste + Este) / 2;
        public static float AnchoAuditorio => Este - Oeste - 0.2f;
        public static float PortalIzq => Oeste + 0.5f;
        public static float PortalDer => GeneradorZonaAscensores.PosicionFrente(C).x - 0.5f;
        public static bool EstaAplicada(Transform piso) => piso.Find(Nombre)?.GetComponent<FICCTElemento>()?.tipo == TipoElementoFICCT.SectorSurAscensores;

        public static Transform Crear(Transform piso, int numero, bool undo = false)
        {
            if (numero < 1 || numero > 4 || PortalDer - PortalIzq < 3 || AnchoAuditorio < 7.8f)
                throw new InvalidOperationException("El sector sur requiere P1-P4, portal >=3 m y recinto >=7.8 m.");
            var t = Grupo(Nombre, piso);
            try
            {
                Marca(t, TipoElementoFICCT.SectorSurAscensores, numero, descripcion:
                    "Ampliacion hacia -Z desde el hall de ascensores: P1 terraza, P2/P3 oficinas, P4 salon auditorio.");
                float h = C.alturaInterior - 0.05f, ancho = Este - Oeste, fondo = Norte - Sur;
                // Espesor localizado: no intersecta la marquesina preexistente de PB.
                Caja("LosaAmpliacion", t, new Vector3(CentroX, -0.07f, (Norte + Sur) / 2), new Vector3(ancho, 0.14f, fondo), M["Piso"]);
                // Cierre de la oficina B conservado; el hueco esta SOLO ante el hall.
                Caja("CierreNorteIzquierdo", t, new Vector3((Oeste + PortalIzq) / 2, h / 2, Norte), new Vector3(PortalIzq - Oeste, h, 0.08f), M["VidrioAccesos"]);
                float finCierreB = Este - 0.08f; // Cara interior del cierre este existente; no atravesarlo.
                Caja("CierreOficinaB", t, new Vector3((PortalDer + finCierreB) / 2, h / 2, Norte), new Vector3(finCierreB - PortalDer, h, 0.08f), M["VidrioAccesos"]);
                Caja("DintelPortalHall", t, new Vector3((PortalIzq + PortalDer) / 2, (2.5f + h) / 2, Norte), new Vector3(PortalDer - PortalIzq, h - 2.5f, 0.08f), M["VidrioAccesos"]);
                foreach (float x in new[] { PortalIzq, PortalDer })
                    Caja("PerfilPortalHall", t, new Vector3(x, 1.25f, Norte), new Vector3(0.04f, 2.5f, 0.08f), M["Metal"]);
                if (numero == 1)
                {
                    var terraza = Grupo("TerrazaAbierta", t);
                    Marca(terraza, TipoElementoFICCT.TerrazaSectorSur, 1, descripcion: "Terraza exterior abierta lateralmente, cubierta por el nivel 2.");
                    foreach (float x in new[] { Oeste + 0.12f, Este - 0.12f })
                        Baranda(terraza, new Vector3(x, 0, Norte - 0.12f), new Vector3(x, 0, Sur + 0.12f));
                    Baranda(terraza, new Vector3(Oeste + 0.12f, 0, Sur + 0.12f), new Vector3(Este - 0.12f, 0, Sur + 0.12f));
                    Letrero("TERRAZA", t, new Vector3((PortalIzq + PortalDer) / 2, 2.7f, Norte + 0.08f), 1.8f, 180);
                }
                else
                {
                    float finVestibulo = numero == 4 ? FrenteAuditorio + 0.08f : Sur + 0.1f;
                    foreach (float x in new[] { Oeste + 0.1f, Este - 0.1f })
                        Caja("CierreLateral", t, new Vector3(x, h / 2, (Norte + finVestibulo) / 2), new Vector3(0.16f, h, Norte - finVestibulo), M["VidrioAccesos"]);
                    float finCubierta = numero == 4 ? FrenteAuditorio : finVestibulo;
                    Caja("CubiertaSector", t, new Vector3(CentroX, C.alturaInterior, (Norte + finCubierta) / 2), new Vector3(ancho, 0.1f, Norte - finCubierta), M["Pared"]);
                    if (numero < 4)
                    {
                        Caja("TesteroSur", t, new Vector3(CentroX, h / 2, Sur + 0.1f), new Vector3(ancho - 0.2f, h, 0.16f), M["VidrioAccesos"]);
                        float comienzo = Norte - 5.8f;
                        float profundidad = (comienzo - (Sur + 0.3f) - 0.4f) / 2;
                        for (int i = 0; i < 2; i++)
                            Oficina(t, numero, i + 1, comienzo - profundidad / 2 - i * (profundidad + 0.4f), profundidad);
                        Letrero("OFICINAS · SECTOR SUR", t, new Vector3(CentroX, 2.7f, Norte - 4), 3, 180);
                    }
                }
                return t;
            }
            finally { if (undo) RegistrarJerarquiaCreada(t, "Ampliacion sur completa P" + numero); }
        }

        static void Oficina(Transform sector, int piso, int numero, float z, float fondo)
        {
            float izquierda = Oeste + 2.4f, derecha = Este - 0.18f, ancho = derecha - izquierda, h = C.alturaInterior - 0.05f;
            var t = Grupo("OficinaSur_" + numero, sector, new Vector3((izquierda + derecha) / 2, 0, z));
            Marca(t, TipoElementoFICCT.OficinaSectorSur, piso, numero);
            foreach (float extremo in new[] { -fondo / 2, fondo / 2 })
                Caja("TabiqueOficina", t, new Vector3(0, h / 2, extremo), new Vector3(ancho, h, 0.12f), M["Pared"]);
            const float hueco = 1.3f;
            float finVidrio = fondo / 2 - 0.06f;
            foreach (float signo in new[] { -1f, 1f })
                Caja("FrenteVidrio", t, new Vector3(-ancho / 2, h / 2, signo * (finVidrio + hueco / 2) / 2), new Vector3(0.04f, h, finVidrio - hueco / 2), M["VidrioAccesos"]);
            var acceso = Grupo("AccesoOficinaSur", t, new Vector3(-ancho / 2, 0, 0), 90);
            Caja("VidrioSuperior", acceso, new Vector3(0, (2.3f + h) / 2, 0), new Vector3(hueco, h - 2.3f, 0.04f), M["VidrioAccesos"]);
            foreach (float x in new[] { -hueco / 2, hueco / 2 })
                Caja("Marco", acceso, new Vector3(x, 1.15f, 0), new Vector3(0.04f, 2.3f, 0.06f), M["Metal"]);
            var hoja = GeneradorMamparas.CrearHoja(acceso, "PuertaOficinaSur", new Vector3(-0.56f, 0.02f, 0), 1.12f, 2.16f, true);
            hoja.localRotation = Quaternion.Euler(0, -90, 0); // Hacia la oficina, nunca hacia la galeria.
            Letrero("OFICINA " + piso + "0" + numero, acceso, new Vector3(0, 2.6f, -0.08f), 1.2f);
            Instancia(GeneradorMobiliario.Prefab("MesaUniversitaria"), t, new Vector3(0.6f, 0, 2), "MesaOficinaSur");
            Instancia(GeneradorMobiliario.Prefab("SillaUniversitaria"), t, new Vector3(0.6f, 0, 1.3f), "SillaOficinaSur");
            Instancia(GeneradorMobiliario.Prefab("Computadora"), t, new Vector3(0.6f, 0.8f, 2), "ComputadoraOficinaSur");
        }
    }
}
