using System;
using UnityEngine;
using UnityEngine.Events;

public class GestorEmergencia : MonoBehaviour
{

    [SerializeField] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;
    [SerializeField] bool inicioAutomatico=true;
    bool iniciada;
    public bool Iniciada => iniciada;

    void Start()
    {
        if(inicioAutomatico) Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    public void IniciarEmergencia()
    {
        if(iniciada) return;
        iniciada=true;
        Debug.Log("!Empezo la emergencia!");
        alIniciarEmergencia?.Invoke();
    }
}
