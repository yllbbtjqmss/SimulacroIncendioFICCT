using System;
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
    [InitializeOnLoad]
    public static class PruebasDecanatoFICCT
    {
        const string Clave="FICCT.PruebaPuntajeAutorizada";
        static PruebasDecanatoFICCT() { EditorApplication.playModeStateChanged+=Cambio; }
        static PartidaFICCT Actual() => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PartidaFICCT>(true)).Single();
        [MenuItem("FICCT/Validar puntaje y Decanato",priority=10)]
        public static void Validar()
        {
            var p=Actual(); var errores=InstaladorJugabilidadFICCT.Validar(p);
            if(errores.Count>0) throw new InvalidOperationException(string.Join("\n",errores));
            string texto="PASS: 24 NPC = 1 Decano (100) + 2 Docentes (80) + 21 Estudiantes (50); maximo 1310; HUD/oficina/referencias sin duplicados detectados. Validacion sin modificar la escena.\nEsto no certifica idempotencia ejecutada, movimiento ni Carve: probar instalacion en copia nativa y Play por separado.";
            Directory.CreateDirectory("Evidencia/Puntaje"); File.WriteAllText("Evidencia/Puntaje/ValidacionEditor.txt",texto); Debug.Log(texto,p);
        }
        [MenuItem("FICCT/Probar puntaje en Play (escenario controlado)",priority=11)]
        public static void Iniciar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play.");
            Validar(); if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(Clave,true); EditorApplication.ExecuteMenuItem("Window/General/Game"); EditorApplication.isPlaying=true;
        }
        static void Cambio(PlayModeStateChange estado)
        {
            // No instala ni prueba nada por recarga. Solo responde a una orden explicita del menu.
            if(!SessionState.GetBool(Clave,false)) return;
            if(estado==PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground=true;
                PruebaPuntajeFICCT.Preparar();
                var go=new GameObject("EnsayoPuntajeFICCT"); Object.DontDestroyOnLoad(go); go.AddComponent<PruebaPuntajeFICCT>();
                EditorApplication.update+=Revisar;
            }
            if(estado==PlayModeStateChange.ExitingPlayMode)
            { SessionState.SetBool(Clave,false); EditorApplication.update-=Revisar; }
        }
        static void Revisar() { if(EditorApplication.isPlaying && PruebaPuntajeFICCT.Terminada) EditorApplication.isPlaying=false; }
    }
}
