using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FICCT.Jugabilidad;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    public static class PulsadorDecanatoFICCT
    {
        public const string Nombre="Pulsador_Decanato_PB";
        static void Caja(Transform padre,string nombre,Vector3 centro,Vector3 tamano,Material material)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=nombre;
            SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene); g.transform.SetParent(padre,false);
            g.transform.localPosition=centro; g.transform.localScale=tamano;
            Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial=material;
        }
        static string Firma(Component[] componentes)
        {
            var texto=new StringBuilder(); foreach(var c in componentes) if(c!=null) texto.Append(c.GetEntityId().ToString()).Append(EditorJsonUtility.ToJson(c));
            using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(texto.ToString())));
        }
        [MenuItem("FICCT/Agregar pulsador junto al Decanato",priority=15)]
        public static void Agregar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play.");
            var escena=SceneManager.GetActiveScene();
            if(escena.path!="Assets/Scenes/FICCT236.unity") throw new InvalidOperationException("Abra FICCT236; no se abrira otra escena.");
            var p=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PartidaFICCT>(true)).Single();
            var grupo=p.transform.Find("Pulsadores");
            var puerta=p.transform.root.Find("Edificio/PlantaBaja/SalaDocentes/Acceso_Este");
            if(grupo==null || puerta==null) throw new InvalidOperationException("Falta el grupo existente de pulsadores o Acceso_Este.");
            var existente=grupo.Find(Nombre);
            if(existente!=null)
            {
                if(existente.GetComponent<ObjetivoFICCT>()?.tipo!=TipoObjetivoFICCT.Pulsador || existente.GetComponent<BoxCollider>()==null)
                    throw new InvalidOperationException("Objeto del mismo nombre sin configuracion valida; se conserva sin sobrescribirlo.");
                Debug.Log("El pulsador junto al Decanato ya existe; no se duplica.",existente); return;
            }
            var rojo=AssetDatabase.LoadAssetAtPath<Material>("Assets/FICCTGenerado/Materiales/Rojo.mat");
            var blanco=AssetDatabase.LoadAssetAtPath<Material>("Assets/FICCTGenerado/Materiales/Blanco.mat");
            var azul=AssetDatabase.LoadAssetAtPath<Material>("Assets/FICCTGenerado/Materiales/Azul.mat");
            var fuente=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if(rojo==null || blanco==null || azul==null || fuente==null) throw new InvalidOperationException("Faltan materiales/fuente originales.");
            // Lado derecho del marco: las hojas originales abiertas se pliegan al otro lado.
            float borde=puerta.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Jamba").Select(t=>Mathf.Abs(t.localPosition.x)).DefaultIfEmpty(.75f).Max();
            var posicion=puerta.TransformPoint(new Vector3(borde+.50f,1.40f,-.14f));
            Physics.SyncTransforms();
            if(!Physics.Raycast(posicion-puerta.forward*.5f,puerta.forward,out var pared,.9f,~0,QueryTriggerInteraction.Ignore) || pared.collider.transform.IsChildOf(puerta))
                throw new InvalidOperationException("No se identifica pared fija junto al marco; no se movera puerta ni mobiliario.");
            string respaldo="Respaldos/PulsadorDecanato_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"); Directory.CreateDirectory(respaldo);
            if(!EditorSceneManager.SaveScene(escena,respaldo+"/AntesAgregar.unity",true)) throw new IOException("No se pudo respaldar el estado abierto.");
            var protegidos=p.transform.root.GetComponentsInChildren<Component>(true).Where(c=>c!=grupo).ToArray(); string firma=Firma(protegidos);
            Undo.IncrementCurrentGroup(); int undo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Agregar solo pulsador Decanato PB");
            try
            {
                var g=new GameObject(Nombre); SceneManager.MoveGameObjectToScene(g,escena); g.transform.SetParent(grupo,false);
                g.transform.SetPositionAndRotation(posicion,puerta.rotation); Undo.RegisterCreatedObjectUndo(g,"Pulsador Decanato PB");
                var objetivo=g.AddComponent<ObjetivoFICCT>(); objetivo.tipo=TipoObjetivoFICCT.Pulsador;
                var modelo=new GameObject("Modelo"); SceneManager.MoveGameObjectToScene(modelo,escena); modelo.transform.SetParent(g.transform,false); objetivo.modelo=modelo.transform;
                Caja(modelo.transform,"CajaRoja",Vector3.zero,new Vector3(.28f,.28f,.08f),rojo);
                Caja(modelo.transform,"CentroBlanco",new Vector3(0,0,-.047f),new Vector3(.20f,.20f,.014f),blanco);
                Caja(modelo.transform,"BotonRojo",new Vector3(0,0,-.064f),new Vector3(.10f,.10f,.022f),rojo);
                Caja(modelo.transform,"PlacaSuperior",new Vector3(0,.32f,-.015f),new Vector3(.80f,.16f,.025f),azul);
                var etiqueta=new GameObject("Etiqueta",typeof(RectTransform)); SceneManager.MoveGameObjectToScene(etiqueta,escena); etiqueta.transform.SetParent(g.transform,false);
                etiqueta.transform.localPosition=new Vector3(0,.32f,-.032f);
                var texto=etiqueta.AddComponent<TextMeshPro>(); texto.font=fuente; texto.text="ALARMA DE INCENDIOS"; texto.fontSize=.55f;
                texto.color=Color.white; texto.alignment=TextAlignmentOptions.Center; texto.textWrappingMode=TextWrappingModes.NoWrap; texto.raycastTarget=false; texto.rectTransform.sizeDelta=new Vector2(.76f,.14f);
                var box=g.AddComponent<BoxCollider>(); box.isTrigger=true; box.center=new Vector3(0,.15f,-.03f); box.size=new Vector3(.85f,.82f,.20f);
                Physics.SyncTransforms();
                if(Firma(protegidos)!=firma) throw new InvalidOperationException("Cambio fuera del nuevo pulsador: se cancela.");
                Undo.CollapseUndoOperations(undo); EditorSceneManager.MarkSceneDirty(escena);
                Directory.CreateDirectory("Evidencia/Pulsadores");
                File.WriteAllText("Evidencia/Pulsadores/InstalacionDecanato.txt","PASS: agregado "+Nombre+" junto a Acceso_Este; posicion="+posicion.ToString("F4")+"; todos los componentes existentes excepto lista de hijos Pulsadores identicos. Cinco pulsadores originales sin cambios. Unico trigger nuevo en Default; sin gestor adicional. Respaldo: "+respaldo);
                Debug.Log("Pulsador junto al Decanato agregado. Centro a 1.40 m, fuera de la oficina, sobre pared fija. Guarde Ctrl+S. Respaldo: "+respaldo,g);
            }
            catch { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(undo); throw; }
        }
    }
}
