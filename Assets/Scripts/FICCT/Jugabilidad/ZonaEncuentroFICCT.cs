using UnityEngine;
namespace FICCT.Jugabilidad
{
    public sealed class ZonaEncuentroFICCT : MonoBehaviour
    {
        public PartidaFICCT partida;
        public BoxCollider zona;
        float consulta;
        void OnTriggerEnter(Collider otro) { Registrar(otro); }
        void OnTriggerStay(Collider otro) { Registrar(otro); }
        void Registrar(Collider otro)
        {
            if(partida.Finalizada) return;
            var persona=otro.GetComponentInParent<PersonaSimulacroFICCT>();
            if(persona!=null) partida.RegistrarPersona(persona);
            if(otro.GetComponentInParent<ControladorPrimeraPersona>()==partida.jugador && !partida.JugadorSeguro) partida.RegistrarJugador(true);
        }
        void Update()
        {
            if(partida.Finalizada) return;
            consulta-=Time.deltaTime; if(consulta>0) return; consulta=0.25f;
            bool dentro=zona.bounds.Contains(partida.jugador.transform.position+Vector3.up*0.5f);
            if(dentro!=partida.JugadorSeguro) partida.RegistrarJugador(dentro);
            foreach(var p in partida.personas) if(!p.ASalvo && zona.bounds.Contains(p.transform.position+Vector3.up*0.5f)) partida.RegistrarPersona(p);
        }
    }
}
