using System.Globalization;
using UnityEditor;
using UnityEngine;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorEscaleras
    {
        public static Transform Crear(Transform edificio, bool undo = false)
        {
            var escaleras = Grupo("Escaleras", edificio);
            try
            {
            Marca(escaleras, TipoElementoFICCT.EscaleraFrontal, descripcion: "Revisión 2: tramos enfrentados al hall, sin rotar losas ni aulas.");
            float b = C.BordeEdificio;
            float p = C.anchoPasillo / 2;
            float inicioX = -p - 1.6f;
            float descansoX = -b + 1.6f;
            float largo = inicioX - descansoX;
            if (largo < 4.9f) throw new System.InvalidOperationException("El núcleo no admite descansos y tramos frontales seguros con estas dimensiones.");
            for (int nivel = 0; nivel < 4; nivel++)
            {
                var nucleo = Grupo($"Conexion_{nivel}_a_{nivel + 1}", escaleras, new Vector3(0, nivel * C.separacionPisos, 0));
                Marca(nucleo, TipoElementoFICCT.TramoEscalera, nivel, nivel + 1,
                    descripcion: "Dos tramos frontales de 2.2 m, descanso de 1.5 m y rampas de colisión continuas.");
                Tramo(nucleo, new Vector3(inicioX, 0, -3.7f), -90, largo, "TramoSubidaInicial");
                Tramo(nucleo, new Vector3(descansoX, C.separacionPisos / 2, -7.2f), 90, largo, "TramoRetorno");
                Caja("DescansoIntermedio", nucleo, new Vector3(descansoX - 0.75f, C.separacionPisos / 2 - 0.1f, -5.45f),
                    new Vector3(1.5f, 0.2f, 6.1f), M["Piso"]);
                Baranda(nucleo, new Vector3(descansoX - 1.45f, C.separacionPisos / 2, -8.45f), new Vector3(descansoX - 1.45f, C.separacionPisos / 2, -2.45f));
                foreach (float z in new[] { -8.45f, -2.45f })
                    Baranda(nucleo, new Vector3(descansoX - 1.45f, C.separacionPisos / 2, z), new Vector3(descansoX, C.separacionPisos / 2, z));
                Baranda(nucleo, new Vector3(descansoX, C.separacionPisos / 2, -6), new Vector3(descansoX, C.separacionPisos / 2, -4.9f));
            }
            for (int nivel = 0; nivel < 5; nivel++)
            {
                float y = nivel * C.separacionPisos;
                // Sólo una franja junto al hall. El hueco sobre los tramos sigue abierto.
                if (nivel > 0)
                    Caja("DescansoFrontal_P" + nivel, escaleras, new Vector3(-p - 0.8f, y - 0.12f, -7), new Vector3(1.6f, 0.24f, 10), M["Piso"]);
                Caja("ParedExteriorEscalera", escaleras, new Vector3(-b, y + C.alturaInterior / 2, -5),
                    new Vector3(C.grosorPared, C.alturaInterior, 14), M["Pared"]);
                Caja("ParedFondoEscalera", escaleras, new Vector3((-b - p) / 2, y + C.alturaInterior / 2, -12),
                    new Vector3(b - p, C.alturaInterior, C.grosorPared), M["Pared"]);
                // Sin el tabique lateral antiguo: desde el hall se ve de frente el primer tramo.
                Instancia(GeneradorMobiliario.Prefab("LuminariaLED"), escaleras,
                    new Vector3(-p - 0.8f, y + C.alturaInterior - 0.08f, -5.4f), "LED_Descanso_" + nivel);
                foreach (var segmento in new[] { new Vector2(-11.9f, -8.4f), new Vector2(-6, -4.9f), new Vector2(-2.5f, -2) })
                    Baranda(escaleras, new Vector3(inicioX, y, segmento.x), new Vector3(inicioX, y, segmento.y));
                Baranda(escaleras, new Vector3(-b + 0.15f, y, -2), new Vector3(inicioX, y, -2));
                if (nivel == 4)
                    Baranda(escaleras, new Vector3(inicioX, y, -4.8f), new Vector3(inicioX, y, -2.6f));
                if (nivel == 0)
                    Baranda(escaleras, new Vector3(inicioX, y, -8.3f), new Vector3(inicioX, y, -6.1f));
                if (nivel >= 1 && nivel <= 3) Rejilla(escaleras, nivel);
                Letrero("ESCALERA · PB / SALIDA\nRuta virtual del simulador", escaleras,
                    new Vector3(-p + 0.08f, y + 2.65f, -3.7f), 2.0f, -90, M["Verde"]);
            }
            return escaleras;
            }
            finally { if (undo) RegistrarJerarquiaCreada(escaleras, "Núcleo completo de escaleras frontales"); }
        }

        static void Tramo(Transform padre, Vector3 posicion, float giro, float largo, string nombre)
        {
            var t = Grupo(nombre, padre, posicion, giro);
            float h = C.separacionPisos / 2;
            const int pasos = 10;
            for (int i = 0; i < pasos; i++)
                Caja("Escalon_" + (i + 1), t, new Vector3(0, (i + 1) * h / pasos - 0.09f, (i + 0.5f) * largo / pasos),
                    new Vector3(2.2f, 0.18f, largo / pasos), M["Piso"], false);
            var rampa = Grupo("ColisionInclinada_NavMesh", t);
            var colision = rampa.gameObject.AddComponent<MeshCollider>();
            colision.sharedMesh = MallaRampa(2.2f, largo, h);
            Baranda(t, new Vector3(-1.08f, 0, 0), new Vector3(-1.08f, h, largo));
            Baranda(t, new Vector3(1.08f, 0, 0), new Vector3(1.08f, h, largo));
        }

        static void Rejilla(Transform padre, int piso)
        {
            var t = Grupo("RejillaEscalera_P" + piso, padre, new Vector3(-C.anchoPasillo / 2 - 0.20f, piso * C.separacionPisos, -5.4f), -90);
            Marca(t, TipoElementoFICCT.RejillaEscalera, piso, descripcion: "Reja enrollable levantada; paso inferior libre hasta 2.35 m.");
            foreach (float x in new[] { -3.2f, 3.2f })
                Caja("GuiaVertical", t, new Vector3(x, 1.55f, 0), new Vector3(0.07f, 3.1f, 0.09f), M["Metal"]);
            MallaMetalica(t, new Vector3(0, 2.7f, 0), 6.4f, 0.7f, "RejaLevantada");
            MallaMetalica(t, new Vector3(-4.825f, 1.15f, 0), 3.15f, 2.3f, "PanelLateralSur");
            // Terminar antes del retorno de la mampara académica: no enterrar malla en pared.
            MallaMetalica(t, new Vector3(4.575f, 1.15f, 0), 2.65f, 2.3f, "PanelLateralNorte");
            Caja("RematePanelNorte", t, new Vector3(5.9f, 1.15f, 0), new Vector3(0.05f, 2.3f, 0.06f), M["Metal"]);
            var rollo = Primitiva(PrimitiveType.Cylinder, "TamborEnrollado", t, new Vector3(0, 3.03f, 0), new Vector3(0.24f, 3.2f, 0.24f), M["Metal"], false);
            rollo.transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        static void MallaMetalica(Transform padre, Vector3 p, float ancho, float alto, string nombre)
        {
            var t = Grupo(nombre, padre, p);
            for (float x = -ancho / 2; x <= ancho / 2 + 0.01f; x += 0.2f)
                Caja("AlambreVertical", t, new Vector3(x, 0, 0), new Vector3(0.012f, alto, 0.018f), M["Metal"], false);
            for (float y = -alto / 2; y <= alto / 2 + 0.01f; y += 0.15f)
                Caja("AlambreHorizontal", t, new Vector3(0, y, 0), new Vector3(ancho, 0.012f, 0.018f), M["Metal"], false);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(ancho, alto, 0.025f); // Sólo el paño real: jamás el paso inferior abierto.
        }

        // Prisma delgado inclinado. La cara superior llega exactamente a ambos descansos.
        public static Mesh MallaRampa(float ancho, float largo, float subida)
        {
            if (!AssetDatabase.IsValidFolder(Carpeta + "/Mallas")) AssetDatabase.CreateFolder(Carpeta, "Mallas");
            string ruta = Carpeta + string.Format(CultureInfo.InvariantCulture, "/Mallas/Rampa_{0:F3}_{1:F3}_{2:F3}.asset", ancho, largo, subida);
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente != null) return existente;
            float a = ancho / 2;
            var mesh = new Mesh { name = "RampaContinua" };
            mesh.vertices = new[] {
                new Vector3(-a,0,0), new Vector3(a,0,0), new Vector3(-a,subida,largo), new Vector3(a,subida,largo),
                new Vector3(-a,-0.15f,0), new Vector3(a,-0.15f,0), new Vector3(-a,subida-0.15f,largo), new Vector3(a,subida-0.15f,largo) };
            mesh.triangles = new[] { 0,2,1, 1,2,3, 4,5,6, 5,7,6, 0,1,4, 1,5,4,
                2,6,3, 3,6,7, 0,4,2, 2,4,6, 1,3,5, 3,7,5 };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one,
                Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, ruta);
            return mesh;
        }
    }
}
