using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FICCT
{
    public enum UsoDefinitivo { Aula, Laboratorio, Oficina, Terraza, Descanso, Bano, Cerrado, Biblioteca, Docentes, Guardia, Caja, Tienda, Comedor, Auditorio }
    public enum LadoDefinitivo { Oeste, Este, Frente, Fondo }
    public enum MuebleCroquis { Banco, Mesa, Pizarra }

    [Serializable]
    public sealed class MuebleCroquisDefinitivo
    {
        public string id, ambiente;
        public int nivel;
        public MuebleCroquis tipo;
        public Vector3 posicion;
        public float longitud, giro;
    }

    [Serializable]
    public sealed class AmbienteDefinitivo
    {
        public string id;
        public int nivel, numero;
        public UsoDefinitivo uso;
        public Rect rect;
        public bool oeste = true, este = true, frente = true, fondo = true;
        public float giroInterior;
        public Vector2 Centro => rect.center;
    }

    [Serializable]
    public sealed class AberturaDefinitiva
    {
        public string ambiente;
        public int nivel;
        public LadoDefinitivo lado;
        public float centro, ancho, inferior, superior;
        public bool ventana, vidrio, cerrada, reja, cuatroHojas;
        public bool PlanoX => lado == LadoDefinitivo.Oeste || lado == LadoDefinitivo.Este;
    }

    // UNICA fuente del trazado vigente. +X estacionamiento, -X plaza, +Z fondo.
    // Las coordenadas son planos centrales de tabiques; su espesor se descuenta
    // al calcular superficie util. Nada se anade fuera de este rectangulo.
    public sealed class FICCTPlanoDefinitivo
    {
        public readonly FICCTConfiguracion c;
        public readonly List<AmbienteDefinitivo> ambientes = new List<AmbienteDefinitivo>();
        public readonly List<AberturaDefinitiva> aberturas = new List<AberturaDefinitiva>();
        public readonly List<MuebleCroquisDefinitivo> mobiliarioCroquis = new List<MuebleCroquisDefinitivo>();
        public const string ReferenciaCroquis = "Croquis_Digitales_FICCT_corregido — PB PNG corregido; P1-P4 PNG/SVG; revision 2026-12-11";
        public float G => c.grosorPared;
        public float W => c.anchoRectangulo;
        public float H => c.alturaDefinitiva;
        public float S => c.entrepisoDefinitivo;
        public float F => c.fondoSectorFrontal;
        public float A => F + c.fondoHallDefinitivo;
        public float B => A + 4 * c.moduloAcademico;
        public float L => B + c.fondoServiciosPosteriores;
        public float Pasillo => 2 * (0.08f + 2 * c.anchoHojaMampara + 0.12f + 0.06f);
        public float Interior => Pasillo / 2 + G / 2;
        public float Exterior => W / 2 - G / 2;
        public float FrenteAscensor => W / 2 - 4;
        public float CentroHall => (F + A) / 2;
        // PNG PB corregido: linea negra Y=1157, frente Y=1237,
        // encuentro con gradas Y=1010. Proporcion dentro del sector, NO metros.
        public float InicioDocentesPB => F * (80f/227f);
        // Correccion localizada de entrada: no modificar F, A, B ni L.
        public float FrenteTerraza => InicioDocentesPB;
        public float LimiteTerraza => F * (2f / 3f);
        public float InicioEscalera => -4.3f;
        public float FinEscalera => -W / 2 + 2;
        public float LargoTramo => InicioEscalera - FinEscalera;
        public float AnchoSalon => F - 1.5f * G;
        public float LargoSalon => W - 2 * G;
        public int FilasSalon => Math.Min(c.filasAuditorio, (int)Math.Floor((LargoSalon - 7.7f) / c.pasoFilasSalon) + 1);
        public int ColumnasSalon => Math.Min(c.columnasAuditorio, (int)Math.Floor((AnchoSalon - 3) / c.pasoPupitresSalon) + 1);
        public float ZSubida => CentroHall - 2.7f;
        public float ZRetorno => CentroHall + 2.1f;
        public float ZColumna(float propuesta, bool izquierda)
        {
            float z=propuesta;
            // Misma reticula en todos los niveles, evitando que un pilar
            // atraviese un tabique transversal o la abertura hacia la plaza.
            var limites=ambientes.SelectMany(r=>new[]{r.rect.yMin,r.rect.yMax}).Distinct().OrderBy(v=>v).ToArray();
            foreach(float limite in limites) if(Math.Abs(z-limite)<0.4f) z=limite+0.4f;
            z=Math.Min(z,L-0.5f);
            if(izquierda && z>L-6.7f && z<L-3.3f)
            {
                z=L-6.9f;
                for(int i=limites.Length-1;i>=0;i--) if(Math.Abs(z-limites[i])<0.4f) z=limites[i]-0.4f;
            }
            return z;
        }
        public const float AnchoColumnaModular=0.3f;
        public static readonly Vector3 TamanoLavamanos=new Vector3(0.45f,0.25f,0.6f);
        // Holgura constructiva de colocacion; NO es tolerancia del validador.
        public const float HolguraSanitaria=0.05f;
        public IEnumerable<Vector3> ColumnasModulares()
        {
            for(float z=A+1;z<L;z+=6)
                foreach(float x in new[]{-W/2+0.5f,W/2-0.5f})
                    yield return new Vector3(x,H/2,ZColumna(z,x<0));
        }
        public IEnumerable<Vector3> Lavamanos(AmbienteDefinitivo r)
        {
            if(r.uso!=UsoDefinitivo.Bano) throw new ArgumentException("Se requiere un bano.",nameof(r));
            float x=r.id=="BanoHombres"?r.rect.xMin+0.5f:r.rect.xMax-0.5f;
            var columnas=ColumnasModulares().Where(c=>Math.Abs(c.x-x)<(AnchoColumnaModular+TamanoLavamanos.x)/2+HolguraSanitaria)
                .OrderBy(c=>c.z).ToArray();
            float anterior=r.rect.yMin-1;
            for(int i=0;i<(r.nivel==0?1:3);i++)
            {
                float z=Math.Max(r.rect.yMin+1+i*1.1f,anterior+1.1f);
                float separacion=(AnchoColumnaModular+TamanoLavamanos.z)/2+HolguraSanitaria;
                foreach(var columna in columnas)
                    if(Math.Abs(z-columna.z)<separacion) z=columna.z+separacion;
                if(z+TamanoLavamanos.z/2+HolguraSanitaria>r.rect.yMax-G/2)
                    throw new InvalidOperationException("No caben lavamanos sin invadir columnas/paredes en P"+r.nivel+" "+r.id+". No se movera el ambiente ni se omitira el collider.");
                yield return new Vector3(x,0.8f,z);
                anterior=z;
            }
        }
        public Vector3 InicioJugador => new Vector3(0, 0.05f, 3);
        public Vector3 Encuentro => new Vector3(-W / 2 - 9, 0.03f, -8);

        public FICCTPlanoDefinitivo(FICCTConfiguracion configuracion)
        {
            c = configuracion;
            Comprobar();
            PlantaBaja();
            for (int n = 1; n <= 4; n++) Superior(n);
            MobiliarioDeCroquis();
        }

        public void Comprobar()
        {
            if(c==null) throw new ArgumentNullException(nameof(c));
            var errores=c.ErroresDefinitivos();
            if(errores.Count>0)
                throw new InvalidOperationException("Configuracion definitiva fuera del dominio geometrico comprobado.\n"+
                    string.Join("\n",errores)+"\nNo se usaran proporciones heredadas. Use la reconstruccion definitiva para migrar assets v0.");
        }

        AmbienteDefinitivo Room(string id, int n, UsoDefinitivo uso, float x0, float x1, float z0, float z1, int numero = 0)
        {
            var r = new AmbienteDefinitivo { id = id, nivel = n, uso = uso, rect = Rect.MinMaxRect(x0, z0, x1, z1), numero = numero };
            ambientes.Add(r); return r;
        }

        public void Puerta(AmbienteDefinitivo r, LadoDefinitivo lado, float centro, float ancho = 1.4f, bool vidrio = false, bool cerrada = false, bool reja = false, bool cuatroHojas = false)
        {
            aberturas.Add(new AberturaDefinitiva { ambiente = r.id, nivel = r.nivel, lado = lado, centro = centro, ancho = ancho,
                inferior = 0, superior = 2.3f, vidrio = vidrio, cerrada = cerrada, reja = reja, cuatroHojas=cuatroHojas });
        }

        public void Ventana(AmbienteDefinitivo r, LadoDefinitivo lado, float centro, float ancho, float inferior = 1.15f, float superior = 2.9f)
        {
            aberturas.Add(new AberturaDefinitiva { ambiente = r.id, nivel = r.nivel, lado = lado, centro = centro, ancho = ancho, inferior = inferior, superior = superior, ventana = true, vidrio = true });
        }

        void Superior(int n)
        {
            VentanaEscalera(n);
            for (int fila = 0; fila < 4; fila++)
                for (int lado = 0; lado < 2; lado++)
                {
                    bool derecha = lado == 0;
                    int numero = n * 10 + fila * 2 + (derecha ? 1 : 2);
                    bool descanso = n <= 2 && fila == 3 && !derecha;
                    float z0 = A + fila * c.moduloAcademico, z1 = descanso ? B + 2.6f : z0 + c.moduloAcademico;
                    var r = Room(descanso ? "DescansoPosterior" : "Aula_" + numero, n,
                        descanso ? UsoDefinitivo.Descanso : n == 4 ? UsoDefinitivo.Laboratorio : UsoDefinitivo.Aula,
                        derecha ? Interior : -Exterior, derecha ? Exterior : -Interior, z0, z1, descanso ? 0 : numero);
                    r.giroInterior = fila % 2 == 0 ? 180 : 0;
                    var interior = derecha ? LadoDefinitivo.Oeste : LadoDefinitivo.Este;
                    if (descanso) { if (derecha) r.oeste = false; else r.este = false; }
                    else Puerta(r, interior, fila % 2 == 0 ? z1 - 1.5f : z0 + 1.5f);
                    if(descanso)
                    {
                        Ventana(r,LadoDefinitivo.Oeste,z0+(z1-z0)*0.3f,2.8f);
                        Ventana(r,LadoDefinitivo.Oeste,z0+(z1-z0)*0.7f,2.8f);
                    }
                    else Ventana(r, derecha ? LadoDefinitivo.Este : LadoDefinitivo.Oeste, (z0 + z1) / 2, c.moduloAcademico - 2);
                    if (!descanso) Ventana(r, interior, (z0 + z1) / 2, 5.8f, 2.5f, 3.05f);
                }
            for (int i = 0; i < 2; i++)
            {
                bool hombre = i == 0;
                var b = Room(hombre ? "BanoHombres" : "BanoMujeres", n, UsoDefinitivo.Bano,
                    hombre ? -Exterior : Interior, hombre ? -Interior : Exterior, B + 2.6f, L - G / 2);
                // Marcas violetas del croquis: accesos en la pared FRONTAL,
                // cerca de los extremos interiores, no en el costado del bano.
                Puerta(b,LadoDefinitivo.Frente,(hombre?-1:1)*(Interior+1.6f));
                Ventana(b, LadoDefinitivo.Fondo, b.Centro.x, 3);
                Ventana(b,hombre?LadoDefinitivo.Oeste:LadoDefinitivo.Este,b.Centro.y,2.3f,1.9f,2.9f);
            }
            if (n <= 2)
            {
                // El SVG situa este recinto en x=765..890, dejando x=685..765
                // abierto para llegar al bano de mujeres desde el corredor.
                var cierra = Room("EspacioCerradoDerecho", n, UsoDefinitivo.Cerrado, Interior+(Exterior-Interior)*(80f/205f), Exterior, B, B + 2.6f);
                Puerta(cierra, LadoDefinitivo.Oeste, B + 1.3f, 1.1f, cerrada: true);
            }
            var desconocido = Room("AmbientePosteriorCerrado", n, UsoDefinitivo.Cerrado, n<=2?-0.7f:0, n<=2?0.7f:Interior, n<=2?L-2.8f:B+2.6f, L - G / 2);
            Puerta(desconocido,LadoDefinitivo.Oeste,desconocido.Centro.y,1.1f,cerrada:true);
            Ventana(desconocido,LadoDefinitivo.Fondo,-1.35f,0.9f);
            if(n<=2) Ventana(desconocido,LadoDefinitivo.Fondo,1.35f,0.9f);
            for (int i = 0; i < 2; i++)
            {
                float centro = CentroHall + (i == 0 ? 1 : -1) * (2.8f + (c.fondoHallDefinitivo / 2 - 2.8f) / 2);
                var oficina = Room("OficinaAscensor_" + (i + 1), n, UsoDefinitivo.Oficina, FrenteAscensor, Exterior,
                    i == 0 ? CentroHall + 2.8f : F, i == 0 ? A : CentroHall - 2.8f, i + 1);
                Puerta(oficina, LadoDefinitivo.Oeste, centro, 1.4f, true);
                // Frente vidriado completo: paños hasta los extremos, sin bolsillos.
                Ventana(oficina, LadoDefinitivo.Oeste, oficina.Centro.y, oficina.rect.height - 0.12f, 0, H - 0.08f);
            }
            if (n == 1)
            {
                float limite = LimiteTerraza;
                var terraza = Room("TerrazaFrontal", n, UsoDefinitivo.Terraza, -Exterior, Exterior, FrenteTerraza, limite);
                terraza.oeste = terraza.este = terraza.frente = false;
                Puerta(terraza, LadoDefinitivo.Fondo, 0, Pasillo, true, cuatroHojas:true);
                foreach (float signo in new[] { -1f, 1f })
                {
                    var of = Room("OficinaFrontal_" + (signo < 0 ? 1 : 2), n, UsoDefinitivo.Oficina,
                        signo < 0 ? -Exterior : Interior, signo < 0 ? -Interior : Exterior, limite, F);
                    Puerta(of, signo < 0 ? LadoDefinitivo.Este : LadoDefinitivo.Oeste, of.Centro.y, 1.3f, true);
                }
            }
            else if (n < 4)
            {
                foreach (float signo in new[] { -1f, 1f })
                    for (int fila = 0; fila < 2; fila++)
                    {
                        var of = Room("OficinaFrontal_" + (fila * 2 + (signo < 0 ? 1 : 2)), n, UsoDefinitivo.Oficina,
                            signo < 0 ? -Exterior : Interior, signo < 0 ? -Interior : Exterior, G / 2 + fila * (F - G / 2) / 2, G / 2 + (fila + 1) * (F - G / 2) / 2);
                        Puerta(of, signo < 0 ? LadoDefinitivo.Este : LadoDefinitivo.Oeste, of.Centro.y, 1.3f, c.puertasOficinasFrontalesDeVidrio);
                    }
            }
            else
            {
                var salon = Room("SalonAuditorio", n, UsoDefinitivo.Auditorio, -Exterior, Exterior, G / 2, F);
                salon.giroInterior = 90; // Escenario a +X, estacionamiento. Acceso NO gira con los asientos.
                Puerta(salon, LadoDefinitivo.Fondo, 0, Pasillo, true, cuatroHojas:true);
                Ventana(salon, LadoDefinitivo.Frente, 0, W - 4, 1.2f, 2.9f);
            }
        }

        void PlantaBaja()
        {
            VentanaEscalera(0);
            float e = Exterior, galeria = e - 4;
            var docentes = Room("SalaDocentes", 0, UsoDefinitivo.Docentes, -e, -3, InicioDocentesPB, F);
            Puerta(docentes, LadoDefinitivo.Este, InicioDocentesPB+(F-InicioDocentesPB)*0.15f); Puerta(docentes, LadoDefinitivo.Fondo, -6);
            var guardia = Room("OficinaGuardia", 0, UsoDefinitivo.Guardia, -e, -e+3.5f, A, A + 5);
            Puerta(guardia, LadoDefinitivo.Este, A + 2.5f);
            float division=-e+(galeria+e)*0.34f;
            var descanso = Room("GaleriaDescansoPB", 0, UsoDefinitivo.Descanso, -e, division, A + 5, A + 11);
            Puerta(descanso, LadoDefinitivo.Frente, division-1.3f);
            var caja = Room("Caja", 0, UsoDefinitivo.Caja, division, galeria, A + 5, A + 11);
            Puerta(caja, LadoDefinitivo.Frente, galeria-1.8f);
            Ventana(caja, LadoDefinitivo.Este, caja.Centro.y, caja.rect.height-2, 1, 2.5f);
            var biblioteca = Room("Biblioteca", 0, UsoDefinitivo.Biblioteca, -e, galeria, A + 11, A + 31);
            Puerta(biblioteca, LadoDefinitivo.Este, A + 16, 2.6f, true, reja: true);
            Ventana(biblioteca, LadoDefinitivo.Oeste, A + 21, 12);
            var descansoI = Room("DescansoPosteriorIzquierdoPB", 0, UsoDefinitivo.Descanso, -e, -2, A + 31, A + 37);
            Puerta(descansoI, LadoDefinitivo.Fondo, descansoI.rect.xMin+1.6f);
            var descansoD = Room("DescansoPosteriorDerechoPB", 0, UsoDefinitivo.Descanso, -2, galeria, A + 31, A + 37);
            Puerta(descansoD, LadoDefinitivo.Este, A + 34);
            var comedor = Room("MesasComer", 0, UsoDefinitivo.Comedor, -e, 3.5f, A + 37, L - 6.5f);
            Ventana(comedor,LadoDefinitivo.Fondo,comedor.Centro.x,comedor.rect.width-0.12f,0,H-0.08f);
            Puerta(comedor,LadoDefinitivo.Fondo,2,1.4f,true);
            var tienda = Room("Tienda", 0, UsoDefinitivo.Tienda, 3.5f, galeria, A + 37, L - 6.5f);
            Puerta(tienda, LadoDefinitivo.Fondo, 5.5f, 1.3f, true);
            Ventana(tienda, LadoDefinitivo.Este, A + 42.5f, 5, 0.9f, 3.1f);
            Ventana(tienda, LadoDefinitivo.Frente, tienda.Centro.x, tienda.rect.width - 0.1f, 0, H - 0.1f);
            var cerrado = Room("AmbienteDesconocidoPB", 0, UsoDefinitivo.Cerrado, -e, -0.85f, L - 3.5f, L - G / 2);
            Puerta(cerrado,LadoDefinitivo.Este,cerrado.Centro.y,1.1f,cerrada:true);
            var bano = Room("BanosDocentes", 0, UsoDefinitivo.Bano, 0.85f, galeria, L - 3.5f, L - G / 2);
            Puerta(bano,LadoDefinitivo.Oeste,bano.Centro.y,1.4f);
            // El pasillo posterior esta entre mesas (A+46) y estos ambientes.
            // Se cierra el resto de la fachada oeste; ese tramo queda libre.
        }

        void Mueble(string id,string ambiente,int n,MuebleCroquis tipo,float x,float z,float longitud=3.2f,float y=0)
        {
            mobiliarioCroquis.Add(new MuebleCroquisDefinitivo { id=id,ambiente=ambiente,nivel=n,tipo=tipo,posicion=new Vector3(x,y,z),longitud=longitud });
        }
        void MobiliarioDeCroquis()
        {
            for(int i=0;i<4;i++) Mueble("BancoEntrada_"+i,"",0,MuebleCroquis.Banco,7.2f,2.2f+i*2.8f,5.8f);
            var docentes=Ambiente("SalaDocentes",0);
            Mueble("BancoFrontalIzquierdoDocentes","",0,MuebleCroquis.Banco,docentes.Centro.x,InicioDocentesPB/2,5.8f);
            Mueble("BancoPasilloPosterior","",0,MuebleCroquis.Banco,-3,L-5,5.8f);
            for(int n=1;n<=2;n++)
            {
                var r=Ambiente("DescansoPosterior",n);
                var fracciones=new[]{0.86f,0.72f,0.53f,0.34f,0.18f};
                for(int i=0;i<fracciones.Length;i++)
                    Mueble("Descanso_"+(i==0||i==4?"Mesa_":"Banco_")+i,r.id,n,i==0||i==4?MuebleCroquis.Mesa:MuebleCroquis.Banco,r.Centro.x,r.rect.yMin+r.rect.height*fracciones[i],6);
                Mueble("PizarraDescanso",r.id,n,MuebleCroquis.Pizarra,r.Centro.x-0.5f,r.rect.yMax-G/2-0.12f,3.2f,1.9f);
            }
            var terraza=Ambiente("TerrazaFrontal",1);
            float centro=(Exterior+Interior)/2;
            foreach(int i in new[]{0,1,2})
                Mueble("BancoIzquierdo_"+i,terraza.id,1,MuebleCroquis.Banco,-centro,Math.Max(1.35f,LimiteTerraza*new[]{0.87f,0.51f,0.10f}[i]),5.8f);
            for(int i=0;i<2;i++) Mueble("BancoDerecho_"+i,terraza.id,1,MuebleCroquis.Banco,centro,LimiteTerraza*(i==0?0.87f:0.60f),5.8f);
            Mueble("BancoMesaNorte",terraza.id,1,MuebleCroquis.Banco,centro,LimiteTerraza*0.42f,5.8f);
            Mueble("MesaEstudioTerraza",terraza.id,1,MuebleCroquis.Mesa,centro,LimiteTerraza*0.29f,5.8f);
            Mueble("BancoMesaSur",terraza.id,1,MuebleCroquis.Banco,centro,LimiteTerraza*0.16f,5.8f);
            foreach(float signo in new[]{-1f,1f})
                Mueble(signo<0?"PizarraTerrazaIzquierda":"PizarraTerrazaDerecha",terraza.id,1,MuebleCroquis.Pizarra,signo*centro,LimiteTerraza-G/2-0.1f,5.5f,1.9f);
            AcomodarMueblesTerraza(mobiliarioCroquis,FrenteTerraza,LimiteTerraza);
        }

        public static void AcomodarMueblesTerraza(IEnumerable<MuebleCroquisDefinitivo> muebles,float frente,float fondo)
        {
            // Mantener X, tamaños, orden y posiciones que sigan siendo viables.
            // .15 eje baranda + .055 radio pasamanos + .05 separacion real.
            foreach(bool izquierda in new[]{true,false})
            {
                float borde=frente+0.255f;
                foreach(var m in muebles.Where(m=>m.nivel==1 && m.ambiente=="TerrazaFrontal" && m.tipo!=MuebleCroquis.Pizarra && (m.posicion.x<0)==izquierda).OrderBy(m=>m.posicion.z))
                {
                    float mitad=m.tipo==MuebleCroquis.Mesa?0.425f:0.3f;
                    var pos=m.posicion; pos.z=Math.Max(pos.z,borde+mitad);
                    if(pos.z+mitad>fondo-0.15f) throw new InvalidOperationException("El mobiliario no cabe en la terraza recortada; no se reduciran bancos ni se invadiran paredes.");
                    m.posicion=pos; borde=pos.z+mitad+0.02f;
                }
            }
        }

        void VentanaEscalera(int n)
        {
            aberturas.Add(new AberturaDefinitiva { ambiente="EscaleraExterior",nivel=n,lado=LadoDefinitivo.Oeste,centro=CentroHall,ancho=c.fondoHallDefinitivo-3,inferior=1.15f,superior=2.95f,ventana=true,vidrio=true });
        }
        public AmbienteDefinitivo Ambiente(string id, int n) => id=="EscaleraExterior" ?
            new AmbienteDefinitivo { id=id,nivel=n,rect=Rect.MinMaxRect(-Exterior,F,InicioEscalera,A) } : ambientes.Find(r => r.id == id && r.nivel == n);
        public Vector3 Posicion(AmbienteDefinitivo r, AberturaDefinitiva a)
        {
            return new Vector3(a.PlanoX ? a.lado == LadoDefinitivo.Oeste ? r.rect.xMin : r.rect.xMax : a.centro, 0,
                a.PlanoX ? a.centro : a.lado == LadoDefinitivo.Frente ? r.rect.yMin : r.rect.yMax);
        }
        public float GiroAcceso(LadoDefinitivo lado) => lado == LadoDefinitivo.Oeste ? 90 : lado == LadoDefinitivo.Este ? -90 : lado == LadoDefinitivo.Frente ? 0 : 180;
    }
}
