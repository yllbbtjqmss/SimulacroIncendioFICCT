using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorAuditorioPiso4
    {
        public const string Interior = "InteriorAuditorio";
        public const float Fondo = 20.4f; // Volumen propio; no depende de modulos de aulas/laboratorios.

        public static Transform Crear(Transform piso, bool undo = false)
        {
            var t = Grupo("Auditorio", piso, new Vector3(GeneradorSectorSurFICCT.CentroX, 0,
                GeneradorSectorSurFICCT.FrenteAuditorio - Fondo / 2), 180);
            try
            {
                Marca(t, TipoElementoFICCT.Auditorio, 4, descripcion: "Salon auditorio del sector sur de ascensores, fuera del corredor academico. Entrada desde vestibulo, proyeccion hacia -Z.");
                float w = GeneradorSectorSurFICCT.AnchoAuditorio, l = Fondo, h = C.alturaInterior - 0.05f, g = 0.16f;
                var estructura = Grupo("EstructuraAuditorio", t);
                Caja("Piso", t, new Vector3(0, 0.005f, 0), new Vector3(w, 0.02f, l), M["Piso"]);
                Caja("Techo", estructura, new Vector3(0, C.alturaInterior, 0), new Vector3(w, 0.1f, l), M["Pared"]);
                Caja("TesteroProyeccion", estructura, new Vector3(0, h / 2, l / 2 - g / 2), new Vector3(w, h, g), M["Pared"]);
                foreach (float x in new[] { -w / 2, w / 2 })
                    Caja("ParedExterior", estructura, new Vector3(x, h / 2, 0), new Vector3(g, h, l), M["Pared"]);
                float entrada = w / 2 - 2.4f;
                const float hueco = 2.3f;
                float inferior = entrada - hueco / 2, superior = entrada + hueco / 2;
                Caja("CierrePosteriorIzquierdo", estructura, new Vector3((-w / 2 + inferior) / 2, h / 2, -l / 2), new Vector3(inferior + w / 2, h, g), M["Pared"]);
                Caja("CierrePosteriorDerecho", estructura, new Vector3((superior + w / 2) / 2, h / 2, -l / 2), new Vector3(w / 2 - superior, h, g), M["Pared"]);
                var acceso = Grupo("AccesoVidrio", t, new Vector3(entrada, 0, -l / 2));
                Marca(acceso, TipoElementoFICCT.AccesoAuditorio, 4);
                foreach (float x in new[] { -1.15f, 1.15f })
                    Caja("JambaAluminio", acceso, new Vector3(x, 1.12f, 0), new Vector3(0.05f, 2.24f, 0.08f), M["Metal"]);
                Caja("PerfilSuperior", acceso, new Vector3(0, 2.23f, 0), new Vector3(2.35f, 0.05f, 0.08f), M["Metal"]);
                Caja("VidrioSuperiorFijo", acceso, new Vector3(0, (2.26f + h) / 2, 0), new Vector3(2.25f, h - 2.26f, 0.02f), M["VidrioAccesos"]);
                for (int i = 0; i < 2; i++)
                {
                    var hoja = GeneradorMamparas.CrearHoja(acceso, "PuertaVidrio_" + (i + 1), new Vector3(i == 0 ? -1.08f : 1.08f, 0.02f, 0), 1.06f, 2.16f, i == 0);
                    // Hacia el interior del auditorio, nunca invadir el pasillo académico.
                    hoja.localRotation = Quaternion.Euler(0, i == 0 ? -90 : 90, 0);
                }
                Letrero("SALÓN AUDITORIO", acceso, new Vector3(0, 2.65f, -0.13f), 2.2f);
                Amueblar(t, w, l, acceso);
                return t;
            }
            finally { if (undo) RegistrarJerarquiaCreada(t, "Auditorio completo del cuarto piso"); }
        }

        public static Transform Amueblar(Transform auditorio, float ancho, float fondo, Transform acceso, bool undo = false)
        {
            if (ancho < 7 || fondo < 12 || C.separacionFilasAuditorio < 1 || C.separacionAsientosAuditorio < 0.76f ||
                C.alturaTarimaAuditorio < 0.12f || C.alturaTarimaAuditorio > 0.24f)
                throw new InvalidOperationException("Dimensiones de auditorio o mobiliario fuera del rango de circulación.");
            int columnas = Mathf.Min(C.columnasAuditorio, Mathf.FloorToInt((ancho - 2.5f) / C.separacionAsientosAuditorio) + 1);
            float primera = fondo / 2 - 5.4f;
            // Reserva circulación posterior y la apertura de las dos hojas del acceso lateral.
            float ultimaMinima = -fondo / 2 + 4.705f;
            int filas = Mathf.Min(C.filasAuditorio, Mathf.FloorToInt((primera - ultimaMinima) / C.separacionFilasAuditorio) + 1);
            if (columnas < 4 || filas < 3) throw new InvalidOperationException("No cabe un auditorio ordenado con circulación perimetral en ese recinto.");
            var t = Grupo(Interior, auditorio);
            try
            {
                var datos = t.gameObject.AddComponent<FICCTAuditorio>();
                datos.ancho = ancho; datos.fondo = fondo; datos.filas = filas; datos.columnas = columnas;
                datos.pasoColumnas = C.separacionAsientosAuditorio; datos.pasoFilas = C.separacionFilasAuditorio;
                datos.primeraFila = primera; datos.accesoConservado = acceso;
                var alumnos = Grupo("AsientosUniformes", t);
                for (int f = 0; f < filas; f++)
                    for (int col = 0; col < columnas; col++)
                    {
                        var silla = Instancia(GeneradorMobiliario.Prefab("PupitreAuditorio"), alumnos,
                            new Vector3((col - (columnas - 1) / 2f) * datos.pasoColumnas, 0, primera - f * datos.pasoFilas), $"Pupitre_F{f + 1:00}_C{col + 1:00}");
                        Marca(silla, TipoElementoFICCT.AsientoAuditorio, 4, (f + 1) * 100 + col + 1);
                    }
                float alto = C.alturaTarimaAuditorio, frente = fondo / 2 - 3.2f;
                var tarima = Caja("TarimaBaja", t, new Vector3(0, alto / 2, fondo / 2 - 1.75f), new Vector3(ancho - 0.6f, alto, 2.9f), M["Madera"]);
                Marca(tarima.transform, TipoElementoFICCT.TarimaAuditorio, 4);
                var rampa = Grupo("RampaTarima", t, new Vector3(-ancho / 2 + 1.2f, 0, frente - 1));
                var mesh = MallaTarima(alto);
                rampa.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                rampa.gameObject.AddComponent<MeshRenderer>().sharedMaterial = M["Madera"];
                rampa.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                var zona = Grupo("ZonaExposicion", t, Vector3.up * alto);
                GeneradorMobiliario.Pizarra(zona, new Vector3(0, 1.9f, fondo / 2 - 0.24f));
                zona.Find("Pizarra").localScale = new Vector3(1.3f, 1.1f, 1);
                var mesa = Grupo("MesaMaderaDerecha", zona, new Vector3(ancho / 2 - 2.1f, 0, fondo / 2 - 1.3f));
                Marca(mesa, TipoElementoFICCT.MesaCeremonias, 4);
                Caja("TableroMaderaOscura", mesa, new Vector3(0, 0.75f, 0), new Vector3(2, 0.09f, 0.75f), M["MaderaOscura"]);
                foreach (float x in new[] { -0.85f, 0.85f })
                    foreach (float z in new[] { -0.27f, 0.27f })
                        Caja("PataMesa", mesa, new Vector3(x, 0.36f, z), new Vector3(0.07f, 0.72f, 0.07f), M["MaderaOscura"]);
                for (int i = 0; i < 2; i++)
                    Instancia(GeneradorMobiliario.Prefab("SillaBlancaActos"), zona,
                        new Vector3(ancho / 2 - 2.1f + (i == 0 ? -0.6f : 0.6f), 0, fondo / 2 - 0.65f), "SillaBlanca_" + (i + 1), 180);
                var podio = Grupo("AtrilMaderaIzquierda", zona, new Vector3(-ancho / 2 + 1.5f, 0, fondo / 2 - 1.4f));
                Marca(podio, TipoElementoFICCT.PodioAuditorio, 4);
                Caja("BaseAtril", podio, new Vector3(0, 0.05f, 0), new Vector3(0.7f, 0.1f, 0.65f), M["MaderaOscura"]);
                Caja("CuerpoAtril", podio, new Vector3(0, 0.58f, 0), new Vector3(0.48f, 1.06f, 0.4f), M["MaderaOscura"]);
                var apoyo = Caja("ApoyoInclinado", podio, new Vector3(0, 1.14f, 0), new Vector3(0.8f, 0.08f, 0.55f), M["MaderaOscura"]);
                apoyo.transform.localRotation = Quaternion.Euler(12, 0, 0);
                var telon = Grupo("CortinasRojasFrontales", zona);
                foreach (float signo in new[] { -1, 1 })
                    for (int i = 0; i < 9; i++)
                        Primitiva(PrimitiveType.Cylinder, "PliegueTelonRojo", telon, new Vector3(signo * (2.35f + i * 0.12f), 1.65f, fondo / 2 - 0.22f),
                            new Vector3(0.16f, 1.25f, 0.12f), M["TelonRojo"], false);
                var luces = Grupo("IluminacionInstitucional", t);
                for (int i = 0; i < 4; i++)
                    foreach (float x in new[] { -2.1f, 2.1f })
                        Instancia(GeneradorMobiliario.Prefab("LuminariaLED"), luces, new Vector3(x, C.alturaInterior - 0.06f, -fondo / 2 + 3 + i * (fondo - 6) / 3), "PanelLED");
                Caja("AireAcondicionado", luces, new Vector3(ancho / 2 - 0.22f, 2.65f, fondo / 2 - 3), new Vector3(0.25f, 0.35f, 1.1f), M["Blanco"], false);
                return t;
            }
            finally { if (undo) RegistrarJerarquiaCreada(t, "Mobiliario completo del auditorio"); }
        }

        static Mesh MallaTarima(float alto)
        {
            // Cuna apoyada SOBRE la losa. No reutilizar la rampa de escalera,
            // cuyo espesor constante quedaria enterrado bajo el nivel del piso.
            if (!AssetDatabase.IsValidFolder(Carpeta + "/Mallas")) AssetDatabase.CreateFolder(Carpeta, "Mallas");
            string ruta = Carpeta + string.Format(CultureInfo.InvariantCulture, "/Mallas/RampaTarimaSur_{0:F3}.asset", alto);
            var anterior = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (anterior != null) return anterior;
            var mesh = new Mesh { name = "CunaTarimaSur" };
            mesh.vertices = new[] {
                new Vector3(-0.6f,0,0), new Vector3(0.6f,0,0), new Vector3(-0.6f,alto,1), new Vector3(0.6f,alto,1),
                new Vector3(-0.6f,0,1), new Vector3(0.6f,0,1) };
            mesh.triangles = new[] { 0,2,1, 1,2,3, 0,1,4, 1,5,4, 2,4,3, 3,4,5, 0,4,2, 1,3,5 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, ruta);
            return mesh;
        }
    }
}
