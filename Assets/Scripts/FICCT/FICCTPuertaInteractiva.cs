using UnityEngine;
using UnityEngine.InputSystem;

namespace FICCT
{
    // No genera arquitectura. Reconfigura hojas editables y permite E al mirar
    // cualquier collider hijo de la puerta. No altera el controlador docente.
    public sealed class FICCTPuertaInteractiva : MonoBehaviour
    {
        public Transform[] hojas;
        public float[] angulos;
        public bool abierta = true;
        public bool bloqueada;
        public void Aplicar()
        {
            if (hojas == null || angulos == null) return;
            for (int i = 0; i < hojas.Length && i < angulos.Length; i++)
                if (hojas[i] != null) hojas[i].localRotation = Quaternion.Euler(0, abierta ? angulos[i] : 0, 0);
        }
        void OnValidate() { Aplicar(); }
        void Update()
        {
            if (bloqueada || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
            var cam = Camera.main;
            if (cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<FICCTPuertaInteractiva>() == this)
            { abierta = !abierta; Aplicar(); Physics.SyncTransforms(); }
        }
    }
}
