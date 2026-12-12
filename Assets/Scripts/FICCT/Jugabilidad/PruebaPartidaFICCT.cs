using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FICCT.Jugabilidad
{
    // Solo se activa con argumento explicito en Development Build/Editor.
    // Las pruebas usan el player REAL, Input System, PhysX, NavMesh y render GPU.
    public sealed class PruebaPartidaFICCT : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Serializable] sealed class Paso { public string prueba,detalle; public bool correcto; }
        [Serializable] sealed class Informe { public string unity,escena,limites; public bool correcto; public List<Paso> pasos=new List<Paso>(); public List<string> errores=new List<string>(); }
        readonly Informe informe=new Informe();
        Keyboard teclado;
        Mouse raton;
        float inicio;
        bool terminado;
        string salida;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if(!Environment.GetCommandLineArgs().Contains("-ficct-autotest") || UnityEngine.Object.FindAnyObjectByType<PruebaPartidaFICCT>()!=null) return;
            var go=new GameObject("PruebasPartidaFICCT_Desarrollo"); DontDestroyOnLoad(go); go.AddComponent<PruebaPartidaFICCT>();
        }
        void Start()
        {
            inicio=Time.realtimeSinceStartup;
            var args=Environment.GetCommandLineArgs(); int i=Array.IndexOf(args,"-ficct-report");
            salida=i>=0 && i+1<args.Length?args[i+1]:Path.Combine(Application.persistentDataPath,"PruebasPartidaFICCT.json");
            informe.unity=Application.unityVersion; informe.escena=SceneManager.GetActiveScene().name;
            informe.limites="Player real de desarrollo; tiempos de propagacion acelerados, teletransporte SOLO del jugador para preparar casos; los NPC no se teletransportan. No equivale a recorrido manual completo.";
            teclado=Keyboard.current??InputSystem.AddDevice<Keyboard>(); raton=Mouse.current??InputSystem.AddDevice<Mouse>();
            Application.logMessageReceived+=Log;
            StartCoroutine(Protegida(Ejecutar()));
        }
        void Log(string mensaje,string pila,LogType tipo)
        { if(tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert) informe.errores.Add(mensaje+"\n"+pila); }
        void Update() { if(!terminado && Time.realtimeSinceStartup-inicio>300) { Comprobar("WATCHDOG",false,"Se superaron 300 segundos reales."); Finalizar(); } }
        IEnumerator Protegida(IEnumerator rutina)
        {
            while(!terminado)
            {
                object espera=null; bool siguiente=false;
                try { siguiente=rutina.MoveNext(); if(siguiente) espera=rutina.Current; }
                catch(Exception e) { informe.errores.Add(e.ToString()); }
                if(!siguiente) break;
                yield return espera;
            }
            Finalizar();
        }
        void Comprobar(string id,bool ok,string detalle="")
        {
            informe.pasos.Add(new Paso { prueba=id,correcto=ok,detalle=detalle });
            Debug.Log("[FICCT TEST] "+id+": "+(ok?"PASS":"FAIL")+" "+detalle);
        }
        void Tecla(params Key[] keys) { InputSystem.QueueStateEvent(teclado,new KeyboardState(keys)); }
        void Clic(bool presionado) { InputSystem.QueueStateEvent(raton,new MouseState().WithButton(MouseButton.Left,presionado)); }
        static PartidaFICCT Partida() => UnityEngine.Object.FindAnyObjectByType<PartidaFICCT>();
        void PrepararInteraccion(PartidaFICCT p,Vector3 objeto,Vector3 posicion)
        {
            if(NavMesh.SamplePosition(posicion,out var hit,1.5f,NavMesh.AllAreas)) p.jugador.Teletransportar(hit.position+Vector3.up*.05f);
            p.jugador.enabled=false;
            p.camara.transform.rotation=Quaternion.LookRotation(objeto-p.camara.transform.position);
            Physics.SyncTransforms(); p.interaccion.Seleccionar();
        }
        IEnumerator Ejecutar()
        {
            yield return null; yield return null;
            var p=Partida();
            Comprobar("AF_escena_inicial",p!=null && SceneManager.GetActiveScene().name=="FICCT236",SceneManager.GetActiveScene().name);
            if(p==null) yield break;
            p.demoraPropagacion=4; p.intervaloPropagacion=4; p.bloqueoAutomatico=false;
            foreach(var f in p.focos) f.crecimiento=5;
            Comprobar("A_inicio",p.salud.VidaActual==100 && p.jugador.enabled && p.Estado==EstadoSimulacro.Normal);
            Comprobar("I_poblacion",p.personas.Length==24 && p.personas.Count(n=>n.tipo==TipoPersonaFICCT.Normal && n.agente.enabled && n.agente.isOnNavMesh)==20);
            var inicioJugador=p.jugador.transform.position; Tecla(Key.W); yield return new WaitForSeconds(.35f);
            var entrada=p.jugador.EntradaActual; var colision=p.jugador.UltimaColision; Tecla(); yield return null;
            Comprobar("A_movimiento_InputSystem",Vector3.Distance(inicioJugador,p.jugador.transform.position)>.3f,
                "Desde="+inicioJugador.ToString("F4")+" hasta="+p.jugador.transform.position.ToString("F4")+" input="+entrada+" colision="+colision+" forward="+p.jugador.transform.forward);
            Tecla(Key.C); yield return new WaitForSeconds(.5f); Tecla();
            Comprobar("E_agachado_InputSystem",p.jugador.Agachado && p.jugador.GetComponent<CharacterController>().height<1.3f);
            yield return new WaitForSeconds(2);
            Comprobar("E_incorporarse_al_soltar_C",!p.jugador.Agachado && p.jugador.GetComponent<CharacterController>().height>1.7f,
                "altura="+p.jugador.GetComponent<CharacterController>().height);
            Comprobar("J_actividad_previa",p.personas.Count(n=>n.tipo==TipoPersonaFICCT.Normal && n.DistanciaRecorrida>.1f)>=4,
                "NPC con movimiento="+p.personas.Count(n=>n.DistanciaRecorrida>.1f));
            var recogible=p.GetComponentsInChildren<ObjetivoFICCT>().First(o=>o.tipo==TipoObjetivoFICCT.Extintor);
            PrepararInteraccion(p,recogible.transform.position+Vector3.up*.45f,recogible.transform.position-Vector3.forward*1.7f);
            Tecla(Key.E); yield return null; yield return null; Tecla(); yield return null;
            Comprobar("O_extintor_E",p.interaccion.Equipado && !recogible.gameObject.activeSelf && p.interaccion.Carga==p.interaccion.capacidad,p.interaccion.Contexto);
            p.jugador.enabled=true;
            float espera=Time.time+15;
            while(p.Estado==EstadoSimulacro.Normal && Time.time<espera) yield return null;
            Comprobar("B_incendio_automatico",p.focos[0].Activo && p.Estado==EstadoSimulacro.Incendio);
            var f0=p.focos[0]; float intensidad=f0.Intensidad;
            p.jugador.Teletransportar(f0.transform.position+Vector3.left*2+Vector3.up*.05f);
            Tecla(); yield return new WaitForSeconds(.6f);
            float antes=p.salud.VidaActual; yield return new WaitForSeconds(1); float danoPie=antes-p.salud.VidaActual;
            Tecla(Key.C); yield return new WaitForSeconds(.5f); antes=p.salud.VidaActual; yield return new WaitForSeconds(1); float danoC=antes-p.salud.VidaActual; Tecla();
            Comprobar("D_humo_danio_real",danoPie>5 && p.humo.DensidadActual>0,"De pie="+danoPie);
            Comprobar("E_reduccion_humo",danoC>0 && danoC<danoPie*.65f,"Agachado="+danoC);
            Comprobar("C_crecimiento",f0.Intensidad>intensidad,"Intensidad="+f0.Intensidad);
            PrepararInteraccion(p,f0.transform.position+Vector3.up*.7f,f0.transform.position-Vector3.forward*2.5f);
            Clic(true); yield return new WaitForSeconds(.4f);
            Comprobar("P_descarga_Raycast_particulas",p.interaccion.Descargando && p.interaccion.Espuma.isPlaying && p.interaccion.RaycastsDescarga>0);
            yield return new WaitForSeconds(2.5f); Clic(false); yield return null;
            Comprobar("Q_fuego_pequeno_extinguido",!f0.Activo && !f0.obstaculo.enabled && p.interaccion.Carga<p.interaccion.capacidad-2.4f);
            p.jugador.enabled=true;
            var pulsador=p.GetComponentsInChildren<ObjetivoFICCT>().First(o=>o.tipo==TipoObjetivoFICCT.Pulsador);
            PrepararInteraccion(p,pulsador.transform.position,pulsador.transform.position-Vector3.right*1.5f);
            Tecla(Key.E); yield return null; yield return null; Tecla(); yield return null;
            Comprobar("F_pulsador_E",p.PulsadorCompletado && p.HayAlarma,p.interaccion.Contexto);
            Comprobar("G_sirena",p.sirena.isPlaying);
            var luces=p.transform.root.Find("Iluminacion").GetComponentsInChildren<Light>();
            Comprobar("H_luces",p.luces.Activas && luces.Where(l=>l.type!=LightType.Directional).All(l=>!l.enabled) &&
                p.emergencia.GetComponentsInChildren<Light>().Any(l=>l.enabled));
            p.jugador.enabled=true;
            espera=Time.time+6;
            while(p.personas.Count(n=>n.tipo==TipoPersonaFICCT.Normal && (n.ASalvo || (n.SalidaElegida>=0 && n.agente.hasPath)))<16 && Time.time<espera) yield return null;
            Comprobar("K_evacuacion",p.personas.Count(n=>n.tipo==TipoPersonaFICCT.Normal && (n.ASalvo || (n.SalidaElegida>=0 && n.agente.hasPath)))>=16,
                string.Join(" | ",p.personas.Where(n=>n.tipo==TipoPersonaFICCT.Normal).Select(n=>n.identificador+":"+(n.ASalvo?"seguro":n.agente.pathStatus.ToString()))));
            Comprobar("L_variacion",p.personas.Select(n=>n.velocidadEvacuacion).Distinct().Count()>4 && p.personas.Where(n=>n.tipo==TipoPersonaFICCT.Normal).Select(n=>n.SalidaElegida).Distinct().Count()>1);
            var grande=p.focos.First(f=>f.grande && !f.esBloqueo);
            espera=Time.time+15; while(!grande.Activo && Time.time<espera) yield return null;
            Comprobar("C_propagacion",p.focos.Count(f=>f.Usado)>=3 && grande.Activo);
            PrepararInteraccion(p,grande.transform.position+Vector3.up,grande.transform.position-Vector3.forward*3);
            Clic(true); yield return new WaitForSeconds(3); Clic(false); yield return null;
            Comprobar("R_fuego_grande_no_apagable",grande.Activo && grande.ProgresoExtincion==0);
            p.jugador.enabled=true;
            Comprobar("V_dos_salidas",p.salidas.All(s=>p.RutaCompleta(s.interior.position,s.exterior.position)));
            float largoAntes=Largo(p.salidas[0].interior.position,p.salidas[0].exterior.position);
            int recalcAntes=p.personas.Sum(n=>n.Recalculos);
            bool bloqueo=false; espera=Time.time+60; var rechazos=new HashSet<string>();
            while(!bloqueo && Time.time<espera)
            { bloqueo=p.IntentarBloqueo(); if(!bloqueo) { rechazos.Add(p.MotivoBloqueo); yield return new WaitForSeconds(1); } }
            Comprobar("S_bloqueo_seguro_reintentos",bloqueo,string.Join(" | ",rechazos));
            yield return new WaitForSeconds(2.5f);
            float largoDespues=Largo(p.salidas[0].interior.position,p.salidas[0].exterior.position);
            Comprobar("S_carving_REAL",bloqueo && (float.IsInfinity(largoDespues) || largoDespues>largoAntes+10),"Longitud antes="+largoAntes+" despues="+largoDespues);
            Comprobar("T_ruta_alternativa",p.RutaCompleta(p.salidas[1].interior.position,p.encuentro.position) &&
                p.personas.Sum(n=>n.Recalculos)>recalcAntes && p.personas.Any(n=>n.SalidaElegida==1 && !n.ASalvo));
            Comprobar("U_estados_independientes",p.senales[0].Estado==2 && p.senales[1].Estado==1);
            // Render real: el grafo debe producir colores distintos, no solo cambiar un float.
            var cam=p.camara; int mascara=cam.cullingMask; var target=cam.targetTexture;
            bool controladorActivo=p.jugador.enabled; p.jugador.enabled=false;
            var rt=new RenderTexture(32,32,24); rt.Create(); cam.targetTexture=rt; cam.cullingMask=1<<30;
            var cubo=GameObject.CreatePrimitive(PrimitiveType.Cube); cubo.layer=30; cubo.transform.position=cam.transform.position+cam.transform.forward*2;
            var mat=new Material(p.senales[0].soporte.sharedMaterial); cubo.GetComponent<Renderer>().sharedMaterial=mat;
            var canvas=p.hud.GetComponentInParent<Canvas>(); canvas.enabled=false;
            // Control conocido: distingue un fallo de la sonda de uno del Shader Graph.
            var control=new Material(Resources.Load<Material>("ControlGPU"));
            cubo.GetComponent<Renderer>().sharedMaterial=control;
            var request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination=rt };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);
            var pixelControl=LeerPixel(rt);
            Comprobar("U_control_render_GPU",pixelControl.g>.4f && pixelControl.b>.4f && pixelControl.r<.3f,pixelControl.ToString());
            cubo.GetComponent<Renderer>().sharedMaterial=mat;
            Color[] colores=new Color[3];
            for(int estado=0;estado<3;estado++)
            {
                mat.SetFloat("_Estado",estado);
                for(int frame=0;frame<8;frame++) yield return null;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);
                colores[estado]=LeerPixel(rt);
            }
            Comprobar("U_ShaderGraph_GPU",colores[0].g>colores[0].r && colores[1].g>colores[0].g && colores[2].r>colores[2].g,
                string.Join(" | ",colores.Select(c=>c.ToString())));
            cam.targetTexture=target; cam.cullingMask=mascara; canvas.enabled=true; p.jugador.enabled=controladorActivo;
            Destroy(cubo); Destroy(control); Destroy(mat); rt.Release(); Destroy(rt);
            var des=p.personas.Single(n=>n.tipo==TipoPersonaFICCT.Desorientada);
            PrepararInteraccion(p,des.transform.position+Vector3.up,des.transform.position-Vector3.forward*2);
            Tecla(Key.E); yield return null; yield return null; Tecla(); yield return null;
            Comprobar("M_desorientado_E",des.Ayudada && p.Rescatados==0);
            p.jugador.enabled=true;
            foreach(var herido in p.personas.Where(n=>n.tipo==TipoPersonaFICCT.Rescatable))
            {
                PrepararInteraccion(p,herido.transform.position+Vector3.up,herido.transform.position-Vector3.forward*2);
                Tecla(Key.E); yield return null; yield return null; Tecla(); yield return null;
                p.jugador.enabled=true;
            }
            Comprobar("N_tres_seguidores",p.personas.Count(n=>n.tipo==TipoPersonaFICCT.Rescatable && n.Ayudada)==3 && p.Rescatados==0);
            float tiempoPrevio=p.Tiempo; yield return new WaitForSeconds(.5f); Comprobar("X_cronometro",p.Tiempo>tiempoPrevio);
            p.jugador.Teletransportar(p.encuentro.position+Vector3.right*7+Vector3.up*.05f);
            Time.timeScale=4; espera=Time.time+220;
            while(p.Evacuados<21 && Time.time<espera && !p.Finalizada) yield return null;
            Comprobar("K_llegada_NPC",p.personas.Count(n=>n.tipo==TipoPersonaFICCT.Normal && n.ASalvo)>=18,"Evacuados="+p.Evacuados);
            p.jugador.Teletransportar(p.encuentro.position+Vector3.up*.05f);
            espera=Time.time+120; while(!p.Finalizada && Time.time<espera) yield return null;
            Time.timeScale=1;
            Comprobar("Y_misiones_y_rescates",p.PulsadorCompletado && p.Rescatados==3,"Rescatados="+p.Rescatados);
            Comprobar("Z_victoria",p.Estado==EstadoSimulacro.Victoria && p.hud.panelResultados.activeSelf);
            int evacuados=p.Evacuados;
            foreach(var n in p.personas) if(n.ASalvo) p.RegistrarPersona(n);
            Comprobar("W_llegadas_unicas",p.Evacuados==evacuados);
            float final=p.Tiempo; p.salud.AplicarDanio(1000); yield return new WaitForSeconds(.2f);
            Comprobar("Z_resultados_congelados",p.Tiempo==final && p.Estado==EstadoSimulacro.Victoria);
            Comprobar("Z_interaccion_exclusiva_final",InteraccionFICCT.ControlExclusivo && !p.interaccion.enabled);
            Tecla(Key.R); yield return null; yield return null; Tecla();
            yield return new WaitForSeconds(.8f); p=Partida();
            Comprobar("AA_reinicio_victoria_R",p!=null && p.Estado==EstadoSimulacro.Normal && p.salud.VidaActual==100 && p.Rescatados==0 && !p.HayAlarma && !p.PulsadorCompletado && !p.interaccion.Equipado && Time.timeScale==1);
            p.inicioIncendio=.1f; p.tiempoMaximo=.7f; yield return new WaitForSeconds(1.2f);
            Comprobar("Z_derrota_tiempo",p.Estado==EstadoSimulacro.Derrota && p.hud.panelResultados.activeSelf);
            var boton=p.hud.panelResultados.GetComponentsInChildren<Button>().First(); boton.onClick.Invoke();
            yield return new WaitForSeconds(.8f); p=Partida();
            Comprobar("AA_reinicio_derrota_boton",p.Estado==EstadoSimulacro.Normal && p.salud.VidaActual==100 && p.personas.All(n=>!n.ASalvo && !n.Ayudada));
            p.inicioIncendio=.05f; p.alarmaAutomatica=.2f; yield return new WaitForSeconds(.65f);
            Comprobar("F_alarma_automatica_sin_mision",p.HayAlarma && !p.PulsadorCompletado && p.sirena.isPlaying);
            p.ActivarAlarma(true);
            Comprobar("F_mision_despues_de_automatica",p.PulsadorCompletado);
            p.salud.AplicarDanio(1000); yield return null;
            Comprobar("Z_derrota_salud",p.Estado==EstadoSimulacro.Derrota && p.salud.EstaMuerto);
            Comprobar("AB_sin_excepciones",informe.errores.Count==0,string.Join("\n",informe.errores));
        }
        static float Largo(Vector3 a,Vector3 b)
        {
            var path=new NavMeshPath();
            if(!NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) return float.PositiveInfinity;
            float d=0; for(int i=1;i<path.corners.Length;i++) d+=Vector3.Distance(path.corners[i-1],path.corners[i]); return d;
        }
        static Color LeerPixel(RenderTexture rt)
        {
            var previo=RenderTexture.active; RenderTexture.active=rt; var tex=new Texture2D(32,32,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,32,32),0,0); tex.Apply(); var c=tex.GetPixel(16,16); Destroy(tex); RenderTexture.active=previo; return c;
        }
        void Finalizar()
        {
            if(terminado) return; terminado=true; Time.timeScale=1;
            informe.correcto=informe.pasos.Count>20 && informe.pasos.All(p=>p.correcto) && informe.errores.Count==0;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(salida)));
            File.WriteAllText(salida,JsonUtility.ToJson(informe,true));
            Application.logMessageReceived-=Log;
            Debug.Log("[FICCT TEST] FINAL "+informe.correcto+" -> "+salida);
            if(!Application.isEditor) Application.Quit(informe.correcto?0:1);
        }
#endif
    }
}
