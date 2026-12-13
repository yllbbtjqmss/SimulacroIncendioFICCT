using System;
using System.Collections.Generic;

namespace FICCT.Jugabilidad
{
    // Categoria institucional independiente de Normal/Rescatable/Desorientada.
    public enum CategoriaPersonaFICCT { Estudiante=0,Docente=1,Decano=2 }

    // Modelo de datos puro: no conoce escenas, agentes ni UI.
    public sealed class MarcadorPuntajeFICCT
    {
        readonly HashSet<string> procesadas=new HashSet<string>(StringComparer.Ordinal);
        public int Total { get; private set; }
        public int Estudiantes { get; private set; }
        public int Docentes { get; private set; }
        public bool Decano { get; private set; }
        public static int Valor(CategoriaPersonaFICCT categoria)
        {
            switch(categoria)
            {
                case CategoriaPersonaFICCT.Estudiante: return 50;
                case CategoriaPersonaFICCT.Docente: return 80;
                case CategoriaPersonaFICCT.Decano: return 100;
                default: throw new ArgumentOutOfRangeException(nameof(categoria));
            }
        }
        public bool Registrar(string id,CategoriaPersonaFICCT categoria)
        {
            if(string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Identificador vacio.",nameof(id));
            int valor=Valor(categoria); // Validar antes de consumir el identificador.
            if(!procesadas.Add(id)) return false;
            Total+=valor;
            if(categoria==CategoriaPersonaFICCT.Estudiante) Estudiantes++;
            else if(categoria==CategoriaPersonaFICCT.Docente) Docentes++;
            else Decano=true;
            return true;
        }
        public void Reiniciar() { procesadas.Clear(); Total=Estudiantes=Docentes=0; Decano=false; }
        public string Clasificacion(int maximo)
        {
            float proporcion=maximo>0?(float)Total/maximo:0;
            return proporcion>=.9f?"Evacuación excelente":proporcion>=.7f?"Evacuación destacada":proporcion>=.4f?"Evacuación aceptable":"Evacuación deficiente";
        }
    }
}
