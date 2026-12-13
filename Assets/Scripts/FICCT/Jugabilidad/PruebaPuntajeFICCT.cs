using UnityEngine;

namespace FICCT.Jugabilidad
{
    // Se agrega SOLO desde el menu explicito de prueba; no arranca automaticamente.
    public sealed class PruebaPuntajeFICCT : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [System.Serializable] sealed class Paso { public string prueba,detalle; public bool correcto; }
        [System.Serializable] sealed class Informe
        {
            public bool correcto;
            public string limites="Escenario controlado en Play: NPC se ubican con Warp a 8 m del encuentro SOLO al preparar casos y luego caminan realmente; resto de NPC detenidos temporalmente. No certifica recorrido completo.";
            public System.Collections.Generic.List<Paso> pasos=new System.Collections.Generic.List<Paso>();
            public System.Collections.Generic.List<string> errores=new System.Collections.Generic.List<string>();
        }
        readonly Informe informe=new Informe();
        public static bool Terminada { get; private set; }
        public static bool Aprobada { get; private set; }
        public static void Preparar() { Terminada=false; Aprobada=false; }
        float inicio;
        void Start()
        {
            Preparar(); inicio=Time.realtimeSinceStartup;
            Application.logMessageReceived+=Log;
            StartCoroutine(Protegida(Ejecutar()));
        }
        void Log(string mensaje,string pila,LogType tipo)
        { if(tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert) informe.errores.Add(mensaje+"\n"+pila); }
        void Update() { if(!Terminada && Time.realtimeSinceStartup-inicio>100) { Check("Watchdog",false,"100 segundos reales superados"); Finalizar(); } }
        void Check(string id,bool ok,string detalle="") { informe.pasos.Add(new Paso { prueba=id,correcto=ok,detalle=detalle }); }
        System.Collections.IEnumerator Protegida(System.Collections.IEnumerator rutina)
        {
            while(!Terminada)
            {
                bool siguiente=false; object espera=null;
                try { siguiente=rutina.MoveNext(); if(siguiente) espera=rutina.Current; }
                catch(System.Exception e) { informe.errores.Add(e.ToString()); }
                if(!siguiente) break;
                yield return espera;
            }
            Finalizar();
        }
        System.Collections.IEnumerator Ejecutar()
        {
            yield return null; yield return new WaitForSeconds(1.2f); // Esperar tambien Carve local de visita.
            var p=Object.FindAnyObjectByType<PartidaFICCT>();
            Check("Partida_y_categorias",p!=null && p.personas.Length==24 && p.TotalCategoria(CategoriaPersonaFICCT.Decano)==1 && p.TotalCategoria(CategoriaPersonaFICCT.Docente)==2 && p.TotalCategoria(CategoriaPersonaFICCT.Estudiante)==21);
            if(p==null) yield break;
            Check("Inicio_cero",p.PuntajeTotal==0 && p.PuntajeMaximo==1310 && !p.DecanoEvacuado);
            var oficina=p.GetComponentInChildren<OficinaDecanoFICCT>();
            Check("Oficina_unica",p.GetComponentsInChildren<OficinaDecanoFICCT>().Length==1 && oficina.puertaExistente!=null && oficina.sillaVisita!=null);
            bool rutas=true;
            foreach(var n in p.personas) rutas&=n.agente.enabled && n.agente.isOnNavMesh && n.TieneRutaHacia(p.pasoPlantaBaja.position);
            foreach(var s in p.salidas) rutas&=p.RutaCompleta(p.pasoPlantaBaja.position,s.interior.position) && p.RutaCompleta(s.interior.position,s.exterior.position) && p.RutaCompleta(s.exterior.position,p.encuentro.position);
            Check("NavMesh_24_y_dos_salidas_con_Carve_oficina",rutas);
            PersonaSimulacroFICCT estudiante=null,docente=null,decano=null;
            foreach(var n in p.personas)
            {
                var datos=n.GetComponent<DatosPersonaFICCT>();
                if(datos.categoria==CategoriaPersonaFICCT.Decano) decano=n;
                else if(datos.categoria==CategoriaPersonaFICCT.Docente && docente==null) docente=n;
                else if(datos.categoria==CategoriaPersonaFICCT.Estudiante && n.tipo==TipoPersonaFICCT.Rescatable && estudiante==null) estudiante=n;
                n.enabled=false; n.agente.isStopped=true; n.agente.ResetPath();
            }
            if(estudiante==null || docente==null || decano==null) throw new System.InvalidOperationException("Faltan actores de prueba.");
            p.IniciarIncendio(); p.ActivarAlarma(true);
            estudiante.Ayudar(); decano.Ayudar();
            Check("Ayuda_no_otorga_puntos",p.PuntajeTotal==0 && estudiante.Ayudada && decano.Ayudada);
            p.RegistrarPersona(estudiante); Check("Registro_lejano_rechazado",p.PuntajeTotal==0 && !estudiante.GetComponent<DatosPersonaFICCT>().YaPuntuada);
            int[] esperados={50,130,230}; var actores=new[]{estudiante,docente,decano};
            for(int i=0;i<actores.Length;i++)
            {
                var n=actores[i];
                var inicial=p.encuentro.position+Vector3.right*8+Vector3.forward*(i-1)*.8f;
                if(!UnityEngine.AI.NavMesh.SamplePosition(inicial,out var punto,.8f,UnityEngine.AI.NavMesh.AllAreas) || Vector3.Distance(punto.position,p.encuentro.position)<7)
                    throw new System.InvalidOperationException("Preparacion sin espacio exterior navegable a 8 m.");
                if(!n.agente.Warp(punto.position)) throw new System.InvalidOperationException("No se pudo preparar NPC.");
                n.agente.speed=3; n.agente.stoppingDistance=.15f; n.agente.isStopped=false;
                if(!n.agente.SetDestination(p.encuentro.position)) throw new System.InvalidOperationException("Sin ruta real hacia encuentro.");
                float limite=Time.time+12;
                while(!n.ASalvo && Time.time<limite) yield return null;
                Check("Llegada_real_"+n.GetComponent<DatosPersonaFICCT>().categoria,n.ASalvo && n.GetComponent<DatosPersonaFICCT>().YaPuntuada && p.PuntajeTotal==esperados[i],"Total="+p.PuntajeTotal);
                int antes=p.PuntajeTotal; p.RegistrarPersona(n); p.RegistrarPersona(n);
                Check("No_duplicados_"+i,p.PuntajeTotal==antes);
            }
            yield return new WaitForSeconds(.2f);
            Check("Desglose_230",p.PuntajeTotal==230 && p.EstudiantesEvacuados==1 && p.DocentesEvacuados==1 && p.DecanoEvacuado);
            Check("HUD_visible",p.hud.puntaje!=null && p.hud.puntaje.gameObject.activeInHierarchy && p.hud.puntaje.text.Contains("230") && p.hud.puntaje.text.Contains("Docentes: 1/2"));
            p.Terminar(false,"Ensayo de resumen de derrota");
            Check("Resumen_derrota",p.hud.panelResultados.activeSelf && p.hud.resumen.text.Contains("230") && p.hud.resumen.text.Contains("Decano: Sí"));
            int congelado=p.PuntajeTotal; p.RegistrarPersona(docente); Check("Congelado_al_final",p.PuntajeTotal==congelado);
            p.Reiniciar(); yield return null; yield return new WaitForSeconds(.8f);
            p=Object.FindAnyObjectByType<PartidaFICCT>();
            bool reinicio=p!=null && p.PuntajeTotal==0 && p.EstudiantesEvacuados==0 && p.DocentesEvacuados==0 && !p.DecanoEvacuado;
            if(p!=null) foreach(var n in p.personas) reinicio&=!n.GetComponent<DatosPersonaFICCT>().YaPuntuada;
            Check("Reinicio_limpia_puntaje_y_banderas",reinicio);
            if(p!=null)
            {
                p.Terminar(true,"Ensayo visual del resumen de victoria; no acredita misiones");
                Check("Resumen_victoria",p.hud.panelResultados.activeSelf && p.hud.titulo.text.Contains("EXITOSA") && p.hud.resumen.text.Contains("PUNTAJE: 0"));
            }
        }
        void Finalizar()
        {
            if(Terminada) return; Terminada=true;
            Aprobada=informe.pasos.Count>=15 && informe.errores.Count==0;
            foreach(var paso in informe.pasos) Aprobada&=paso.correcto;
            informe.correcto=Aprobada; Application.logMessageReceived-=Log;
            System.IO.Directory.CreateDirectory("Evidencia/Puntaje");
            System.IO.File.WriteAllText("Evidencia/Puntaje/PlayPuntaje.json",JsonUtility.ToJson(informe,true));
            Debug.Log("[FICCT PUNTAJE] "+(Aprobada?"PASS":"FAIL")+" - Evidencia/Puntaje/PlayPuntaje.json");
        }
        void OnDestroy() { Application.logMessageReceived-=Log; }
#endif
    }
}
