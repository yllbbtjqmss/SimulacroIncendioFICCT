using UnityEngine;
namespace FICCT.Jugabilidad
{
    public enum TipoObjetivoFICCT { Pulsador,Extintor }
    public sealed class ObjetivoFICCT : MonoBehaviour
    {
        public TipoObjetivoFICCT tipo;
        public Transform modelo;
    }
}
