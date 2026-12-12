using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorMobiliario
    {
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        public static GameObject Prefab(string nombre) => prefabs[nombre];

        public static void Preparar()
        {
            prefabs.Clear();
            Directory.CreateDirectory(Carpeta + "/Prefabs");
            AssetDatabase.Refresh();
            Guardar("SillaUniversitaria", Silla);
            Guardar("MesaUniversitaria", Mesa);
            Guardar("Computadora", Computadora);
            Guardar("Banca", Banca);
            Guardar("PuertaMadera", Puerta);
            Guardar("LuminariaLED", LED);
            Guardar("Ventilador", Ventilador);
            Guardar("ArbolTropical", Arbol);
            Guardar("PupitreAuditorio", PupitreAuditorio);
            Guardar("SillaBlancaActos", t => SillaColor(t, M["Blanco"]));
            Guardar("BancoListonesDefinitivo", BancoListones);
        }

        static void Guardar(string nombre, Action<Transform> construir)
        {
            string ruta = Carpeta + "/Prefabs/" + nombre + ".prefab";
            var existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (existente != null) { prefabs[nombre] = existente; return; }
            var raiz = Grupo(nombre, null);
            try
            {
                construir(raiz);
                prefabs[nombre] = PrefabUtility.SaveAsPrefabAsset(raiz.gameObject, ruta);
            }
            finally { UnityEngine.Object.DestroyImmediate(raiz.gameObject); }
        }

        static void ColisionUnica(Transform padre, Vector3 centro, Vector3 tamano)
        {
            var colision = padre.gameObject.AddComponent<BoxCollider>();
            colision.center = centro;
            colision.size = tamano;
        }

        static void Silla(Transform t)
        {
            SillaColor(t, M["Azul"]);
        }

        static void SillaColor(Transform t, Material color, bool colision = true)
        {
            Caja(color == M["Azul"] ? "AsientoAzul" : "AsientoBlanco", t, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.07f, 0.45f), color, false);
            Caja(color == M["Azul"] ? "RespaldoAzul" : "RespaldoBlanco", t, new Vector3(0, 0.75f, -0.22f), new Vector3(0.45f, 0.36f, 0.06f), color, false);
            foreach (float x in new[] { -0.18f, 0.18f })
                foreach (float z in new[] { -0.18f, 0.18f })
                    Caja("PataTubular", t, new Vector3(x, 0.22f, z), new Vector3(0.035f, 0.44f, 0.035f), M["Metal"], false);
            foreach (float x in new[] { -0.18f, 0.18f })
                Caja("SoporteRespaldo", t, new Vector3(x, 0.65f, -0.22f), new Vector3(0.03f, 0.5f, 0.03f), M["Metal"], false);
            if (colision) ColisionUnica(t, new Vector3(0, 0.46f, 0), new Vector3(0.45f, 0.92f, 0.48f));
        }

        static void PupitreAuditorio(Transform t)
        {
            SillaColor(Grupo("SillaAzul", t, new Vector3(-0.1f, 0, 0)), M["Azul"], false);
            Caja("SoportePaleta", t, new Vector3(0.23f, 0.57f, 0.12f), new Vector3(0.035f, 0.38f, 0.035f), M["Metal"], false);
            Caja("BordePaletaAzul", t, new Vector3(0.24f, 0.755f, 0.26f), new Vector3(0.25f, 0.05f, 0.4f), M["Azul"], false);
            Caja("ApoyoEscritura", t, new Vector3(0.24f, 0.79f, 0.26f), new Vector3(0.23f, 0.02f, 0.38f), M["Blanco"], false);
            ColisionUnica(t, new Vector3(0.02f, 0.5f, 0.105f), new Vector3(0.70f, 1, 0.72f));
        }

        static void Mesa(Transform t)
        {
            Caja("BordeAzul", t, new Vector3(0, 0.74f, 0), new Vector3(2.65f, 0.075f, 0.62f), M["Azul"], false);
            Caja("TableroBlanco", t, new Vector3(0, 0.785f, 0), new Vector3(2.59f, 0.025f, 0.57f), M["Blanco"], false);
            foreach (float x in new[] { -1.15f, 1.15f })
                foreach (float z in new[] { -0.22f, 0.22f })
                    Caja("SoporteMetalico", t, new Vector3(x, 0.36f, z), new Vector3(0.05f, 0.72f, 0.05f), M["Metal"], false);
            Caja("Travesano", t, new Vector3(0, 0.3f, 0.22f), new Vector3(2.35f, 0.04f, 0.04f), M["Metal"], false);
            ColisionUnica(t, new Vector3(0, 0.4f, 0), new Vector3(2.65f, 0.8f, 0.62f));
        }

        static void Computadora(Transform t)
        {
            // Origen: superficie de la mesa. Pantalla visible desde -Z.
            Caja("MonitorNegro", t, new Vector3(0, 0.27f, 0.13f), new Vector3(0.53f, 0.33f, 0.045f), M["Negro"], false);
            Caja("PantallaAzul", t, new Vector3(0, 0.27f, 0.102f), new Vector3(0.48f, 0.28f, 0.008f), M["Pantalla"], false);
            Caja("CuelloMonitor", t, new Vector3(0, 0.07f, 0.15f), new Vector3(0.05f, 0.12f, 0.05f), M["Negro"], false);
            Caja("BaseMonitor", t, new Vector3(0, 0.015f, 0.13f), new Vector3(0.25f, 0.025f, 0.15f), M["Negro"], false);
            Caja("CPU", t, new Vector3(0.34f, 0.18f, 0.12f), new Vector3(0.13f, 0.36f, 0.27f), M["Negro"], false);
            Caja("Teclado", t, new Vector3(-0.015f, 0.018f, -0.17f), new Vector3(0.38f, 0.025f, 0.12f), M["Negro"], false);
            Caja("Teclas", t, new Vector3(-0.015f, 0.034f, -0.17f), new Vector3(0.34f, 0.005f, 0.09f), M["Metal"], false);
            Primitiva(PrimitiveType.Sphere, "Raton", t, new Vector3(0.26f, 0.025f, -0.17f), new Vector3(0.055f, 0.035f, 0.09f), M["Negro"], false);
        }

        static void Banca(Transform t)
        {
            Caja("AsientoMadera", t, new Vector3(0, 0.46f, 0), new Vector3(2.8f, 0.12f, 0.5f), M["Madera"], false);
            Caja("RespaldoMadera", t, new Vector3(0, 0.78f, 0.2f), new Vector3(2.8f, 0.35f, 0.08f), M["Madera"], false);
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                Caja("SoporteConcreto", t, new Vector3(x, 0.2f, 0), new Vector3(0.14f, 0.4f, 0.5f), M["Oscuro"], false);
                Caja("SoporteMetal", t, new Vector3(x, 0.66f, 0.2f), new Vector3(0.04f, 0.55f, 0.04f), M["Metal"], false);
            }
            ColisionUnica(t, new Vector3(0, 0.46f, 0), new Vector3(2.8f, 0.92f, 0.55f));
        }

        static void BancoListones(Transform t)
        {
            for (int i = 0; i < 5; i++)
                Caja("ListonMadera", t, new Vector3(0, 0.48f, (i - 2) * 0.12f), new Vector3(3.2f, 0.07f, 0.1f), M["MaderaOscura"], false);
            foreach (float x in new[] { -1.2f, 1.2f })
            {
                foreach (float z in new[] { -0.25f, 0.25f })
                    Caja("PataMetalRectangular", t, new Vector3(x, 0.23f, z), new Vector3(0.06f, 0.46f, 0.06f), M["Metal"], false);
                Caja("SoporteMetal", t, new Vector3(x, 0.42f, 0), new Vector3(0.06f, 0.05f, 0.6f), M["Metal"], false);
            }
            ColisionUnica(t, new Vector3(0, 0.26f, 0), new Vector3(3.2f, 0.52f, 0.6f));
        }

        static void Puerta(Transform t)
        {
            // Hoja sobre +Z con bisagra en el origen. Vidrio vertical con abertura real.
            Caja("MaderaInferior", t, new Vector3(0, 0.58f, 0.55f), new Vector3(0.065f, 1.16f, 1.06f), M["Puerta"], false);
            Caja("MaderaSuperior", t, new Vector3(0, 2.02f, 0.55f), new Vector3(0.065f, 0.18f, 1.06f), M["Puerta"], false);
            Caja("LateralBisagra", t, new Vector3(0, 1.55f, 0.22f), new Vector3(0.065f, 0.78f, 0.4f), M["Puerta"], false);
            Caja("LateralManija", t, new Vector3(0, 1.55f, 0.86f), new Vector3(0.065f, 0.78f, 0.38f), M["Puerta"], false);
            Caja("VentanaVertical", t, new Vector3(0, 1.55f, 0.55f), new Vector3(0.025f, 0.75f, 0.23f), M["Vidrio"], false);
            Caja("ManijaMetalica", t, new Vector3(0.07f, 1.02f, 0.9f), new Vector3(0.08f, 0.04f, 0.15f), M["Metal"], false);
            ColisionUnica(t, new Vector3(0, 1.06f, 0.55f), new Vector3(0.07f, 2.12f, 1.06f));
        }

        static void LED(Transform t)
        {
            Caja("MarcoLED", t, Vector3.zero, new Vector3(0.6f, 0.08f, 1.2f), M["Metal"], false);
            Caja("DifusorLED", t, new Vector3(0, -0.048f, 0), new Vector3(0.54f, 0.018f, 1.14f), M["LED"], false);
        }

        static void Ventilador(Transform t)
        {
            Primitiva(PrimitiveType.Cylinder, "Soporte", t, new Vector3(0, -0.14f, 0), new Vector3(0.045f, 0.14f, 0.045f), M["Metal"], false);
            Primitiva(PrimitiveType.Cylinder, "Motor", t, new Vector3(0, -0.28f, 0), new Vector3(0.25f, 0.07f, 0.25f), M["Blanco"], false);
            for (int i = 0; i < 3; i++)
            {
                var aspa = Grupo("Aspa_" + i, t, new Vector3(0, -0.28f, 0), i * 120);
                Caja("Paleta", aspa, new Vector3(0, 0, 0.43f), new Vector3(0.16f, 0.025f, 0.7f), M["Blanco"], false);
            }
        }

        static void Arbol(Transform t)
        {
            Primitiva(PrimitiveType.Cylinder, "Tronco", t, new Vector3(0, 2.5f, 0), new Vector3(0.6f, 2.5f, 0.6f), M["Madera"]);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.4f;
                Primitiva(PrimitiveType.Sphere, "CopaTropical_" + i, t,
                    new Vector3(Mathf.Cos(a) * 1.35f, 5.1f + (i % 2) * 0.8f, Mathf.Sin(a) * 1.35f),
                    new Vector3(3.8f, 3, 3.5f), M["Cesped"], false);
            }
        }

        public static void Pizarra(Transform padre, Vector3 posicion, float giro = 0, bool marcar = false)
        {
            var p = Grupo("Pizarra", padre, posicion, giro);
            Caja("MarcoMetalico", p, Vector3.zero, new Vector3(3.2f, 1.25f, 0.07f), M["Metal"], false);
            Caja("SuperficieBlanca", p, new Vector3(0, 0, -0.045f), new Vector3(3.1f, 1.15f, 0.02f), M["Blanco"], false);
            Caja("Bandeja", p, new Vector3(0, -0.65f, -0.08f), new Vector3(3.15f, 0.035f, 0.14f), M["Metal"], false);
            if (marcar) Marca(p, TipoElementoFICCT.Pizarra);
        }

        public static void MesasEstudiantes(Transform padre, Transform computadoras, bool laboratorio)
        {
            for (int bloque = 0; bloque < 2; bloque++)
                for (int fila = 0; fila < 5; fila++)
                {
                    float x = bloque == 0 ? -2.1f : 2.1f;
                    float z = 1.8f - fila * 1.3f;
                    Instancia(Prefab("MesaUniversitaria"), padre, new Vector3(x, 0, z), $"Mesa_B{bloque + 1}_Fila{fila + 1}");
                    for (int silla = 0; silla < C.sillasPorMesa; silla++)
                    {
                        float dx = C.sillasPorMesa == 1 ? 0 : (silla - (C.sillasPorMesa - 1) * 0.5f) * 0.83f;
                        Instancia(Prefab("SillaUniversitaria"), padre, new Vector3(x + dx, 0, z - 0.52f), $"Silla_B{bloque + 1}_F{fila + 1}_{silla + 1}");
                        if (laboratorio)
                        {
                            var pc = Instancia(Prefab("Computadora"), computadoras, new Vector3(x + dx, 0.8f, z), $"PC_B{bloque + 1}_F{fila + 1}_{silla + 1}");
                            Marca(pc, TipoElementoFICCT.Computadora, laboratorio: true);
                        }
                    }
                }
        }
    }
}
