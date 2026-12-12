using UnityEngine;

namespace FICCT
{
    public sealed class FICCTEdificioDefinitivo : MonoBehaviour
    {
        public int version = 2;
        public FICCTConfiguracion configuracion;
        [TextArea] public string referencia = FICCTPlanoDefinitivo.ReferenciaCroquis+". +X parqueo, -X plaza, +Z fondo. Croquis no a escala, sin certificacion de evacuacion.";
        void OnDrawGizmosSelected()
        {
            if(configuracion==null) return;
            float largo=configuracion.fondoSectorFrontal+configuracion.fondoHallDefinitivo+4*configuracion.moduloAcademico+configuracion.fondoServiciosPosteriores;
            Gizmos.color=Color.green;
            Gizmos.DrawWireCube(new Vector3(0,2*configuracion.entrepisoDefinitivo,largo/2),new Vector3(configuracion.anchoRectangulo,4*configuracion.entrepisoDefinitivo+configuracion.alturaDefinitiva,largo));
            Gizmos.color=Color.red; Gizmos.DrawLine(new Vector3(0,0.1f,-2),new Vector3(6,0.1f,-2));
            Gizmos.color=Color.blue; Gizmos.DrawLine(new Vector3(0,0.1f,-2),new Vector3(0,0.1f,4));
        }
    }
}
