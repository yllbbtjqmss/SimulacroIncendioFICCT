using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FICCT.Jugabilidad
{
    [DefaultExecutionOrder(-50)]
    public sealed class InteraccionFICCT : MonoBehaviour
    {
        public PartidaFICCT partida;
        public InputActionReference accionInteractuar,accionDescargar;
        public Material materialEspuma;
        public float alcance=2.7f,alcanceDescarga=4,capacidad=20;
        public static bool ControlExclusivo { get; private set; }
        public bool EnHumo { get; set; }
        public string Contexto { get; private set; }
        public float Carga { get; private set; }
        public bool Equipado => modeloEquipado!=null;
        public bool Descargando { get; private set; }
        public int RaycastsDescarga { get; private set; }
        public int PulsacionesInteractuar { get; private set; }
        public ParticleSystem Espuma => espuma;
        Component seleccionado;
        GameObject modeloEquipado;
        ParticleSystem espuma;
        float consulta;
        InputAction entradaInteractuar;
        bool interaccionPendiente;
        void OnEnable()
        {
            ControlExclusivo=true;
            entradaInteractuar=accionInteractuar!=null?accionInteractuar.action:null;
            if(entradaInteractuar!=null) { entradaInteractuar.started+=SolicitarInteraccion; entradaInteractuar.Enable(); }
            if(accionDescargar!=null) accionDescargar.action.Enable();
        }
        void OnDisable()
        {
            if(entradaInteractuar!=null) entradaInteractuar.started-=SolicitarInteraccion;
            entradaInteractuar=null; interaccionPendiente=false;
            ControlExclusivo=partida!=null && partida.Finalizada; DetenerDescarga(); Contexto="";
        }
        void SolicitarInteraccion(InputAction.CallbackContext contexto)
        {
            // Interact usa Hold en el asset docente. started captura el toque
            // inicial, sin exigir mantener E ni depender de un sondeo por frame.
            if(partida!=null && !partida.Pausada && !partida.Finalizada && contexto.ReadValueAsButton()) interaccionPendiente=true;
        }
        void OnDestroy() { ControlExclusivo=false; }
        void Update()
        {
            if(partida.Finalizada || partida.Pausada) { interaccionPendiente=false; DetenerDescarga(); return; }
            consulta-=Time.unscaledDeltaTime;
            if(consulta<=0) { consulta=0.05f; Seleccionar(); }
            bool interactuar=interaccionPendiente || (entradaInteractuar==null && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame);
            interaccionPendiente=false;
            if(interactuar) { PulsacionesInteractuar++; Seleccionar(); EjecutarSeleccion(); }
            bool usar=accionDescargar!=null?accionDescargar.action.IsPressed():Mouse.current!=null && Mouse.current.leftButton.isPressed;
            if(usar) Descargar(Time.deltaTime); else DetenerDescarga();
        }
        public void Seleccionar()
        {
            seleccionado=null; Contexto="";
            var cam=partida.camara.transform;
            var hits=Physics.RaycastAll(cam.position,cam.forward,alcance,~0,QueryTriggerInteraction.Collide);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.transform.IsChildOf(partida.jugador.transform)) continue;
                var objetivo=hit.collider.GetComponentInParent<ObjetivoFICCT>();
                if(objetivo!=null)
                {
                    if(objetivo.tipo==TipoObjetivoFICCT.Extintor && Equipado && Carga>0) { Contexto="Ya tienes un extintor equipado."; return; }
                    seleccionado=objetivo;
                    Contexto=objetivo.tipo==TipoObjetivoFICCT.Pulsador?"[E] Activar alarma":"[E] Recoger extintor";
                    if(objetivo.tipo==TipoObjetivoFICCT.Pulsador && partida.Estado==EstadoSimulacro.Normal) Contexto+="\nEspera a que comience el incendio";
                    if(objetivo.tipo==TipoObjetivoFICCT.Pulsador && partida.PulsadorCompletado) Contexto+="\nAlarma ya activada · misión completada.";
                    return;
                }
                var persona=hit.collider.GetComponentInParent<PersonaSimulacroFICCT>();
                if(persona!=null && persona.PuedeAyudarse)
                {
                    seleccionado=persona;
                    var datos=persona.GetComponent<DatosPersonaFICCT>();
                    Contexto=persona.tipo==TipoPersonaFICCT.Rescatable?"[E] Ayudar a persona herida":datos!=null && datos.categoria==CategoriaPersonaFICCT.Decano?"[E] Guiar al Decano":"[E] Guiar "+(datos!=null?datos.nombreVisible:"persona");
                    if(datos!=null) Contexto+=" · "+datos.Puntaje+" puntos al llegar al encuentro";
                    return;
                }
                var puerta=hit.collider.GetComponentInParent<FICCTPuertaInteractiva>();
                if(puerta!=null) { if(!puerta.bloqueada) { seleccionado=puerta; Contexto="[E] "+(puerta.abierta?"Cerrar":"Abrir")+" puerta"; } return; }
                var mampara=hit.collider.GetComponentInParent<FICCTMampara>();
                if(mampara!=null) { seleccionado=mampara; Contexto="[E] Accionar mampara"; return; }
                if(!hit.collider.isTrigger) return; // Una pared REAL detiene la seleccion.
            }
        }
        public void EjecutarSeleccion()
        {
            if(partida.Finalizada || partida.Pausada || seleccionado==null) return;
            if(seleccionado is ObjetivoFICCT objetivo)
            {
                if(objetivo.tipo==TipoObjetivoFICCT.Pulsador)
                {
                    if(partida.Estado==EstadoSimulacro.Normal) partida.Notificar("Espera a que comience el incendio",3);
                    else partida.ActivarAlarma(true);
                }
                else Equipar(objetivo);
            }
            else if(seleccionado is PersonaSimulacroFICCT persona) persona.Ayudar();
            else if(seleccionado is FICCTPuertaInteractiva puerta) puerta.Interactuar();
            else if(seleccionado is FICCTMampara mampara) mampara.Interactuar();
            seleccionado=null; Seleccionar();
        }
        public bool Equipar(ObjetivoFICCT objeto)
        {
            if(partida.Finalizada || objeto==null || objeto.tipo!=TipoObjetivoFICCT.Extintor || (Equipado && Carga>0)) return false;
            DetenerDescarga();
            if(modeloEquipado!=null) Destroy(modeloEquipado);
            modeloEquipado=Instantiate(objeto.modelo.gameObject,partida.camara.transform);
            modeloEquipado.name="ExtintorEquipado";
            modeloEquipado.transform.localPosition=new Vector3(0.32f,-0.43f,0.65f);
            modeloEquipado.transform.localRotation=Quaternion.Euler(0,-15,0);
            modeloEquipado.transform.localScale=Vector3.one*0.65f;
            foreach(var col in modeloEquipado.GetComponentsInChildren<Collider>()) col.enabled=false;
            var boquilla=modeloEquipado.transform.Find("Boquilla");
            var go=new GameObject("EspumaExtintor"); go.transform.SetParent(boquilla!=null?boquilla:modeloEquipado.transform,false);
            espuma=go.AddComponent<ParticleSystem>();
            var main=espuma.main; main.playOnAwake=false; main.loop=true; main.startLifetime=0.35f; main.startSpeed=10; main.startSize=0.1f;
            main.startColor=new Color(1,1,1,0.8f); main.maxParticles=300; main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.scalingMode=ParticleSystemScalingMode.Shape; // La escala de la boquilla no reduce velocidad/alcance de la espuma.
            var em=espuma.emission; em.rateOverTime=100;
            var shape=espuma.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=8; shape.radius=0.025f;
            var renderer=espuma.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=materialEspuma; renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            espuma.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            Carga=capacidad; objeto.gameObject.SetActive(false); partida.Notificar("Extintor equipado. Manten clic izquierdo para descargar.");
            return true;
        }
        public void Descargar(float dt)
        {
            if(!Equipado || Carga<=0 || partida.Finalizada || partida.Pausada || dt<=0) { DetenerDescarga(); return; }
            float efectivo=Mathf.Min(Carga,dt); Carga-=efectivo; Descargando=true;
            if(!espuma.isPlaying) espuma.Play();
            var cam=partida.camara.transform; RaycastsDescarga++;
            var hits=Physics.RaycastAll(cam.position,cam.forward,alcanceDescarga,~0,QueryTriggerInteraction.Collide);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.transform.IsChildOf(partida.jugador.transform)) continue;
                var foco=hit.collider.GetComponentInParent<FocoIncendioFICCT>();
                if(foco!=null && foco.Activo) { foco.Descargar(efectivo); break; }
                if(!hit.collider.isTrigger) break;
            }
            if(Carga<=0) { DetenerDescarga(); partida.Notificar("Extintor agotado. Puedes recoger otro."); }
        }
        public void DetenerDescarga() { Descargando=false; if(espuma!=null && espuma.isPlaying) espuma.Stop(); }
    }
}
