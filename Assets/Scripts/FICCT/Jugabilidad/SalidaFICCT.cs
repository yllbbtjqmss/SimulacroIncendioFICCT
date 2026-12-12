using System.Collections.Generic;
using UnityEngine;

namespace FICCT.Jugabilidad
{
    public sealed class SalidaFICCT : MonoBehaviour
    {
        public string identificador;
        public Transform interior,exterior;
        public bool emergencia,bloqueada;
        public bool JugadorCruzo { get; private set; }
        public readonly HashSet<string> personasQueCruzaron=new HashSet<string>();
        void OnTriggerEnter(Collider otro)
        {
            if(bloqueada) return;
            var persona=otro.GetComponentInParent<PersonaSimulacroFICCT>();
            if(persona!=null) personasQueCruzaron.Add(persona.identificador);
            if(otro.GetComponentInParent<ControladorPrimeraPersona>()!=null) JugadorCruzo=true;
        }
    }
}
