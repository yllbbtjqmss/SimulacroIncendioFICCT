using System;
using System.IO;
using System.Linq;
using FICCT.Jugabilidad;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    public static class PruebasJugabilidadFICCT
    {
        public const string Copia="Assets/FICCTJugabilidad/Build/FICCT236.unity";
        public static string UltimoInforme { get; private set; }
        [MenuItem("FICCT/Probar instalacion de jugabilidad en copia nativa",priority=4)]
        public static void MenuCopia() => Debug.Log(PrepararCopia());
        public static string PrepararCopia()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play.");
            var original=SceneManager.GetActiveScene();
            var raiz=original.GetRootGameObjects().Single(g=>g.name=="FICCT236").transform;
            string firmaOriginal=InstaladorJugabilidadFICCT.FirmaArquitectura(raiz);
            bool dirty=original.isDirty; var seleccion=Selection.objects;
            string informe=Path.Combine("Respaldos","Jugabilidad_Nativa_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")); Directory.CreateDirectory(informe);
            if(!EditorSceneManager.SaveScene(original,Path.Combine(informe,"EscenaAbierta_Recuperacion.unity"),true)) throw new IOException("Fallo respaldo de escena abierta.");
            Scene copia=default; NavMeshSurface superficie=null;
            var erroresNativos=new System.Collections.Generic.List<string>();
            Application.LogCallback capturar=(mensaje,pila,tipo)=>
            { if(tipo==LogType.Exception || tipo==LogType.Error || tipo==LogType.Assert) erroresNativos.Add(mensaje+"\n"+pila); };
            Application.logMessageReceived+=capturar;
            try
            {
                copia=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive); SceneManager.SetActiveScene(copia);
                var contenedor=new GameObject("ContenedorPruebaInactivo"); contenedor.SetActive(false);
                var clon=Object.Instantiate(raiz,contenedor.transform,false); clon.name="FICCT236"; clon.gameObject.SetActive(false); clon.SetParent(null,false);
                Object.DestroyImmediate(contenedor);
                superficie=clon.GetComponent<NavMeshSurface>(); superficie.enabled=false;
                clon.position=Vector3.right*1000; clon.gameObject.SetActive(true); superficie.AddData(); Physics.SyncTransforms();
                string firma=InstaladorJugabilidadFICCT.FirmaArquitectura(clon);
                var partida=InstaladorJugabilidadFICCT.InstalarEn(clon);
                int objetos=clon.GetComponentsInChildren<Transform>(true).Length;
                if(InstaladorJugabilidadFICCT.InstalarEn(clon)!=partida || objetos!=clon.GetComponentsInChildren<Transform>(true).Length)
                    throw new InvalidOperationException("La segunda instalacion no fue idempotente.");
                var errores=InstaladorJugabilidadFICCT.Validar(partida);
                foreach(var npc in partida.personas)
                {
                    if(!partida.RutaCompleta(npc.transform.position,partida.encuentro.position)) errores.Add("NPC sin ruta: "+npc.identificador);
                    if(!partida.RutaCompleta(npc.transform.position,partida.pasoPlantaBaja.position)) errores.Add("NPC sin tramo a PB: "+npc.identificador);
                }
                foreach(var salida in partida.salidas)
                    if(!partida.RutaCompleta(partida.pasoPlantaBaja.position,salida.interior.position)) errores.Add("Paso PB sin tramo a salida: "+salida.identificador);
                if(firma!=InstaladorJugabilidadFICCT.FirmaArquitectura(clon)) errores.Add("Arquitectura del candidato alterada.");
                errores.AddRange(erroresNativos);
                if(errores.Count>0) throw new InvalidOperationException(string.Join("\n",errores));
                File.WriteAllText(Path.Combine(informe,"InstalacionYReferencias.txt"),
                    "PASS: instalacion nativa, 24 NPC (20+3+1), referencias y dos salidas con rutas completas.\n"+
                    "PASS: segunda instalacion sin duplicados; firma serializada de Edificio/Exteriores sin cambios.\n"+
                    "Esto NO certifica comportamiento en Play. Ese resultado se registra por separado en el ejecutable.\nFirma candidato="+firma);
                superficie.RemoveData(); clon.position=Vector3.zero; superficie.enabled=true;
                Directory.CreateDirectory(Path.GetDirectoryName(Copia)); AssetDatabase.Refresh();
                if(!EditorSceneManager.SaveScene(copia,Copia)) throw new IOException("No se pudo guardar copia integrada para build.");
                superficie.RemoveData();
                UltimoInforme=informe;
            }
            catch(Exception e) { File.WriteAllText(Path.Combine(informe,"Fallo.txt"),e.ToString()); throw; }
            finally
            {
                Application.logMessageReceived-=capturar;
                if(superficie!=null) superficie.RemoveData();
                if(copia.IsValid()) EditorSceneManager.CloseScene(copia,true);
                SceneManager.SetActiveScene(original); Selection.objects=seleccion;
                if(firmaOriginal!=InstaladorJugabilidadFICCT.FirmaArquitectura(raiz) || original.isDirty!=dirty)
                    throw new InvalidOperationException("Se detecto cambio en la escena original durante la prueba; conservar respaldo.");
            }
            return "EXITO NATIVO DE INSTALACION (NO Play): "+informe+"; copia integrada="+Copia;
        }
        [MenuItem("FICCT/Generar ejecutable Windows del simulacro",priority=5)]
        public static void MenuBuild() => Debug.Log(ConstruirWindows());
        public static string ConstruirWindows()
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Instale Windows Build Support (Mono) para Unity 6000.4.9f1 desde Unity Hub > Installs > Add modules. No hay build generado.");
            PrepararCopia();
            InstaladorJugabilidadFICCT.ConfigurarEscenasBuild();
            Directory.CreateDirectory("Builds/SimulacroIncendioFICCT");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{Copia},locationPathName="Builds/SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development });
            string texto="Resultado="+report.summary.result+"; errores="+report.summary.totalErrors+"; advertencias="+report.summary.totalWarnings+"; bytes="+report.summary.totalSize;
            File.WriteAllText(Path.Combine(UltimoInforme,"BuildWindows.txt"),texto);
            if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(texto);
            return texto+"; ejecutable=Builds/SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe";
        }
    }
}
