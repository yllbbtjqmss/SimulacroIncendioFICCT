using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class PersonaEvacuando : MonoBehaviour
{
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    NavMeshAgent agente;
    Vector3 positionCuerpo;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        positionCuerpo = cuerpo.localPosition;
    }

    public void Evacuar()
    {
        if(puntoEncuentro!=null) EvacuarHacia(puntoEncuentro.position);
    }
    public bool EvacuarHacia(Vector3 destino) => agente!=null && agente.enabled && agente.isOnNavMesh && agente.SetDestination(destino);
    public void ConfigurarEncuentro(Transform destino) { puntoEncuentro=destino; }

    void Update()
    {
        float rapidez = agente.enabled && agente.isOnNavMesh?agente.velocity.magnitude / Mathf.Max(0.01f,agente.speed):0;
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;      
        cuerpo.localPosition = positionCuerpo + Vector3.up * rebote;
    }
}
