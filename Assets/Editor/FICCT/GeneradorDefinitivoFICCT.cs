using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static FICCT.Editor.FICCTObjetos;
using K = FICCT.ClasePiezaDefinitiva;

namespace FICCT.Editor
{
    internal sealed class GeneradorDefinitivoFICCT
    {
        readonly FICCTPlanoDefinitivo p;
        readonly Dictionary<int, Transform> niveles = new Dictionary<int, Transform>();
        readonly Dictionary<string, Transform> habitaciones = new Dictionary<string, Transform>();
        readonly Material piso, pared, corcho;
        public GeneradorDefinitivoFICCT(FICCTPlanoDefinitivo plano)
        {
            p = plano;
            piso = MaterialPropio("DefinitivoCeramica", new Color(0.78f, 0.79f, 0.79f), 0.32f);
            pared = MaterialPropio("DefinitivoPared", new Color(0.93f, 0.93f, 0.9f), 0.16f);
            corcho = MaterialPropio("DefinitivoCorcho", new Color(0.53f, 0.34f, 0.16f), 0.1f);
        }

        Material MaterialPropio(string nombre, Color color, float brillo)
        {
            string ruta = Carpeta + "/Materiales/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m != null) return m;
            m = new Material(M["Pared"]) { name = nombre };
            m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", brillo);
            if (nombre == "DefinitivoCeramica")
            {
                string textura = Carpeta + "/Texturas/JuntasFinasDefinitivas.asset";
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(textura);
                if (t == null)
                {
                    t = new Texture2D(128, 128, TextureFormat.RGB24, true) { name = "JuntasFinasDefinitivas", wrapMode = TextureWrapMode.Repeat };
                    var colores = new Color[128 * 128];
                    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                    { float v = x % 32 == 0 || y % 32 == 0 ? 0.89f : 0.98f; colores[y * 128 + x] = new Color(v, v, v); }
                    t.SetPixels(colores); t.Apply(); AssetDatabase.CreateAsset(t, textura);
                }
                m.SetTexture("_BaseMap", t);
            }
            AssetDatabase.CreateAsset(m, ruta); return m;
        }

        static string Key(int n, string id) => n + "/" + id;
        internal static FICCTPiezaDefinitiva Tag(Transform t, K clase, string conjunto, int nivel)
        {
            var d = t.GetComponent<FICCTPiezaDefinitiva>();
            if(d==null) d=t.gameObject.AddComponent<FICCTPiezaDefinitiva>();
            d.clase = clase; d.conjunto = conjunto; d.nivel = nivel; return d;
        }
        Transform Box(string nombre, Transform padre, Vector3 centro, Vector3 tamano, Material m, K clase, int n, string conjunto = null, bool collider = true)
        {
            if (tamano.x <= 0 || tamano.y <= 0 || tamano.z <= 0) throw new InvalidOperationException("Caja degenerada: " + nombre);
            var t = Caja(nombre, padre, centro, tamano, m, collider).transform;
            if (collider) Tag(t, clase, conjunto ?? nombre, n);
            return t;
        }
        Transform Modelo(string prefab, Transform padre, Vector3 posicion, string nombre, int n, float giro = 0)
        {
            var t = Instancia(GeneradorMobiliario.Prefab(prefab), padre, posicion, nombre, giro);
            Tag(t, K.Mueble, nombre, n); return t;
        }

        public Transform Crear(Transform candidato)
        {
            var edificio = Grupo("Edificio", candidato);
            edificio.gameObject.AddComponent<FICCTEdificioDefinitivo>().configuracion = C;
            for (int n = 0; n < 5; n++)
            {
                var nivel = Grupo(n == 0 ? "PlantaBaja" : "Piso_" + n, edificio, Vector3.up * (n * p.S));
                niveles[n] = nivel; Marca(nivel, TipoElementoFICCT.Nivel, n);
                Losas(nivel, n); Habitaciones(nivel, n); Muros(nivel, n); Accesos(nivel, n); Hall(nivel, n);
                if (n >= 2) Mampara(nivel, n, p.A, "MamparaAcademica", true);
                if (n == 2 || n == 3) Mampara(nivel,n,p.F,"AccesoOficinasFrontales",false,180);
                if (n == 0) DetallesPB(nivel);
                MobiliarioSegunCroquis(nivel,n);
                DecoracionPasillos(nivel, n);
            }
            var cubierta = Grupo("Cubierta", edificio);
            Box("CubiertaRectangular", cubierta, new Vector3(0, 4 * p.S + p.H + 0.25f, p.L / 2), new Vector3(p.W, 0.2f, p.L), pared, K.Techo, 5);
            Escaleras(edificio); Exteriores(candidato);
            return edificio;
        }

        void Losa(Transform t, int n, float x0, float x1, float z0, float z1)
        {
            Box("Losa", t, new Vector3((x0 + x1) / 2, -0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), piso, K.Suelo, n);
            // Techo del nivel inferior exactamente bajo el mismo hueco.
        }
        void Losas(Transform nivel, int n)
        {
            var t = Grupo("Estructura", nivel);
            if (n == 0) Losa(t, n, -p.W / 2, p.W / 2, 0, p.L);
            else
            {
                Losa(t, n, -p.W / 2, p.W / 2, n==1?p.FrenteTerraza:0, p.F);
                Losa(t, n, p.InicioEscalera, p.W / 2, p.F, p.A);
                Losa(t, n, -p.W / 2, p.InicioEscalera, p.F, p.F + 1.2f);
                Losa(t, n, -p.W / 2, p.InicioEscalera, p.A - 1.7f, p.A);
                Losa(t, n, -p.W / 2, p.W / 2, p.A, p.L);
            }
            foreach (var suelo in t.GetComponentsInChildren<FICCTPiezaDefinitiva>().ToArray())
            {
                var s = suelo.transform;
                // No colocar techo completo sobre el hueco de escalera.
                if (n < 4 && n == 0)
                {
                    // PB tiene suelo continuo, pero techo segmentado igual que P1.
                    continue;
                }
                bool techoFrontalP1=n==1 && Mathf.Abs(s.localPosition.z+s.localScale.z/2-p.F)<0.001f;
                Box("Techo", t, new Vector3(s.localPosition.x, p.H + 0.06f, techoFrontalP1?p.F/2:s.localPosition.z), new Vector3(s.localScale.x, 0.12f, techoFrontalP1?p.F:s.localScale.z), pared, K.Techo, n);
            }
            if (n == 0)
            {
                foreach (var r in new[] { Rect.MinMaxRect(-p.W/2,p.FrenteTerraza,p.W/2,p.F), Rect.MinMaxRect(p.InicioEscalera,p.F,p.W/2,p.A),
                    Rect.MinMaxRect(-p.W/2,p.F,p.InicioEscalera,p.F+1.2f), Rect.MinMaxRect(-p.W/2,p.A-1.7f,p.InicioEscalera,p.A), Rect.MinMaxRect(-p.W/2,p.A,p.W/2,p.L) })
                    Box("Techo", t, new Vector3(r.center.x, p.H + 0.06f, r.center.y), new Vector3(r.width, 0.12f, r.height), pared, K.Techo, n);
            }
        }

        void Habitaciones(Transform nivel, int n)
        {
            foreach (var r in p.ambientes.Where(a => a.nivel == n))
            {
                var t = Grupo(r.id, nivel);
                habitaciones[Key(n, r.id)] = t;
                var d = t.gameObject.AddComponent<FICCTAmbienteDefinitivo>();
                d.identificador = r.id; d.nivel = n; d.numero = r.numero; d.uso = r.uso; d.planta = r.rect; d.giroInterior = r.giroInterior;
                if (r.uso == UsoDefinitivo.Aula || r.uso == UsoDefinitivo.Laboratorio)
                { Marca(t, TipoElementoFICCT.Aula, n, r.numero, r.uso == UsoDefinitivo.Laboratorio); Aula(t, r); }
                else if (r.uso == UsoDefinitivo.Oficina) Oficina(t, r);
                else if (r.uso == UsoDefinitivo.Auditorio) Salon(t, r);
                else if (r.uso == UsoDefinitivo.Terraza) Terraza(t, r);
                else if (r.uso == UsoDefinitivo.Bano) Bano(t, r);
                else if (r.uso == UsoDefinitivo.Cerrado) { /* Deliberadamente sin interior inventado. */ }
                else MobiliarioPB(t, r);
            }
        }

