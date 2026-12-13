using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FICCT.Jugabilidad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FICCT.Editor
{
    public static class CorreccionPulsadoresFICCT
    {
        public static readonly Vector3 Centro=new Vector3(0,.18f,-.04f);
        public static readonly Vector3 Tamano=new Vector3(.55f,.95f,.20f);
        public static void Configurar(BoxCollider collider)
        {
            // Abarca la caja roja Y su etiqueta ALARMA [E], sin cambiar paredes.
            collider.center=Centro; collider.size=Tamano; collider.isTrigger=true;
        }
        static string Firma(Component[] componentes)
        {
            var texto=new StringBuilder();
            foreach(var c in componentes) if(c!=null) texto.Append(c.GetEntityId().ToString()).Append(EditorJsonUtility.ToJson(c));
            using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(texto.ToString())));
        }
        [MenuItem("FICCT/Corregir solo interaccion de pulsadores",priority=14)]
        public static void Aplicar()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play antes de corregir los pulsadores.");
            var escena=SceneManager.GetActiveScene();
            if(escena.path!="Assets/Scenes/FICCT236.unity") throw new InvalidOperationException("Abra FICCT236; no se abrira otra escena automaticamente.");
            var p=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PartidaFICCT>(true)).Single();
            var botones=p.GetComponentsInChildren<ObjetivoFICCT>(true).Where(o=>o.tipo==TipoObjetivoFICCT.Pulsador).ToArray();
            if(botones.Length!=5 || botones.Any(o=>o.GetComponent<BoxCollider>()==null)) throw new InvalidOperationException("Se requieren los cinco pulsadores y sus BoxCollider existentes. No se crearan sustitutos.");
            var cajas=botones.Select(o=>o.GetComponent<BoxCollider>()).ToArray();
            var protegidos=p.transform.root.GetComponentsInChildren<Component>(true).Where(c=>!cajas.Contains(c)).ToArray();
            string firma=Firma(protegidos), carpeta="Respaldos/Pulsador_Correccion_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(carpeta);
            if(!EditorSceneManager.SaveScene(escena,carpeta+"/AntesPulsadores.unity",true)) throw new IOException("Fallo respaldo del estado abierto.");
            Undo.IncrementCurrentGroup(); int grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Solo area interactiva de pulsadores");
            try
            {
                foreach(var caja in cajas) { Undo.RecordObject(caja,"Area de pulsador y etiqueta"); Configurar(caja); }
                if(Firma(protegidos)!=firma) throw new InvalidOperationException("Se modifico un componente fuera de los cinco colliders: se cancela.");
                EditorSceneManager.MarkSceneDirty(escena); Undo.CollapseUndoOperations(grupo);
                Directory.CreateDirectory("Evidencia/Pulsadores");
                File.WriteAllText("Evidencia/Pulsadores/CorreccionLocal.txt","PASS: solo se ajustaron cinco BoxCollider existentes de pulsadores. Resto de componentes identicos. Etiqueta incluida, paredes/capas/arquitectura/NPC/Decanato/puntajes intactos. Respaldo: "+carpeta);
                Debug.Log("Cinco areas de pulsador corregidas; sin cambios fuera de sus BoxCollider. Guarde Ctrl+S. Respaldo: "+carpeta);
            }
            catch { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); throw; }
        }
    }
}
