using UnityEngine;

namespace FICCT
{
    public enum ClasePiezaDefinitiva { Muro, Suelo, Techo, Marco, Vidrio, Puerta, Mueble, Rampa, Baranda, Columna, Ascensor, Rejilla }
    public sealed class FICCTPiezaDefinitiva : MonoBehaviour
    {
        public ClasePiezaDefinitiva clase;
        public string conjunto;
        public int nivel;
    }
}