        sealed class Segmento { public bool x; public float fijo, a, b; public string owner; }
        void Muros(Transform nivel, int n)
        {
            var t = Grupo("ParedesCompartidas", nivel);
            var lineas = new List<Segmento>();
            Action<bool,float,float,float,string> add = (x,f,a,b,o) => lineas.Add(new Segmento { x=x, fijo=f, a=a, b=b, owner=o });
            foreach (var r in p.ambientes.Where(a => a.nivel == n))
            {
                if (r.oeste) add(true,r.rect.xMin,r.rect.yMin,r.rect.yMax,r.id);
                if (r.este) add(true,r.rect.xMax,r.rect.yMin,r.rect.yMax,r.id);
                if (r.frente) add(false,r.rect.yMin,r.rect.xMin,r.rect.xMax,r.id);
                if (r.fondo) add(false,r.rect.yMax,r.rect.xMin,r.rect.xMax,r.id);
            }
            add(true,-p.Exterior,p.F,p.A,"EscaleraExterior");
            // Respaldo del bloque central de ascensores; oficinas ocupan sus extremos.
            add(true,p.Exterior,p.CentroHall-2.8f,p.CentroHall+2.8f,"RespaldoAscensores");
            add(true,p.FrenteAscensor,p.CentroHall-2.8f,p.CentroHall+2.8f,"ParedGrisAscensores");
            if(n==0) foreach(float z in new[]{p.CentroHall-2.8f,p.CentroHall+2.8f}) add(false,z,p.FrenteAscensor,p.Exterior,"ParedGrisAscensores");
            if(n>0) add(false,p.L-p.G/2,-p.Interior,p.Interior,"VentanasPosterioresHall");
            if(n==0) add(true,-p.Exterior,p.G/2,p.InicioDocentesPB,"CierreFrontalIzquierdoPB");
            if(n==0)
            {
                add(false,p.G/2,-p.Exterior,-3,"FrenteIzquierdoEntradaPB");
                add(false,p.G/2,3,p.Exterior,"FrenteDerechoEntradaPB");
            }
            if (n == 0) add(true,-p.Exterior,p.A+37,p.A+39,"CierreIzquierdoPB");
            // Cada plano compartido se genera UNA vez, aberturas incluidas.
            foreach (var grupo in lineas.GroupBy(l => (l.x ? "X" : "Z") + l.fijo.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)))
            {
                var s = grupo.First();
                var holes = p.aberturas.Where(a => a.nivel == n).Select(a => new { a, r = p.Ambiente(a.ambiente,n) })
                    .Where(v => v.a.PlanoX == s.x && Mathf.Abs((s.x ? p.Posicion(v.r,v.a).x : p.Posicion(v.r,v.a).z)-s.fijo)<0.001f).Select(v => v.a).ToArray();
                var cortes = grupo.SelectMany(l => new[] {l.a,l.b}).Concat(holes.SelectMany(a => new[] { a.centro-a.ancho/2,a.centro+a.ancho/2 }))
                    .Concat(lineas.Where(l=>l.x!=s.x && s.fijo>=l.a-0.001f && s.fijo<=l.b+0.001f).Select(l=>l.fijo)).Distinct().OrderBy(v => v).ToArray();
                for (int i=0;i<cortes.Length-1;i++)
                {
                    float a=cortes[i], b=cortes[i+1], medio=(a+b)/2;
                    if (b-a<0.001f || !grupo.Any(l => medio>l.a-0.001f && medio<l.b+0.001f)) continue;
                    // Uniones en T/esquina a tope: los planos Z se recortan
                    // contra los X, no se admiten interpenetraciones por rutina.
                    if (!s.x)
                    {
                        if (lineas.Any(l => l.x && Mathf.Abs(l.fijo-a)<0.001f && s.fijo>=l.a-0.001f && s.fijo<=l.b+0.001f)) a+=p.G/2;
                        if (lineas.Any(l => l.x && Mathf.Abs(l.fijo-b)<0.001f && s.fijo>=l.a-0.001f && s.fijo<=l.b+0.001f)) b-=p.G/2;
                        foreach(var perpendicular in lineas.Where(l=>l.x && s.fijo>=l.a-0.001f && s.fijo<=l.b+0.001f && l.fijo>=a-p.G/2 && l.fijo<=b+p.G/2))
                            if(perpendicular.fijo<=medio) a=Mathf.Max(a,perpendicular.fijo+p.G/2); else b=Mathf.Min(b,perpendicular.fijo-p.G/2);
                    }
                    else
                    {
                        if(!grupo.Any(l=>l.a<a-0.001f && l.b>=a) && lineas.Any(l=>!l.x && Mathf.Abs(l.fijo-a)<0.001f && s.fijo>=l.a && s.fijo<=l.b)) a-=p.G/2;
                        if(!grupo.Any(l=>l.b>b+0.001f && l.a<=b) && lineas.Any(l=>!l.x && Mathf.Abs(l.fijo-b)<0.001f && s.fijo>=l.a && s.fijo<=l.b)) b+=p.G/2;
                    }
                    if (b-a<0.001f) continue;
                    // Se conservan los planos de junta para NO cambiar los muros
                    // reales de Docentes. Solo omitir estos tres cerramientos PB.
                    if(n==0 && ((s.x && Mathf.Abs(s.fijo+p.Exterior)<0.001f && b<=p.InicioDocentesPB+0.001f) ||
                        (!s.x && Mathf.Abs(s.fijo-p.G/2)<0.001f && (b<=-3+0.001f || a>=3-0.001f)))) continue;
                    var puerta = holes.FirstOrDefault(h => !h.ventana && medio>h.centro-h.ancho/2 && medio<h.centro+h.ancho/2);
                    var ventana = holes.FirstOrDefault(h => h.ventana && medio>h.centro-h.ancho/2 && medio<h.centro+h.ancho/2);
                    if (puerta != null)
                    {
                        if(puerta.cuatroHojas) continue; // Su propio armazon incluye dintel/paneles superiores.
                        Paño(t,n,s.x,s.fijo,a,b,puerta.superior,p.H,puerta.vidrio?M["VidrioAccesos"]:pared,puerta.vidrio?K.Vidrio:K.Muro,puerta.vidrio?0.025f:0);
                        if (ventana != null && puerta.superior < ventana.superior)
                        {
                            // Frente completamente vidriado de oficina: dintel
                            // superior transparente en lugar de pared opaca.
                            var arriba = t.GetChild(t.childCount-1); arriba.GetComponent<Renderer>().sharedMaterial=M["VidrioAccesos"];
                            arriba.GetComponent<FICCTPiezaDefinitiva>().clase=K.Vidrio;
                        }
                    }
                    else if (ventana != null)
                    {
                        if (ventana.inferior>0) Paño(t,n,s.x,s.fijo,a,b,0,ventana.inferior,pared,K.Muro);
                        if (ventana.superior<p.H) Paño(t,n,s.x,s.fijo,a,b,ventana.superior,p.H,pared,K.Muro);
                        Paño(t,n,s.x,s.fijo,a,b,ventana.inferior,ventana.superior,M["VidrioAccesos"],K.Vidrio,0.025f);
                        // Perfiles visuales sobre las caras del cristal, sin caja
                        // global invisible atravesando el hueco de una puerta.
                        foreach (float y in new[] {ventana.inferior,ventana.superior})
                            Paño(t,n,s.x,s.fijo,a,b,y+0.005f,y+0.035f,M["Metal"],K.Marco,0.06f,false);
                        foreach(float extremo in new[]{a+0.015f,b-0.015f})
                            Box("PerfilVentanaVertical",t,new Vector3(s.x?s.fijo:extremo,(ventana.inferior+ventana.superior)/2,s.x?extremo:s.fijo),
                                new Vector3(s.x?0.06f:0.03f,ventana.superior-ventana.inferior,s.x?0.03f:0.06f),M["Metal"],K.Marco,n,collider:false);
                    }
                    else
                    {
                        bool ascensor=grupo.Any(l=>(l.owner=="ParedGrisAscensores" || l.owner=="RespaldoAscensores") && medio>l.a-0.001f && medio<l.b+0.001f);
                        Paño(t,n,s.x,s.fijo,a,b,0,p.H,ascensor?M["Oscuro"]:pared,ascensor?K.Ascensor:K.Muro);
                    }
                }
            }
        }

