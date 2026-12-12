using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using K = FICCT.ClasePiezaDefinitiva;

namespace FICCT.Editor
{
    internal static class ValidadorDefinitivoFICCT
    {
        internal static bool EsDefinitiva(Transform raiz) => raiz != null && raiz.Find("Edificio")?.GetComponent<FICCTEdificioDefinitivo>() != null;
        static string Ruta(Transform t) => GeometriaMamparasFICCT.Ruta(t);
        static string Datos(Collider c) => Ruta(c.transform) + "; id="+c.GetEntityId()+"; pos=" + c.transform.position.ToString("F6") +
            "; rotacion="+c.transform.rotation.ToString("F6")+"; bounds.center=" + c.bounds.center.ToString("F6") +
            "; bounds.size=" + c.bounds.size.ToString("F6") + "; escala=" + c.transform.lossyScale.ToString("F6");
        [Serializable] sealed class Incidencia { public string etapa,mensaje,objeto; }
        [Serializable] sealed class Informe { public int pruebas,errores; public List<Incidencia> incidencias=new List<Incidencia>(); }

        internal static bool Validar(Transform raiz, string informe = null)
        {
            int errores=0,pruebas=0;
            string etapa="Distribucion y referencias";
            var registro=new Informe();
            Action<bool,string,Object> v=(ok,msg,obj)=>{pruebas++;if(!ok){errores++;
                registro.incidencias.Add(new Incidencia { etapa=etapa,mensaje=msg,objeto=obj is Component componente?Ruta(componente.transform):obj!=null?obj.name:"ninguno" });
                Debug.LogError("[FICCT DEFINITIVA] "+etapa+": "+msg,obj);}};
            void Revisar(string nombre,Action accion)
            {
                etapa=nombre;
                try { accion(); } catch(Exception e) { v(false,"Excepcion durante la prueba: "+e,raiz); }
            }
            try
            {
            var edif=raiz.Find("Edificio");
            var marca=edif!=null?edif.GetComponent<FICCTEdificioDefinitivo>():null;
            v(marca!=null && marca.configuracion!=null,"Raiz definitiva y configuracion presentes.",raiz);
            if(marca==null || marca.configuracion==null) return false;
            var p=marca.configuracion.PlanoDefinitivo();
            v(marca.version==2,"Trazado basado en croquis digitales corregidos (v2). Reconstruya si la escena aun es v1.",marca);
            ReferenciasJugador(raiz,v);
            v(raiz.GetComponentsInChildren<GestorEmergencia>(true).All(g=>!g.enabled) && raiz.GetComponentsInChildren<Fuego>(true).All(f=>!f.gameObject.activeInHierarchy),"Incendio automatico inicialmente desactivado.",raiz);
            v(raiz.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))==0,"Ningun Missing Script.",raiz);
            var ambientes=edif.GetComponentsInChildren<FICCTAmbienteDefinitivo>(true);
            var elementos=edif.GetComponentsInChildren<FICCTElemento>(true);
            var aulas=ambientes.Where(a=>a.uso==UsoDefinitivo.Aula || a.uso==UsoDefinitivo.Laboratorio).ToArray();
            v(aulas.Length==30,"30 aulas, no 28; auditorio independiente.",edif);
            v(elementos.Count(e=>e.tipo==TipoElementoFICCT.Nivel)==5,"Exactamente cinco niveles.",edif);
            for(int n=0;n<5;n++)
            {
                var t=edif.Find(n==0?"PlantaBaja":"Piso_"+n);
                v(t!=null && Vector3.Distance(t.localPosition,Vector3.up*(n*p.S))<0.001f && Quaternion.Angle(t.localRotation,Quaternion.identity)<0.01f && Vector3.Distance(t.localScale,Vector3.one)<0.001f,"Nivel "+n+": pose vertical alineada.",edif);
                var numeros=aulas.Where(a=>a.nivel==n).Select(a=>a.numero).OrderBy(a=>a).ToArray();
                int cantidad=n==0?0:n<=2?7:8;
                v(numeros.SequenceEqual(Enumerable.Range(n*10+1,cantidad)),"P"+n+": numeracion exacta, sin duplicados.",edif);
                int of=ambientes.Count(a=>a.nivel==n && a.uso==UsoDefinitivo.Oficina);
                v(of==(n==0?0:n==1?4:n==4?2:6),"P"+n+": oficinas segun croquis definitivo.",edif);
                v(ambientes.Count(a=>a.nivel==n && a.uso==UsoDefinitivo.Bano)==(n==0?1:2),"P"+n+": banos docentes/superiores.",edif);
                v(elementos.Count(e=>e.piso==n && e.tipo==TipoElementoFICCT.FrenteAscensor)==2,"P"+n+": dos ascensores.",edif);
                var botones=elementos.Where(e=>e.piso==n && e.tipo==TipoElementoFICCT.BotoneraAscensor).ToArray();
                v(botones.Length==2 && botones.Select(b=>b.numero).OrderBy(b=>b).SequenceEqual(new[]{1,2}) && botones.All(b=>Mathf.Abs(b.transform.position.z-p.CentroHall)<0.2f),"P"+n+": ambas botoneras unicas en el centro, no en extremos.",edif);
                v(elementos.Count(e=>e.piso==n && e.tipo==TipoElementoFICCT.MamparaAcademica)==(n>=2?1:0),"P"+n+": mampara solo en 2/3/4.",edif);
            }
            foreach(var esperado in p.ambientes)
            {
                var encontrados=ambientes.Where(a=>a.nivel==esperado.nivel && a.identificador==esperado.id).ToArray();
                v(encontrados.Length==1,"P"+esperado.nivel+" unico ambiente "+esperado.id,edif);
                if(encontrados.Length!=1) continue;
                var a=encontrados[0];
                v(a.uso==esperado.uso && a.planta==esperado.rect && Mathf.Abs(a.giroInterior-esperado.giroInterior)<0.01f,"Ambiente coincide con unica fuente: "+a.identificador,a);
                v(a.planta.xMin>=-p.W/2 && a.planta.xMax<=p.W/2 && a.planta.yMin>=0 && a.planta.yMax<=p.L,"Sin ambiente/anexo fuera del rectangulo: "+a.identificador,a);
                if(a.uso==UsoDefinitivo.Aula || a.uso==UsoDefinitivo.Laboratorio)
                {
                    var puertas=a.GetComponentsInChildren<FICCTElemento>().Where(e=>e.tipo==TipoElementoFICCT.PuertaAula).ToArray();
                    v(puertas.Length==1,"Puerta unica de "+a.identificador+": "+string.Join(", ",puertas.Select(d=>Ruta(d.transform))),a);
                    var puerta=puertas.Length==1?puertas[0]:null;
                    var tabla=a.transform.Find("InteriorOrientado/Pizarra");
                    var esperadoPuerta=p.aberturas.Single(h=>h.nivel==a.nivel && h.ambiente==a.identificador && !h.ventana);
                    var pos=p.Posicion(esperado,esperadoPuerta)+Vector3.up*(a.nivel*p.S);
                    v(puerta!=null && Vector3.Distance(puerta.transform.position,pos)<0.001f,"Puerta posterior en extremo alternado: "+a.identificador,a);
                    if(tabla!=null && puerta!=null)
                        v(Mathf.Abs(tabla.position.z-puerta.transform.position.z)>a.planta.height-2.1f,"Pizarra opuesta a puerta posterior: "+a.identificador,a);
                    else v(false,"Falta puerta/pizarra: "+a.identificador,a);
                    int pcs=a.GetComponentsInChildren<FICCTElemento>().Count(e=>e.tipo==TipoElementoFICCT.Computadora);
                    v(pcs==(a.nivel==4?31:0),"PC unicamente en ocho laboratorios; 30 puestos + docente: "+a.identificador,a);
                    v(a.GetComponentsInChildren<FICCTPiezaDefinitiva>().Count(e=>e.name.StartsWith("Mesa_"))==10,"Dos sectores x cinco filas: "+a.identificador,a);
                }
                if(a.uso==UsoDefinitivo.Cerrado)
                    v(!a.GetComponentsInChildren<FICCTPiezaDefinitiva>().Any(q=>q.clase==K.Mueble) && a.GetComponentsInChildren<FICCTPuertaInteractiva>().All(q=>q.bloqueada && !q.abierta),"Ambiente desconocido cerrado sin mobiliario inventado: "+a.identificador,a);
            }
            var salones=ambientes.Where(a=>a.uso==UsoDefinitivo.Auditorio).ToArray();
            var salon=salones.Length==1?salones[0]:null;
            v(salon!=null && salon.nivel==4 && salon.planta.yMax==p.F && salon.planta.xMin==-p.Exterior && salon.planta.xMax==p.Exterior,"Un auditorio frontal completo, integrado, no junto LAB46 ni banos.",edif);
            if(salon!=null)
            {
                var datos=salon.GetComponentInChildren<FICCTAuditorio>();
                var asientos=salon.GetComponentsInChildren<FICCTElemento>().Where(e=>e.tipo==TipoElementoFICCT.AsientoAuditorio).ToArray();
                v(asientos.Length==p.FilasSalon*p.ColumnasSalon && asientos.All(a=>Vector3.Dot(a.transform.forward,Vector3.right)>0.999f),"Pupitres segun configuracion (inicialmente 80), bloque unico mirando +X al escenario.",salon);
                foreach(var a in asientos)
                {
                    int f=a.numero/100-1,c=a.numero%100-1;
                    var local=datos.transform.InverseTransformPoint(a.transform.position);
                    v(Vector3.Distance(local,new Vector3((c-(datos.columnas-1)/2f)*datos.pasoColumnas,0,datos.primeraFila-f*datos.pasoFilas))<0.001f,"Asiento uniforme "+a.name,a);
                }
                v(salon.GetComponentsInChildren<FICCTPuertaInteractiva>().Length+salon.GetComponentsInChildren<FICCTMampara>().Length==1,"Un solo acceso directo de vidrio desde hall; sin vestibulo ni puerta secundaria.",salon);
                v(salon.transform.Find("InteriorAuditorio/Escenario/AtrilIzquierdo")!=null && salon.transform.Find("InteriorAuditorio/Escenario/MesaUnicaDerecha")!=null,"Atril izquierda y unica mesa derecha desde los asientos.",salon);
                v(salon.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="CortinasRojas") && salon.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="CortinaAzulMarino"),"Cortinas rojas y azul marino.",salon);
            }
            v(ambientes.Count(a=>a.uso==UsoDefinitivo.Terraza)==1 && ambientes.Single(a=>a.uso==UsoDefinitivo.Terraza).nivel==1,"Terraza solo P1 dentro del edificio.",edif);
            v(ambientes.Count(a=>a.identificador=="DescansoPosterior" && (a.nivel==1 || a.nivel==2))==2,"Descanso posterior academico solo P1/P2.",edif);
            v(elementos.Count(e=>e.tipo==TipoElementoFICCT.TramoEscalera)==4,"Cuatro conexiones, ninguna por encima de P4.",edif);
            v(elementos.Where(e=>e.tipo==TipoElementoFICCT.RejillaEscalera).Select(e=>e.piso).OrderBy(n=>n).SequenceEqual(new[]{1,2,3}),"Rejillas solo 1/2/3.",edif);
            foreach(var ficha in p.mobiliarioCroquis)
            {
                var objetos=edif.GetComponentsInChildren<FICCTPiezaDefinitiva>().Where(e=>e.name==ficha.id && e.nivel==ficha.nivel).ToArray();
                v(objetos.Length==1,"Mueble/pizarra unico segun croquis: P"+ficha.nivel+" "+ficha.id,edif);
                if(objetos.Length==1)
                    v(Vector3.Distance(objetos[0].transform.position,ficha.posicion+Vector3.up*(ficha.nivel*p.S))<0.001f,
                        "Posicion de mobiliario segun croquis: "+ficha.id,objetos[0]);
            }
            var docentes=p.Ambiente("SalaDocentes",0);
            var bancoDocente=p.mobiliarioCroquis.Single(m=>m.id=="BancoFrontalIzquierdoDocentes");
            v(bancoDocente.posicion.z+0.3f<docentes.rect.yMin-p.G/2 && bancoDocente.posicion.x>docentes.rect.xMin && bancoDocente.posicion.x<docentes.rect.xMax,
                "PB corregida: banco frontal izquierdo FUERA del volumen cerrado de docentes.",edif);
            for(int n=1;n<=4;n++)
            {
                foreach(string id in new[]{"BanoHombres","BanoMujeres"})
                    v(p.aberturas.Single(h=>h.nivel==n && h.ambiente==id && !h.ventana).lado==LadoDefinitivo.Frente,
                        "Croquis: acceso frontal de "+id+" P"+n,edif);
                v(p.aberturas.Single(h=>h.nivel==n && h.ambiente=="AmbientePosteriorCerrado" && !h.ventana).lado==LadoDefinitivo.Oeste,
                    "Croquis: puerta cerrada en lateral izquierdo del recinto posterior P"+n,edif);
            }
            var ext=raiz.Find("Exteriores");
            v(ext!=null && ext.Find("Plaza")!=null && ext.Find("Parqueo_Autos")!=null && ext.Find("Parqueo_Motos")!=null,"Plaza y parqueos independientes.",raiz);
            if(ext!=null)
            {
                v(ext.Find("Plaza/PavimentoPlaza")?.position.x< -p.W/2 && ext.Find("Parqueo_Autos/PavimentoAutos")?.position.x>p.W/2 && ext.Find("Parqueo_Motos/PavimentoMotos")?.position.x>p.W/2,"Plaza -X, parqueos +X desde entrada.",ext);
                var mastiles=ext.GetComponentsInChildren<Transform>().Where(t=>t.name=="MastilBandera").OrderBy(t=>t.position.x).ToArray();
                v(mastiles.Length==3 && mastiles.All(t=>t.position.z<0) && Mathf.Abs((mastiles[1].position.x-mastiles[0].position.x)-(mastiles[2].position.x-mastiles[1].position.x))<0.001f,"Tres mastiles alineados fuera de fachadas/losas.",ext);
            }
            Physics.SyncTransforms();
            Revisar("Entrada abierta y recorte exclusivo P1",()=>EntradaTerraza(raiz,p,v));
            Revisar("Sanitarios y reticula estructural",()=>Sanitarios(edif,p,v));
            etapa="Distribucion y referencias";
            foreach(var col in edif.GetComponentsInChildren<Collider>())
            {
                var bounds=col.bounds;
                v(bounds.min.x>=-p.W/2-0.001f && bounds.max.x<=p.W/2+0.001f && bounds.min.z>=-0.001f && bounds.max.z<=p.L+0.001f,
                    "Collider del edificio dentro del rectangulo, sin anexos: "+Datos(col),col);
            }
            Revisar("Interpenetraciones y duplicados",()=>Colisiones(raiz,v));
            Revisar("Puertas y barridos",()=>Puertas(raiz,v));
            Revisar("Circulacion y apoyos",()=>Rutas(raiz,p,v,informe));
            Revisar("Mamparas estados A-D",()=>Mamparas(raiz,p,v));
            if(informe!=null) Exportar(raiz,informe);
            Debug.Log($"FICCT definitiva: {pruebas-errores}/{pruebas} verificaciones, {errores} errores. No sustituye recorrido real/Undo/NavMesh.",raiz);
            return errores==0;
            }
            catch(Exception e) { v(false,"Excepcion de validacion: "+e,raiz); return false; }
            finally
            {
                // No contiene referencias a objetos destruidos por Undo. Se
                // escribe ANTES de volver al llamador, incluso ante excepcion.
                registro.pruebas=pruebas; registro.errores=errores;
                if(informe!=null)
                {
                    string dir=Path.GetDirectoryName(informe);
                    File.WriteAllText(Path.Combine(dir,"InformeValidacion.json"),JsonUtility.ToJson(registro,true));
                    var texto=new StringBuilder($"Pruebas: {pruebas}; incidencias: {errores}\n");
                    for(int i=0;i<registro.incidencias.Count;i++)
                    { var e=registro.incidencias[i]; texto.AppendLine($"\n#{i+1} [{e.etapa}] {e.objeto}\n{e.mensaje}"); }
                    File.WriteAllText(Path.Combine(dir,"InformeValidacion.txt"),texto.ToString());
                }
            }
        }

        static void EntradaTerraza(Transform raiz,FICCTPlanoDefinitivo p,Action<bool,string,Object> v)
        {
            var edificio=raiz.Find("Edificio"); var pb=edificio.Find("PlantaBaja"); var p1=edificio.Find("Piso_1");
            var muros=pb.Find("ParedesCompartidas").GetComponentsInChildren<Collider>();
            v(!muros.Any(c=>(Mathf.Abs(c.bounds.center.z-p.G/2)<0.001f && c.bounds.size.x>8) ||
                (Mathf.Abs(c.bounds.center.x+p.Exterior)<0.001f && c.bounds.max.z<=p.FrenteTerraza+0.001f && c.bounds.min.z<0.01f)),
                "Tres paredes sobrantes y sus colliders ausentes, sin reemplazos.",pb);
            var fisica=raiz.gameObject.scene.GetPhysicsScene();
            foreach(float x in new[]{-7.65f,7.2f})
                v(!fisica.Raycast(new Vector3(x,1.3f,-1),Vector3.forward,out _,2,~0,QueryTriggerInteraction.Ignore),"Vista abierta desde exterior hacia bancos PB en X="+x,pb);
            v(!fisica.Raycast(new Vector3(-p.W/2-1,1.3f,p.InicioDocentesPB/2),Vector3.right,out _,2,~0,QueryTriggerInteraction.Ignore),"Lateral del banco exterior Docentes sin collider invisible.",pb);
            var terraza=p1.Find("TerrazaFrontal"); var ambiente=terraza.GetComponent<FICCTAmbienteDefinitivo>();
            v(Mathf.Abs(ambiente.planta.yMin-p.FrenteTerraza)<0.001f,"Frente terraza alineado al plano frontal de Docentes.",terraza);
            foreach(var c in p1.Find("Estructura").GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Losa" && c.bounds.min.z<p.F))
                v(Mathf.Abs(c.bounds.min.z-p.FrenteTerraza)<0.001f,"Losa/ceramica P1 recortada, sin collider en voladizo anterior.",c);
            foreach(var c in pb.Find("Estructura").GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Techo" && c.bounds.min.z<p.F))
                v(Mathf.Abs(c.bounds.min.z-p.FrenteTerraza)<0.001f,"Intrados de la losa recortado, sin lamina flotante.",c);
            var cubierto=p1.Find("Estructura").GetComponentsInChildren<BoxCollider>().Single(c=>c.name=="Techo" && c.bounds.max.z<=p.F+0.001f);
            v(cubierto.bounds.min.z<0.001f && Mathf.Abs(cubierto.bounds.max.z-p.F)<0.001f,"Cubierta superior conservada completa.",cubierto);
            foreach(var render in terraza.GetComponentsInChildren<Renderer>())
                v(render.bounds.min.z>=p.FrenteTerraza-0.001f,"Sin resto visual fuera del nuevo frente: "+Ruta(render.transform),render);
            foreach(var col in terraza.GetComponentsInChildren<Collider>())
                v(col.bounds.min.z>=p.FrenteTerraza-0.001f,"Sin resto de collider fuera de terraza: "+Datos(col),col);
            foreach(var m in p.mobiliarioCroquis.Where(m=>m.nivel==1 && m.ambiente=="TerrazaFrontal" && m.tipo!=MuebleCroquis.Pizarra))
            {
                var t=terraza.Find(m.id);
                v(t!=null && fisica.Raycast(new Vector3(m.posicion.x,p.S+0.01f,m.posicion.z),Vector3.down,out var hit,0.08f,~0,QueryTriggerInteraction.Ignore) && hit.collider.name=="Losa",
                    "Banco/mesa apoyado sobre losa real, no flotante: "+m.id,t);
            }
        }

        internal static void ReferenciasJugador(Transform raiz,Action<bool,string,Object> v)
        {
            foreach(var jugador in raiz.GetComponentsInChildren<ControladorPrimeraPersona>(true))
            {
                var so=new SerializedObject(jugador);
                foreach(string campo in new[]{"camara","accionMover","accionMirar","accionCorrer"})
                    v(so.FindProperty(campo)?.objectReferenceValue!=null,"Referencia conservada del controlador: "+campo,jugador);
                var salud=jugador.GetComponent<SaludJugador>();
                v(salud!=null && jugador.GetComponent<LimiteEscenario>()!=null && jugador.GetComponent<CharacterController>()!=null,"Salud, limite y CharacterController originales.",jugador);
                if(salud!=null)
                    foreach(string campo in new[]{"controlador","barraVida","pantallaRoja","llamasEnVista","sonidoQuemadura","mensajeFinal"})
                        v(new SerializedObject(salud).FindProperty(campo)?.objectReferenceValue!=null,"Referencia de salud/HUD: "+campo,salud);
            }
        }
        static Transform Ensamble(Collider col)
        {
            // Solo juntas internas de UN mueble/UNA hoja. Nunca omitir toda
            // una habitacion, un muro, el auditorio ni cualquier collider vecino.
            Transform root=null;
            foreach(var d in col.GetComponentsInParent<FICCTPiezaDefinitiva>())
                if(d.clase==K.Mueble || d.clase==K.Puerta) root=d.transform;
            return root;
        }
        static void Sanitarios(Transform edificio,FICCTPlanoDefinitivo p,Action<bool,string,Object> v)
        {
            var piezas=edificio.GetComponentsInChildren<FICCTPiezaDefinitiva>();
            for(int n=0;n<5;n++)
            {
                var columnas=piezas.Where(q=>q.nivel==n && q.name=="ColumnaModularAlineada").Select(q=>q.GetComponent<BoxCollider>()).ToArray();
                var esperadas=p.ColumnasModulares().ToArray();
                v(columnas.Length==esperadas.Length && columnas.All(c=>c!=null && c.enabled && !c.isTrigger),"P"+n+": reticula completa con colliders activos.",edificio);
                foreach(var posicion in esperadas)
                    v(columnas.Count(c=>c!=null && Vector3.Distance(c.transform.position,posicion+Vector3.up*(n*p.S))<0.001f)==1,
                        "P"+n+": columna estructural conservada en "+posicion.ToString("F4"),edificio);
                foreach(var r in p.ambientes.Where(r=>r.nivel==n && r.uso==UsoDefinitivo.Bano))
                {
                    var ambiente=edificio.GetComponentsInChildren<FICCTAmbienteDefinitivo>().Single(a=>a.nivel==n && a.identificador==r.id);
                    var lavabos=ambiente.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Lavamanos").OrderBy(c=>c.transform.position.z).ToArray();
                    var espejos=ambiente.GetComponentsInChildren<Transform>().Where(t=>t.name=="Espejo").OrderBy(t=>t.position.z).ToArray();
                    var posiciones=p.Lavamanos(r).ToArray();
                    v(lavabos.Length==posiciones.Length && espejos.Length==posiciones.Length,"P"+n+" "+r.id+": lavamanos y espejos completos.",ambiente);
                    v(ambiente.GetComponentsInChildren<BoxCollider>().Count(c=>c.name=="InodoroAproximado" && c.enabled && !c.isTrigger)==3,
                        "Tres inodoros conservados: "+r.id,ambiente);
                    for(int i=0;i<lavabos.Length;i++)
                    {
                        var lavabo=lavabos[i]; var b=lavabo.bounds;
                        v(i<posiciones.Length && Vector3.Distance(lavabo.transform.position,posiciones[i]+Vector3.up*(n*p.S))<0.001f &&
                            Vector3.Distance(b.size,FICCTPlanoDefinitivo.TamanoLavamanos)<0.001f && lavabo.enabled && !lavabo.isTrigger,
                            "Sanitario real coincide con colocacion y dimensiones: "+Datos(lavabo),lavabo);
                        v(i<espejos.Length && Mathf.Abs(espejos[i].position.z-lavabo.transform.position.z)<0.001f,
                            "Espejo alineado al lavamanos, no a su antigua posicion.",lavabo);
                        v(b.min.x>=r.rect.xMin+p.G/2 && b.max.x<=r.rect.xMax-p.G/2 && b.min.z>=r.rect.yMin+p.G/2 && b.max.z<=r.rect.yMax-p.G/2,
                            "Sanitario dentro del bano, sin desplazar tabiques/accesos.",lavabo);
                        foreach(var columna in columnas.Where(c=>c!=null))
                        {
                            var c=columna.bounds;
                            float gap=Mathf.Max(Mathf.Max(c.min.x-b.max.x,b.min.x-c.max.x),Mathf.Max(c.min.z-b.max.z,b.min.z-c.max.z));
                            v(gap+0.0001f>=FICCTPlanoDefinitivo.HolguraSanitaria,"Separacion constructiva de 5 cm sanitario/columna: "+Datos(lavabo)+" / "+Datos(columna),lavabo);
                        }
                    }
                }
            }
        }
        // Consultar la escena fisica REAL de la raiz, no siempre la global.
        // Si se llena el buffer se repite con mas espacio: nunca truncar contactos.
        static Collider[] Caja(Transform raiz,Vector3 centro,Vector3 mitad)
        {
            var fisica=raiz.gameObject.scene.GetPhysicsScene();
            var buffer=new Collider[32];
            while(true)
            {
                int n=fisica.OverlapBox(centro,mitad,buffer,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
                if(n<buffer.Length) { Array.Resize(ref buffer,n); return buffer; }
                Array.Resize(ref buffer,checked(buffer.Length*2));
            }
        }
        static Collider[] Capsula(Transform raiz,Vector3 a,Vector3 b,float radio)
        {
            var fisica=raiz.gameObject.scene.GetPhysicsScene();
            var buffer=new Collider[32];
            while(true)
            {
                int n=fisica.OverlapCapsule(a,b,radio,buffer,~0,QueryTriggerInteraction.Ignore);
                if(n<buffer.Length) { Array.Resize(ref buffer,n); return buffer; }
                Array.Resize(ref buffer,checked(buffer.Length*2));
            }
        }
        static void Colisiones(Transform raiz,Action<bool,string,Object> v)
        {
            var cols=raiz.GetComponentsInChildren<Collider>().Where(c=>c.enabled && !c.isTrigger && c.GetComponentInParent<ControladorPrimeraPersona>()==null).ToArray();
            foreach(var conjunto in cols.OfType<BoxCollider>().GroupBy(c=>c.transform))
            {
                var cajas=conjunto.ToArray();
                for(int a=0;a<cajas.Length;a++) for(int b=a+1;b<cajas.Length;b++)
                    v(Vector3.Distance(cajas[a].center,cajas[b].center)>0.00001f || Vector3.Distance(cajas[a].size,cajas[b].size)>0.00001f,
                        "BoxCollider duplicado incluso dentro de un mueble/hoja: "+Datos(cajas[a]),cajas[a]);
            }
            var indices=cols.Select((c,i)=>new{c,i}).ToDictionary(t=>t.c,t=>t.i);
            for(int i=0;i<cols.Length;i++)
            {
                var a=cols[i]; var bounds=a.bounds; var owner=Ensamble(a);
                foreach(var b in Caja(raiz,bounds.center,bounds.extents+Vector3.one*0.001f))
                {
                    if(b==a || b.GetComponentInParent<ControladorPrimeraPersona>()!=null || (indices.TryGetValue(b,out int j) && j<i)) continue;
                    if(owner!=null && owner==Ensamble(b)) continue;
                    if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float profundidad) && profundidad>0.001f)
                        v(false,"Interpenetracion real (sin excepciones generales de muros/losas):\nA: "+Datos(a)+"\nB: "+Datos(b)+$"\nProfundidad={profundidad:F6} m; corregir geometria del generador.",a);
                }
            }
        }

        internal static void Paso(Transform raiz,CapsuleCollider sonda,Vector3 pie,string zona,Action<bool,string,Object> v,bool apoyo=true)
        {
            Physics.SyncTransforms();
            if(apoyo)
            {
                bool suelo=raiz.gameObject.scene.GetPhysicsScene().Raycast(pie+Vector3.up*0.3f,Vector3.down,out var hit,0.65f,~0,QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(raiz) && Mathf.Abs(hit.point.y-pie.y)<0.08f;
                v(suelo,zona+": apoyo, pie="+pie.ToString("F4")+"; impacto="+(hit.collider!=null?Datos(hit.collider):"ninguno"),raiz);
            }
            var centro=pie+Vector3.up*(0.05f+sonda.height/2);
            var extremo=Vector3.up*(sonda.height/2-sonda.radius);
            foreach(var col in Capsula(raiz,centro-extremo,centro+extremo,sonda.radius))
                if(col.GetComponentInParent<ControladorPrimeraPersona>()==null && Physics.ComputePenetration(sonda,centro,Quaternion.identity,col,col.transform.position,col.transform.rotation,out _,out float d) && d>0.001f)
                    v(false,zona+": paso obstruido, pie="+pie.ToString("F4")+"; "+Datos(col)+$"; profundidad={d:F6} m.",col);
        }
        static void Ruta(Transform raiz,CapsuleCollider sonda,Action<bool,string,Object> v,string zona,params Vector3[] puntos)
        {
            for(int j=0;j<puntos.Length-1;j++)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(puntos[j],puntos[j+1])/0.3f));
                for(int i=0;i<=n;i++) Paso(raiz,sonda,Vector3.Lerp(puntos[j],puntos[j+1],(float)i/n),zona,v);
            }
        }
        [Serializable] sealed class Muestra { public string zona; public Vector3 pie; public float radio,altura; }
        [Serializable] sealed class Recorridos { public List<Muestra> muestras=new List<Muestra>(); }
        static void Rutas(Transform raiz,FICCTPlanoDefinitivo p,Action<bool,string,Object> v,string informe)
        {
            var tmp=new GameObject("SondaDefinitiva") { hideFlags=HideFlags.HideAndDontSave }; tmp.transform.position=Vector3.down*10000;
            var sonda=tmp.AddComponent<CapsuleCollider>();
            var jugador=raiz.GetComponentInChildren<CharacterController>();
            sonda.radius=Mathf.Max(0.33f,jugador!=null?jugador.radius:0.33f);
            sonda.height=Mathf.Max(2*sonda.radius,jugador!=null?jugador.height:1.8f);
            var recorridos=new Recorridos();
            void Recorrer(string zona,params Vector3[] puntos)
            {
                for(int j=0;j<puntos.Length-1;j++)
                {
                    int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(puntos[j],puntos[j+1])/0.3f));
                    for(int i=0;i<=n;i++)
                    {
                        var pie=Vector3.Lerp(puntos[j],puntos[j+1],(float)i/n);
                        recorridos.muestras.Add(new Muestra { zona=zona,pie=pie,radio=sonda.radius,altura=sonda.height });
                        Paso(raiz,sonda,pie,zona,v);
                    }
                }
            }
            try
            {
                for(int n=1;n<=4;n++)
                {
                    float y=n*p.S;
                    float par=-(p.Pasillo/2+0.08f)/2;
                    float pasoPosterior=n<=2?-(p.Interior+0.7f)/2:-p.Pasillo/4;
                    Recorrer("P"+n+" hall -> corredor",new Vector3(0,y,p.CentroHall),new Vector3(par,y,p.A-2),new Vector3(par,y,p.A+2),
                        new Vector3(0,y,p.A+3),new Vector3(0,y,p.B+1.3f),new Vector3(pasoPosterior,y,p.B+1.3f),new Vector3(pasoPosterior,y,p.L-0.8f));
                    foreach(var r in p.ambientes.Where(r=>r.nivel==n && (r.uso==UsoDefinitivo.Aula || r.uso==UsoDefinitivo.Laboratorio || r.uso==UsoDefinitivo.Oficina || r.uso==UsoDefinitivo.Bano || r.uso==UsoDefinitivo.Auditorio || r.uso==UsoDefinitivo.Terraza)))
                    {
                        var a=p.aberturas.First(h=>h.nivel==n && h.ambiente==r.id && !h.ventana);
                        var centro=p.Posicion(r,a)+Vector3.up*y;
                        if(a.cuatroHojas)
                            centro+=Quaternion.Euler(0,p.GiroAcceso(a.lado),0)*Vector3.left*(0.14f+p.c.anchoHojaMampara);
                        Vector3 dentro=Quaternion.Euler(0,p.GiroAcceso(a.lado),0)*Vector3.forward;
                        Recorrer("P"+n+" acceso "+r.id,centro-dentro*0.55f,centro+dentro*0.65f);
                        if(r.uso==UsoDefinitivo.Aula || r.uso==UsoDefinitivo.Laboratorio)
                        {
                            var m=Matrix4x4.TRS(new Vector3(r.Centro.x,y,r.Centro.y),Quaternion.Euler(0,r.giroInterior,0),Vector3.one);
                            var inicio=m.inverse.MultiplyPoint3x4(centro+dentro*0.65f);
                            float atras=-(r.rect.height-p.G)/2+0.4f;
                            Recorrer("P"+n+" circulacion posterior "+r.id,centro+dentro*0.65f,m.MultiplyPoint3x4(new Vector3(inicio.x,0,atras)),m.MultiplyPoint3x4(new Vector3(0,0,atras)),m.MultiplyPoint3x4(new Vector3(0,0,3.7f)));
                            for(int fila=0;fila<4;fila++)
                            {
                                float z=3.2f-fila*1.9f-1.255f;
                                // Pasar por delante de la cara INTERIOR de los
                                // pilares, no por dentro del pilar junto a ventana.
                                float lateral=(r.rect.width-p.G)/2-0.9f;
                                Recorrer("P"+n+" entre filas "+r.id,m.MultiplyPoint3x4(new Vector3(-lateral,0,z)),m.MultiplyPoint3x4(new Vector3(lateral,0,z)));
                            }
                        }
                    }
                }
                for(int n=0;n<4;n++)
                {
                    float y=n*p.S,mid=y+p.S/2,x=p.FinEscalera-0.9f;
                    Recorrer("Escalera "+n+" a "+(n+1),new Vector3(-3.2f,y,p.ZSubida),new Vector3(p.InicioEscalera,y,p.ZSubida),new Vector3(p.FinEscalera,mid,p.ZSubida),new Vector3(x,mid,p.ZSubida),new Vector3(x,mid,p.ZRetorno),new Vector3(p.FinEscalera,mid,p.ZRetorno),new Vector3(p.InicioEscalera,y+p.S,p.ZRetorno),new Vector3(-3.2f,y+p.S,p.ZRetorno));
                }
                Recorrer("Entrada principal",new Vector3(0,-0.35f,-6),new Vector3(0,-0.35f,-5),Vector3.zero,new Vector3(0,0,p.CentroHall));
                float galeria=p.Exterior-2,trasera=p.L-5;
                Recorrer("Galeria PB / salida plaza",new Vector3(0,0,p.A-1),new Vector3(galeria,0,p.A-1),new Vector3(galeria,0,p.L-6),new Vector3(-7,0,p.L-6),new Vector3(-7,0,trasera),new Vector3(-p.W/2,0,trasera),new Vector3(-p.W/2-5,-0.35f,trasera));
                foreach(var hueco in p.aberturas.Where(h=>h.nivel==0 && !h.ventana && !h.cerrada))
                {
                    var r=p.Ambiente(hueco.ambiente,0); var centro=p.Posicion(r,hueco);
                    var direccion=Quaternion.Euler(0,p.GiroAcceso(hueco.lado),0)*Vector3.forward;
                    Recorrer("PB acceso "+r.id,centro-direccion*0.55f,centro+direccion*0.65f);
                }
                var banoPB=p.Ambiente("BanosDocentes",0);
                Recorrer("PB pasillo central a banos docentes",new Vector3(galeria,0,p.L-6),new Vector3(0.4f,0,p.L-6),
                    new Vector3(0.4f,0,banoPB.Centro.y),new Vector3(1.5f,0,banoPB.Centro.y));
                var salon=raiz.Find("Edificio").GetComponentsInChildren<FICCTAuditorio>().FirstOrDefault();
                if(salon==null) { v(false,"Falta distribucion de salon auditorio para comprobar recorridos.",raiz); return; }
                float yy=4*p.S,w=salon.ancho,l=salon.fondo,back=salon.primeraFila-(salon.filas-1)*salon.pasoFilas-1.1f;
                Func<float,float,Vector3> pos=(x,z)=>salon.transform.TransformPoint(new Vector3(x,0,z));
                // Primero atravesar COMPLETAMENTE las hojas abiertas; luego
                // girar. En el frente dejar libre la cara interior de columnas.
                float pasoAcceso=0.14f+p.c.anchoHojaMampara;
                Recorrer("Auditorio perimetro norte",new Vector3(0,yy,p.F+2),new Vector3(pasoAcceso,yy,p.F+1),
                    new Vector3(pasoAcceso,yy,p.F-0.8f),pos(-w/2+2.1f,0),pos(-w/2+2.1f,back),pos(w/2-1.0f,back),pos(w/2-1.0f,salon.primeraFila+1.1f));
                // Navegacion entre todas las filas, no solo un muestreo central.
                for(int f=0;f<salon.filas-1;f++) Recorrer("Auditorio entre filas "+f,pos(-3.8f,salon.primeraFila-(f+0.5f)*salon.pasoFilas+0.105f),pos(3.8f,salon.primeraFila-(f+0.5f)*salon.pasoFilas+0.105f));
            }
            finally
            {
                if(informe!=null) File.WriteAllText(Path.Combine(Path.GetDirectoryName(informe),"MuestrasCirculacion.json"),JsonUtility.ToJson(recorridos,true));
                Object.DestroyImmediate(tmp); Physics.SyncTransforms();
            }
        }

        static void Mamparas(Transform raiz,FICCTPlanoDefinitivo p,Action<bool,string,Object> v)
        {
            var tmp=new GameObject("SondaEstadosMampara") { hideFlags=HideFlags.HideAndDontSave };
            tmp.transform.position=Vector3.down*10000;
            var sonda=tmp.AddComponent<CapsuleCollider>(); sonda.radius=0.33f; sonda.height=1.8f;
            try
            {
            foreach(var m in raiz.GetComponentsInChildren<FICCTMampara>())
            {
                var antes=m.apertura;
                try
                {
                    foreach(AperturaMampara estado in Enum.GetValues(typeof(AperturaMampara)))
                    {
                        m.apertura=estado; m.AplicarApertura(); Physics.SyncTransforms();
                        foreach(var hoja in m.pivotes)
                            foreach(var col in hoja.GetComponentsInChildren<Collider>())
                                foreach(var otro in Caja(raiz,col.bounds.center,col.bounds.extents+Vector3.one*0.001f))
                                    if(!otro.transform.IsChildOf(hoja) && otro.GetComponentInParent<ControladorPrimeraPersona>()==null && Physics.ComputePenetration(col,col.transform.position,col.transform.rotation,otro,otro.transform.position,otro.transform.rotation,out _,out float d) && d>0.001f)
                                        v(false,"Mampara "+estado+": "+Datos(col)+" / "+Datos(otro)+$"; penetracion={d:F6} m.",m);
                        for(int par=0;par<2;par++)
                        {
                            float x=(m.pivotes[2*par].localPosition.x+m.pivotes[2*par+1].localPosition.x)/2;
                            // Holgura de dos hojas con espesor y angulo real.
                            float libre=2*m.anchoHoja-2*m.anchoHoja*Mathf.Cos(m.anguloApertura*Mathf.Deg2Rad)-0.18f;
                            if(m.ParAbierto(par))
                            {
                                v(libre>=1.3f,"Mampara "+estado+": ancho conservador >=1.3 m por par abierto.",m);
                                Ruta(raiz,sonda,v,"Mampara "+estado+" par "+par,m.transform.TransformPoint(new Vector3(x,0,-0.8f)),m.transform.TransformPoint(new Vector3(x,0,0.8f)));
                            }
                            else
                            {
                                var centro=m.transform.TransformPoint(new Vector3(x,0.95f,0));
                                bool bloqueado=Capsula(raiz,centro-Vector3.up*0.57f,centro+Vector3.up*0.57f,0.33f)
                                    .Any(c=>c.transform.IsChildOf(m.pivotes[2*par]) || c.transform.IsChildOf(m.pivotes[2*par+1]));
                                v(bloqueado,"Mampara "+estado+": par "+par+" cerrado debe bloquear fisicamente.",m);
                            }
                        }
                    }
                }
                finally { m.apertura=antes; m.AplicarApertura(); Physics.SyncTransforms(); }
            }
            }
            finally { Object.DestroyImmediate(tmp); Physics.SyncTransforms(); }
        }

        static void Puertas(Transform raiz,Action<bool,string,Object> v)
        {
            foreach(var puerta in raiz.GetComponentsInChildren<FICCTPuertaInteractiva>())
            {
                bool antes=puerta.abierta;
                try
                {
                    float[] angulosAntes=puerta.angulos.ToArray();
                    foreach(float fraccion in puerta.bloqueada?new[]{0f}:new[]{0f,1f/6,2f/6,3f/6,4f/6,5f/6,1f})
                    {
                        for(int i=0;i<puerta.hojas.Length;i++)
                            puerta.hojas[i].localRotation=Quaternion.Euler(0,angulosAntes[i]*fraccion,0);
                        Physics.SyncTransforms();
                        foreach(var hoja in puerta.hojas)
                            foreach(var a in hoja.GetComponentsInChildren<Collider>())
                                foreach(var b in Caja(raiz,a.bounds.center,a.bounds.extents+Vector3.one*0.001f))
                                {
                                    var owner=Ensamble(a);
                                    if(a==b || b.GetComponentInParent<ControladorPrimeraPersona>()!=null || (owner!=null && owner==Ensamble(b))) continue;
                                    if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float d) && d>0.001f)
                                        v(false,"Puerta fraccion="+fraccion.ToString("F4")+": "+Datos(a)+" / "+Datos(b)+$"; penetracion={d:F6} m.",a);
                                }
                    }
                }
                finally { puerta.abierta=antes; puerta.Aplicar(); Physics.SyncTransforms(); }
            }
        }

        [Serializable] sealed class Inventario { public string nota="Colliders reales del Editor; las mallas no se convierten en cajas para declarar PhysX correcto."; public List<Pieza> piezas=new List<Pieza>(); }
        [Serializable] sealed class Pieza
        {
            public string ruta,rutaUnica,tipo,clase,malla,ensamble;
            public string id; public Vector3 centro,tamano,escala,tamanoLocal,centroLocal,posicion;
            public Quaternion rotacion; public bool convexa,trigger,habilitado;
            public Vector3[] vertices; public int[] triangulos;
            public float radio,altura; public int direccion;
        }
        static string RutaUnica(Transform t)
        {
            string ruta="";
            while(t!=null) { ruta="/"+t.name+"["+t.GetSiblingIndex()+"]"+ruta; t=t.parent; }
            return ruta;
        }
        internal static void Exportar(Transform raiz,string ruta)
        {
            var datos=new Inventario();
            foreach(var c in raiz.GetComponentsInChildren<Collider>())
            {
                var box=c as BoxCollider; var mesh=c as MeshCollider; var capsula=c as CapsuleCollider; var controlador=c as CharacterController;
                var ensamble=Ensamble(c);
                datos.piezas.Add(new Pieza { ruta=Ruta(c.transform),rutaUnica=RutaUnica(c.transform),id=c.GetEntityId().ToString(),tipo=c.GetType().Name,clase=c.GetComponentInParent<FICCTPiezaDefinitiva>()?.clase.ToString(),
                    centro=c.bounds.center,tamano=c.bounds.size,escala=c.transform.lossyScale,rotacion=c.transform.rotation,
                    posicion=c.transform.position,ensamble=ensamble!=null?RutaUnica(ensamble):null,trigger=c.isTrigger,habilitado=c.enabled,
                    tamanoLocal=box!=null?box.size:Vector3.zero,centroLocal=box!=null?box.center:capsula!=null?capsula.center:controlador!=null?controlador.center:Vector3.zero,
                    radio=capsula!=null?capsula.radius:controlador!=null?controlador.radius:0,altura=capsula!=null?capsula.height:controlador!=null?controlador.height:0,direccion=capsula!=null?capsula.direction:1,
                    convexa=mesh!=null && mesh.convex,malla=mesh!=null?AssetDatabase.GetAssetPath(mesh.sharedMesh):null,
                    vertices=mesh!=null && mesh.sharedMesh!=null?mesh.sharedMesh.vertices:null,
                    triangulos=mesh!=null && mesh.sharedMesh!=null?mesh.sharedMesh.triangles:null });
            }
            File.WriteAllText(ruta,JsonUtility.ToJson(datos,true));
        }
    }
}
