using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FICCT.Jugabilidad;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FICCT.Editor
{
    // Correccion exclusivamente visual: no reinstala oficina ni sistemas.
    public static class RotuloDecanatoFICCT
    {
        public static readonly Vector3 PosicionEnPuerta=new Vector3(0,2.46f,-.111f);
        static bool Identificacion(string texto)
        {
            string limpio=Regex.Replace(Regex.Replace(texto??"","<[^>]*>"," "),@"\s+"," ").ToUpperInvariant();
            return Regex.IsMatch(limpio,@"\bDECANATO\b|\bOFICINA\b.*\bDECANO\b|\bDECANO\s+FICCT\b");
        }
        static void BorrarVisual(GameObject objeto,bool undo)
        {
            if(objeto==null) return;
            if(objeto.GetComponentsInChildren<Component>(true).Any(c=>c!=null && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter) && !(c is TMP_Text) && !(c is TextMesh)))
                throw new InvalidOperationException("Se conserva "+objeto.name+": contiene componentes no visuales. No se modificaran colliders ni logica.");
            if(undo) Undo.DestroyObjectImmediate(objeto); else Object.DestroyImmediate(objeto);
        }
        public static void CrearPlaca(OficinaDecanoFICCT oficina,bool undo=false)
        {
            if(oficina==null || oficina.puertaExistente==null) throw new InvalidOperationException("Falta la oficina o su puerta existente.");
            var azul=AssetDatabase.LoadAssetAtPath<Material>("Assets/FICCTGenerado/Materiales/Azul.mat");
            var fuente=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if(azul==null || fuente==null) throw new InvalidOperationException("Faltan material azul/fuente institucionales; no se reemplazaran recursos.");
            var raices=new[]{oficina.transform,oficina.salaDocentes}.Where(t=>t!=null).Distinct().ToArray();
            var textos=raices.SelectMany(t=>t.GetComponentsInChildren<TMP_Text>(true))
                .Where(t=>t.GetComponentInParent<PersonaSimulacroFICCT>()==null && t.GetComponentInParent<Canvas>()==null && Identificacion(t.text))
                .Select(t=>t.gameObject)
                .Concat(raices.SelectMany(t=>t.GetComponentsInChildren<TextMesh>(true)).Where(t=>t.GetComponentInParent<PersonaSimulacroFICCT>()==null && Identificacion(t.text)).Select(t=>t.gameObject))
                .Distinct().ToArray();
            foreach(var t in textos) BorrarVisual(t,undo);
            // Limpiar solo restos visuales con estos nombres, nunca mobiliario.
            foreach(string nombre in new[]{"PlacaEscritorio","RotuloPuertaDecanato"})
            { var viejo=oficina.transform.Find(nombre); if(viejo!=null) BorrarVisual(viejo.gameObject,undo); }
            var go=new GameObject("RotuloPuertaDecanato",typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(go,oficina.gameObject.scene);
            go.transform.SetParent(oficina.transform,false);
            go.transform.SetPositionAndRotation(oficina.puertaExistente.TransformPoint(PosicionEnPuerta),oficina.puertaExistente.rotation);
            if(undo) Undo.RegisterCreatedObjectUndo(go,"Placa discreta Decanato");
            var texto=go.AddComponent<TextMeshPro>(); texto.font=fuente; texto.text="DECANATO";
            texto.fontSize=1.05f; texto.color=Color.white; texto.alignment=TextAlignmentOptions.Center; texto.raycastTarget=false;
            texto.textWrappingMode=TextWrappingModes.NoWrap; texto.rectTransform.sizeDelta=new Vector2(.75f,.16f);
            var placa=GameObject.CreatePrimitive(PrimitiveType.Cube); placa.name="PlacaAzulDecanato";
            SceneManager.MoveGameObjectToScene(placa,oficina.gameObject.scene);
            placa.transform.SetParent(go.transform,false); placa.transform.localPosition=new Vector3(0,0,.012f);
            placa.transform.localScale=new Vector3(.85f,.20f,.012f);
            Object.DestroyImmediate(placa.GetComponent<Collider>()); // No deja ningun collider nuevo.
            var renderer=placa.GetComponent<Renderer>(); renderer.sharedMaterial=azul;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows=false;
            if(undo) Undo.RegisterCreatedObjectUndo(placa,"Fondo azul Decanato");
        }
        [MenuItem("FICCT/Corregir solo rotulo del Decanato",priority=12)]
        public static void CorregirMenu()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play.");
            var escena=SceneManager.GetActiveScene();
            if(escena.path!="Assets/Scenes/FICCT236.unity") throw new InvalidOperationException("Abra FICCT236. No se abrira otra escena automaticamente.");
            var oficina=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<OficinaDecanoFICCT>(true)).Single();
            string carpeta="Respaldos/RotuloDecanato_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"); Directory.CreateDirectory(carpeta);
            if(!EditorSceneManager.SaveScene(escena,carpeta+"/AntesRotulo_Abierta.unity",true)) throw new IOException("No se pudo respaldar la escena abierta.");
            Undo.IncrementCurrentGroup(); int grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Solo senalizacion Decanato");
            try
            {
                CrearPlaca(oficina,true); EditorSceneManager.MarkSceneDirty(escena); Undo.CollapseUndoOperations(grupo);
                Debug.Log("Solo senalizacion corregida: una placa DECANATO de 85 x 20 cm sobre Acceso existente. Sin cambios funcionales. Guarde con Ctrl+S. Respaldo: "+carpeta);
            }
            catch { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); throw; }
        }
    }
}
