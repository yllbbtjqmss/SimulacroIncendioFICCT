using UnityEngine;

namespace FICCT
{
    public enum TipoElementoFICCT
    {
        Nivel, Aula, Bano, Descanso, Ascensor, TramoEscalera,
        SalidaVirtual, Plazuela, PuertaAula, Pizarra, Computadora, Punto,
        // Agregar al final: los valores anteriores ya están serializados en la escena.
        FrenteAscensor, ParedAscensores, BotoneraAscensor, OficinaLateral,
        PuertaVidrioOficina, MamparaAcademica, HojaMampara,
        OficinaVidriada, HallRedistribuido, Auditorio, AsientoAuditorio,
        TarimaAuditorio, MesaCeremonias, PodioAuditorio, RejillaEscalera,
        EscaleraFrontal, AccesoAuditorio,
        SectorSurAscensores, TerrazaSectorSur, OficinaSectorSur
    }

    // Metadatos editables: la validación no depende sólo de nombres en la jerarquía.
    public class FICCTElemento : MonoBehaviour
    {
        public TipoElementoFICCT tipo;
        public int piso;
        public int numero;
        public bool laboratorio;
        public string descripcion;
        public FICCTConfiguracion configuracion;

        void OnDrawGizmosSelected()
        {
            if (tipo != TipoElementoFICCT.Punto && tipo != TipoElementoFICCT.SalidaVirtual) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.25f);
            Gizmos.DrawRay(transform.position, transform.forward);
        }
    }
}
