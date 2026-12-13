using UnityEngine;

namespace FICCT.Jugabilidad
{
    // Solo se instancia por el menu explicito de pruebas; nunca en una partida normal.
    public sealed class PruebaPulsadorFICCT : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [System.Serializable] sealed class Paso { public string prueba,detalle; public bool correcto; }
        [System.Serializable] sealed class Informe
        {
            public bool correcto;
            public string limites="Play real: se teletransporta SOLO al jugador para preparar distancias/pisos; se fija la mirada. La tecla E se inyecta por Input System. No se llama a Seleccionar, EjecutarSeleccion ni ActivarAlarma desde la prueba. Sirena comprobada por reproduccion/muestras, no por escucha humana.";
            public System.Collections.Generic.List<Paso> pasos=new System.Collections.Generic.List<Paso>();
            public System.Collections.Generic.List<string> errores=new System.Collections.Generic.List<string>();
        }
        readonly Informe informe=new Informe();
        public string carpeta;
        public static bool Terminada { get; private set; }
        public static bool Aprobada { get; private set; }
        UnityEngine.InputSystem.Keyboard teclado;
        bool tecladoCreado;
        float inicio;
        Vector3 camaraLocal;
        PartidaFICCT p;
        public static void Preparar() { Terminada=false; Aprobada=false; }
        void Start()
        {
            Preparar(); inicio=Time.realtimeSinceStartup;
            teclado=UnityEngine.InputSystem.Keyboard.current;
            if(teclado==null) { teclado=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); tecladoCreado=true; }
            Application.logMessageReceived+=Log;
            System.IO.Directory.CreateDirectory(carpeta);
            StartCoroutine(Protegida(Ejecutar()));
        }
        void Log(string mensaje,string pila,LogType tipo)
        { if(tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert) informe.errores.Add(mensaje+"\n"+pila); }
        void Update() { if(!Terminada && Time.realtimeSinceStartup-inicio>150) { Check("WATCHDOG",false,"150 segundos reales"); Finalizar(); } }
        void Check(string id,bool ok,string detalle="")
        { informe.pasos.Add(new Paso { prueba=id,correcto=ok,detalle=detalle }); Debug.Log("[PULSADOR TEST] "+id+": "+(ok?"PASS":"FAIL")+" "+detalle); }
        void E(bool pulsada)
        { UnityEngine.InputSystem.InputSystem.QueueStateEvent(teclado,pulsada?new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.E):new UnityEngine.InputSystem.LowLevel.KeyboardState()); }
        System.Collections.IEnumerator Protegida(System.Collections.IEnumerator rutina)
        {
            while(!Terminada)
            {
                bool sigue=false; object espera=null;
                try { sigue=rutina.MoveNext(); if(sigue) espera=rutina.Current; }
                catch(System.Exception e) { informe.errores.Add(e.ToString()); }
                if(!sigue) break;
                yield return espera;
            }
            Finalizar();
        }
        void Apuntar(ObjetivoFICCT pulsador,float distancia)
        {
            p.camara.transform.localPosition=camaraLocal;
            var propuesta=pulsador.transform.position-Vector3.up*1.4f-pulsador.transform.forward*distancia;
            if(!UnityEngine.AI.NavMesh.SamplePosition(propuesta,out var hit,.8f,UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(hit.position.y-propuesta.y)>.3f)
                throw new System.InvalidOperationException("Posicion de prueba sin NavMesh del piso correcto: "+pulsador.name);
            p.jugador.Teletransportar(hit.position+Vector3.up*.05f);
            p.jugador.enabled=false;
            p.camara.transform.rotation=Quaternion.LookRotation(pulsador.transform.position-p.camara.transform.position);
            Physics.SyncTransforms();
        }
        System.Collections.IEnumerator Ejecutar()
        {
            yield return null; yield return null;
            p=Object.FindAnyObjectByType<PartidaFICCT>();
            if(p==null) throw new System.InvalidOperationException("Partida ausente.");
            p.inicioIncendio=100; p.alarmaAutomatica=120; // Solo durante el ensayo, no se guarda.
            camaraLocal=p.camara.transform.localPosition;
            var lista=new System.Collections.Generic.List<ObjetivoFICCT>();
            foreach(var o in p.GetComponentsInChildren<ObjetivoFICCT>()) if(o.tipo==TipoObjetivoFICCT.Pulsador) lista.Add(o);
            lista.Sort((a,b)=>string.CompareOrdinal(a.name,b.name));
            Check("Seis_pulsadores_cinco_originales",lista.Count==6 && lista.Exists(o=>o.name=="Pulsador_Decanato_PB"));
            var accion=p.interaccion.accionInteractuar?.action;
            bool vinculada=false; if(accion!=null) foreach(var b in accion.bindings) vinculada|=b.effectivePath=="<Keyboard>/e";
            Check("Input_Interact_E_habilitado",accion!=null && accion.enabled && vinculada,"Accion="+accion?.name+" enabled="+accion?.enabled+" interactions="+accion?.interactions);
            foreach(var o in lista)
            {
                var col=o.GetComponent<BoxCollider>();
                Check("Collider_"+o.name,col!=null && col.enabled && col.isTrigger && o.gameObject.activeInHierarchy,"capa="+o.gameObject.layer);
                Apuntar(o,1.5f); yield return new WaitForSeconds(.22f);
                Check("Raycast_prompt_"+o.name,p.interaccion.Contexto.Split('\n')[0]=="[E] Activar alarma","distanciaCamara="+Vector3.Distance(p.camara.transform.position,o.transform.position)+" contexto="+p.interaccion.Contexto);
                Check("HUD_"+o.name,p.hud.contexto.gameObject.activeInHierarchy && p.hud.contexto.color.a>.5f && p.hud.contexto.text.Contains("[E] Activar alarma"));
                if(o.name=="Pulsador_Decanato_PB")
                {
                    p.camara.transform.rotation=Quaternion.LookRotation(o.transform.Find("Etiqueta").position-p.camara.transform.position);
                    yield return new WaitForSeconds(.18f);
                    Check("Etiqueta_ALARMA_interactiva_"+o.name,p.interaccion.Contexto.Split('\n')[0]=="[E] Activar alarma",p.interaccion.Contexto);
                }
            }
            var boton=lista.Find(o=>o.name=="Pulsador_Decanato_PB");
            Apuntar(boton,3.6f); yield return new WaitForSeconds(.18f);
            Check("Fuera_de_alcance_sin_prompt",!p.interaccion.Contexto.Contains("[E] Activar alarma"));
            E(true); yield return null; E(false); yield return new WaitForSeconds(.15f);
            Check("E_lejos_no_activa",!p.HayAlarma && !p.PulsadorCompletado);
            Apuntar(boton,1.5f); p.camara.transform.rotation=Quaternion.LookRotation(-boton.transform.forward);
            yield return new WaitForSeconds(.18f); Check("Sin_apuntar_no_prompt",!p.interaccion.Contexto.Contains("[E] Activar alarma"));
            p.camara.transform.position=boton.transform.position+boton.transform.forward*1.4f;
            p.camara.transform.rotation=Quaternion.LookRotation(boton.transform.position-p.camara.transform.position); Physics.SyncTransforms();
            yield return new WaitForSeconds(.18f); Check("Pared_real_impide_seleccion",!p.interaccion.Contexto.Contains("[E] Activar alarma"),p.interaccion.Contexto);
            Apuntar(boton,1.5f); yield return new WaitForSeconds(.18f);
            E(true); yield return null; E(false); yield return new WaitForSeconds(.18f);
            Check("Antes_incendio_E_no_activa",p.Estado==EstadoSimulacro.Normal && !p.HayAlarma && !p.PulsadorCompletado);
            Check("Antes_incendio_explica_condicion",p.Notificacion.Contains("incendio"),p.Notificacion);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta,"Prompt.png"));
            p.inicioIncendio=.01f; yield return new WaitForSeconds(.2f);
            Check("Incendio_automatico_preparado",p.Estado==EstadoSimulacro.Incendio);
            p.Pausar(true); E(true); yield return null; E(false); yield return new WaitForSecondsRealtime(.15f);
            Check("Pausa_bloquea_E",!p.HayAlarma && !p.PulsadorCompletado);
            p.Pausar(false); p.jugador.enabled=false;
            Apuntar(boton,1.5f); yield return new WaitForSeconds(.18f);
            p.camara.transform.rotation=Quaternion.LookRotation(boton.transform.Find("Etiqueta").position-p.camara.transform.position);
            yield return new WaitForSeconds(.18f);
            int entradas=p.interaccion.PulsacionesInteractuar;
            E(true); yield return null;
            E(false); yield return new WaitForSeconds(.25f);
            Check("E_real_InputSystem",p.interaccion.PulsacionesInteractuar>entradas,"solicitudes antes="+entradas+" despues="+p.interaccion.PulsacionesInteractuar);
            Check("E_activa_y_completa_mision",p.HayAlarma && p.PulsadorCompletado && p.emergencia.Iniciada);
            Check("Mensaje_exacto_confirmacion",p.Notificacion=="¡Alarma activada!",p.Notificacion);
            Check("HUD_confirmacion_y_mision",p.hud.notificacion.text=="¡Alarma activada!" && p.hud.alarma.text.Contains("PULSADOR: COMPLETADO"),p.hud.notificacion.text);
            Check("Sirena_reproduciendose",p.sirena.isPlaying && p.sirena.clip!=null && p.sirena.volume>0 && !p.sirena.mute,"clip="+p.sirena.clip?.name+" volume="+p.sirena.volume+" muted="+p.sirena.mute);
            int muestras=p.sirena.timeSamples; yield return new WaitForSeconds(.12f);
            Check("Sirena_avanza_muestras",p.sirena.timeSamples!=muestras,"samples="+p.sirena.timeSamples+" listenerPause="+AudioListener.pause+" listenerVolume="+AudioListener.volume);
            Check("Luces_alarma",p.luces.Activas);
            var posiciones=new Vector3[p.personas.Length];
            for(int i=0;i<p.personas.Length;i++) if(p.personas[i]!=null) posiciones[i]=p.personas[i].transform.position;
            yield return new WaitForSeconds(.8f);
            int enMovimiento=0;
            for(int i=0;i<p.personas.Length;i++)
            {
                var n=p.personas[i];
                if(n!=null && (n.agente.hasPath || Vector3.Distance(posiciones[i],n.transform.position)>.02f)) enMovimiento++;
            }
            Check("NPC_inician_evacuacion",p.Estado==EstadoSimulacro.Evacuando && enMovimiento>0,"moviendo="+enMovimiento+"/"+p.personas.Length);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(carpeta,"AlarmaActivada.png"));
            E(true); yield return null; E(false); yield return new WaitForSeconds(.2f);
            Check("E_repetida_estado_estable",p.HayAlarma && p.PulsadorCompletado && p.sirena.isPlaying);
            Check("Sin_excepciones",informe.errores.Count==0);
        }
        void Finalizar()
        {
            if(Terminada) return; Terminada=true; E(false);
            Aprobada=informe.pasos.Count>=25 && informe.errores.Count==0;
            foreach(var paso in informe.pasos) Aprobada&=paso.correcto;
            informe.correcto=Aprobada; Application.logMessageReceived-=Log;
            System.IO.File.WriteAllText(System.IO.Path.Combine(carpeta,"Resultado.json"),JsonUtility.ToJson(informe,true));
            Debug.Log("[PULSADOR TEST] FINAL "+Aprobada+" -> "+carpeta);
        }
        void OnDestroy()
        {
            Application.logMessageReceived-=Log;
            if(teclado!=null && tecladoCreado) UnityEngine.InputSystem.InputSystem.RemoveDevice(teclado);
        }
#endif
    }
}
