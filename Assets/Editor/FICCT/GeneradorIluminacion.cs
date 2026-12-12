using UnityEngine;
using UnityEngine.Rendering;
using static FICCT.Editor.FICCTObjetos;

namespace FICCT.Editor
{
    internal static class GeneradorIluminacion
    {
        public static Light Crear(Transform raiz)
        {
            var luces = Grupo("Iluminacion", raiz);
            var sol = Grupo("SolSantaCruz", luces).gameObject.AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.color = new Color(1, 0.96f, 0.88f);
            sol.intensity = 1.15f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(48, -35, 0);
            RenderSettings.sun = sol;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.7f, 0.79f, 0.87f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.65f, 0.67f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.37f, 0.39f);
            RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = false;
            // Sólo cinco luces de relleno sin sombras; los cientos de paneles son emisivos.
            for (int piso = 0; piso < 5; piso++)
            {
                var luz = Grupo("RellenoPasillo_" + piso, luces, new Vector3(0, piso * C.separacionPisos + 2.6f, 20)).gameObject.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.intensity = 1.1f;
                luz.range = 12;
                luz.shadows = LightShadows.None;
            }
            return sol;
        }
    }
}