        void Paño(Transform t,int n,bool x,float fijo,float a,float b,float bajo,float alto,Material m,K k,float espesor=0,bool collider=true)
        {
            if (alto-bajo<0.001f || b-a<0.001f) return;
            float g=espesor>0?espesor:p.G;
            Box(k.ToString(),t,new Vector3(x?fijo:(a+b)/2,(bajo+alto)/2,x?(a+b)/2:fijo),
                new Vector3(x?g:b-a,alto-bajo,x?b-a:g),m,k,n,collider:collider);
        }

        void Accesos(Transform nivel, int n)
        {
            foreach(var a in p.aberturas.Where(h=>h.nivel==n && !h.ventana))
            {
                var r=p.Ambiente(a.ambiente,n);
                var pos=p.Posicion(r,a);
                // El recinto posterior central de P3/P4 queda junto al bano:
                // plegar su puerta hacia el lado libre, sin mover el hueco.
                bool bisagraDerecha=r.id=="BanoMujeres" && n>=3;
                var acceso=a.cuatroHojas?
                    Mampara(habitaciones[Key(n,r.id)],n,pos.z,"Acceso_"+a.lado,false,p.GiroAcceso(a.lado)):
                    AccesoDoble(habitaciones[Key(n,r.id)],"Acceso_"+a.lado,pos,p.GiroAcceso(a.lado),a.ancho,n,a.vidrio,a.cerrada,a.reja,r.uso==UsoDefinitivo.Cerrado,bisagraDerecha);
                if(r.uso==UsoDefinitivo.Aula || r.uso==UsoDefinitivo.Laboratorio)
                {
                    Marca(acceso,TipoElementoFICCT.PuertaAula,n,r.numero);
                    Letrero((n==4?"LAB ":"AULA ")+r.numero,acceso,new Vector3(0,2.65f,-0.16f),0.9f);
                    Box("Horario",acceso,new Vector3(a.ancho/2+0.2f,1.6f,-0.14f),new Vector3(0.25f,0.65f,0.025f),M["Blanco"],K.Marco,n,collider:false);
                }
                else if(r.uso==UsoDefinitivo.Auditorio) Letrero("SALÓN AUDITORIO",acceso,new Vector3(0,2.65f,-0.14f),2.2f);
                else if(r.uso!=UsoDefinitivo.Cerrado) Letrero(r.id.Replace("_"," "),acceso,new Vector3(0,2.65f,-0.14f),Mathf.Min(2,a.ancho+0.3f));
            }
        }

        Transform AccesoDoble(Transform padre,string nombre,Vector3 posicion,float giro,float ancho,int n,bool vidrio,bool cerrada=false,bool reja=false,bool metal=false,bool bisagraDerecha=false)
        {
            var t=Grupo(nombre,padre,posicion,giro);
            var inter=t.gameObject.AddComponent<FICCTPuertaInteractiva>(); inter.abierta=!cerrada; inter.bloqueada=cerrada;
            int cantidad=ancho>2?2:1;
            // Jamba ocupa 0..0.05 desde el extremo; hoja de 0.06 de
            // espesor necesita >=0.03 al girar. .10 deja .02 de holgura
            // REAL a 90 grados (antes .06 producia penetracion .02).
            const float retiroBisagra=0.10f;
            float w=(ancho-2*retiroBisagra)/cantidad;
            inter.hojas=new Transform[cantidad]; inter.angulos=new float[cantidad];
            // Jambas alojadas en el hueco, nunca dentro de los muros contiguos.
            float altoMarco=nombre=="AccesoOficinasFrontales"?p.H:2.25f;
            foreach(float x in new[]{-ancho/2+0.025f,ancho/2-0.025f})
                Box("Jamba",t,new Vector3(x,altoMarco/2,0),new Vector3(0.05f,altoMarco,0.1f),M["Metal"],K.Marco,n,nombre);
            Box("Travesano",t,new Vector3(0,2.275f,0),new Vector3(ancho-0.1f,0.05f,0.08f),M["Metal"],K.Marco,n,nombre);
            for(int i=0;i<cantidad;i++)
            {
                bool izquierda=vidrio?i==0:!bisagraDerecha;
                float x=izquierda?-ancho/2+retiroBisagra:ancho/2-retiroBisagra;
                var hoja=vidrio?GeneradorMamparas.CrearHoja(t,"HojaVidrio_"+i,new Vector3(x,0.02f,0),w,2.2f,izquierda):HojaMadera(t,x,w,n,metal,izquierda);
                Tag(hoja,K.Puerta,nombre,n); inter.hojas[i]=hoja;
                ObstaculoPuerta(hoja,w,izquierda?1:-1);
                if(vidrio) inter.angulos[i]=izquierda?-90:90;
                else
                {
                    // Madera abierta 180 junto a pared, fuera del aula. Al
                    // cerrarla con E, la hoja ocupa el hueco real de acceso.
                    hoja.localPosition+=Vector3.back*(p.G/2+0.065f); inter.angulos[i]=izquierda?180:-180;
                }
            }
            inter.Aplicar();
            if(vidrio && nombre=="AccesoOficinasFrontales")
                Box("VidrioSuperior",t,new Vector3(0,(2.3f+p.H)/2,0),new Vector3(ancho-0.1f,p.H-2.3f,0.02f),M["VidrioAccesos"],K.Vidrio,n,nombre);
            if(reja)
            {
                var rej=Grupo("RejaExteriorBiblioteca",t,Vector3.back*0.28f);
                for(int i=0;i<2;i++)
                {
                    var hoja=Grupo("HojaReja_"+i,rej,new Vector3(i==0?-ancho/2:ancho/2,0,0));
                    float signo=i==0?1:-1, rw=ancho/2-0.03f;
                    for(int j=0;j<10;j++) Box("LaminaHorizontal",hoja,new Vector3(signo*rw/2,0.12f+j*0.225f,0),new Vector3(rw,0.025f,0.03f),M["Metal"],K.Rejilla,n,collider:false);
                    Box("MarcoReja",hoja,new Vector3(signo*rw/2,1.15f,0),new Vector3(rw,2.3f,0.04f),M["Metal"],K.Rejilla,n,collider:true).GetComponent<Renderer>().enabled=false;
                    hoja.localRotation=Quaternion.Euler(0,i==0?90:-90,0);
                }
            }
            return t;
        }

