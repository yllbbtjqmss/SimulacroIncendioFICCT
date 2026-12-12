using UnityEngine;
namespace FICCT.Jugabilidad
{
    public sealed class SenalFICCT : MonoBehaviour
    {
        public PartidaFICCT partida;
        public SalidaFICCT salida;
        public Renderer soporte;
        public int Estado { get; private set; }
        MaterialPropertyBlock bloque;
        void Start() { ActualizarEstado(); }
        public void ActualizarEstado()
        {
            Estado=salida.bloqueada?2:partida.HayAlarma?1:0;
            if(bloque==null) bloque=new MaterialPropertyBlock();
            soporte.GetPropertyBlock(bloque); bloque.SetFloat("_Estado",Estado); soporte.SetPropertyBlock(bloque);
        }
    }
}
