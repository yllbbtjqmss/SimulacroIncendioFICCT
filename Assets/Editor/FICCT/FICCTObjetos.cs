using UnityEditor;
using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Globalization;

namespace FICCT.Editor
{
    internal static class FICCTObjetos
    {
        public const string Carpeta = "Assets/FICCTGenerado";
        public static FICCTConfiguracion C;
        public static GeneradorMateriales M;
        public static TMP_FontAsset Fuente;
        static readonly Dictionary<string, Mesh> mallasBaldosas = new Dictionary<string, Mesh>();

        // Registrar DESPUÉS de completar hijos/componentes. Nunca añadir hijos a esta raíz después.
        // El padre existente se registra aparte con SetTransformParent; no es un objeto nuevo.
        public static void RegistrarJerarquiaCreada(Transform raiz, string accion)
        {
            var padre = raiz.parent;
            raiz.SetParent(null, true); // Sólo se mueve una raíz recién creada, todavía no registrada.
            Undo.RegisterCreatedObjectUndo(raiz.gameObject, accion); // Incluye todos sus hijos actuales.
            Undo.RegisterFullObjectHierarchyUndo(raiz.gameObject, accion);
            if (padre != null) Undo.SetTransformParent(raiz, padre, accion);
        }

        public static Transform Grupo(string nombre, Transform padre, Vector3 posicion = default, float giro = 0)
        {
            var objeto = new GameObject(nombre);
            if(padre!=null && objeto.scene!=padre.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(objeto,padre.gameObject.scene);
            objeto.transform.SetParent(padre, false);
            objeto.transform.localPosition = posicion;
            objeto.transform.localRotation = Quaternion.Euler(0, giro, 0);
            return objeto.transform;
        }

        public static GameObject Caja(string nombre, Transform padre, Vector3 posicion, Vector3 tamano,
            Material material, bool colision = true)
        {
            return Primitiva(PrimitiveType.Cube, nombre, padre, posicion, tamano, material, colision);
        }

        public static GameObject Primitiva(PrimitiveType tipo, string nombre, Transform padre,
            Vector3 posicion, Vector3 tamano, Material material, bool colision = true)
        {
            var objeto = GameObject.CreatePrimitive(tipo);
            objeto.name = nombre;
            if(padre!=null && objeto.scene!=padre.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(objeto,padre.gameObject.scene);
            objeto.transform.SetParent(padre, false);
            objeto.transform.localPosition = posicion;
            objeto.transform.localScale = tamano;
            objeto.GetComponent<Renderer>().sharedMaterial = material;
            if (tipo == PrimitiveType.Cube && tamano.y < 0.5f &&
                (material == M["Piso"] || material == M["Adoquin"] || material.name == "DefinitivoCeramica"))
                objeto.GetComponent<MeshFilter>().sharedMesh = MallaBaldosas(objeto.GetComponent<MeshFilter>().sharedMesh, tamano);
            if (!colision) Object.DestroyImmediate(objeto.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(objeto, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            return objeto;
        }

        // UV según metros, para que una losa larga no estire las baldosas/adoquines.
        // Se comparte y guarda la malla: no se añaden objetos por cada pieza del piso.
        internal static Mesh MallaBaldosas(Mesh cubo, Vector3 tamano)
        {
            string clave = string.Format(CultureInfo.InvariantCulture, "CuboUV_{0:F3}_{1:F3}_{2:F3}", tamano.x, tamano.y, tamano.z);
            if (mallasBaldosas.TryGetValue(clave, out var guardada) && guardada != null) return guardada;
            if (!AssetDatabase.IsValidFolder(Carpeta + "/Mallas")) AssetDatabase.CreateFolder(Carpeta, "Mallas");
            string ruta = Carpeta + "/Mallas/" + clave + ".asset";
            guardada = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (guardada == null)
            {
                guardada = Object.Instantiate(cubo);
                guardada.name = clave;
                var vertices = guardada.vertices;
                var normales = guardada.normals;
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = Vector3.Scale(vertices[i], tamano);
                    Vector3 n = normales[i];
                    uv[i] = Mathf.Abs(n.y) > 0.5f ? new Vector2(p.x, p.z) / 2 :
                        Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y) / 2 : new Vector2(p.x, p.y) / 2;
                }
                guardada.uv = uv;
                AssetDatabase.CreateAsset(guardada, ruta);
            }
            mallasBaldosas[clave] = guardada;
            return guardada;
        }

        public static FICCTElemento Marca(Transform objeto, TipoElementoFICCT tipo, int piso = 0,
            int numero = 0, bool laboratorio = false, string descripcion = "")
        {
            var marca = objeto.gameObject.AddComponent<FICCTElemento>();
            marca.tipo = tipo;
            marca.piso = piso;
            marca.numero = numero;
            marca.laboratorio = laboratorio;
            marca.descripcion = descripcion;
            marca.configuracion = C;
            return marca;
        }

        // Los textos miran hacia -Z local; giro 0 es legible desde el sur.
        public static Transform Texto(string nombre, string contenido, Transform padre, Vector3 posicion,
            float ancho = 2, float alto = 0.5f, float giro = 0, float fuente = 3)
        {
            var t = Grupo(nombre, padre, posicion, giro);
            var texto = t.gameObject.AddComponent<TextMeshPro>();
            texto.font = Fuente;
            texto.text = contenido;
            texto.fontSize = fuente;
            texto.alignment = TextAlignmentOptions.Center;
            texto.color = Color.white;
            texto.rectTransform.sizeDelta = new Vector2(ancho, alto);
            texto.enableAutoSizing = true;
            texto.fontSizeMin = 0.5f;
            texto.fontSizeMax = fuente;
            texto.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        public static Transform Letrero(string texto, Transform padre, Vector3 posicion,
            float ancho = 1.4f, float giro = 0, Material fondo = null)
        {
            var t = Grupo("Letrero_" + texto.Replace('\n', '_'), padre, posicion, giro);
            Caja("Placa", t, Vector3.zero, new Vector3(ancho, 0.45f, 0.05f), fondo != null ? fondo : M["Azul"], false);
            Texto("Texto", texto, t, new Vector3(0, 0, -0.032f), ancho - 0.06f, 0.4f);
            return t;
        }

        public static void Barra(Transform padre, string nombre, Vector3 inicio, Vector3 fin,
            float grosor, Material material, bool colision = false)
        {
            var pieza = Caja(nombre, padre, (inicio + fin) / 2,
                new Vector3(grosor, grosor, Vector3.Distance(inicio, fin)), material, colision);
            pieza.transform.localRotation = Quaternion.LookRotation(fin - inicio);
        }

        public static void Baranda(Transform padre, Vector3 inicio, Vector3 fin)
        {
            var t = Grupo("Baranda", padre);
            int postes = Mathf.CeilToInt(Vector3.Distance(inicio, fin) / 1.2f);
            for (int i = 0; i <= postes; i++)
            {
                Vector3 p = Vector3.Lerp(inicio, fin, (float)i / postes);
                Caja("Poste", t, p + Vector3.up * 0.55f, new Vector3(0.06f, 1.1f, 0.06f), M["Metal"], false);
            }
            foreach (float y in new[] { 0.25f, 0.55f, 0.85f })
                Barra(t, "BarraHorizontal", inicio + Vector3.up * y, fin + Vector3.up * y, 0.045f, M["Metal"]);
            Barra(t, "PasamanosMarron", inicio + Vector3.up * 1.1f, fin + Vector3.up * 1.1f, 0.09f, M["Madera"]);
            // Barrera continua invisible: no se puede pasar entre las barras.
            var barrera = Caja("ColisionContinua", t, (inicio + fin) / 2 + Vector3.up * 0.55f,
                new Vector3(0.1f, 1.1f, Vector3.Distance(inicio, fin)), M["Metal"]);
            barrera.transform.localRotation = Quaternion.LookRotation(fin - inicio);
            barrera.GetComponent<Renderer>().enabled = false;
        }

        public static Transform Instancia(GameObject prefab, Transform padre, Vector3 posicion,
            string nombre, float giro = 0)
        {
            var objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            objeto.name = nombre;
            objeto.transform.localPosition = posicion;
            objeto.transform.localRotation = Quaternion.Euler(0, giro, 0);
            return objeto.transform;
        }
    }
}
