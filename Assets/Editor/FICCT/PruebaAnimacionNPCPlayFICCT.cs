using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FICCT.Jugabilidad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    // Ensayo corto en Play real. Ninguna modificacion de prueba se guarda en la escena.
    [InitializeOnLoad]
    public static class PruebaAnimacionNPCPlayFICCT
    {
        const string Clave="FICCT.PruebaAnimacionNPC";
        static double inicio;
        static float inicioSimulado;
        static readonly HashSet<int> caminando=new HashSet<int>(),corriendo=new HashSet<int>(),brazos=new HashSet<int>();
        static readonly Dictionary<int,Quaternion> anterior=new Dictionary<int,Quaternion>();
        static readonly List<string> errores=new List<string>();
        static bool alarma,ayuda,heridos;
        static PruebaAnimacionNPCPlayFICCT() { EditorApplication.playModeStateChanged+=Cambio; }
        [MenuItem("FICCT/Probar animacion NPC en Play (12 segundos)",priority=8)]
        public static void Iniciar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play antes del ensayo.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            SessionState.SetBool(Clave,true); EditorApplication.isPlaying=true;
        }
        static void Cambio(PlayModeStateChange estado)
        {
            if(!SessionState.GetBool(Clave,false)) return;
            if(estado==PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground=true;
                inicio=EditorApplication.timeSinceStartup; inicioSimulado=Time.time; alarma=ayuda=heridos=false;
                caminando.Clear(); corriendo.Clear(); brazos.Clear(); anterior.Clear(); errores.Clear();
                Application.logMessageReceived+=Log; EditorApplication.update+=Medir;
            }
            if(estado==PlayModeStateChange.ExitingPlayMode)
            { EditorApplication.update-=Medir; Application.logMessageReceived-=Log; SessionState.SetBool(Clave,false); }
        }
        static void Log(string mensaje,string pila,LogType tipo)
        { if(tipo==LogType.Error || tipo==LogType.Exception || tipo==LogType.Assert) errores.Add(mensaje+"\n"+pila); }
        static void Medir()
        {
            if(!EditorApplication.isPlaying || EditorApplication.isPaused) return;
            // No contar como simulacion los segundos que tarda Unity en cargar/recuperar foco.
            float t=Time.time-inicioSimulado;
            try
            {
                var p=Object.FindAnyObjectByType<PartidaFICCT>(); if(p==null) throw new Exception("Partida ausente en Play.");
                if(EditorApplication.timeSinceStartup-inicio>100) throw new Exception("Watchdog: no avanzo suficiente la simulacion; Time="+Time.time+" scale="+Time.timeScale+" partida activa="+p.isActiveAndEnabled);
                EditorApplication.QueuePlayerLoopUpdate();
                var modelos=p.personas.Select(n=>n.GetComponentInChildren<AnimacionPersonaFICCT>()).ToArray();
                if(modelos.Length!=24 || modelos.Any(a=>a==null)) throw new Exception("Modelos ausentes en Play.");
                if(t>1 && t<3) heridos=p.personas.Where(n=>n.tipo==TipoPersonaFICCT.Rescatable).All(n=>!n.Ayudada && n.GetComponentInChildren<AnimacionPersonaFICCT>().transform.localPosition.y<-.1f);
                foreach(var a in modelos)
                {
                    var n=a.GetComponentInParent<PersonaSimulacroFICCT>();
                    if(a.VelocidadVisual>.3f) caminando.Add(n.indice);
                    if(a.VelocidadVisual>2.05f) corriendo.Add(n.indice);
                    if(anterior.TryGetValue(n.indice,out var r) && a.VelocidadVisual>.3f && Quaternion.Angle(r,a.brazoIzquierdo.localRotation)>.05f) brazos.Add(n.indice);
                    anterior[n.indice]=a.brazoIzquierdo.localRotation;
                }
                if(t>3 && !alarma) { p.IniciarIncendio(); p.ActivarAlarma(true); alarma=p.HayAlarma; }
                if(t>5 && !ayuda)
                { foreach(var n in p.personas.Where(n=>n.tipo!=TipoPersonaFICCT.Normal)) n.Ayudar(); ayuda=true; }
                if(t<12) return;
                bool seLevantan=p.personas.Where(n=>n.tipo==TipoPersonaFICCT.Rescatable).All(n=>n.Ayudada && n.GetComponentInChildren<AnimacionPersonaFICCT>().transform.localPosition.y>-.08f);
                bool ok=caminando.Count>=16 && corriendo.Count>=3 && brazos.Count>=16 && heridos && seLevantan && errores.Count==0;
                string texto="Unity="+Application.unityVersion+"; Play real 12 s simulados; correcto="+ok+"; Time="+Time.time+"; partidaActiva="+p.isActiveAndEnabled+"\n"+
                    "24 modelos presentes; caminando="+caminando.Count+"; corriendo="+corriendo.Count+"; brazos sincronizados="+brazos.Count+"; heridos agachados="+heridos+"; se levantan tras ayudar="+seLevantan+"; errores="+errores.Count+"\n"+string.Join("\n",errores)+
                    "\nPrueba llama alarma y ayuda mediante API existente solo en Play; no certifica partida completa ni sustituye las 44 pruebas historicas.";
                Directory.CreateDirectory("Evidencia/NPC"); File.WriteAllText("Evidencia/NPC/PlayAnimacion.txt",texto);
                EditorApplication.update-=Medir; Application.logMessageReceived-=Log;
                EditorApplication.isPlaying=false;
                if(ok) Debug.Log("PASS: "+texto); else Debug.LogWarning("FALLO: "+texto);
            }
            catch(Exception e)
            {
                Directory.CreateDirectory("Evidencia/NPC"); File.WriteAllText("Evidencia/NPC/PlayAnimacion.txt",e.ToString());
                EditorApplication.update-=Medir; Application.logMessageReceived-=Log; EditorApplication.isPlaying=false;
                Debug.LogException(e);
            }
        }
    }
}
