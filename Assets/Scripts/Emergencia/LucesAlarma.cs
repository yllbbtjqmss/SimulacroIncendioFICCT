using System;
using UnityEngine;

public class LucesAlarma : MonoBehaviour
{
    [SerializeField] Light[] luces;
    [SerializeField] Light sol;
    [SerializeField] float intensidadMaxima = 4f;
    [SerializeField] float velocidad = 2f;
    [SerializeField] float intendidadSolEmergencia = 0.4f;
    [SerializeField] float intensidadCieloEmergencia = 0.3f;
    [SerializeField] Light[] lucesNormales=Array.Empty<Light>();
    [SerializeField] Renderer[] luminariasNormales=Array.Empty<Renderer>();
    [SerializeField] Light[] respaldoEmergencia=Array.Empty<Light>();
    [SerializeField] bool conservarLuzNatural;
    public bool Activas => activas;

    bool activas;

    void Awake()
    {
        foreach (Light luz in luces)
        {
            luz.enabled = false;
        }
        foreach(var l in respaldoEmergencia) if(l!=null) l.enabled=false;
    }

    public void Activar()
    {
        activas = true;
        if(!conservarLuzNatural) sol.intensity = intendidadSolEmergencia;
        foreach(var l in lucesNormales) if(l!=null) l.enabled=false;
        foreach(var l in respaldoEmergencia) if(l!=null) l.enabled=true;
        var bloque=new MaterialPropertyBlock();
        foreach(var r in luminariasNormales) if(r!=null)
        { r.GetPropertyBlock(bloque); bloque.SetColor("_EmissionColor",Color.black); r.SetPropertyBlock(bloque); bloque.Clear(); }

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        foreach (Light luz in luces)
        {
            luz.enabled = true;
        }
    }

    void Update()
    {
        if (!activas)
        {
            return;
        }

        float latido = Mathf.PingPong(Time.time * velocidad, 1f);
        foreach (Light luz in luces)
        {
            luz.intensity = latido * intensidadMaxima;
        }
    }
}
