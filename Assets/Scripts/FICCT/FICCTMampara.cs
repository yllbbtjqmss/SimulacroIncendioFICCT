using UnityEngine;
using UnityEngine.InputSystem;

namespace FICCT
{
    public enum AperturaMampara {
        [InspectorName("D - todas cerradas")] TodasCerradas,
        [InspectorName("A - par izquierdo abierto")] ParIzquierdoAbierto,
        [InspectorName("B - par derecho abierto")] ParDerechoAbierto,
        [InspectorName("C - ambos pares abiertos")] AmbosParesAbiertos
    }

    // Sólo configura puertas ya construidas. No genera objetos ni añade interacción.
    [ExecuteAlways]
    public class FICCTMampara : MonoBehaviour
    {
        public AperturaMampara apertura = AperturaMampara.ParIzquierdoAbierto;
        [Range(85, 90)] public float anguloApertura = 90;
        public float anchoHoja = 0.85f;
        public float alturaHoja = 2.15f;
        public Transform[] pivotes = new Transform[4];

        public bool ParAbierto(int par)
        {
            return apertura == AperturaMampara.AmbosParesAbiertos ||
                (par == 0 && apertura == AperturaMampara.ParIzquierdoAbierto) ||
                (par == 1 && apertura == AperturaMampara.ParDerechoAbierto);
        }

        [ContextMenu("Aplicar configuración de apertura")]
        public void AplicarApertura()
        {
            if (pivotes == null || pivotes.Length != 4) return;
            for (int i = 0; i < 4; i++)
            {
                if (pivotes[i] == null) continue;
                bool abierto = ParAbierto(i / 2);
                // Izquierda: +X gira hacia -Z; derecha: -X gira hacia -Z.
                float giro = abierto ? Mathf.Clamp(anguloApertura, 85, 90) * (i % 2 == 0 ? 1 : -1) : 0;
                pivotes[i].localRotation = Quaternion.Euler(0, giro, 0);
            }
        }

        void OnValidate() { AplicarApertura(); }
        public void Interactuar()
        {
            apertura=apertura==AperturaMampara.TodasCerradas?AperturaMampara.ParIzquierdoAbierto:
                apertura==AperturaMampara.ParIzquierdoAbierto?AperturaMampara.ParDerechoAbierto:
                apertura==AperturaMampara.ParDerechoAbierto?AperturaMampara.AmbosParesAbiertos:AperturaMampara.TodasCerradas;
            AplicarApertura(); Physics.SyncTransforms();
        }
        void Update()
        {
            if(FICCT.Jugabilidad.InteraccionFICCT.ControlExclusivo) return;
            if (!Application.isPlaying || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
            var cam = Camera.main;
            if (cam == null || !Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<FICCTMampara>() != this) return;
            Interactuar();
        }
    }
}
