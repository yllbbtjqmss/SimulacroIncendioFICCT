using UnityEngine;

namespace FICCT.Jugabilidad
{
    // Referencias de la ampliacion local. No gobierna evacuacion ni reconstruye nada.
    public sealed class OficinaDecanoFICCT : MonoBehaviour
    {
        public Transform salaDocentes,puertaExistente,escritorioExistente,sillaDecanoExistente,sillaVisita;
        public PersonaSimulacroFICCT decano;
        public Vector3 posicionInicialDecano;
    }
}
