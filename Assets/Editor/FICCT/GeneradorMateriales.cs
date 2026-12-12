using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FICCT.Editor
{
    internal class GeneradorMateriales
    {
        readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
        public Material this[string nombre] => materiales[nombre];

        public GeneradorMateriales()
        {
            Directory.CreateDirectory(FICCTObjetos.Carpeta + "/Materiales");
            Directory.CreateDirectory(FICCTObjetos.Carpeta + "/Texturas");
            AssetDatabase.Refresh();
            Crear("Pared", "#EDEDE8", "Concreto");
            Crear("Piso", "#A5A6A3", "Baldosas");
            Crear("Oscuro", "#484B50");
            Crear("Puerta", "#583A2C", "Madera");
            Crear("Azul", "#244F9C");
            Crear("Cortina", "#252F52", "Tela");
            Crear("Adoquin", "#B66C50", "Adoquines");
            Crear("Verde", "#448367");
            Crear("Rojo", "#BD242B");
            Crear("Madera", "#79513A", "Madera");
            Crear("Beige", "#D9D4C1");
            Crear("Negro", "#252525");
            Crear("Metal", "#9AA5AB", null, 0.7f);
            Crear("Vidrio", "#A3C3D4", null, 0.25f, true);
            Crear("Cesped", "#4A783F", "Cesped");
            Crear("Amarillo", "#E6BC37");
            Crear("Blanco", "#F4F4EF");
            Crear("Pantalla", "#163F69", null, 0, false, true);
            Crear("LED", "#F5F2DE", null, 0, false, true);
            // Materiales nuevos; no se altera el vidrio ni los materiales ya usados por aulas/PB.
            Crear("VidrioAccesos", "#E0E6E6", null, 0.15f, true, opacidad: 0.16f);
            Crear("IndicadorBotonera", "#549A72", null, 0, false, true);
            Crear("TelonRojo", "#8F2632", "Tela");
            Crear("MaderaOscura", "#4D3327", "Madera");
        }

        void Crear(string nombre, string hex, string textura = null, float metal = 0,
            bool vidrio = false, bool emision = false, float opacidad = 0.3f)
        {
            string ruta = FICCTObjetos.Carpeta + "/Materiales/" + nombre + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material != null) { materiales[nombre] = material; return; }
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("No se encontró URP/Lit. No se modificó el pipeline original.");
            material = new Material(shader) { name = nombre, enableInstancing = true };
            ColorUtility.TryParseHtmlString(hex, out Color color);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", vidrio ? 0.85f : metal > 0 ? 0.5f : 0.2f);
            if (textura != null)
            {
                material.SetTexture("_BaseMap", Textura(textura));
                material.SetTextureScale("_BaseMap", nombre == "Piso" || nombre == "Adoquin" ? Vector2.one : new Vector2(4, 4));
            }
            if (vidrio)
            {
                color.a = opacidad;
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Surface", 1);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0);
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetShaderPassEnabled("ShadowCaster", false);
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            if (emision)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 0.55f);
            }
            AssetDatabase.CreateAsset(material, ruta);
            materiales[nombre] = material;
        }

        static Texture2D Textura(string tipo)
        {
            string ruta = FICCTObjetos.Carpeta + "/Texturas/" + tipo + ".png";
            if (!File.Exists(ruta))
            {
                const int lado = 128;
                var t = new Texture2D(lado, lado, TextureFormat.RGB24, false);
                var colores = new Color[lado * lado];
                for (int y = 0; y < lado; y++)
                    for (int x = 0; x < lado; x++)
                    {
                        float ruido = Mathf.PerlinNoise(x * 0.23f, y * 0.23f);
                        float v = 0.88f + ruido * 0.12f;
                        if (tipo == "Baldosas" && (x % 32 < 1 || y % 32 < 1)) v = 0.58f;
                        if (tipo == "Adoquines" && (y % 16 < 2 || (x + (y / 16 % 2) * 16) % 32 < 2)) v = 0.62f;
                        if (tipo == "Madera") v *= 0.86f + 0.14f * Mathf.Sin(y * 0.5f + ruido);
                        if (tipo == "Tela") v *= 0.8f + 0.2f * Mathf.Sin(x * Mathf.PI / 8);
                        if (tipo == "Cesped") v *= 0.65f + ruido * 0.35f;
                        colores[y * lado + x] = new Color(v, v, v);
                    }
                t.SetPixels(colores);
                t.Apply();
                File.WriteAllBytes(ruta, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(ruta);
                var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
                importador.wrapMode = TextureWrapMode.Repeat;
                importador.filterMode = FilterMode.Bilinear;
                importador.mipmapEnabled = true;
                importador.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }
    }
}
