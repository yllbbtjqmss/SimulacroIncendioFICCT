using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FICCT.Jugabilidad
{
    public enum EstadoSimulacro { Normal,Incendio,Alarma,Evacuando,Victoria,Derrota }
    [DefaultExecutionOrder(-100)]
    public sealed class PartidaFICCT : MonoBehaviour
    {
        [Header("Unico coordinador: referencias del proyecto docente")]
        public ControladorPrimeraPersona jugador;
        public SaludJugador salud;
        public Camera camara;
        public GestorEmergencia emergencia;
        public HumoAmbiente humo;
        public LucesAlarma luces;
        public AudioSource sirena;
        public InteraccionFICCT interaccion;
        public HUDFICCT hud;
        public Transform encuentro;
        // Propiedad, no campo serializado: mantiene el esquema binario del
        // player existente y encuentra el punto aditivo al cargar la escena.
        Transform pasoPB;
        public Transform pasoPlantaBaja
        {
            get { if(pasoPB==null) pasoPB=transform.Find("PasoNavegablePlantaBaja"); return pasoPB; }
            set { pasoPB=value; }
        }
        public FocoIncendioFICCT[] focos=Array.Empty<FocoIncendioFICCT>();
        public PersonaSimulacroFICCT[] personas=Array.Empty<PersonaSimulacroFICCT>();
        public SalidaFICCT[] salidas=Array.Empty<SalidaFICCT>();
        public SenalFICCT[] senales=Array.Empty<SenalFICCT>();
        public FICCTPuertaInteractiva[] puertas=Array.Empty<FICCTPuertaInteractiva>();
        public FICCTMampara[] mamparas=Array.Empty<FICCTMampara>();
        [Header("Dificultad y tiempos (segundos)")]
        [Min(0)] public float inicioIncendio=10;
        [Min(1)] public float alarmaAutomatica=30;
        [Min(1)] public float tiempoMaximo=480;
        [Min(1)] public float demoraPropagacion=25;
        [Min(1)] public float intervaloPropagacion=12;
        [Min(1)] public float demoraBloqueo=25;
        [Min(1)] public float duracionBloqueo=65;
        [Range(2,12)] public int maximoFocos=6;
        [Min(0)] public float humoDePie=8;
        [Min(0)] public float humoAgachado=3;
        public bool bloqueoAutomatico=true;
        public EstadoSimulacro Estado { get; private set; }
        public bool Finalizada => Estado==EstadoSimulacro.Victoria || Estado==EstadoSimulacro.Derrota;
        public bool HayAlarma { get; private set; }
        public bool PulsadorCompletado { get; private set; }
        public bool JugadorSeguro { get; private set; }
        public bool Pausada { get; private set; }
        public float Tiempo { get; private set; }
        public int Rescatados => rescatados.Count;
        public int Evacuados => evacuados.Count;
        readonly MarcadorPuntajeFICCT marcador=new MarcadorPuntajeFICCT();
        public int PuntajeTotal => marcador.Total;
        public int EstudiantesEvacuados => marcador.Estudiantes;
        public int DocentesEvacuados => marcador.Docentes;
        public bool DecanoEvacuado => marcador.Decano;
        public int TotalCategoria(CategoriaPersonaFICCT categoria)
        {
            int total=0;
            foreach(var n in personas) if(n!=null && Categoria(n)==categoria) total++;
            return total;
        }
        public int PuntajeMaximo => TotalCategoria(CategoriaPersonaFICCT.Estudiante)*50+TotalCategoria(CategoriaPersonaFICCT.Docente)*80+TotalCategoria(CategoriaPersonaFICCT.Decano)*100;
        public string ClasificacionPuntaje => marcador.Clasificacion(PuntajeMaximo);
        static CategoriaPersonaFICCT Categoria(PersonaSimulacroFICCT n) => n.GetComponent<DatosPersonaFICCT>()?.categoria??CategoriaPersonaFICCT.Estudiante;
        public string Notificacion { get; private set; }
        public string MotivoFinal { get; private set; }
        public int CambiosRuta { get; private set; }
        public string MotivoBloqueo { get; private set; }
        float inicioBloqueoReal;
        float relojNormal,relojAlarma,proximaPropagacion,notificacionHasta,revisionPuertas,proximoIntentoBloqueo;
        bool bloqueoIntentado,bloqueoRetirado;
        readonly HashSet<string> rescatados=new HashSet<string>();
        readonly HashSet<string> evacuados=new HashSet<string>();
        void Awake()
        {
            marcador.Reiniciar();
            foreach(var n in personas) if(n!=null) n.GetComponent<DatosPersonaFICCT>()?.Reiniciar();
            Time.timeScale=1;
            // Compatibilidad aditiva con la copia integrada anterior: el punto
            // nuevo no exige reemplazar escena/arquitectura para un hotfix Mono.
            if(pasoPlantaBaja==null)
            {
                pasoPlantaBaja=transform.Find("PasoNavegablePlantaBaja");
                if(pasoPlantaBaja==null)
                {
                    pasoPlantaBaja=new GameObject("PasoNavegablePlantaBaja").transform;
                    pasoPlantaBaja.SetParent(transform,false);
                    pasoPlantaBaja.position=jugador.transform.root.TransformPoint(new Vector3(0,.01f,12));
                }
            }
            salud.GestionExterna=true; salud.DanioBloqueado=false; salud.AlMorir+=AlMorir;
            Estado=EstadoSimulacro.Normal;
        }
        void Start()
        {
            if(!NavMesh.SamplePosition(pasoPlantaBaja.position,out var paso,.5f,NavMesh.AllAreas) || Mathf.Abs(paso.position.y-pasoPlantaBaja.position.y)>.35f)
                throw new InvalidOperationException("El paso de evacuacion de PB no esta sobre el NavMesh existente.");
            pasoPlantaBaja.position=paso.position;
            humo.Desactivar();
            foreach(var foco in focos) foco.Preparar(this);
            foreach(var persona in personas) persona.Inicializar(this);
            Notificar("SIMULACRO DE INCENDIO — FICCT\nExplora la facultad y permanece atento a cualquier emergencia.\nWASD · Ratón · Shift correr · C agacharse · E interactuar · Clic extintor · Esc pausa",8);
        }
        void OnDestroy()
        {
            if(salud!=null) salud.AlMorir-=AlMorir;
            Time.timeScale=1;
        }
        void AlMorir() { Terminar(false,"La salud del jugador llego a cero."); }
        void Update()
        {
            if(Finalizada)
            {
                if(Keyboard.current!=null && Keyboard.current.rKey.wasPressedThisFrame) Reiniciar();
                return;
            }
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) Pausar(!Pausada);
            if(Pausada) return;
            if(Estado==EstadoSimulacro.Normal)
            { relojNormal+=Time.deltaTime; if(relojNormal>=inicioIncendio) IniciarIncendio(); }
            else
            {
                Tiempo+=Time.deltaTime;
                if(Tiempo>=tiempoMaximo) { Terminar(false,"Tiempo maximo de evacuacion agotado."); return; }
                if(!HayAlarma && Tiempo>=alarmaAutomatica) ActivarAlarma(false);
                if(Tiempo>=proximaPropagacion) { Propagar(); proximaPropagacion=Tiempo+intervaloPropagacion; }
                AplicarExposicionHumo(Time.deltaTime);
            }
            if(HayAlarma)
            {
                relojAlarma+=Time.deltaTime;
                if(bloqueoAutomatico && !bloqueoIntentado && relojAlarma>=demoraBloqueo && Time.time>=proximoIntentoBloqueo)
                { proximoIntentoBloqueo=Time.time+1; IntentarBloqueo(); }
                if(bloqueoIntentado && !bloqueoRetirado && relojAlarma>=inicioBloqueoReal+duracionBloqueo) RetirarBloqueo();
                revisionPuertas-=Time.deltaTime;
                if(revisionPuertas<=0) { revisionPuertas=0.6f; AbrirPuertasDeEvacuacion(); }
            }
            if(notificacionHasta<Time.unscaledTime) Notificacion="";
            RevisarVictoria();
        }
        public void IniciarIncendio()
        {
            if(Estado!=EstadoSimulacro.Normal || Finalizada) return;
            Estado=EstadoSimulacro.Incendio; Tiempo=0; proximaPropagacion=demoraPropagacion;
            humo.Activar();
            foreach(var f in focos) if(!f.esBloqueo) { f.Encender(); break; }
            Notificar("¡INCENDIO DETECTADO! Activa un pulsador. Humo peligroso: manten C para agacharte.",6);
        }
        public void ActivarAlarma(bool manual)
        {
            if(Finalizada || Estado==EstadoSimulacro.Normal) return;
            if(manual && !PulsadorCompletado)
            { PulsadorCompletado=true; Notificar("¡Alarma activada!",5); }
            if(HayAlarma) return;
            HayAlarma=true; Estado=EstadoSimulacro.Alarma;
            emergencia.IniciarEmergencia(); // Evento docente: SOLO sirena y luces, sin volver a encender focos.
            AbrirPuertasDeEvacuacion(true);
            foreach(var persona in personas) persona.RecibirAlarma();
            foreach(var senal in senales) senal.ActualizarEstado();
            Estado=EstadoSimulacro.Evacuando;
            if(!manual) Notificar("ALARMA AUTOMATICA. Aun puedes activar un pulsador para completar la mision.",6);
        }
        void Propagar()
        {
            int activos=0; foreach(var f in focos) if(f.Activo) activos++;
            if(activos>=maximoFocos-1) return; // Reservar un cupo para el bloqueo controlado.
            foreach(var f in focos)
                if(!f.esBloqueo && !f.Usado && Vector3.Distance(f.transform.position,jugador.transform.position)>3)
                {
                    bool ocupado=false;
                    foreach(var n in personas) if(!n.ASalvo && Vector3.Distance(f.transform.position,n.transform.position)<2.4f) { ocupado=true; break; }
                    if(ocupado) continue;
                    f.Encender(); Notificar("El incendio se ha extendido. Busca una zona segura.",4); break;
                }
        }
        public void AplicarExposicionHumo(float dt)
        {
            if(Finalizada || JugadorSeguro || Estado==EstadoSimulacro.Normal || salud.EstaMuerto) return;
            bool expuesto=false;
            foreach(var f in focos) if(f.Expuesto(jugador.transform.position)) { expuesto=true; break; }
            // Una sola dosis por frame aunque se solapen varios focos.
            if(expuesto) salud.AplicarDanio((jugador.Agachado?humoAgachado:humoDePie)*dt);
            interaccion.EnHumo=expuesto;
        }
        public bool RutaCompleta(Vector3 desde,Vector3 hacia)
        {
            var filtro=new NavMeshQueryFilter { agentTypeID=0,areaMask=NavMesh.AllAreas };
            if(!NavMesh.SamplePosition(desde,out var a,0.8f,filtro) || !NavMesh.SamplePosition(hacia,out var b,0.8f,filtro)) return false;
            var path=new NavMeshPath();
            return NavMesh.CalculatePath(a.position,b.position,filtro,path) && path.status==NavMeshPathStatus.PathComplete;
        }
        public bool IntentarBloqueo()
        {
            bool Posponer(string motivo) { MotivoBloqueo=motivo; return false; }
            if(!HayAlarma || Finalizada || salidas.Length<2 || bloqueoIntentado) return Posponer("Estado no apto o bloqueo ya aplicado.");
            int activos=0; foreach(var f in focos) if(f.Activo) activos++;
            if(activos>=maximoFocos) return Posponer("Limite de focos activos.");
            foreach(var f in focos) if(f.esBloqueo)
            {
                bool EnFranja(Vector3 pos) => Mathf.Abs(pos.y-f.transform.position.y)<2 && Mathf.Abs(pos.z-f.transform.position.z)<2.1f && Mathf.Abs(pos.x-f.transform.position.x)<f.anchoBloqueo/2+.4f;
                if(EnFranja(jugador.transform.position)) return Posponer("Jugador dentro del volumen de Carve.");
                foreach(var n in personas) if(!n.ASalvo && EnFranja(n.transform.position)) return Posponer(n.identificador+" dentro del volumen de Carve.");
            }
            if(!RutaCompleta(salidas[1].interior.position,encuentro.position))
            { Notificar("Bloqueo pospuesto: se conserva una salida segura.",4); return Posponer("Salida alternativa sin ruta al encuentro."); }
            foreach(var p in personas)
                if(!p.ASalvo && !(p.FueraDelEdificio?p.TieneRutaHacia(encuentro.position):p.RutaHaciaSalidaDisponible(salidas[1])))
                    return Posponer(p.identificador+" sin ruta alternativa desde "+p.transform.position.ToString("F3")+" onMesh="+p.agente.isOnNavMesh+" onLink="+p.agente.isOnOffMeshLink);
            bloqueoIntentado=true; inicioBloqueoReal=relojAlarma; salidas[0].bloqueada=true; MotivoBloqueo="Aplicado";
            foreach(var f in focos) if(f.esBloqueo) { f.Encender(); break; }
            foreach(var p in personas) p.SolicitarRecalculo();
            foreach(var s in senales) s.ActualizarEstado();
            CambiosRuta++;
            Notificar("RUTA BLOQUEADA. Sigue la señalizacion alternativa hacia la plaza.",7);
            return true;
        }
        public void RetirarBloqueo()
        {
            if(!bloqueoIntentado || bloqueoRetirado) return;
            bloqueoRetirado=true; salidas[0].bloqueada=false;
            foreach(var f in focos) if(f.esBloqueo) f.RetirarBloqueoControlado();
            foreach(var s in senales) s.ActualizarEstado();
            foreach(var p in personas) p.SolicitarRecalculo();
            Notificar("La ruta principal vuelve a estar disponible.",4);
        }
        public void RegistrarPersona(PersonaSimulacroFICCT persona)
        {
            if(persona==null || Finalizada || !HayAlarma || Array.IndexOf(personas,persona)<0 || Vector3.Distance(persona.transform.position,encuentro.position)>6.5f) return;
            if(!evacuados.Add(persona.identificador)) return;
            // Unico punto de concesion: misma llegada real y mismo ID que el contador existente.
            if(marcador.Registrar(persona.identificador,Categoria(persona)))
                persona.GetComponent<DatosPersonaFICCT>()?.ConfirmarLlegada();
            if(persona.tipo==TipoPersonaFICCT.Rescatable && persona.Ayudada) rescatados.Add(persona.identificador);
            persona.PonerASalvo(); RevisarVictoria();
        }
        public void RegistrarJugador(bool dentro)
        {
            JugadorSeguro=dentro; humo.ZonaSegura(dentro);
            if(dentro) { interaccion.EnHumo=false; if(!Finalizada) Notificar("PUNTO DE ENCUENTRO. Se registran personas solo al llegar realmente.",4); }
            RevisarVictoria();
        }
        void RevisarVictoria()
        { if(!Finalizada && HayAlarma && JugadorSeguro && Rescatados==3 && PulsadorCompletado && !salud.EstaMuerto) Terminar(true,"Objetivos obligatorios completados."); }
        public void Terminar(bool victoria,string motivo)
        {
            if(Finalizada) return;
            Estado=victoria?EstadoSimulacro.Victoria:EstadoSimulacro.Derrota; MotivoFinal=motivo;
            salud.DetenerDanio(); jugador.enabled=false; interaccion.enabled=false;
            foreach(var f in focos) f.DetenerDanio();
            foreach(var p in personas) p.Detener();
            humo.Desactivar(); sirena.Stop();
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            Pausada=false; Time.timeScale=1; hud.MostrarResultados();
        }
        public void Notificar(string texto,float segundos=4) { Notificacion=texto; notificacionHasta=Time.unscaledTime+segundos; }
        public string Objetivo => Estado==EstadoSimulacro.Normal?"Explora la facultad.":!PulsadorCompletado?"Activa un pulsador de alarma.":Rescatados<3?"Ayuda a las tres personas heridas y acompañalas al punto de encuentro.":"Dirigete al punto de encuentro.";
        public void Pausar(bool pausa)
        {
            if(Finalizada) return;
            Pausada=pausa; Time.timeScale=pausa?0:1; jugador.enabled=!pausa;
            Cursor.lockState=pausa?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=pausa;
        }
        public void Reiniciar() { Time.timeScale=1; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
        public void Salir() { Time.timeScale=1; Application.Quit(); }
        void AbrirPuertasDeEvacuacion(bool todas=false)
        {
            foreach(var p in puertas)
            {
                if(p==null || p.bloqueada || p.abierta) continue;
                bool cerca=todas;
                if(!cerca) foreach(var n in personas) if(!n.ASalvo && (n.transform.position-p.transform.position).sqrMagnitude<16) { cerca=true; break; }
                if(cerca) { p.abierta=true; p.Aplicar(); }
            }
            foreach(var m in mamparas) if(m!=null && m.apertura!=AperturaMampara.AmbosParesAbiertos)
            { m.apertura=AperturaMampara.AmbosParesAbiertos; m.AplicarApertura(); }
        }
    }
}
