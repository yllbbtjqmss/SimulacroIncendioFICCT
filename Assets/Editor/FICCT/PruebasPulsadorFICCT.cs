using System;
using System.IO;
using FICCT.Jugabilidad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    [InitializeOnLoad]
    public static class PruebasPulsadorFICCT
    {
        const string Clave="FICCT.PruebaPulsador.Autorizada";
        static PruebasPulsadorFICCT() { EditorApplication.playModeStateChanged+=Cambio; }
        [MenuItem("FICCT/Probar pulsadores con E en Play",priority=13)]
        public static void Iniciar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play.");
            var escena=SceneManager.GetActiveScene();
            if(escena.path!="Assets/Scenes/FICCT236.unity" || escena.isDirty) throw new InvalidOperationException("Abra FICCT236 y guarde sus cambios antes de la prueba.");
            string fecha=DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string respaldo="Respaldos/Pulsador_"+fecha; Directory.CreateDirectory(respaldo);
            if(!EditorSceneManager.SaveScene(escena,respaldo+"/AntesPrueba.unity",true)) throw new IOException("No se pudo respaldar escena.");
            SessionState.SetString(Clave+".carpeta","Evidencia/Pulsadores/Play_"+fecha);
            SessionState.SetBool(Clave,true); EditorApplication.ExecuteMenuItem("Window/General/Game"); EditorApplication.isPlaying=true;
        }
        static void Cambio(PlayModeStateChange estado)
        {
            if(!SessionState.GetBool(Clave,false)) return;
            if(estado==PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground=true; PruebaPulsadorFICCT.Preparar();
                var go=new GameObject("PruebaRealPulsadorE_FICCT");
                go.AddComponent<PruebaPulsadorFICCT>().carpeta=SessionState.GetString(Clave+".carpeta","");
                EditorApplication.update+=Revisar;
            }
            if(estado==PlayModeStateChange.ExitingPlayMode)
            { SessionState.SetBool(Clave,false); EditorApplication.update-=Revisar; }
        }
        static void Revisar() { if(EditorApplication.isPlaying && PruebaPulsadorFICCT.Terminada) EditorApplication.isPlaying=false; }
    }
}
