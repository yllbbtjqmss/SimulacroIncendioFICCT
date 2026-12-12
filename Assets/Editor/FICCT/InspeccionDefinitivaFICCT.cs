using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FICCT.Editor
{
    internal sealed class InspeccionDefinitivaFICCT : EditorWindow
    {
        static readonly List<GameObject> ocultados=new List<GameObject>();
        int pisoReferencia;
        Texture2D croquis;
        [MenuItem("FICCT/Revision arquitectonica por piso",priority=15)]
        static void Abrir() => GetWindow<InspeccionDefinitivaFICCT>("Revision FICCT");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Oculta solo en Scene View usando SceneVisibilityManager. No cambia SetActive, colliders, jugador, geometria guardada ni Play. Cierre la ventana para restaurar.",MessageType.Info);
            for(int n=0;n<5;n++)
            { int piso=n; if(GUILayout.Button(n==0?"Planta baja — vista superior":"Piso "+n+" — vista superior")) Mostrar(piso); }
            if(GUILayout.Button("Vista entrada / orientacion")) VistaGeneral();
            if(GUILayout.Button("Hall y frente de ascensores")) Interior("hall");
            if(GUILayout.Button("Salon auditorio hacia escenario")) Interior("auditorio");
            if(GUILayout.Button("Biblioteca y acceso lateral")) Interior("biblioteca");
            if(GUILayout.Button("Terraza hacia el frente")) Interior("terraza");
            if(GUILayout.Button("Restaurar visibilidad")) Restaurar();
            EditorGUILayout.LabelField("Fuente: croquis digital corregido (no a escala)");
            string ruta=RutaCroquis(pisoReferencia);
            if(GUILayout.Button("Abrir "+Path.GetFileName(ruta))) EditorUtility.OpenWithDefaultApp(ruta);
            if(croquis!=null)
            {
                var rect=GUILayoutUtility.GetRect(position.width-20,Mathf.Min(320,position.height*0.4f));
                GUI.DrawTexture(rect,croquis,ScaleMode.ScaleToFit);
            }
        }
        void OnEnable() { CargarCroquis(0); }
        void OnDisable() { Restaurar(); if(croquis!=null) DestroyImmediate(croquis); }
        static string RutaCroquis(int n) => "Croquis_Digitales_FICCT/"+(n==0?"00_Planta_Baja.png":"0"+n+"_Piso_"+n+".png");
        void CargarCroquis(int n)
        {
            pisoReferencia=n;
            if(croquis!=null) DestroyImmediate(croquis);
            if(!File.Exists(RutaCroquis(n))) return;
            croquis=new Texture2D(2,2) { hideFlags=HideFlags.HideAndDontSave };
            croquis.LoadImage(File.ReadAllBytes(RutaCroquis(n)));
        }
        internal static void Restaurar()
        {
            foreach(var g in ocultados) if(g!=null) SceneVisibilityManager.instance.Show(g,false);
            ocultados.Clear(); SceneView.RepaintAll();
        }
        static void Ocultar(GameObject g)
        {
            foreach(var t in g.GetComponentsInChildren<Transform>(true))
                if(!SceneVisibilityManager.instance.IsHidden(t.gameObject)) { SceneVisibilityManager.instance.Hide(t.gameObject,false); ocultados.Add(t.gameObject); }
        }
        static void Mostrar(int n)
        {
            foreach(var ventana in Resources.FindObjectsOfTypeAll<InspeccionDefinitivaFICCT>()) ventana.CargarCroquis(n);
            Restaurar(); var raiz=ValidadorFICCT.BuscarRaiz();
            var edificio=raiz!=null?raiz.Find("Edificio"):null;
            var marca=edificio!=null?edificio.GetComponent<FICCTEdificioDefinitivo>():null;
            if(marca==null) { Debug.LogWarning("Primero reconstruya la facultad definitiva."); return; }
            var p=marca.configuracion.PlanoDefinitivo();
            foreach(var e in edificio.GetComponentsInChildren<FICCTElemento>().Where(e=>e.tipo==TipoElementoFICCT.Nivel && e.piso!=n)) Ocultar(e.gameObject);
            var nivel=edificio.Find(n==0?"PlantaBaja":"Piso_"+n);
            foreach(var pieza in nivel.GetComponentsInChildren<FICCTPiezaDefinitiva>().Where(e=>e.clase==ClasePiezaDefinitiva.Techo)) Ocultar(pieza.gameObject);
            Ocultar(edificio.Find("Cubierta").gameObject);
            var esc=edificio.Find("Escaleras");
            foreach(Transform conexion in esc) if(conexion.name.StartsWith("Conexion_") && conexion.name!="Conexion_"+n+"_"+(n+1)) Ocultar(conexion.gameObject);
            var view=SceneView.lastActiveSceneView??GetWindow<SceneView>();
            view.LookAt(new Vector3(0,n*p.S+0.1f,p.L/2),Quaternion.Euler(90,0,0),p.L*0.56f,true);
            Selection.activeTransform=nivel;
        }
        internal static void VistaGeneral()
        {
            Restaurar(); var root=ValidadorFICCT.BuscarRaiz();
            var c=root!=null?root.Find("Edificio")?.GetComponent<FICCTEdificioDefinitivo>()?.configuracion:null;
            if(c==null) return;
            var p=c.PlanoDefinitivo(); var view=SceneView.lastActiveSceneView??GetWindow<SceneView>();
            view.LookAt(new Vector3(0,7,15),Quaternion.Euler(18,0,0),p.W*1.3f,false);
        }
        static void Interior(string zona)
        {
            Restaurar(); var raiz=ValidadorFICCT.BuscarRaiz();
            var marca=raiz!=null?raiz.Find("Edificio")?.GetComponent<FICCTEdificioDefinitivo>():null;
            if(marca==null) return;
            var p=marca.configuracion.PlanoDefinitivo();
            Vector3 punto; float yaw,distancia;
            if(zona=="auditorio") { punto=new Vector3(2,4*p.S+1.6f,p.F/2); yaw=90; distancia=7; }
            else if(zona=="biblioteca") { punto=new Vector3(-2,1.6f,p.A+20); yaw=-90; distancia=6; }
            else if(zona=="terraza") { punto=new Vector3(0,p.S+1.6f,3); yaw=180; distancia=3; }
            else { punto=new Vector3(3,3*p.S+1.6f,p.CentroHall); yaw=90; distancia=6; }
            var view=SceneView.lastActiveSceneView??GetWindow<SceneView>(); view.LookAt(punto,Quaternion.Euler(0,yaw,0),distancia,false);
        }
    }
}