        Transform HojaMadera(Transform t,float x,float ancho,int n,bool metal,bool izquierda)
        {
            var pivote=Grupo(metal?"HojaPersianaCerrada":"HojaMadera",t,new Vector3(x,0.02f,0));
            float signo=izquierda?1:-1;
            Box("Hoja",pivote,new Vector3(signo*ancho/2,1.1f,0),new Vector3(ancho,2.2f,0.055f),M[metal?"Metal":"Puerta"],K.Puerta,n,"Hoja");
            if(metal) for(int i=0;i<16;i++) Box("Lamina",pivote,new Vector3(signo*ancho/2,0.07f+i*0.135f,-0.03f),new Vector3(ancho-0.05f,0.014f,0.012f),M["Metal"],K.Marco,n,collider:false);
            Box("Tirador",pivote,new Vector3(signo*(ancho-0.12f),1.05f,-0.05f),new Vector3(0.04f,0.23f,0.035f),M["Metal"],K.Marco,n,collider:false);
            foreach(var pieza in pivote.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(pieza.gameObject,0);
            return pivote;
        }
        static void ObstaculoPuerta(Transform hoja,float ancho,float signo)
        {
            var obstaculo=hoja.gameObject.AddComponent<NavMeshObstacle>();
            obstaculo.shape=NavMeshObstacleShape.Box; obstaculo.center=new Vector3(signo*ancho/2,1.12f,-0.025f);
            obstaculo.size=new Vector3(ancho,2.2f,0.18f); obstaculo.carving=true;
        }

        void Aula(Transform t,AmbienteDefinitivo r)
        {
            var interior=Grupo("InteriorOrientado",t,new Vector3(r.Centro.x,0,r.Centro.y),r.giroInterior);
            float largo=r.rect.height-p.G;
            GeneradorMobiliario.Pizarra(interior,new Vector3(0.6f,1.9f,largo/2-0.12f),marcar:true);
            Modelo("MesaUniversitaria",interior,new Vector3(-2.7f,0,largo/2-1.3f),"EscritorioDocente",r.nivel);
            Modelo("SillaUniversitaria",interior,new Vector3(-2.7f,0,largo/2-0.6f),"SillaDocente",r.nivel,180);
            bool pc=r.uso==UsoDefinitivo.Laboratorio;
            for(int b=0;b<2;b++) for(int fila=0;fila<5;fila++)
            {
                float x=b==0?-2.5f:2.5f, z=3.2f-fila*1.9f;
                Modelo("MesaUniversitaria",interior,new Vector3(x,0,z),"Mesa_"+b+"_"+fila,r.nivel);
                for(int silla=0;silla<3;silla++)
                {
                    float sx=x+(silla-1)*0.83f;
                    Modelo("SillaUniversitaria",interior,new Vector3(sx,0,z-0.68f),"Silla_"+b+"_"+fila+"_"+silla,r.nivel);
                    if(pc) PC(interior,new Vector3(sx,0.8f,z),r.nivel,"Equipo_"+b+"_"+fila+"_"+silla);
                }
            }
            if(pc) PC(interior,new Vector3(-2.7f,0.8f,largo/2-1.3f),r.nivel,"EquipoDocente");
            foreach(float x in new[]{-2.5f,2.5f}) foreach(float z in new[]{-2.5f,1.5f}) Fluorescente(interior,new Vector3(x,p.H-0.09f,z),r.nivel);
            Box("SplitBlanco",interior,new Vector3(2.8f,2.8f,largo/2-0.22f),new Vector3(1.1f,0.32f,0.24f),M["Blanco"],K.Mueble,r.nivel,collider:false);
        }
        void PC(Transform t,Vector3 pos,int n,string nombre)
        { var pc=Modelo("Computadora",t,pos,nombre,n); Marca(pc,TipoElementoFICCT.Computadora,n,laboratorio:true); }
        void Fluorescente(Transform t,Vector3 pos,int n)
        {
            Box("BaseFluorescente",t,pos,new Vector3(0.22f,0.06f,1.4f),M["Blanco"],K.Marco,n,collider:false);
            foreach(float x in new[]{-0.06f,0.06f}) Box("TuboFluorescente",t,pos+new Vector3(x,-0.045f,0),new Vector3(0.035f,0.035f,1.25f),M["LED"],K.Marco,n,collider:false);
        }
        void Oficina(Transform t,AmbienteDefinitivo r)
        {
            var centro=new Vector3(r.Centro.x,0,r.Centro.y);
            Modelo("MesaUniversitaria",t,centro+new Vector3(0.4f,0,1),"EscritorioOficina",r.nivel);
            Modelo("SillaUniversitaria",t,centro+new Vector3(0.4f,0,0.2f),"SillaOficina",r.nivel);
            PC(t,centro+new Vector3(0.4f,0.8f,1),r.nivel,"ComputadoraOficina");
            Fluorescente(t,centro+Vector3.up*(p.H-0.1f),r.nivel);
        }

        void Banco(Transform t,Vector3 pos,string nombre,int n,float giro=0) => Modelo("BancoListonesDefinitivo",t,pos,nombre,n,giro);
        void MesaLarga(Transform t,Vector3 pos,int n,string nombre,float ancho=3.4f)
        {
            var mesa=Grupo(nombre,t,pos); Tag(mesa,K.Mueble,nombre,n);
            Box("Tablero",mesa,new Vector3(0,0.8f,0),new Vector3(ancho,0.08f,0.85f),M["MaderaOscura"],K.Mueble,n,nombre);
            foreach(float x in new[]{-ancho/2+0.25f,ancho/2-0.25f}) foreach(float z in new[]{-0.3f,0.3f})
                Box("Pata",mesa,new Vector3(x,0.38f,z),new Vector3(0.06f,0.76f,0.06f),M["Metal"],K.Mueble,n,nombre);
        }
        void Terraza(Transform t,AmbienteDefinitivo r)
        {
            Marca(t,TipoElementoFICCT.TerrazaSectorSur,1,descripcion:"Terraza integrada dentro del rectangulo, no ampliacion.");
            Baranda(t,new Vector3(-p.Exterior+0.15f,0,0.25f),new Vector3(p.Exterior-0.15f,0,0.25f),1);
            // Encuentro a tope, no dos cajas que se penetran .04 en la esquina.
            foreach(float signo in new[]{-1f,1f}) Baranda(t,new Vector3(signo*(p.Exterior-0.15f),0,0.29f),new Vector3(signo*(p.Exterior-0.15f),0,r.rect.yMax-0.15f),1);
            CorreccionEntradaTerrazaFICCT.AjustarBarandas(t,r.rect.yMin,false);
            Box("BasureroAmarillo",t,new Vector3(-10.7f,0.4f,r.rect.yMax-1.4f),new Vector3(0.5f,0.8f,0.5f),M["Amarillo"],K.Mueble,1);
            foreach(float x in new[]{-8f,-3f,3f,8f})
            {
                Box("LuminariaCuadrada",t,new Vector3(x,p.H-0.08f,Mathf.Max(4,r.rect.yMin+0.3f)),new Vector3(0.6f,0.08f,0.6f),M["LED"],K.Marco,1,collider:false);
                if(Mathf.Abs(x)>7) Box("LamparaColgante",t,new Vector3(x,p.H-0.4f,r.rect.yMax-0.8f),new Vector3(0.35f,0.15f,0.35f),M["Blanco"],K.Marco,1,collider:false);
            }
        }

        void Baranda(Transform t,Vector3 a,Vector3 b,int n,bool vertical=false)
        {
            var r=Grupo("Baranda",t);
            float largo=Vector3.Distance(a,b);
            int cuenta=Mathf.CeilToInt(largo/(vertical?0.16f:1.2f));
            for(int i=0;i<=cuenta;i++)
                Box(vertical?"BarroteVertical":"Poste",r,Vector3.Lerp(a,b,(float)i/cuenta)+Vector3.up*0.55f,new Vector3(0.035f,1.1f,0.035f),M["Metal"],K.Baranda,n,collider:false);
            foreach(float h in vertical?new[]{0.1f}:new[]{0.25f,0.55f,0.85f}) Barra(r,"BarraHorizontal",a+Vector3.up*h,b+Vector3.up*h,0.04f,M["Metal"]);
            Barra(r,"PasamanosMadera",a+Vector3.up*1.1f,b+Vector3.up*1.1f,0.11f,M["MaderaOscura"]);
            if(Mathf.Abs(b.y-a.y)<0.00001f)
            {
                var col=Box("BarreraBaranda",r,(a+b)/2+Vector3.up*0.55f,new Vector3(0.08f,1.1f,largo),M["Metal"],K.Baranda,n);
                col.localRotation=Quaternion.LookRotation(b-a); col.GetComponent<Renderer>().enabled=false;
            }
            else
            {
                // Prisma cizallado: caras terminales VERTICALES y altura
                // vertical de 1.1. Inclinar una caja tambien inclinaba sus
                // extremos, invadiendo .02488 m las losas/descansos.
                var lado=Vector3.Cross(Vector3.up,(b-a).normalized).normalized*0.04f;
                var malla=new Mesh { name="BarandaInclinadaExtremosVerticales" };
                malla.vertices=new[]{a-lado,a+lado,b-lado,b+lado,a-lado+Vector3.up*1.1f,a+lado+Vector3.up*1.1f,b-lado+Vector3.up*1.1f,b+lado+Vector3.up*1.1f};
                malla.triangles=new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5};
                malla.RecalculateNormals(); malla.RecalculateBounds();
                if(!AssetDatabase.IsValidFolder(Carpeta+"/Mallas")) AssetDatabase.CreateFolder(Carpeta,"Mallas");
                string clave=string.Join("_",new[]{a.x,a.y,a.z,b.x,b.y,b.z}.Select(v=>v.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)));
                string ruta=Carpeta+"/Mallas/BarandaVertical_v2_"+clave+".asset";
                var existente=AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                if(existente==null) AssetDatabase.CreateAsset(malla,ruta); else { UnityEngine.Object.DestroyImmediate(malla); malla=existente; }
                var col=Grupo("BarreraBaranda",r);
                var mc=col.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh=malla; mc.convex=true;
                Tag(col,K.Baranda,"BarandaInclinada",n);
            }
        }

        void Salon(Transform t,AmbienteDefinitivo r)
        {
            Marca(t,TipoElementoFICCT.Auditorio,4);
            var interior=Grupo("InteriorAuditorio",t,new Vector3(0,0,r.Centro.y),90);
            float ancho=r.rect.height-p.G, largo=r.rect.width-p.G;
            var d=interior.gameObject.AddComponent<FICCTAuditorio>();
            d.ancho=ancho; d.fondo=largo; d.columnas=p.ColumnasSalon; d.filas=p.FilasSalon; d.pasoColumnas=C.pasoPupitresSalon; d.pasoFilas=C.pasoFilasSalon;
            d.primeraFila=largo/2-5.6f;
            for(int f=0;f<d.filas;f++) for(int col=0;col<d.columnas;col++)
            {
                var pupitre=Modelo("PupitreAuditorio",interior,new Vector3((col-(d.columnas-1)/2f)*d.pasoColumnas,0,d.primeraFila-f*d.pasoFilas),$"Pupitre_F{f+1:00}_C{col+1:00}",4);
                Marca(pupitre,TipoElementoFICCT.AsientoAuditorio,4,(f+1)*100+col+1);
            }
            float alto=C.alturaTarimaAuditorio;
            var tarima=Box("TarimaBaja",interior,new Vector3(0,alto/2,largo/2-1.7f),new Vector3(ancho-1.0f,alto,2.8f),M["Madera"],K.Mueble,4);
            Marca(tarima,TipoElementoFICCT.TarimaAuditorio,4);
            Rampa(interior,new Vector3(-ancho/2+1.2f,0,largo/2-4.1f),0,1.2f,1,alto,4,"CunaTarima",true);
            var escena=Grupo("Escenario",interior,Vector3.up*alto);
            GeneradorMobiliario.Pizarra(escena,new Vector3(0,1.8f,largo/2-0.2f));
            Box("PantallaProyeccion",escena,new Vector3(0,2.5f,largo/2-0.26f),new Vector3(3.8f,0.12f,0.12f),M["Blanco"],K.Marco,4,collider:false);
            var pantalla=Grupo("PantallaDesplegadaOpcional",escena); pantalla.gameObject.SetActive(false);
            Box("SuperficieProyeccion",pantalla,new Vector3(0,1.6f,largo/2-0.3f),new Vector3(3.5f,1.8f,0.015f),M["Blanco"],K.Marco,4,collider:false);
            MesaLarga(escena,new Vector3(ancho/2-2.8f,0,largo/2-1.4f),4,"MesaUnicaDerecha",3.6f);
            var mesa=escena.Find("MesaUnicaDerecha"); Marca(mesa,TipoElementoFICCT.MesaCeremonias,4);
            foreach(float x in new[]{-1f,0,1f}) Modelo("SillaBlancaActos",escena,new Vector3(ancho/2-2.8f+x,0,largo/2-0.65f),"SillaBlanca",4,180);
            var podio=Grupo("AtrilIzquierdo",escena,new Vector3(-ancho/2+1.7f,0,largo/2-1.3f));
            Tag(podio,K.Mueble,"Atril",4); Marca(podio,TipoElementoFICCT.PodioAuditorio,4);
            Box("BaseAtril",podio,new Vector3(0,0.05f,0),new Vector3(0.7f,0.1f,0.6f),M["MaderaOscura"],K.Mueble,4,"Atril");
            Box("CuerpoAtril",podio,new Vector3(0,0.6f,0),new Vector3(0.45f,1,0.35f),M["MaderaOscura"],K.Mueble,4,"Atril");
            Box("ApoyoInclinado",podio,new Vector3(0,1.15f,0),new Vector3(0.8f,0.08f,0.55f),M["MaderaOscura"],K.Mueble,4,"Atril").localRotation=Quaternion.Euler(12,0,0);
            var cortinas=Grupo("CortinasRojas",escena);
            foreach(float signo in new[]{-1f,1f}) for(int i=0;i<10;i++)
                Primitiva(PrimitiveType.Cylinder,"PliegueRojo",cortinas,new Vector3(signo*(2.1f+i*0.13f),1.6f,largo/2-0.18f),new Vector3(0.15f,1.2f,0.12f),M["TelonRojo"],false);
            var cierre=Grupo("TelonCerradoOpcional",escena); cierre.gameObject.SetActive(false);
            Box("TelaRoja",cierre,new Vector3(0,1.5f,largo/2-0.28f),new Vector3(4.2f,2.8f,0.03f),M["TelonRojo"],K.Marco,4,collider:false);
            for(int i=0;i<12;i++) Box("CortinaAzulMarino",t,new Vector3(-p.W/2+2+i*(p.W-4)/11,2,p.G/2+0.12f),new Vector3(0.15f,1.9f,0.09f),M["Cortina"],K.Marco,4,collider:false);
            foreach(float x in new[]{-7f,-2f,3f,8f}) foreach(float z in new[]{3f,8f,11.5f})
                Box("PanelLED",t,new Vector3(x,p.H-0.09f,z),new Vector3(0.6f,0.08f,0.6f),M["LED"],K.Marco,4,collider:false);
            Box("SplitAuditorio",t,new Vector3(-p.Exterior+0.2f,2.8f,5),new Vector3(0.25f,0.35f,1.1f),M["Blanco"],K.Marco,4,collider:false);
            Box("Proyector",t,new Vector3(0,p.H-0.3f,7),new Vector3(0.35f,0.2f,0.3f),M["Blanco"],K.Marco,4,collider:false);
        }

        void Bano(Transform t,AmbienteDefinitivo r)
        {
            Marca(t,TipoElementoFICCT.Bano,r.nivel,r.id.Contains("Hombres")?0:1,descripcion:"Interior sanitario aproximado, no levantamiento real.");
            float x=r.rect.xMin+1, z=r.rect.yMax-1;
            for(int i=0;i<3;i++)
            {
                Box("InodoroAproximado",t,new Vector3(x+i*1.5f,0.35f,z),new Vector3(0.5f,0.7f,0.7f),M["Blanco"],K.Mueble,r.nivel);
            }
            bool oeste=r.id=="BanoHombres";
            foreach(var posicion in p.Lavamanos(r))
            {
                Box("Lavamanos",t,posicion,FICCTPlanoDefinitivo.TamanoLavamanos,M["Blanco"],K.Mueble,r.nivel);
                Box("Espejo",t,new Vector3(oeste?r.rect.xMin+p.G/2+0.03f:r.rect.xMax-p.G/2-0.03f,1.5f,posicion.z),new Vector3(0.025f,0.6f,0.6f),M["Metal"],K.Marco,r.nivel,collider:false);
            }
            Fluorescente(t,new Vector3(r.Centro.x,p.H-0.1f,r.Centro.y),r.nivel);
        }

        void MobiliarioPB(Transform t,AmbienteDefinitivo r)
        {
            var c=new Vector3(r.Centro.x,0,r.Centro.y);
            if(r.uso==UsoDefinitivo.Descanso && r.nivel>0)
            {
                Marca(t,TipoElementoFICCT.Descanso,r.nivel);
                Fluorescente(t,c+Vector3.up*(p.H-0.1f),r.nivel);
            }
            else if(r.uso==UsoDefinitivo.Descanso || r.uso==UsoDefinitivo.Comedor)
            {
                if(r.nivel>0) Marca(t,TipoElementoFICCT.Descanso,r.nivel);
                MesaLarga(t,c,r.nivel,"MesaDescanso");
                foreach(float z in new[]{-1.1f,1.1f}) Banco(t,c+Vector3.forward*z,"BancoDescanso",r.nivel);
                GeneradorMobiliario.Pizarra(t,new Vector3(r.Centro.x,1.8f,r.rect.yMax-p.G/2-0.12f));
                Fluorescente(t,c+Vector3.up*(p.H-0.1f),r.nivel);
            }
            else if(r.uso==UsoDefinitivo.Biblioteca)
            {
                for(int fila=0;fila<3;fila++) for(int col=0;col<3;col++)
                {
                    var est=Grupo("EstanteriaLibros",t,new Vector3(r.rect.xMin+2+col*3,0,r.rect.yMin+3+fila*5));
                    Tag(est,K.Mueble,"Estanteria",0);
                    Box("MuebleEstante",est,new Vector3(0,1,0),new Vector3(2,2,0.45f),M["Madera"],K.Mueble,0,"Estante");
                    for(int libro=0;libro<12;libro++) Box("Libro",est,new Vector3(-0.85f+libro*0.15f,1.4f,-0.25f),new Vector3(0.1f,0.35f,0.2f),M[libro%2==0?"Azul":"Rojo"],K.Mueble,0,collider:false);
                }
                for(int i=0;i<3;i++)
                {
                    var pos=new Vector3(r.rect.xMax-3,0,r.rect.yMin+9+i*3);
                    Modelo("MesaUniversitaria",t,pos,"MesaBiblioteca",0);
                    Modelo("SillaUniversitaria",t,pos+Vector3.back*0.85f,"SillaEstudio",0);
                }
            }
            else if(r.uso==UsoDefinitivo.Caja)
            {
                Box("MostradorAtencion",t,new Vector3(r.rect.xMax-0.55f,0.5f,r.Centro.y),new Vector3(0.8f,1,5.8f),pared,K.Mueble,0);
                for(int i=0;i<8;i++) Box("RejaHorizontalCaja",t,new Vector3(r.rect.xMax+0.06f,1.2f+i*0.16f,r.Centro.y),new Vector3(0.03f,0.018f,5.8f),M["Metal"],K.Marco,0,collider:false);
                Box("Televisor",t,new Vector3(r.rect.xMax+0.06f,2.95f,r.Centro.y),new Vector3(0.08f,0.55f,0.9f),M["Negro"],K.Marco,0,collider:false);
            }
            else if(r.uso==UsoDefinitivo.Tienda)
            {
                Box("VitrinaVidrio",t,c+new Vector3(0,0.6f,0),new Vector3(r.rect.width-0.8f,1.2f,0.7f),M["VidrioAccesos"],K.Mueble,0);
                Box("RefrigeradorBebidas",t,new Vector3(r.rect.xMax-0.7f,1,r.rect.yMin+1),new Vector3(0.8f,2,0.7f),M["Blanco"],K.Mueble,0);
                for(int i=0;i<8;i++) Box("PaqueteAlimento",t,c+new Vector3((i%4-1.5f)*0.45f,1.3f,(i/4-0.5f)*0.25f),new Vector3(0.22f,0.2f,0.18f),M[i%2==0?"Amarillo":"Rojo"],K.Mueble,0,collider:false);
            }
            else
            {
                Modelo("MesaUniversitaria",t,c+Vector3.forward,"MesaAdministrativa",0);
                Modelo("SillaUniversitaria",t,c+Vector3.forward*0.15f,"SillaAdministrativa",0);
            }
        }

        void Hall(Transform nivel,int n)
        {
            var hall=Grupo("Hall",nivel);
            // Composicion compartida gris: dos ascensores centrales, dos
            // oficinas de vidrio en los extremos SOLO en pisos superiores.
            float frente=p.FrenteAscensor-p.G/2;
            for(int i=0;i<2;i++)
            {
                var asc=Grupo("Ascensor_"+(i+1),hall,new Vector3(frente,0,p.CentroHall+(i==0?1:-1)*1.3f),90);
                Marca(asc,TipoElementoFICCT.FrenteAscensor,n,i+1);
                foreach(float x in new[]{-0.87f,0.87f}) Box("JambaMetal",asc,new Vector3(x,1.13f,-0.03f),new Vector3(0.06f,2.26f,0.06f),M["Metal"],K.Marco,n);
                Box("MarcoSuperior",asc,new Vector3(0,2.29f,-0.03f),new Vector3(1.8f,0.06f,0.06f),M["Metal"],K.Marco,n);
                foreach(float x in new[]{-0.415f,0.415f}) Box("HojaBeige",asc,new Vector3(x,1.13f,-0.035f),new Vector3(0.82f,2.24f,0.04f),M["Beige"],K.Ascensor,n);
                Letrero(n==0?"PB":n.ToString(),asc,new Vector3(0,2.55f,-0.07f),0.45f);
                var boton=Grupo("BotoneraCentral_"+i,hall,new Vector3(frente-0.07f,1.2f,p.CentroHall+(i==0?0.17f:-0.17f)),90);
                Marca(boton,TipoElementoFICCT.BotoneraAscensor,n,i+1);
                Box("PanelBotonera",boton,Vector3.zero,new Vector3(0.13f,0.27f,0.03f),M["Metal"],K.Marco,n,collider:false);
                foreach(float y in new[]{-0.065f,0.04f}) Box("Boton",boton,new Vector3(0,y,-0.025f),new Vector3(0.04f,0.04f,0.015f),M["Oscuro"],K.Marco,n,collider:false);
            }
            if(n==0)
            {
                // Costado del bloque: dos paneles de corcho visibles desde entrada.
                for(int i=0;i<2;i++)
                {
                    var panel=Grupo("CorchoAvisos_"+i,hall,new Vector3(frente+1+i*1.5f,1.7f,p.CentroHall-2.8f-p.G/2-0.035f));
                    Box("PanelCorcho",panel,Vector3.zero,new Vector3(1.25f,1.25f,0.05f),corcho,K.Marco,0,collider:false);
                    for(int j=0;j<4;j++)
                    {
                        Box("Aviso",panel,new Vector3((j%2-0.5f)*0.5f,(j/2-0.5f)*0.5f,-0.035f),new Vector3(0.38f,0.38f,0.012f),M["Blanco"],K.Marco,0,collider:false);
                        Box("Chincheta",panel,new Vector3((j%2-0.5f)*0.5f,(j/2-0.5f)*0.5f+0.15f,-0.05f),new Vector3(0.035f,0.035f,0.02f),M["Rojo"],K.Marco,0,collider:false);
                    }
                }
            }
        }

        Transform Mampara(Transform nivel,int n,float z,string nombre,bool academica,float giro=0)
        {
            var t=Grupo(nombre,nivel,new Vector3(0,0,z),giro);
            if(academica) Marca(t,TipoElementoFICCT.MamparaAcademica,n);
            float s=p.Pasillo/2,w=C.anchoHojaMampara,h=C.alturaHojaMampara;
            var mar=Grupo("MarcoExterior",t);
            foreach(float x in new[]{-s+0.03f,s-0.03f}) Box("MontanteExterior",mar,new Vector3(x,p.H/2,0),new Vector3(0.06f,p.H,0.09f),M["Metal"],K.Marco,n,nombre);
            Box("MontanteCentral",mar,new Vector3(0,p.H/2,0),new Vector3(0.16f,p.H,0.1f),M["Metal"],K.Marco,n,nombre);
            foreach(float signo in new[]{-1f,1f})
            {
                float largo=s-0.06f-0.08f, centro=signo*(0.08f+largo/2);
                Box("PerfilSuperior",mar,new Vector3(centro,p.H-0.03f,0),new Vector3(largo,0.06f,0.08f),M["Metal"],K.Marco,n,nombre);
                Box("Travesano",mar,new Vector3(centro,h+0.06f,0),new Vector3(largo,0.06f,0.08f),M["Metal"],K.Marco,n,nombre);
            }
            float extremo=0.12f+2*w+0.04f;
            var m=t.gameObject.AddComponent<FICCTMampara>(); m.anchoHoja=w; m.alturaHoja=h; m.anguloApertura=C.anguloMampara; m.pivotes=new Transform[4];
            float[] xh={-extremo,-0.12f,0.12f,extremo};
            for(int i=0;i<4;i++)
            {
                var piv=GeneradorMamparas.CrearHoja(t,"Hoja_"+(i+1),new Vector3(xh[i],0.02f,0),w,h,i%2==0);
                Tag(piv,K.Puerta,nombre,n); Marca(piv,TipoElementoFICCT.HojaMampara,n,i+1); m.pivotes[i]=piv;
                ObstaculoPuerta(piv,w,i%2==0?1:-1);
                float panel=(s-0.06f-0.08f)/2;
                float centro=(i<2?-1:1)*(0.08f+panel*(i==0||i==3?1.5f:0.5f));
                Box("VidrioSuperior_"+i,t,new Vector3(centro,(h+0.1f+p.H-0.06f)/2,0),new Vector3(panel-0.02f,p.H-0.06f-h-0.1f,0.02f),M["VidrioAccesos"],K.Vidrio,n,nombre);
            }
            foreach(float signo in new[]{-1f,1f}) Box("DivisionSuperior",t,new Vector3(signo*(0.08f+(s-0.14f)/2),(h+0.1f+p.H-0.06f)/2,0),new Vector3(0.02f,p.H-0.06f-h-0.1f,0.055f),M["Metal"],K.Marco,n,nombre);
            m.apertura=AperturaMampara.AmbosParesAbiertos; m.AplicarApertura();
            return t;
        }

        void DetallesPB(Transform t)
        {
            // Entrada sin puertas: columnas dentro del rectangulo, rampa delante.
            for(float z=p.A+1;z<p.L;z+=6)
            {
                Fluorescente(t,new Vector3(p.W/2-2,p.H-0.1f,z),0);
                for(int i=0;i<4;i++) Box("RejillaSuperiorGaleria",t,new Vector3(p.W/2-0.35f,2.75f+i*0.13f,z+2.5f),new Vector3(0.04f,0.02f,4.7f),M["Metal"],K.Marco,0,collider:false);
            }
            Mural(t,new Vector3(-2.87f,2.2f,11.5f),-90,"FICCT · software / redes / telecomunicaciones");
        }
        void MobiliarioSegunCroquis(Transform nivel,int n)
        {
            foreach(var ficha in p.mobiliarioCroquis.Where(m=>m.nivel==n))
            {
                var padre=string.IsNullOrEmpty(ficha.ambiente)?nivel:habitaciones[Key(n,ficha.ambiente)];
                if(ficha.tipo==MuebleCroquis.Banco)
                {
                    var banco=Modelo("BancoListonesDefinitivo",padre,ficha.posicion,ficha.id,n,ficha.giro);
                    banco.localScale=new Vector3(ficha.longitud/3.2f,1,1);
                }
                else if(ficha.tipo==MuebleCroquis.Mesa)
                    MesaLarga(padre,ficha.posicion,n,ficha.id,ficha.longitud);
                else
                {
                    var grupo=Grupo(ficha.id,padre,ficha.posicion,ficha.giro);
                    GeneradorMobiliario.Pizarra(grupo,Vector3.zero);
                    grupo.localScale=new Vector3(ficha.longitud/3.2f,1,1);
                    Tag(grupo,K.Marco,ficha.id,n);
                }
            }
        }
        void Mural(Transform t,Vector3 pos,float yaw,string texto)
        {
            var m=Grupo("MuralTecnologico",t,pos,yaw);
            Box("PanelAzul",m,Vector3.zero,new Vector3(3,1.1f,0.025f),M["Azul"],K.Marco,0,collider:false);
            Texto("Codigo",texto,m,new Vector3(0,0,-0.02f),2.8f,1,fuente:2);
        }
        void DecoracionPasillos(Transform t,int n)
        {
            if(n>0)
                for(float z=p.A+2;z<p.B;z+=5.5f) Fluorescente(t,new Vector3(0,p.H-0.09f,z),n);
            Box("GabineteIncendio",t,new Vector3(-2.2f,1.3f,p.CentroHall+4.5f),new Vector3(0.2f,0.85f,0.6f),M["Rojo"],K.Mueble,n,collider:false);
            Box("FrenteVidrioGabinete",t,new Vector3(-2.08f,1.3f,p.CentroHall+4.5f),new Vector3(0.02f,0.65f,0.45f),M["VidrioAccesos"],K.Marco,n,collider:false);
            Box("TuberiaRojaVertical",t,new Vector3(-2.5f,p.H/2,p.CentroHall+4.5f),new Vector3(0.06f,p.H,0.06f),M["Rojo"],K.Marco,n,collider:false);
            Box("BasureroAzul",t,new Vector3(-2.4f,0.35f,p.A-1),new Vector3(0.4f,0.7f,0.4f),M["Azul"],K.Mueble,n);
            foreach(float x in new[]{-p.W/2+0.5f,-2.7f,2.7f,p.W/2-0.5f})
                Box(n==0?"ColumnaAccesoGris":"ColumnaFrontalBlanca",t,new Vector3(x,p.H/2,0.5f),new Vector3(0.3f,p.H,0.3f),n==0?M["Oscuro"]:pared,K.Columna,n);
            foreach(var posicion in p.ColumnasModulares())
                Box("ColumnaModularAlineada",t,posicion,new Vector3(FICCTPlanoDefinitivo.AnchoColumnaModular,p.H,FICCTPlanoDefinitivo.AnchoColumnaModular),pared,K.Columna,n);
        }

        void Rampa(Transform t,Vector3 posicion,float giro,float ancho,float largo,float subida,int n,string nombre,bool cuna=false)
        {
            var r=Grupo(nombre,t,posicion,giro);
            string ruta=Carpeta+"/Mallas/Def_Cuna_"+nombre+"_"+ancho.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"_"+largo.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"_"+subida.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if(mesh==null)
            {
                mesh=new Mesh { name=nombre };
                // Base plana sobre la cota inicial: no enterrar el primer tramo
                // en el suelo continuo de PB ni justificarlo por tolerancias.
                float a=ancho/2, b0=0, b1=0;
                mesh.vertices=new[]{new Vector3(-a,0,0),new Vector3(a,0,0),new Vector3(-a,subida,largo),new Vector3(a,subida,largo),new Vector3(-a,b0,0),new Vector3(a,b0,0),new Vector3(-a,b1,largo),new Vector3(a,b1,largo)};
                mesh.triangles=new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5};
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                if(!AssetDatabase.IsValidFolder(Carpeta+"/Mallas")) AssetDatabase.CreateFolder(Carpeta,"Mallas");
                AssetDatabase.CreateAsset(mesh,ruta);
            }
            r.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh; r.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cuna?M["Madera"]:M["Oscuro"];
            var colision=r.gameObject.AddComponent<MeshCollider>(); colision.sharedMesh=mesh; colision.convex=true; Tag(r,K.Rampa,nombre,n);
            if(!cuna)
            {
                int escalones=Mathf.CeilToInt(subida/0.17f);
                for(int i=0;i<escalones;i++)
                {
                    float paso=largo/escalones, alto=subida/escalones;
                    Box("EscalonVisual",r,new Vector3(0,(i+1)*alto-0.035f,(i+0.5f)*paso),new Vector3(ancho,0.07f,paso),M["Oscuro"],K.Marco,n,collider:false);
                    Box("BordeEscalon",r,new Vector3(0,(i+1)*alto+0.003f,(i+1)*paso-0.02f),new Vector3(ancho,0.014f,0.04f),M["Metal"],K.Marco,n,collider:false);
                }
                foreach(float x in new[]{-ancho/2-0.07f,ancho/2+0.07f})
                    Baranda(r,new Vector3(x,0,0),new Vector3(x,subida,largo),n,true);
            }
        }
        void Escaleras(Transform edificio)
        {
            var grupo=Grupo("Escaleras",edificio); Marca(grupo,TipoElementoFICCT.EscaleraFrontal);
            for(int n=0;n<4;n++)
            {
                var c=Grupo("Conexion_"+n+"_"+(n+1),grupo,Vector3.up*(n*p.S)); Marca(c,TipoElementoFICCT.TramoEscalera,n,n+1);
                float mid=p.S/2;
                Rampa(c,new Vector3(p.InicioEscalera,0,p.ZSubida),-90,2.2f,p.LargoTramo,mid,n,"Subida");
                Rampa(c,new Vector3(p.FinEscalera,mid,p.ZRetorno),90,2.2f,p.LargoTramo,mid,n,"Retorno");
                float x=p.FinEscalera-0.9f, z=(p.ZSubida+p.ZRetorno)/2;
                Box("DescansoIntermedio",c,new Vector3(x,mid-0.1f,z),new Vector3(1.8f,0.2f,p.ZRetorno-p.ZSubida+2.2f),piso,K.Suelo,n);
                Baranda(c,new Vector3(p.FinEscalera-1.7f,mid,p.ZSubida-1.1f),new Vector3(p.FinEscalera-1.7f,mid,p.ZRetorno+1.1f),n,true);
                float columna=n<3?p.S-0.2f:4*p.S+p.H+0.15f-(n*p.S+mid);
                Box("ColumnaBlanca",c,new Vector3(p.FinEscalera-1.5f,mid+columna/2,z),new Vector3(0.3f,columna,0.3f),pared,K.Columna,n);
                if(n==0) Box("ApoyoColumnaDesdePB",c,new Vector3(p.FinEscalera-1.5f,(mid-0.2f)/2,z),new Vector3(0.3f,mid-0.2f,0.3f),pared,K.Columna,0);
            }
            for(int n=1;n<5;n++)
            {
                // Dos paños protegen el borde del hueco dejando accesos reales
                // a ambos tramos de 2.2 m; no existe una pared longitudinal.
                float x=p.InicioEscalera+0.06f, y=n*p.S;
                Baranda(grupo,new Vector3(x,y,p.F+1.3f),new Vector3(x,y,p.ZSubida-1.25f),n,true);
                Baranda(grupo,new Vector3(x,y,p.ZSubida+1.25f),new Vector3(x,y,p.ZRetorno-1.25f),n,true);
                Baranda(grupo,new Vector3(x,y,p.ZRetorno+1.25f),new Vector3(x,y,p.A-1.8f),n,true);
                if(n<4)
                {
                    var reja=Grupo("RejillaEnrollada_P"+n,grupo,new Vector3(p.InicioEscalera+0.28f,y,0)); Marca(reja,TipoElementoFICCT.RejillaEscalera,n);
                    foreach(float z in new[]{p.F+1.3f,p.A-1.8f}) Box("GuiaReja",reja,new Vector3(0,1.65f,z),new Vector3(0.06f,3.3f,0.06f),M["Metal"],K.Rejilla,n);
                    Box("CajaSuperior",reja,new Vector3(0,3.1f,(p.F+1.3f+p.A-1.8f)/2),new Vector3(0.18f,0.3f,p.A-p.F-3.16f),M["Metal"],K.Rejilla,n);
                    for(int i=0;i<4;i++) Box("LaminaHorizontal",reja,new Vector3(0,2.42f+i*0.12f,(p.F+1.3f+p.A-1.8f)/2),new Vector3(0.03f,0.025f,p.A-p.F-3.16f),M["Metal"],K.Rejilla,n);
                }
            }
        }

        void Exteriores(Transform raiz)
        {
            var ext=Grupo("Exteriores",raiz);
            // Todos los exteriores parten de la perspectiva obligatoria.
            Box("SueloExplanada",ext,new Vector3(0,-0.47f,-8),new Vector3(p.W+38,0.24f,16),M["Adoquin"],K.Suelo,0);
            Rampa(ext,new Vector3(0,-0.35f,-5),0,5,5,0.35f,0,"RampaEntradaVerde",true);
            ext.Find("RampaEntradaVerde").GetComponent<Renderer>().sharedMaterial=M["Verde"];
            var plaza=Grupo("Plaza",ext); Marca(plaza,TipoElementoFICCT.Plazuela);
            Box("PavimentoPlaza",plaza,new Vector3(-p.W/2-9,-0.47f,p.L/2),new Vector3(18,0.24f,p.L),M["Adoquin"],K.Suelo,0);
            Rampa(plaza,new Vector3(-p.W/2-5,-0.35f,p.L-5),90,2.4f,5,0.35f,0,"RampaSalidaPlaza",true);
            plaza.Find("RampaSalidaPlaza").GetComponent<Renderer>().sharedMaterial=M["Adoquin"];
            for(int i=0;i<7;i++)
            {
                float z=6+i*(p.L-12)/6;
                Modelo("ArbolTropical",plaza,new Vector3(-p.W/2-14,-0.35f,z),"ArbolPlaza",0);
                Banco(plaza,new Vector3(-p.W/2-10,-0.35f,z),"BancoPlaza",0);
                Box("Jardinera",plaza,new Vector3(-p.W/2-15,0.12f,z),new Vector3(4,0.24f,3),M["Cesped"],K.Mueble,0,collider:false);
            }
            var autos=Grupo("Parqueo_Autos",ext);
            Box("PavimentoAutos",autos,new Vector3(p.W/2+9,-0.47f,p.L*0.35f),new Vector3(18,0.24f,p.L*0.7f),M["Adoquin"],K.Suelo,0);
            Rampa(autos,new Vector3(p.W/2+3,-0.35f,p.A+18),-90,3,3,0.35f,0,"RampaGaleriaParqueo",true);
            autos.Find("RampaGaleriaParqueo").GetComponent<Renderer>().sharedMaterial=M["Adoquin"];
            for(int i=0;i<8;i++)
            {
                float z=5+i*5.2f;
                Box("LineaAmarilla",autos,new Vector3(p.W/2+7,-0.344f,z),new Vector3(5,0.01f,0.06f),M["Amarillo"],K.Marco,0,collider:false);
                Box("TopeAmarillo",autos,new Vector3(p.W/2+4.6f,-0.27f,z+2),new Vector3(0.18f,0.16f,1.8f),M["Amarillo"],K.Mueble,0);
                if(i%2==0)
                {
                    var auto=Grupo("VehiculoEstacionado",autos,new Vector3(p.W/2+7,-0.35f,z+2)); Tag(auto,K.Mueble,"Auto",0);
                    Box("Carroceria",auto,new Vector3(0,0.65f,0),new Vector3(3.8f,0.7f,1.7f),M[i%4==0?"Blanco":"Azul"],K.Mueble,0,"Auto");
                    Box("Cabina",auto,new Vector3(0,1.2f,0),new Vector3(1.9f,0.5f,1.5f),M["VidrioAccesos"],K.Mueble,0,"Auto");
                    foreach(float x in new[]{-1.2f,1.2f}) foreach(float zz in new[]{-0.8f,0.8f})
                        Box("Rueda",auto,new Vector3(x,0.32f,zz),new Vector3(0.6f,0.6f,0.25f),M["Negro"],K.Mueble,0,collider:false);
                }
            }
            var motos=Grupo("Parqueo_Motos",ext);
            Box("PavimentoMotos",motos,new Vector3(p.W/2+9,-0.47f,p.L*0.85f),new Vector3(18,0.24f,p.L*0.3f),M["Adoquin"],K.Suelo,0);
            float mz=p.L-12;
            Box("CubiertaCalamina",motos,new Vector3(p.W/2+8,2.8f,mz),new Vector3(10,0.08f,14),M["Metal"],K.Techo,0);
            foreach(float x in new[]{p.W/2+3.1f,p.W/2+12.9f}) foreach(float z in new[]{mz-6.8f,mz+6.8f})
                Box("SoporteCubierta",motos,new Vector3(x,1.205f,z),new Vector3(0.07f,3.11f,0.07f),M["Metal"],K.Columna,0);
            for(int i=0;i<10;i++)
            {
                var moto=Grupo("Moto",motos,new Vector3(p.W/2+5+(i%2)*4,-0.35f,mz-5+(i/2)*2.2f)); Tag(moto,K.Mueble,"Moto",0);
                Box("CuerpoMoto",moto,new Vector3(0,0.55f,0),new Vector3(0.5f,0.7f,1.8f),M["Negro"],K.Mueble,0,"Moto");
                Box("Asiento",moto,new Vector3(0,0.95f,-0.1f),new Vector3(0.45f,0.12f,0.8f),M["Oscuro"],K.Mueble,0,"Moto");
                foreach(float z in new[]{-0.65f,0.65f}) Primitiva(PrimitiveType.Sphere,"RuedaMoto",moto,new Vector3(0,0.27f,z),new Vector3(0.18f,0.54f,0.54f),M["Negro"],false);
            }
            var entrada=Grupo("Entrada_Principal",ext);
            foreach(int i in new[]{-1,0,1})
            {
                float x=i*7;
                Box("MastilBandera",entrada,new Vector3(x,2.65f,-9),new Vector3(0.06f,6,0.06f),M["Metal"],K.Columna,0);
                var bandera=Grupo("Bandera_"+(i+1),entrada,new Vector3(x+0.6f,4.65f,-9));
                string[] colores=i<0?new[]{"Rojo","Amarillo","Verde"}:i==0?new[]{"Verde","Blanco","Verde"}:new[]{"Azul","Blanco","Azul"};
                for(int j=0;j<3;j++) Box("Franja",bandera,new Vector3(0,0.3f-j*0.3f,0),new Vector3(1.2f,0.3f,0.025f),M[colores[j]],K.Marco,0,collider:false);
            }
        }
    }
}
