using UnityEngine;
using UnityEngine.AI;

namespace FICCT.Jugabilidad
{
    public sealed class FocoIncendioFICCT : MonoBehaviour
    {
        public Fuego fuego;
        public NavMeshObstacle obstaculo;
        public bool grande;
        public bool esBloqueo;
        [Min(0.1f)] public float resistencia=2.5f;
        [Min(1)] public float crecimiento=25;
        [Min(0.5f)] public float radioHumo=3;
        [Min(1)] public float altoHumo=2.8f;
        public float anchoBloqueo;
        public bool Activo => fuego!=null && fuego.EstaEncendido;
        public bool Usado { get; private set; }
        public float ProgresoExtincion { get; private set; }
        public float Intensidad { get; private set; }
        PartidaFICCT partida;
        ParticleSystem[] sistemas;
        ParticleSystem llamas;
        Light luz;
        AudioSource audioFuego;
        float edad;
        public void Preparar(PartidaFICCT p)
        {
            partida=p;
            sistemas=GetComponentsInChildren<ParticleSystem>(true);
            foreach(var ps in sistemas)
            {
                var main=ps.main; main.playOnAwake=false; main.maxParticles=grande?160:100;
                main.startLifetime=ps.name.Contains("Humo")?4:1.3f;
                if(ps.name.Contains("Llamas")) llamas=ps;
                if(ps.name.Contains("Humo"))
                { main.startColor=new Color(0.4f,0.4f,0.4f,0.28f); main.startSpeed=0.8f; main.gravityModifier=-0.04f; }
                var renderer=ps.GetComponent<ParticleSystemRenderer>(); if(renderer!=null) renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            luz=GetComponentInChildren<Light>(true); luz.shadows=LightShadows.None;
            audioFuego=GetComponent<AudioSource>(); audioFuego.spatialBlend=1; audioFuego.minDistance=2; audioFuego.maxDistance=22;
            obstaculo.enabled=false;
            gameObject.SetActive(false);
        }
        public void Encender()
        {
            if(Usado || partida.Finalizada) return;
            Usado=true; gameObject.SetActive(true); edad=0;
            fuego.PermitirDanio=true; fuego.Encender();
            obstaculo.enabled=grande;
            if(anchoBloqueo>0)
            {
                obstaculo.size=new Vector3(anchoBloqueo,2.8f,3);
                obstaculo.center=new Vector3(0,1.4f,0);
                foreach(var ps in sistemas) { var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(anchoBloqueo,0.1f,1.5f); }
            }
            else if(grande) { obstaculo.size=new Vector3(1.8f,2.5f,1.8f); obstaculo.center=Vector3.up*1.25f; }
            obstaculo.carving=true; obstaculo.carveOnlyStationary=true;
            var zona=GetComponent<BoxCollider>(); zona.size=anchoBloqueo>0?new Vector3(anchoBloqueo,2.3f,3):grande?new Vector3(2.5f,2.3f,2.5f):new Vector3(1.2f,1.5f,1.2f);
            zona.center=Vector3.up*(zona.size.y/2);
        }
        void Update()
        {
            if(!Activo || partida.Finalizada) return;
            edad+=Time.deltaTime; Intensidad=Mathf.Lerp(0.45f,1,Mathf.Clamp01(edad/crecimiento));
            fuego.ConfigurarIntensidad((grande?5:2)*Intensidad);
            audioFuego.volume=(grande?0.8f:0.45f)*Intensidad;
            foreach(var ps in sistemas)
            {
                var main=ps.main; main.startSizeMultiplier=(ps==llamas?grande?1.3f:0.65f:grande?1.4f:0.8f)*Intensidad;
                var emission=ps.emission; emission.rateOverTime=(grande?35:18)*Intensidad;
            }
        }
        public bool Descargar(float segundos)
        {
            if(!Activo || partida.Finalizada) return false;
            if(grande) { partida.Notificar("Fuego demasiado grande. Busca una ruta alternativa.",2); return false; }
            ProgresoExtincion+=Mathf.Max(0,segundos);
            if(ProgresoExtincion>=resistencia)
            { fuego.Apagar(); obstaculo.enabled=false; partida.Notificar("Fuego pequeño extinguido. Continua con el rescate."); }
            return true;
        }
        public bool Expuesto(Vector3 posicion)
        {
            if(!Activo) return false;
            var delta=posicion-transform.position;
            return delta.y>=-0.2f && delta.y<altoHumo && new Vector2(delta.x,delta.z).sqrMagnitude<radioHumo*radioHumo;
        }
        public void RetirarBloqueoControlado() { fuego.Apagar(); obstaculo.enabled=false; }
        public void DetenerDanio() { fuego.PermitirDanio=false; }
    }
}
