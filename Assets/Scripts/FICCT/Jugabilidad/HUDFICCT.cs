using TMPro;
using UnityEngine;

namespace FICCT.Jugabilidad
{
    public sealed class HUDFICCT : MonoBehaviour
    {
        public PartidaFICCT partida;
        public TMP_Text reloj,estado,rescates,evacuados,alarma,extintor,contexto,objetivo,notificacion,resumen,titulo;
        public GameObject panelResultados;
        float revision;
        void Start() { panelResultados.SetActive(false); }
        void Update()
        {
            revision-=Time.unscaledDeltaTime; if(revision>0) return; revision=0.1f;
            reloj.text=Formato(partida.Tiempo);
            estado.text=partida.Pausada?"PAUSA — Escape para continuar":partida.Estado.ToString().ToUpperInvariant();
            rescates.text="PERSONAS RESCATADAS: "+partida.Rescatados+"/3";
            evacuados.text="EVACUADAS: "+partida.Evacuados+"/"+partida.personas.Length;
            alarma.text="ALARMA: "+(partida.HayAlarma?"ACTIVADA":"PENDIENTE")+"\nPULSADOR: "+(partida.PulsadorCompletado?"COMPLETADO":"PENDIENTE");
            extintor.text=partida.interaccion.Equipado?"EXTINTOR — "+Mathf.CeilToInt(100*partida.interaccion.Carga/partida.interaccion.capacidad)+" %":"";
            contexto.text=partida.Finalizada?"":partida.interaccion.Contexto+(partida.interaccion.EnHumo?"\nHumo peligroso. Manten C para agacharte.":"");
            objetivo.text=partida.Finalizada?"":partida.Objetivo;
            notificacion.text=partida.Finalizada?"":partida.Notificacion;
        }
        public static string Formato(float tiempo) => ((int)tiempo/60).ToString("00")+":"+((int)tiempo%60).ToString("00");
        public void MostrarResultados()
        {
            titulo.text=partida.Estado==EstadoSimulacro.Victoria?"EVACUACIÓN EXITOSA":"SIMULACRO FALLIDO";
            titulo.color=partida.Estado==EstadoSimulacro.Victoria?new Color(0.2f,1,0.55f):new Color(1,0.3f,0.3f);
            resumen.text="Tiempo total: "+Formato(partida.Tiempo)+"\nPersonas rescatadas: "+partida.Rescatados+" / 3"+
                "\nPersonas evacuadas: "+partida.Evacuados+" / "+partida.personas.Length+
                "\nMisiones completadas: "+(partida.PulsadorCompletado?1:0)+" / 1"+
                "\nPulsador: "+(partida.PulsadorCompletado?"COMPLETADO":"PENDIENTE")+
                "\nVida restante: "+Mathf.CeilToInt(partida.salud.VidaActual)+" / 100\n\n"+partida.MotivoFinal+"\n\nR: reiniciar";
            panelResultados.SetActive(true); panelResultados.transform.SetAsLastSibling();
        }
    }
}
