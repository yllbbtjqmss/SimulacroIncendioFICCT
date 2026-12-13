using UnityEngine;

namespace FICCT.Jugabilidad
{
    [DisallowMultipleComponent]
    public sealed class DatosPersonaFICCT : MonoBehaviour
    {
        public CategoriaPersonaFICCT categoria=CategoriaPersonaFICCT.Estudiante;
        public string nombreVisible="Estudiante";
        public int Puntaje => MarcadorPuntajeFICCT.Valor(categoria);
        public bool YaPuntuada { get; private set; }
        internal void Reiniciar() { YaPuntuada=false; }
        internal void ConfirmarLlegada() { YaPuntuada=true; }
    }
}
