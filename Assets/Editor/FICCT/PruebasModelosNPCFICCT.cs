using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FICCT.Jugabilidad;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    public static class PruebasModelosNPCFICCT
    {
        [MenuItem("FICCT/Probar modelos de NPC (sin Play)",priority=7)]
        public static void Ejecutar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play.");
            var escena=SceneManager.GetActiveScene();
            var personas=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PersonaSimulacroFICCT>(true)).ToArray();
            var errores=ModelosNPCFICCT.Validar(personas);
            int pruebas=0;
            void Comprobar(bool ok,string detalle) { pruebas++; if(!ok) errores.Add(detalle); }
            Comprobar(personas.Length==24,"No hay 24 personas.");
            Comprobar(personas.Select(n=>n.GetComponentInChildren<AnimacionPersonaFICCT>()?.femenina).Distinct().Count()==2,"Falta diversidad de personajes.");
            foreach(var p in personas)
            {
                var origen=p.GetComponentInChildren<AnimacionPersonaFICCT>(); if(origen==null) continue;
                // Copiar SOLO el modelo sin agentes ni logica; la escena original no se toca.
                var clon=Object.Instantiate(origen.gameObject); clon.name="SondaVisualNPC";
                clon.transform.SetParent(null); clon.transform.position=Vector3.zero; clon.transform.rotation=Quaternion.identity;
                var a=clon.GetComponent<AnimacionPersonaFICCT>();
                try
                {
                    int cantidad=p.GetComponentsInChildren<Transform>(true).Length;
                    ModelosNPCFICCT.Asegurar(p);
                    Comprobar(cantidad==p.GetComponentsInChildren<Transform>(true).Length,p.name+": Asegurar duplica objetos.");
                    a.AplicarPose(0,0,0,0);
                    var renderers=clon.GetComponentsInChildren<Renderer>();
                    var bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                    Comprobar(Mathf.Abs(bounds.min.y)<.002f && bounds.size.y>=1.53f && bounds.size.y<=1.86f,p.name+": altura/pies en reposo "+bounds);
                    Comprobar(renderers.All(r=>r.sharedMaterial!=null && r.sharedMaterial.shader.isSupported),p.name+": material/shader no soportado.");
                    foreach(float rapidez in new[]{0f,1.2f,3.4f}) foreach(float fase in new[]{0f,.7f,1.57f,3.14f,4.71f})
                    {
                        a.AplicarPose(fase,rapidez,0,0);
                        foreach(var pie in new[]{a.pieIzquierdo,a.pieDerecho})
                        {
                            var suela=pie.Find("Suela").GetComponent<Renderer>();
                            Comprobar(suela.bounds.min.y>=-.002f && suela.bounds.min.y<.16f,p.name+": pie bajo suelo/flotando "+suela.bounds.min.y);
                            Comprobar(Vector3.Dot(pie.up,Vector3.up)>.999f,p.name+": pie no horizontal.");
                        }
                    }
                    a.AplicarPose(0,0,1,0);
                    Comprobar(new[]{a.pieIzquierdo,a.pieDerecho}.All(pie=>Mathf.Abs(pie.Find("Suela").GetComponent<Renderer>().bounds.min.y)<.002f),p.name+": pies agachada sin apoyo.");
                    Comprobar(a.transform.localPosition.y<-.1f,p.name+": no se agacha.");
                }
                finally { Object.DestroyImmediate(clon); }
            }
            string texto="Unity "+Application.unityVersion+"; pruebas="+pruebas+"; errores="+errores.Count+"\n"+string.Join("\n",errores);
            Directory.CreateDirectory("Evidencia/NPC"); File.WriteAllText("Evidencia/NPC/PruebasModelos.txt",texto);
            if(errores.Count>0) throw new InvalidOperationException(texto);
            Debug.Log("PASS: "+texto);
        }
    }
}
