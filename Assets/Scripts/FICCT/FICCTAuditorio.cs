using UnityEngine;

namespace FICCT
{
    // Datos de geometría editable, no genera contenido durante Play.
    public class FICCTAuditorio : MonoBehaviour
    {
        public float ancho;
        public float fondo;
        public int filas;
        public int columnas;
        public float pasoColumnas;
        public float pasoFilas;
        public float primeraFila;
        public Transform accesoConservado;
    }
}
