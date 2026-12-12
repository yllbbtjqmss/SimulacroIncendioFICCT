using UnityEngine;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace FICCT
{
    // Aproximaciones para el simulador; NO es un levantamiento arquitectónico.
    [CreateAssetMenu(menuName = "FICCT/Configuracion del escenario")]
    public class FICCTConfiguracion : ScriptableObject
    {
        // Sin inicializador de instancia: un asset anterior debe seguir siendo v0.
        public const int VersionDefinitivaActual = 1;
        [HideInInspector] public int versionDefinitiva;
        [Header("Metros aproximados (los mínimos preservan la circulación)")]
        [HideInInspector, Min(8)] public float anchoAula = 8;
        [HideInInspector, Min(10)] public float largoAula = 10;
        [HideInInspector, Min(3.2f)] public float alturaInterior = 3.2f;
        [HideInInspector, Min(3.5f)] public float separacionPisos = 3.5f;
        [Header("Definitiva — espesor de tabiques")]
        [Range(0.15f, 0.25f)] public float grosorPared = 0.2f;
        [HideInInspector, Min(3)] public float anchoPasillo = 3;
        [HideInInspector, Range(1.1f, 1.4f)] public float anchoPuerta = 1.1f;
        [HideInInspector, Range(2.15f, 2.4f)] public float altoPuerta = 2.15f;
        [Header("Mobiliario")]
        [HideInInspector, Range(1, 3)] public int sillasPorMesa = 3;
        [Header("Campos heredados — no usados por el plano definitivo")]
        [HideInInspector] public Vector3 posicionAuditorio = new Vector3(-24, 0, 40);
        [HideInInspector] public float giroAuditorio;
        [Header("Inicio seguro: corredor del cuarto piso")]
        [HideInInspector, Range(0, 4)] public int pisoInicialJugador = 4;
        [HideInInspector] public bool hornearNavMeshAlGenerar;

        [Header("Correcciones: acceso académico y oficinas superiores")]
        [Range(0.8f, 0.9f)] public float anchoHojaMampara = 0.85f;
        [Range(2.1f, 2.2f)] public float alturaHojaMampara = 2.15f;
        [Range(85, 90)] public float anguloMampara = 90;
        [HideInInspector, Range(3, 3.6f)] public float profundidadOficinaLateral = 3.4f;
        [HideInInspector, Range(2.8f, 3.4f)] public float anchoOficinaLateral = 3.2f;

        [Header("Auditorio frontal del cuarto piso (no cuenta como laboratorio)")]
        [Range(4, 14)] public int filasAuditorio = 10;
        [Range(4, 8)] public int columnasAuditorio = 8;
        [HideInInspector, Range(0.76f, 0.9f)] public float separacionAsientosAuditorio = 0.78f;
        [HideInInspector, Range(1, 1.25f)] public float separacionFilasAuditorio = 1.05f;
        [Range(0.12f, 0.24f)] public float alturaTarimaAuditorio = 0.18f;

        [Header("Distribucion definitiva 236 — proporciones aproximadas, NO medidas reales")]
        [Range(24, 28)] public float anchoRectangulo = 24.8f;
        [Range(12, 16)] public float fondoSectorFrontal = 14;
        [Range(14, 16)] public float fondoHallDefinitivo = 14;
        [Range(12.5f, 14)] public float moduloAcademico = 12.5f;
        [Range(8, 10)] public float fondoServiciosPosteriores = 8;
        [Range(3.3f, 3.5f)] public float alturaDefinitiva = 3.4f;
        [Range(3.8f, 4.2f)] public float entrepisoDefinitivo = 3.8f;
        [Range(1.4f, 1.6f)] public float pasoFilasSalon = 1.45f;
        [Range(0.85f, 1)] public float pasoPupitresSalon = 0.9f;
        public bool puertasOficinasFrontalesDeVidrio = true;

        public FICCTPlanoDefinitivo PlanoDefinitivo() => new FICCTPlanoDefinitivo(this);

        public sealed class ReglaDefinitiva
        {
            public readonly string campo;
            public readonly float minimo, maximo, inicial;
            public ReglaDefinitiva(string nombre, float min, float max, float defecto)
            { campo=nombre; minimo=min; maximo=max; inicial=defecto; }
            public float Leer(FICCTConfiguracion c) => Convert.ToSingle(typeof(FICCTConfiguracion).GetField(campo).GetValue(c), CultureInfo.InvariantCulture);
            public void Escribir(FICCTConfiguracion c, float valor)
            {
                var f=typeof(FICCTConfiguracion).GetField(campo);
                if(f.FieldType==typeof(int)) f.SetValue(c,(int)valor); else f.SetValue(c,valor);
            }
        }

        // Exactamente el dominio anterior; compartido por diagnostico y migracion.
        static readonly ReglaDefinitiva[] reglasDefinitivas = {
            new ReglaDefinitiva(nameof(anchoRectangulo),24,28,24.8f),
            new ReglaDefinitiva(nameof(fondoSectorFrontal),12,16,14),
            new ReglaDefinitiva(nameof(fondoHallDefinitivo),14,16,14),
            new ReglaDefinitiva(nameof(moduloAcademico),12.5f,14,12.5f),
            new ReglaDefinitiva(nameof(fondoServiciosPosteriores),8,10,8),
            new ReglaDefinitiva(nameof(alturaDefinitiva),3.3f,3.5f,3.4f),
            new ReglaDefinitiva(nameof(entrepisoDefinitivo),3.8f,4.2f,3.8f),
            new ReglaDefinitiva(nameof(grosorPared),0.15f,0.25f,0.2f),
            new ReglaDefinitiva(nameof(anchoHojaMampara),0.8f,0.9f,0.85f),
            new ReglaDefinitiva(nameof(alturaHojaMampara),2.1f,2.2f,2.15f),
            new ReglaDefinitiva(nameof(anguloMampara),85,90,90),
            new ReglaDefinitiva(nameof(pasoFilasSalon),1.4f,1.6f,1.45f),
            new ReglaDefinitiva(nameof(filasAuditorio),4,14,10),
            new ReglaDefinitiva(nameof(columnasAuditorio),4,8,8),
            new ReglaDefinitiva(nameof(pasoPupitresSalon),0.85f,1,0.9f),
            new ReglaDefinitiva(nameof(alturaTarimaAuditorio),0.12f,0.24f,0.18f)
        };
        public static IEnumerable<ReglaDefinitiva> ReglasDefinitivas => reglasDefinitivas;
        static string Numero(float v) => v.ToString("R",CultureInfo.InvariantCulture);
        public List<string> ErroresDefinitivos()
        {
            var errores=new List<string>();
            foreach(var r in reglasDefinitivas)
            {
                float v=r.Leer(this);
                if(float.IsNaN(v) || float.IsInfinity(v) || v<r.minimo || v>r.maximo)
                    errores.Add(r.campo+"="+Numero(v)+"; permitido ["+Numero(r.minimo)+", "+Numero(r.maximo)+"] (finito)");
            }
            if(!float.IsNaN(entrepisoDefinitivo) && !float.IsNaN(alturaDefinitiva) &&
                entrepisoDefinitivo-alturaDefinitiva<0.4f-0.0001f)
                errores.Add("entrepisoDefinitivo-alturaDefinitiva="+Numero(entrepisoDefinitivo-alturaDefinitiva)+
                    " ("+Numero(entrepisoDefinitivo)+"-"+Numero(alturaDefinitiva)+"); requerido >=0.3999 m");
            return errores;
        }

        // Se invoca SOLO sobre una copia candidata, con campos presentes en el
        // archivo guardado, no con SerializedObject (que incluye campos ausentes).
        // No se convierten anchoAula/largoAula/alturaInterior/separacionPisos.
        public List<string> MigrarDefinitiva(ISet<string> camposGuardados)
        {
            if(versionDefinitiva<0 || versionDefinitiva>VersionDefinitivaActual)
                throw new InvalidOperationException("Version definitiva no soportada: "+versionDefinitiva);
            var cambios=new List<string>();
            if(versionDefinitiva==VersionDefinitivaActual) return cambios;
            foreach(var r in reglasDefinitivas)
            {
                float previo=r.Leer(this);
                if(!camposGuardados.Contains(r.campo))
                {
                    if(float.IsNaN(previo) || float.IsInfinity(previo) || previo<r.minimo || previo>r.maximo)
                    {
                        r.Escribir(this,r.inicial);
                        cambios.Add(r.campo+": ausente en disco; cargado="+Numero(previo)+" -> "+Numero(r.inicial));
                    }
                    else cambios.Add(r.campo+": ausente en disco; conservar valor cargado valido="+Numero(previo));
                }
                else if(r.campo==nameof(moduloAcademico) && Math.Abs(previo-11.2f)<0.00001f)
                {
                    r.Escribir(this,r.inicial);
                    cambios.Add("moduloAcademico: prototipo v0 11.2 -> 12.5 (minimo definitivo)");
                }
            }
            // Respetar altura personalizada valida si el entrepiso aun no existia.
            if(!camposGuardados.Contains(nameof(entrepisoDefinitivo)) &&
                alturaDefinitiva>=3.3f && alturaDefinitiva<=3.5f && entrepisoDefinitivo-alturaDefinitiva<0.4f-0.0001f)
            {
                entrepisoDefinitivo=alturaDefinitiva+0.4f;
                cambios.Add("entrepisoDefinitivo ausente ajustado a alturaDefinitiva+0.4="+Numero(entrepisoDefinitivo));
            }
            if(!camposGuardados.Contains(nameof(puertasOficinasFrontalesDeVidrio)))
                cambios.Add("puertasOficinasFrontalesDeVidrio: conservar valor cargado="+puertasOficinasFrontalesDeVidrio);
            var errores=ErroresDefinitivos();
            if(errores.Count>0) throw new InvalidOperationException("Migracion detenida: valores explicitos invalidos; no se sobrescriben personalizaciones.\n"+string.Join("\n",errores));
            versionDefinitiva=VersionDefinitivaActual;
            cambios.Add("versionDefinitiva: 0 -> "+VersionDefinitivaActual);
            return cambios;
        }

        public float Modulo => largoAula + 0.4f;
        public float CentroAla => anchoPasillo / 2 + grosorPared / 2 + anchoAula / 2;
        public float BordeEdificio => CentroAla + anchoAula / 2 + grosorPared / 2;
        public float FinAulas => 2 + Modulo * 4;
        public float FinEdificio => FinAulas + 8;
        public float CentroModulo(int indice) => 2 + largoAula / 2 + indice * Modulo;

        public void Comprobar()
        {
            if (anchoAula < 8 || largoAula < 10 || anchoPasillo < 3 ||
                alturaInterior < 3.2f || separacionPisos < alturaInterior + 0.2f ||
                separacionPisos > 4.2f || anchoAula > 11 || largoAula > 13 ||
                anchoPasillo > 5 || sillasPorMesa < 1 || sillasPorMesa > 3 ||
                grosorPared < 0.15f || grosorPared > 0.25f ||
                anchoPuerta < 1.1f || anchoPuerta > 1.4f || altoPuerta < 2.15f || altoPuerta > 2.4f ||
                pisoInicialJugador < 0 || pisoInicialJugador > 4 || filasAuditorio < 4 || filasAuditorio > 14 ||
                columnasAuditorio < 4 || columnasAuditorio > 8 || separacionAsientosAuditorio < 0.76f || separacionAsientosAuditorio > 0.9f ||
                separacionFilasAuditorio < 1 || separacionFilasAuditorio > 1.25f || alturaTarimaAuditorio < 0.12f || alturaTarimaAuditorio > 0.24f)
                throw new System.InvalidOperationException("Configuración fuera del rango de diseño. Consulte LEEME_FICCT.md.");
            if (posicionAuditorio.x > -20 || posicionAuditorio.x < -32 ||
                posicionAuditorio.z < 30 || posicionAuditorio.z > 49 ||
                Mathf.Abs(posicionAuditorio.y) > 0.01f || Mathf.Abs(giroAuditorio) > 10)
                throw new System.InvalidOperationException("Ubique el auditorio en la zona reservada: X [-32,-20], Y 0, Z [30,49], giro +/-10 grados.");
            float angulo = giroAuditorio * Mathf.Deg2Rad;
            float extremoEste = posicionAuditorio.x + 6.6f * Mathf.Abs(Mathf.Cos(angulo)) + 8.1f * Mathf.Abs(Mathf.Sin(angulo));
            if (extremoEste > -BordeEdificio - 2)
                throw new System.InvalidOperationException("El auditorio se aproxima demasiado al edificio. Desplácelo hacia -X para dejar dos metros libres.");
        }
    }
}
