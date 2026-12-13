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
    public static class ModelosNPCFICCT
    {
        const string Carpeta="Assets/FICCTJugabilidad/ModelosNPC";
        const string Nombre="VisualHumanoFICCT";
        static Mesh cabeza;
        static readonly Dictionary<string,Material> materiales=new Dictionary<string,Material>();
        static readonly Color[] piel={new Color(.94f,.75f,.60f),new Color(.80f,.57f,.39f),new Color(.64f,.40f,.25f),new Color(.39f,.24f,.16f),new Color(.88f,.65f,.47f),new Color(.52f,.32f,.22f)};
        static readonly Color[] pelo={new Color(.035f,.028f,.025f),new Color(.14f,.07f,.035f),new Color(.31f,.16f,.06f),new Color(.67f,.46f,.18f)};
        static readonly Color[] ropa={new Color(.12f,.34f,.63f),new Color(.72f,.16f,.19f),new Color(.15f,.48f,.34f),new Color(.85f,.71f,.31f),new Color(.65f,.46f,.69f),new Color(.86f,.87f,.82f),new Color(.14f,.17f,.23f),new Color(.20f,.60f,.63f)};
        static readonly Color[] pantalon={new Color(.10f,.18f,.30f),new Color(.20f,.28f,.39f),new Color(.16f,.17f,.18f),new Color(.48f,.40f,.28f)};
        static Material Mat(string nombre,Color color)
        {
            if(materiales.TryGetValue(nombre,out var existente) && existente!=null) return existente;
            string ruta=Carpeta+"/"+nombre+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if(m==null)
            {
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if(shader==null) throw new InvalidOperationException("Falta URP Lit para los NPC.");
                m=new Material(shader) { name=nombre }; m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",.12f);
                AssetDatabase.CreateAsset(m,ruta);
            }
            materiales[nombre]=m; return m;
        }
        static Transform Nodo(string nombre,Transform padre,Vector3 posicion)
        {
            var g=new GameObject(nombre);
            SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene);
            g.transform.SetParent(padre,false); g.transform.localPosition=posicion; return g.transform;
        }
        static Transform Caja(string nombre,Transform padre,Vector3 centro,Vector3 tamano,Material m)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=nombre;
            SceneManager.MoveGameObjectToScene(g,padre.gameObject.scene);
            g.transform.SetParent(padre,false); g.transform.localPosition=centro; g.transform.localScale=tamano;
            Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial=m; return g.transform;
        }
        static void Preparar()
        {
            if(!AssetDatabase.IsValidFolder(Carpeta)) { Directory.CreateDirectory(Carpeta); AssetDatabase.Refresh(); }
            cabeza=AssetDatabase.LoadAssetAtPath<Mesh>(Carpeta+"/CabezaFacetada.asset");
            if(cabeza!=null) return;
            // Elipsoide de 8 lados con normales planas reales, sin modelos externos/licencias.
            var puntos=new List<Vector3>(); var indices=new List<int>();
            float[] alturas={-.5f,-.32f,.24f,.45f,.5f}; float[] radios={.18f,.46f,.50f,.33f,0};
            for(int anillo=0;anillo<4;anillo++) for(int lado=0;lado<8;lado++)
            {
                Vector3 P(int fila,int col) { float ang=col*Mathf.PI/4; return new Vector3(Mathf.Cos(ang)*radios[fila],alturas[fila],Mathf.Sin(ang)*radios[fila]); }
                var a=P(anillo,lado); var b=P(anillo+1,lado); var c=P(anillo+1,lado+1); var d=P(anillo,lado+1);
                int n=puntos.Count; puntos.AddRange(new[]{a,b,c,a,c,d}); for(int k=0;k<6;k++) indices.Add(n+k);
            }
            cabeza=new Mesh { name="CabezaFacetada8Lados" }; cabeza.SetVertices(puntos); cabeza.SetTriangles(indices,0); cabeza.RecalculateNormals(); cabeza.RecalculateBounds();
            AssetDatabase.CreateAsset(cabeza,Carpeta+"/CabezaFacetada.asset");
        }
        public static void Asegurar(PersonaSimulacroFICCT persona,bool undo=false)
        {
            var actual=persona.transform.Find(Nombre);
            int perfil=(int)(persona.GetComponent<DatosPersonaFICCT>()?.categoria??CategoriaPersonaFICCT.Estudiante);
            var anim=actual!=null?actual.GetComponent<AnimacionPersonaFICCT>():null;
            if(anim!=null && anim.version==AnimacionPersonaFICCT.VersionModelo && anim.perfilInstitucional==perfil) return;
            Construir(persona,undo);
        }
        public static void Construir(PersonaSimulacroFICCT persona,bool undo)
        {
            Preparar();
            var root=persona.transform; int i=persona.indice;
            var anterior=root.Find(Nombre);
            if(anterior!=null) { if(undo) Undo.DestroyObjectImmediate(anterior.gameObject); else Object.DestroyImmediate(anterior.gameObject); }
            // Se conserva Cuerpo, su escala, collider y referencia del script docente.
            foreach(string viejo in new[]{"Cuerpo","Cabeza"})
            {
                var t=root.Find(viejo); var render=t!=null?t.GetComponent<Renderer>():null;
                if(render!=null) { if(undo) Undo.RecordObject(render,"Ocultar capsula anterior"); render.enabled=false; }
            }
            var categoria=persona.GetComponent<DatosPersonaFICCT>()?.categoria??CategoriaPersonaFICCT.Estudiante;
            bool formal=categoria!=CategoriaPersonaFICCT.Estudiante,decano=categoria==CategoriaPersonaFICCT.Decano;
            bool mujer=!decano && i%2==1;
            float h=1.55f+((i*7)%31)*.01f;
            var v=Nodo(Nombre,root,Vector3.zero);
            var anim=v.gameObject.AddComponent<AnimacionPersonaFICCT>(); anim.altura=h; anim.femenina=mujer;
            anim.perfilInstitucional=(int)categoria;
            var skin=Mat("Piel_"+(i%piel.Length),piel[i%piel.Length]); var hair=Mat("Cabello_"+(i%pelo.Length),pelo[i%pelo.Length]);
            var shirt=Mat("Ropa_"+(i%ropa.Length),ropa[i%ropa.Length]); var pants=Mat("Pantalon_"+(i%pantalon.Length),pantalon[i%pantalon.Length]);
            if(formal)
            {
                shirt=Mat(decano?"SacoDecano":"CamisaDocente_"+(i%2),decano?new Color(.075f,.095f,.14f):i%2==0?new Color(.42f,.48f,.53f):new Color(.64f,.65f,.60f));
                pants=Mat("PantalonFormal",new Color(.12f,.14f,.18f));
                if(decano) hair=Mat("Cabello_0",pelo[0]);
            }
            var shoe=Mat("Calzado_"+(i%2),i%2==0?new Color(.06f,.065f,.075f):new Color(.77f,.79f,.78f));
            var oscuro=Mat("DetalleOscuro",new Color(.035f,.035f,.04f)); var claro=Mat("Suela",new Color(.70f,.69f,.65f));
            var torso=Nodo("Torso",v,new Vector3(0,.50f*h,0)); anim.torso=torso;
            Caja("CinturaPantalon",torso,new Vector3(0,.025f,0)*h,new Vector3(mujer?.205f:.19f,.09f,.12f)*h,pants);
            Caja(i%4==0?"Camisa":"Polera",torso,new Vector3(0,.17f,0)*h,new Vector3(mujer?.19f:.22f,.24f,.125f)*h,shirt);
            Caja("Cuello",torso,new Vector3(0,.305f,0)*h,new Vector3(.048f,.05f,.055f)*h,skin);
            var head=Nodo("Cabeza",torso,new Vector3(0,.394f,0)*h);
            head.gameObject.AddComponent<MeshFilter>().sharedMesh=cabeza;
            head.gameObject.AddComponent<MeshRenderer>().sharedMaterial=skin; head.localScale=new Vector3(.133f,.15f,.135f)*h;
            Caja("Cabello",torso,new Vector3(0,.462f,-.008f)*h,new Vector3(.127f,.065f,.12f)*h,hair);
            Caja("CabelloNuca",torso,new Vector3(0,.395f,-.058f)*h,new Vector3(.12f,mujer?.18f:.08f,.035f)*h,hair);
            if(i%3==1 && !decano) Caja("ColaCabello",torso,new Vector3(0,.382f,-.097f)*h,new Vector3(.045f,.15f,.045f)*h,hair);
            foreach(int lado in new[]{-1,1})
            {
                string suf=lado<0?"Izquierdo":"Derecho";
                Caja("Ojo"+suf,torso,new Vector3(lado*.026f,.408f,.062f)*h,new Vector3(.014f,.012f,.008f)*h,oscuro);
                Caja("Oreja"+suf,torso,new Vector3(lado*.066f,.39f,0)*h,new Vector3(.018f,.03f,.026f)*h,skin);
                var brazo=Nodo("Brazo"+suf,torso,new Vector3(lado*(mujer?.116f:.13f),.26f,0)*h);
                Caja("Manga",brazo,new Vector3(0,-.036f,0)*h,new Vector3(.062f,.082f,.068f)*h,shirt);
                Caja("BrazoSuperior",brazo,new Vector3(0,-.103f,0)*h,new Vector3(.043f,.075f,.047f)*h,skin);
                var codo=Nodo("Codo",brazo,new Vector3(0,-.14f,0)*h);
                Caja("Antebrazo",codo,new Vector3(0,-.06f,0)*h,new Vector3(.042f,.12f,.045f)*h,skin);
                Caja("Mano",codo,new Vector3(0,-.145f,0)*h,new Vector3(.047f,.055f,.034f)*h,skin);
                var muslo=Nodo("Pierna"+suf,v,new Vector3(lado*.052f,.5f,0)*h);
                Caja("MusloPantalon",muslo,new Vector3(0,-.12f,0)*h,new Vector3(.085f,.24f,.092f)*h,pants);
                var rodilla=Nodo("Rodilla",muslo,new Vector3(0,-.24f,0)*h);
                Caja("Pernera",rodilla,new Vector3(0,-.115f,0)*h,new Vector3(.073f,.23f,.077f)*h,pants);
                var pie=Nodo("Pie",rodilla,new Vector3(0,-.23f,0)*h);
                Caja("Zapatilla",pie,new Vector3(0,-.012f,.022f)*h,new Vector3(.082f,.036f,.14f)*h,shoe);
                Caja("Suela",pie,new Vector3(0,-.026f,.022f)*h,new Vector3(.084f,.008f,.142f)*h,claro);
                if(lado<0) { anim.brazoIzquierdo=brazo; anim.codoIzquierdo=codo; anim.musloIzquierdo=muslo; anim.rodillaIzquierda=rodilla; anim.pieIzquierdo=pie; }
                else { anim.brazoDerecho=brazo; anim.codoDerecho=codo; anim.musloDerecho=muslo; anim.rodillaDerecha=rodilla; anim.pieDerecho=pie; }
            }
            Caja("Nariz",torso,new Vector3(0,.389f,.071f)*h,new Vector3(.022f,.025f,.025f)*h,skin);
            if(i%4==0)
            {
                Caja("BotoneraCamisa",torso,new Vector3(0,.17f,.064f)*h,new Vector3(.009f,.21f,.006f)*h,claro);
                Caja("CuelloCamisa",torso,new Vector3(0,.28f,.033f)*h,new Vector3(.074f,.024f,.08f)*h,shirt);
            }
            if(decano)
            {
                Caja("CamisaClaraDecano",torso,new Vector3(0,.18f,.065f)*h,new Vector3(.09f,.20f,.008f)*h,claro);
                Caja("CorbataDecano",torso,new Vector3(0,.18f,.072f)*h,new Vector3(.019f,.17f,.008f)*h,oscuro);
                foreach(int lado in new[]{-1,1})
                {
                    var solapa=Caja("SolapaSaco"+lado,torso,new Vector3(lado*.052f,.23f,.073f)*h,new Vector3(.033f,.12f,.012f)*h,shirt);
                    solapa.localRotation=Quaternion.Euler(0,0,lado*20);
                }
                Caja("InsigniaInstitucional",torso,new Vector3(-.077f,.24f,.073f)*h,new Vector3(.018f,.024f,.009f)*h,Mat("InsigniaDorada",new Color(.72f,.55f,.19f)));
            }
            if(formal)
            {
                Caja("CredencialProfesional",torso,new Vector3(.065f,.17f,.068f)*h,new Vector3(.036f,.043f,.007f)*h,claro);
                foreach(int lado in new[]{-1,1}) Caja("Gafas"+lado,torso,new Vector3(lado*.026f,.405f,.068f)*h,new Vector3(.036f,.007f,.008f)*h,oscuro);
            }
            if(i%3==0 && !formal)
            {
                var bag=Mat("Mochila_"+(i%4),ropa[(i+3)%ropa.Length]);
                Caja("Mochila",torso,new Vector3(0,.16f,-.104f)*h,new Vector3(.16f,.20f,.09f)*h,bag);
                Caja("BolsilloMochila",torso,new Vector3(0,.12f,-.158f)*h,new Vector3(.12f,.075f,.025f)*h,bag);
                foreach(int lado in new[]{-1,1}) Caja("Tirante"+lado,torso,new Vector3(lado*.067f,.19f,.067f)*h,new Vector3(.022f,.22f,.014f)*h,oscuro);
            }
            anim.AplicarPose(0,0,persona.tipo==TipoPersonaFICCT.Rescatable?1:0,0);
            if(undo) Undo.RegisterCreatedObjectUndo(v.gameObject,"Modelo humano NPC");
        }
        [MenuItem("FICCT/Actualizar solo modelos de NPC",priority=6)]
        public static void ActualizarMenu()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detenga Play para actualizar modelos.");
            var escena=SceneManager.GetActiveScene();
            var personas=escena.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PersonaSimulacroFICCT>(true)).ToArray();
            if(personas.Length!=24) throw new InvalidOperationException("La escena actual debe tener los 24 NPC instalados. No se reinstala jugabilidad.");
            string backup="Respaldos/NPC_Visual_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"); Directory.CreateDirectory(backup);
            if(!EditorSceneManager.SaveScene(escena,backup+"/AntesModelos.unity",true)) throw new IOException("No se pudo respaldar el estado abierto.");
            var root=personas[0].transform.root;
            string firma=InstaladorJugabilidadFICCT.FirmaArquitectura(root);
            Undo.IncrementCurrentGroup(); int grupo=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Actualizar solo modelos NPC");
            try
            {
                foreach(var p in personas) Construir(p,true);
                if(firma!=InstaladorJugabilidadFICCT.FirmaArquitectura(root)) throw new InvalidOperationException("Arquitectura modificada; se cancela.");
                var errores=Validar(personas); if(errores.Count>0) throw new InvalidOperationException(string.Join("\n",errores));
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(escena); Undo.CollapseUndoOperations(grupo);
                Debug.Log("24 modelos humanos actualizados. Navegacion y colliders conservados. Guarde la escena (Ctrl+S). Respaldo: "+backup);
            }
            catch { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(grupo); throw; }
        }
        public static List<string> Validar(IEnumerable<PersonaSimulacroFICCT> personas)
        {
            var errores=new List<string>();
            foreach(var p in personas)
            {
                if(p==null) { errores.Add("NPC nulo."); continue; }
                var visual=p.transform.Find(Nombre); var a=visual!=null?visual.GetComponent<AnimacionPersonaFICCT>():null;
                if(a==null || a.altura<1.55f || a.altura>1.85f || a.torso==null || a.brazoIzquierdo==null || a.brazoDerecho==null || a.codoIzquierdo==null || a.codoDerecho==null || a.musloIzquierdo==null || a.musloDerecho==null || a.rodillaIzquierda==null || a.rodillaDerecha==null || a.pieIzquierdo==null || a.pieDerecho==null)
                    errores.Add(p.name+": modelo humano/articulaciones incompletos.");
                if(visual!=null && visual.GetComponentsInChildren<Collider>(true).Length!=0) errores.Add(p.name+": collider visual no autorizado.");
                var r=p.transform.Find("Cuerpo")?.GetComponent<Renderer>(); if(r!=null && r.enabled) errores.Add(p.name+": capsula antigua visible.");
            }
            return errores;
        }
    }
}
