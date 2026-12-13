using UnityEngine;
using UnityEngine.InputSystem;

//Movimiento del jugador

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;
    [SerializeField] InputActionReference accionAgacharse;
    [Header("Agachado (aditivo)")]
    [SerializeField] float alturaAgachado=1.1f;
    [SerializeField] float velocidadAgachado=1.6f;
    [SerializeField] float rapidezAgachado=4;
    public bool Agachado { get; private set; }
    public Vector2 EntradaActual { get; private set; }
    public CollisionFlags UltimaColision { get; private set; }
    float alturaNormal;
    Vector3 camaraNormal;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float gravedad = -20f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        // A FPS altos el desplazamiento por frame puede ser < 1 mm.
        // No descartarlo: la velocidad debe ser independiente del framerate.
        controlador.minMoveDistance=0;
        alturaNormal=controlador.height; camaraNormal=camara.localPosition;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        if(accionAgacharse!=null) accionAgacharse.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        ActualizarAgachado(accionAgacharse!=null?accionAgacharse.action.IsPressed():Keyboard.current!=null && Keyboard.current.cKey.isPressed,Time.deltaTime);
        Mirar();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        EntradaActual=entrada;
        float velocidad = Agachado?velocidadAgachado:accionCorrer.action.IsPressed() ? velocidadCorrer : velocidadCaminar;

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        UltimaColision=controlador.Move(movimiento * Time.deltaTime);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        if(controlador==null) controlador=GetComponent<CharacterController>();
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }

    public void ActualizarAgachado(bool solicitado,float dt)
    {
        if(controlador==null) return;
        bool bloqueado=false;
        if(!solicitado && controlador.height<alturaNormal-0.01f)
        {
            float r=controlador.radius*0.98f;
            // Comprobar solo el volumen NUEVO sobre la cabeza agachada.
            // No confundir el contacto/skinWidth con el suelo con un techo.
            var a=transform.position+Vector3.up*Mathf.Max(r+0.05f,controlador.height-r);
            var b=transform.position+Vector3.up*(alturaNormal-r);
            foreach(var c in Physics.OverlapCapsule(a,b,r,~0,QueryTriggerInteraction.Ignore))
                if(!c.transform.IsChildOf(transform)) { bloqueado=true; break; }
        }
        Agachado=solicitado || bloqueado;
        controlador.height=Mathf.MoveTowards(controlador.height,Agachado?alturaAgachado:alturaNormal,rapidezAgachado*dt);
        var centro=controlador.center; centro.y=controlador.height/2; controlador.center=centro;
        var destino=camaraNormal+Vector3.down*(alturaNormal-controlador.height);
        camara.localPosition=Vector3.Lerp(camara.localPosition,destino,Mathf.Clamp01(rapidezAgachado*dt*3));
    }
}
