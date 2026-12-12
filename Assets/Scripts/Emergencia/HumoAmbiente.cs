using UnityEngine;

public class HumoAmbiente : MonoBehaviour
{

    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    [SerializeField] float densidadMaxima = 0.06f;
    [SerializeField] float segundosHastaMaximo = 30;

    bool activo;
    float densidadActual;
    bool zonaSegura;
    public float DensidadActual => densidadActual;
    public void ZonaSegura(bool segura) { zonaSegura=segura; }
    public void Desactivar() { activo=false; densidadActual=0; RenderSettings.fog=false; RenderSettings.fogDensity=0; }

    public void Activar()
    {
        activo = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colorHumo;
        RenderSettings.fogDensity = 0f;
        densidadActual=0;
    }

    void Update()
    {
        if (!activo)
        {
            return;
        }

        float paso = densidadMaxima / segundosHastaMaximo * Time.deltaTime;
        densidadActual=Mathf.MoveTowards(densidadActual,densidadMaxima,paso);
        RenderSettings.fogDensity=zonaSegura?0:densidadActual;
    }
}
