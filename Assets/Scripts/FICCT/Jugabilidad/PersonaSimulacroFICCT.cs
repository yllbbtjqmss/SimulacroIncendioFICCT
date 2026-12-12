using UnityEngine;
using UnityEngine.AI;
using TMPro;

namespace FICCT.Jugabilidad
{
    public enum TipoPersonaFICCT { Normal,Rescatable,Desorientada }
    public sealed class PersonaSimulacroFICCT : MonoBehaviour
    {
        public string identificador;
        public int indice;
        public TipoPersonaFICCT tipo;
        public NavMeshAgent agente;
        public PersonaEvacuando original;
        public Transform[] actividad;
        public TMP_Text rotulo;
        public float velocidadEvacuacion=2.4f;
        public bool Ayudada { get; private set; }
        public bool ASalvo { get; private set; }
        public int Recalculos { get; private set; }
        public int SalidaElegida { get; private set; }=-1;
        public float DistanciaRecorrida { get; private set; }
        public bool FueraDelEdificio => evacua && fase>=2;
        bool RequierePasoPB => partida.pasoPlantaBaja!=null && transform.position.y>partida.pasoPlantaBaja.position.y+1;
        public bool PuedeAyudarse => partida!=null && partida.HayAlarma && !partida.Finalizada && !Ayudada && !ASalvo && tipo!=TipoPersonaFICCT.Normal;
        PartidaFICCT partida;
        float revision,pausa;
        bool evacua;
        int fase,turno;
        Vector3 anterior;
        NavMeshPath path;
        void Awake() { path=new NavMeshPath(); }
        public void Inicializar(PartidaFICCT p)
        {
            partida=p; anterior=transform.position; revision=0.1f+indice*0.035f;
            // Start ocurre despues de OnEnable del NavMeshSurface existente.
            // Evita intentar registrar agentes antes de que se carguen sus datos.
            agente.enabled=true;
            agente.autoRepath=true; agente.autoTraverseOffMeshLink=true;
            agente.speed=tipo==TipoPersonaFICCT.Normal?1+0.15f*(indice%5):0.9f;
            agente.avoidancePriority=20+indice*2; agente.stoppingDistance=0.35f;
            if(rotulo!=null) rotulo.gameObject.SetActive(false);
            if(agente.isOnNavMesh) agente.isStopped=tipo!=TipoPersonaFICCT.Normal;
            original.ConfigurarEncuentro(p.encuentro);
        }
        void Update()
        {
            if(partida==null || partida.Finalizada || ASalvo || !agente.enabled || !agente.isOnNavMesh) return;
            DistanciaRecorrida+=Vector3.Distance(anterior,transform.position); anterior=transform.position;
            revision-=Time.deltaTime;
            if(revision>0) return;
            revision=0.65f+(indice%7)*0.055f;
            if(rotulo!=null && rotulo.gameObject.activeSelf)
                rotulo.transform.rotation=Quaternion.LookRotation(rotulo.transform.position-partida.camara.transform.position);
            if(tipo==TipoPersonaFICCT.Rescatable)
            {
                if(Ayudada) SeguirJugador();
                return;
            }
            if(evacua) AvanzarEvacuacion();
            else if(tipo==TipoPersonaFICCT.Normal) ActividadNormal();
        }
        void ActividadNormal()
        {
            if(agente.pathPending || (agente.hasPath && agente.remainingDistance>0.65f)) return;
            if(pausa>0) { pausa-=revision; return; }
            if(actividad==null || actividad.Length==0) return;
            for(int intento=0;intento<actividad.Length;intento++)
            {
                var punto=actividad[(turno++ + indice)%actividad.Length];
                if(Mathf.Abs(punto.position.y-transform.position.y)>0.5f || Vector3.Distance(punto.position,transform.position)<1.3f) continue;
                if(AsignarDestino(punto.position)) { pausa=0.8f+(indice%4)*0.6f; return; }
            }
        }
        public void RecibirAlarma()
        {
            if(partida.Finalizada || ASalvo) return;
            agente.speed=velocidadEvacuacion;
            if(tipo==TipoPersonaFICCT.Normal) { evacua=true; SolicitarRecalculo(); }
            else if(rotulo!=null) rotulo.gameObject.SetActive(true);
        }
        public void Ayudar()
        {
            if(!PuedeAyudarse) return;
            Ayudada=true; agente.isStopped=false;
            if(tipo==TipoPersonaFICCT.Desorientada)
            { evacua=true; SolicitarRecalculo(); partida.Notificar("Persona desorientada orientada. Evacuara por una salida disponible."); }
            else { rotulo.text="SIGUIENDO AL JUGADOR"; partida.Notificar("Rescate iniciado. La persona cuenta como salvada SOLO al llegar al encuentro."); SeguirJugador(); }
        }
        void SeguirJugador()
        {
            var jugador=partida.jugador.transform;
            var deseado=jugador.position-jugador.forward*(1.3f+(indice%3)*0.45f)+jugador.right*((indice%3-1)*0.7f);
            agente.stoppingDistance=0.7f;
            if(Vector3.Distance(transform.position,jugador.position)<1.6f) { agente.isStopped=true; return; }
            if(!AsignarDestino(deseado) && RequierePasoPB) AsignarDestino(partida.pasoPlantaBaja.position);
        }
        public void SolicitarRecalculo()
        {
            revision=0.65f+indice*0.025f;
            // Quien ya cruzo una salida no debe volver a entrar al edificio.
            if(evacua && fase>=2) return;
            fase=0; SalidaElegida=-1;
        }
        public bool ElegirRuta()
        {
            Recalculos++;
            for(int intento=0;intento<partida.salidas.Length;intento++)
            {
                int i=(indice+intento)%partida.salidas.Length; var salida=partida.salidas[i];
                if(salida.bloqueada || !RutaHaciaSalidaDisponible(salida) ||
                    !partida.RutaCompleta(salida.interior.position,salida.exterior.position) || !partida.RutaCompleta(salida.exterior.position,partida.encuentro.position)) continue;
                SalidaElegida=i; fase=RequierePasoPB?-1:0;
                return AsignarDestino(fase<0?partida.pasoPlantaBaja.position:salida.interior.position);
            }
            agente.isStopped=true; return false;
        }
        void AvanzarEvacuacion()
        {
            if(agente.pathPending) return;
            if(SalidaElegida<0 || (fase<2 && partida.salidas[SalidaElegida].bloqueada) || agente.pathStatus==NavMeshPathStatus.PathPartial || agente.pathStatus==NavMeshPathStatus.PathInvalid)
            { ElegirRuta(); return; }
            if(!agente.hasPath || agente.remainingDistance<0.8f)
            {
                fase++;
                if(fase==0) AsignarDestino(partida.salidas[SalidaElegida].interior.position);
                else if(fase==1) AsignarDestino(partida.salidas[SalidaElegida].exterior.position);
                else
                {
                    var offset=new Vector3((indice%5-2)*0.75f,0,(indice/5-2)*0.7f);
                    if(Vector3.Distance(transform.position,partida.encuentro.position)<5.3f) partida.RegistrarPersona(this);
                    else AsignarDestino(partida.encuentro.position+offset);
                }
            }
        }
        public bool AsignarDestino(Vector3 destino)
        {
            if(!agente.enabled || !agente.isOnNavMesh || !NavMesh.SamplePosition(destino,out var hit,0.8f,agente.areaMask) || Mathf.Abs(hit.position.y-destino.y)>0.5f) return false;
            if(!agente.CalculatePath(hit.position,path) || path.status!=NavMeshPathStatus.PathComplete) return false;
            agente.isStopped=false;
            return original.EvacuarHacia(hit.position);
        }
        public bool TieneRutaHacia(Vector3 destino)
        {
            if(!agente.enabled || !agente.isOnNavMesh || !NavMesh.SamplePosition(destino,out var hit,.8f,agente.areaMask)) return false;
            // Usar el poligono nativo del agente evita reproyectarlo a otro
            // tramo/piso al consultar una escalera. No altera su destino.
            if(agente.isOnOffMeshLink)
                return partida.RutaCompleta(agente.currentOffMeshLinkData.endPos,hit.position);
            if(path==null) path=new NavMeshPath();
            return agente.CalculatePath(hit.position,path) && path.status==NavMeshPathStatus.PathComplete;
        }
        public bool RutaHaciaSalidaDisponible(SalidaFICCT salida)
        {
            // Las consultas largas entre plantas y el extremo norte exceden
            // la consulta completa del NavMesh existente. Validar y RECORRER
            // ambos tramos reales, no aceptar un PathPartial ni saltar al NPC.
            return RequierePasoPB?
                TieneRutaHacia(partida.pasoPlantaBaja.position) && partida.RutaCompleta(partida.pasoPlantaBaja.position,salida.interior.position):
                TieneRutaHacia(salida.interior.position);
        }
        public void PonerASalvo()
        {
            ASalvo=true; Detener();
            foreach(var c in GetComponentsInChildren<Collider>()) c.enabled=false;
            agente.enabled=false;
            if(rotulo!=null) { rotulo.text="A SALVO"; rotulo.color=Color.green; }
        }
        public void Detener() { if(agente.enabled && agente.isOnNavMesh) { agente.isStopped=true; agente.ResetPath(); } }
    }
}
