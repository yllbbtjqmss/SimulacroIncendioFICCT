using UnityEngine;
using UnityEngine.AI;

namespace FICCT.Jugabilidad
{
    // Solo presentacion: nunca escribe en el agente, colliders o estado de rescate.
    public sealed class AnimacionPersonaFICCT : MonoBehaviour
    {
        public const int VersionModelo=1;
        public int version=VersionModelo;
        public float altura=1.7f;
        public bool femenina;
        public int perfilInstitucional;
        public Transform torso,brazoIzquierdo,brazoDerecho,codoIzquierdo,codoDerecho;
        public Transform musloIzquierdo,musloDerecho,rodillaIzquierda,rodillaDerecha,pieIzquierdo,pieDerecho;
        NavMeshAgent agente;
        PersonaSimulacroFICCT persona;
        float fase,velocidad,herida;
        public float VelocidadVisual => velocidad;

        void Awake()
        {
            agente=GetComponentInParent<NavMeshAgent>();
            persona=GetComponentInParent<PersonaSimulacroFICCT>();
            fase=persona!=null?persona.indice*.73f:0;
            herida=persona!=null && persona.tipo==TipoPersonaFICCT.Rescatable && !persona.Ayudada?1:0;
        }
        void LateUpdate()
        {
            if(agente==null || torso==null) return;
            var v=agente.enabled && agente.isOnNavMesh?agente.velocity:Vector3.zero;
            float real=new Vector2(v.x,v.z).magnitude;
            velocidad=Mathf.Lerp(velocidad,real,1-Mathf.Exp(-12*Time.deltaTime));
            bool espera=persona!=null && persona.tipo==TipoPersonaFICCT.Rescatable && !persona.Ayudada && !persona.ASalvo;
            herida=Mathf.MoveTowards(herida,espera?1:0,Time.deltaTime*3);
            // Distancia real, no speed deseado ni reloj: al detenerse cesa el paso.
            fase+=real*Time.deltaTime/(altura*.85f)*Mathf.PI*2;
            AplicarPose(fase,velocidad,herida,Time.time);
        }
        public void AplicarPose(float ciclo,float rapidez,float agachada,float reloj)
        {
            if(torso==null || pieDerecho==null) return;
            float movimiento=Mathf.Clamp01(rapidez/.35f)*(1-agachada);
            float correr=Mathf.InverseLerp(1.7f,3.4f,rapidez);
            float s=Mathf.Sin(ciclo),c=Mathf.Cos(ciclo);
            float bajo=altura*(.03f*movimiento+.13f*agachada);
            transform.localPosition=new Vector3(0,-bajo,0);
            float z=altura*Mathf.Lerp(.10f,.16f,correr)*movimiento;
            float levantar=altura*Mathf.Lerp(.045f,.075f,correr)*movimiento;
            Pierna(musloIzquierdo,rodillaIzquierda,pieIzquierdo,s*z,Mathf.Max(0,c)*levantar,bajo);
            Pierna(musloDerecho,rodillaDerecha,pieDerecho,-s*z,Mathf.Max(0,-c)*levantar,bajo);
            // Respiracion solo en el torso: nunca hace flotar los pies.
            torso.localScale=new Vector3(1,1+Mathf.Sin(reloj*2.1f)*.004f,1);
            torso.localRotation=Quaternion.Euler(correr*8*movimiento+agachada*22,0,Mathf.Sin(ciclo)*movimiento*1.5f);
            float swing=Mathf.Lerp(22,42,correr)*s*movimiento;
            brazoIzquierdo.localRotation=Quaternion.Euler(swing-agachada*30,0,-5);
            brazoDerecho.localRotation=Quaternion.Euler(-swing-agachada*30,0,5);
            codoIzquierdo.localRotation=Quaternion.Euler(-Mathf.Lerp(8,65,correr)*movimiento-agachada*45,0,0);
            codoDerecho.localRotation=codoIzquierdo.localRotation;
        }
        void Pierna(Transform muslo,Transform rodilla,Transform pie,float adelante,float alzar,float bajo)
        {
            float a=altura*.24f,b=altura*.23f;
            float y=altura*.03f+alzar-(altura*.50f-bajo);
            float distancia=Mathf.Clamp(Mathf.Sqrt(y*y+adelante*adelante),.001f,a+b-.00001f);
            float flexion=Mathf.Acos(Mathf.Clamp((distancia*distancia-a*a-b*b)/(2*a*b),-1,1));
            float angulo=Mathf.Atan2(-adelante,-y)-Mathf.Atan2(b*Mathf.Sin(flexion),a+b*Mathf.Cos(flexion));
            muslo.localRotation=Quaternion.Euler(angulo*Mathf.Rad2Deg,0,0);
            rodilla.localRotation=Quaternion.Euler(flexion*Mathf.Rad2Deg,0,0);
            pie.localRotation=Quaternion.Euler(-(angulo+flexion)*Mathf.Rad2Deg,0,0);
        }
    }
}
