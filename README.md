# Simulacro de Incendio — FICCT 236

Videojuego educativo en primera persona que recrea el módulo 236 de la FICCT y plantea una evacuación ante un incendio. El jugador debe activar la alarma, ayudar a las personas heridas y llegar con vida al punto de encuentro, utilizando el extintor y las rutas disponibles.

- **Evaluación:** segundo parcial de Programación Gráfica.
- **Estudiante:** Angelica Yandira Vásquez Cordero.
- **Universidad:** Universidad Autónoma Gabriel René Moreno.
- **Facultad:** Facultad de Ingeniería en Ciencias de la Computación y Telecomunicaciones.
- **Unity:** 6.4, versión **6000.4.9f1**.
- **Escena principal:** [Assets/Scenes/FICCT236.unity](Assets/Scenes/FICCT236.unity).

## Ejecutable y video de demostración

| Recurso | Estado | Descarga |
|---|---|---|
| Ejecutable Windows x86-64 | Compilación final nativa, sin modo Development, de la versión final del proyecto: 24 personajes animados, Decanato, puntuación y seis pulsadores. 55,8 MiB. | [SimulacroIncendioFICCT_Windows.zip](https://github.com/yllbbtjqmss/SimulacroIncendioFICCT/releases/download/v1.0/SimulacroIncendioFICCT_Windows.zip) |
| Video de presentación | **2 minutos y 33 segundos**; MP4/H.264, 1920 × 1080, 30 FPS y audio del videojuego. 76,6 MiB. | [SimulacroIncendioFICCT_Presentacion.mp4](https://github.com/yllbbtjqmss/SimulacroIncendioFICCT/releases/download/v1.0/SimulacroIncendioFICCT_Presentacion.mp4) |

Ambos recursos son archivos descargables de la **[Release v1.0](https://github.com/yllbbtjqmss/SimulacroIncendioFICCT/releases/tag/v1.0)**; no están dentro del código fuente del repositorio. Para jugar, extraer **toda** la carpeta del ZIP en Windows y ejecutar `SimulacroIncendioFICCT.exe`: **no requiere instalar Unity**.

## Características del escenario

La escena incluye **planta baja y cuatro pisos superiores**, con aulas, laboratorios de computación, escaleras que comunican los niveles, oficinas y baños. El Decanato ocupa un sector de `SalaDocentes` en planta baja; la terraza está en el primer piso y el salón auditorio en el cuarto.

Los exteriores contienen plaza, estacionamientos de autos y motos y un punto de encuentro señalizado. Hay dos salidas de evacuación: **principal frontal** y **salida de emergencia hacia la plaza**, en el sector posterior.

Paredes, pisos y mobiliario con collider son sólidos. El jugador utiliza `CharacterController`. Los NPC tienen colliders **Trigger** para detección e interacción: no bloquean físicamente al jugador; su separación durante la navegación depende de la evitación de `NavMeshAgent`. El fuego también utiliza áreas Trigger: se puede atravesar, pero causa daño.

## Controles

| Tecla | Acción |
|---|---|
| W, A, S, D o flechas | Moverse; mantener la dirección deseada. |
| Ratón | Girar la cámara y apuntar. |
| Shift izquierdo | Mantener para correr; no se aplica mientras se está agachado. |
| C | Mantener para agacharse. Al soltar, se incorpora si hay espacio sobre la cabeza. |
| E | Pulsar una vez para activar pulsadores, recoger extintores, ayudar u orientar personas y accionar puertas o mamparas, según el mensaje contextual. |
| Clic izquierdo o Enter | Mantener para descargar el extintor equipado. |
| Esc | Pausar y liberar el cursor; pulsar otra vez para continuar. |
| R | Reiniciar desde la pantalla de resultados. También está disponible el botón **REINICIAR SIMULACRO**. |

Las interacciones con E requieren apuntar al objetivo a **2,7 m o menos desde la cámara**, sin una pared interpuesta. En los pulsadores originales, apuntar a la caja roja; en el del Decanato también se puede apuntar a su placa.

## Cómo se juega

1. **Inicio:** se comienza con **100 de vida** y NPC en actividad. El incendio aparece a los **10 segundos**; desde entonces hay **8 minutos (480 segundos)** para completar los objetivos.
2. **Fuego y humo:** los focos crecen durante **25 segundos**. La propagación intenta activar otro foco a los **25 segundos del incendio** y después cada **12 segundos**, evitando al jugador y a los NPC. Hay hasta **6 focos activos**, incluido el reservado para bloquear una ruta; la niebla aumenta durante **90 segundos**.
3. **Alarma:** apuntar al pulsador y presionar E ante **[E] Activar alarma**. Antes del incendio pide esperar; al activarlo confirma **¡Alarma activada!**, enciende sirena y luces e inicia la evacuación. La alarma automática suena **30 segundos después del incendio**, pero **no acredita la misión manual**. Las activaciones repetidas no duplican la emergencia.
4. **Evacuación:** los NPC normales buscan salida; los heridos necesitan ayuda y el Decano, orientación. Desde los **25 segundos de la alarma** puede bloquearse la salida principal si existe una alternativa segura y el área está libre. Cambian las señales y se recalculan las rutas; el bloqueo dura **65 segundos desde su aplicación**.
5. **Extintor:** recogerlo con E y mantener clic izquierdo apuntando al foco. Dispone de **20 segundos de carga**, alcance de **4 m** y apaga fuegos pequeños con **2,5 segundos de descarga efectiva**; los grandes obligan a buscar otra ruta. Solo se equipa uno y, al agotarlo, se puede recoger otro.
6. **Supervivencia:** el humo próximo a un foco resta **8 de vida/s de pie** o **3 agachado**, sin acumular zonas superpuestas; la niebla sola no daña. El fuego causa **20 de vida/s**, puede seguir quemando **2 segundos** al salir y sumar su daño al del humo.
7. **Resultado:** activar un pulsador, llevar a los tres heridos y llegar vivo al encuentro concede la victoria. Salud cero o tiempo agotado provocan derrota. El final detiene daño, tiempo y evacuación y muestra el resumen y puntaje. **R** o **REINICIAR SIMULACRO** comienzan otra partida.

## Misiones y objetivos

### Obligatorios para ganar

1. **Activar manualmente un pulsador de alarma**, incluso si ya sonó la alarma automática.
2. **Rescatar a las tres personas heridas:** ayudarlas con E y acompañarlas hasta el punto de encuentro.
3. **Llegar con vida al punto de encuentro.**

Presionar E sobre un herido solo inicia la ayuda: **no acredita todavía el rescate**. Una persona se registra como evacuada cuando llega a la zona de encuentro; si es uno de los tres heridos y fue ayudada, también se registra como rescatada. Cada identificador se contabiliza una sola vez.

### Adicionales

- **Orientar al Decano con E** durante la alarma para que evacúe por una salida disponible. No sustituye a ninguno de los tres heridos.
- Conseguir que lleguen más personas a salvo para aumentar la puntuación.

La victoria **no exige evacuar a los 24 personajes ni alcanzar el puntaje máximo**. La partida termina al cumplirse las condiciones obligatorias y entonces deja de registrar nuevas llegadas.

### Ubicaciones iniciales

| Elemento | Ubicación en la escena |
|---|---|
| Herido `Persona_20` | Planta baja, galería junto a la Biblioteca. |
| Herido `Persona_21` | Primer piso, `Aula_11`. |
| Herido `Persona_22` | Segundo piso, `Aula_21`. |
| Decano `Persona_23` | Planta baja, oficina del Decanato dentro de `SalaDocentes`. |
| Pulsadores `Pulsador_P0` a `Pulsador_P4` | Uno en cada nivel, junto al sector del ascensor y el hall central. |
| `Pulsador_Decanato_PB` | Pared exterior del Decanato, junto a `SalaDocentes/Acceso_Este`, a aproximadamente **1,40 m** del suelo. Caja roja con centro blanco y placa **ALARMA DE INCENDIOS**. |
| Extintores `Extintor_P0` a `Extintor_P4` | Uno por nivel: en PB, pasillo de acceso próximo al Decanato; en los pisos superiores, hall central. |

## Personajes y sistema de puntuación

Los **24 NPC** tienen modelos humanos low poly con variaciones de apariencia y animaciones procedurales de brazos y piernas vinculadas a su velocidad real. Los heridos permanecen agachados hasta recibir ayuda y después se incorporan.

Se distinguen dos clasificaciones independientes:

- **Comportamiento:** 20 normales que realizan actividades y evacúan al sonar la alarma, 3 heridos que siguen al jugador después de recibir ayuda y 1 desorientado —el Decano— que necesita orientación. Las velocidades de evacuación varían entre **1,8 y 3,4 m/s**.
- **Categoría institucional:** determina el valor de cada llegada, no el comportamiento de navegación. Los tres heridos forman parte de los estudiantes.

| Personaje | Cantidad | Puntos por persona | Puntaje total |
|---|---:|---:|---:|
| Decano | 1 | 100 | 100 |
| Docentes | 2 | 80 | 160 |
| Estudiantes | 21 | 50 | 1.050 |
| **Total** | **24** | — | **1.310** |

Los puntos se conceden **únicamente cuando la persona llega a salvo al punto de encuentro**, nunca solo por presionar E. El registro por identificador impide contar dos veces a una misma persona. El HUD muestra total y desglose; los resultados incluyen una clasificación según el porcentaje obtenido.

## Dónde está implementado cada requerimiento

La tabla distingue **código**, **recursos** y **componentes del Inspector**. Las rutas de objetos se expresan desde la raíz `FICCT236` de la escena principal. Los generadores de Editor explican la construcción del escenario; **no se ejecutan para jugar**.

| Requerimiento | Qué hace | Dónde está implementado |
|---|---|---|
| Construcción del edificio | Define la distribución y crea la geometría de los cinco niveles. | [FICCTPlanoDefinitivo.cs](Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs) y [GeneradorDefinitivoFICCT.cs](Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs), `Crear`. Inspector: `Edificio/PlantaBaja` y `Piso_1` a `Piso_4`. |
| Aulas, laboratorios y escaleras | Construye ambientes equipados y conexiones entre pisos. | `Aula` y `Escaleras` en [GeneradorDefinitivoFICCT.cs](Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs). Datos de ambiente en [FICCTAmbienteDefinitivo.cs](Assets/Scripts/FICCT/FICCTAmbienteDefinitivo.cs). |
| Salidas de emergencia | Mantiene dos salidas con puntos de paso y estado de bloqueo. | [SalidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/SalidaFICCT.cs). Inspector: `JugabilidadFICCT/SistemaEvacuacion/SalidaPrincipal` y `SalidaEmergenciaPlaza`. |
| Colisiones de paredes, pisos y objetos | Impide atravesar la geometría sólida. | Inspector: colliders sólidos de `Edificio`, `Exteriores` y mobiliario. Su creación utiliza `BoxCollider` mediante [FICCTObjetos.cs](Assets/Editor/FICCT/FICCTObjetos.cs). |
| Detección de personas | Permite seleccionarlas y detectar su llegada; no constituye una barrera física para el jugador. | Inspector: `CapsuleCollider` de las instancias de [Persona.prefab](Assets/Prefabs/Persona.prefab), sobrescrito como Trigger en la escena; evitación entre agentes mediante `NavMeshAgent`. |
| CharacterController | Resuelve desplazamiento, gravedad y contacto del jugador con superficies. | Inspector: `Jugador/CharacterController`. Código: `Mover` en [ControladorPrimeraPersona.cs](Assets/Scripts/ControladorPrimeraPersona.cs). |
| Primera persona y controles | Movimiento, cámara, carrera y agachado. | `Mirar`, `Mover` y `ActualizarAgachado` en [ControladorPrimeraPersona.cs](Assets/Scripts/ControladorPrimeraPersona.cs); enlaces del Inspector a [InputSystem_Actions.inputactions](Assets/InputSystem_Actions.inputactions). |
| Límites del escenario | Devuelve al inicio al jugador que cae o sale del área permitida. | [LimiteEscenario.cs](Assets/Scripts/LimiteEscenario.cs), `Update`; volumen `limites` configurado en el Inspector de `Jugador`. |
| NavMesh | Representa las superficies navegables del edificio y exteriores. | Inspector: `NavMeshSurface` de la raíz de la escena y sus datos guardados en [EntradaTerrazaP1.asset](Assets/FICCTGenerado/Navegacion/EntradaTerrazaP1.asset). |
| NavMeshAgent | Mueve a cada NPC por caminos válidos, con evitación y velocidades diferentes. | Inspector: `NavMeshAgent` en cada persona; [PersonaEvacuando.cs](Assets/Scripts/Emergencia/PersonaEvacuando.cs), `EvacuarHacia`; [PersonaSimulacroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs), `AsignarDestino`. |
| Actividad antes de la alarma | Desplazamientos y pausas entre puntos de actividad del mismo piso. | [PersonaSimulacroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs), `ActividadNormal`; puntos asignados en el Inspector. |
| Evacuación automática | Comunica la alarma a los NPC y comienza la salida de quienes pueden evacuar sin ayuda. | [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `ActivarAlarma`; [PersonaSimulacroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs), `RecibirAlarma` y `AvanzarEvacuacion`. |
| Comportamientos diferentes | Distingue normales, heridos y desorientado. | `TipoPersonaFICCT`, `PuedeAyudarse` y `Update` en [PersonaSimulacroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs); tipo configurado por NPC en el Inspector. |
| Modelos humanos y animaciones | Construye modelos geométricos y anima marcha, carrera, reposo e incorporación. | [ModelosNPCFICCT.cs](Assets/Editor/FICCT/ModelosNPCFICCT.cs), `Asegurar`; [AnimacionPersonaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/AnimacionPersonaFICCT.cs), `LateUpdate` y `AplicarPose`. |
| Rescate de heridos | E inicia la ayuda; los heridos siguen al jugador y se acreditan al llegar. | [InteraccionFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/InteraccionFICCT.cs), `EjecutarSeleccion`; [PersonaSimulacroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs), `Ayudar` y `SeguirJugador`; [PartidaFICCT.RegistrarPersona](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs). |
| Orientación del Decano | Identifica su categoría y permite ayudarlo durante la emergencia. | [DatosPersonaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/DatosPersonaFICCT.cs), [OficinaDecanoFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/OficinaDecanoFICCT.cs) y [PersonaSimulacroFICCT.Ayudar](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs). Inspector: `JugabilidadFICCT/DecanatoPB_FICCT`. |
| Pulsadores de alarma | Selección por Raycast, mensaje contextual y activación con E a 2,7 m. | [ObjetivoFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/ObjetivoFICCT.cs), [InteraccionFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/InteraccionFICCT.cs), `Seleccionar` y `SolicitarInteraccion`; [PartidaFICCT.ActivarAlarma](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs). Inspector: seis objetos en `JugabilidadFICCT/Pulsadores`, con `BoxCollider` Trigger. |
| Sonidos de fuego y alarma | Reproduce fuego espacial y sirena mediante AudioSource. | [Fuego.wav](Assets/Audio/Fuego.wav), [Alarma.wav](Assets/Audio/Alarma.wav), [Fuego.cs](Assets/Scripts/Emergencia/Fuego.cs), `Encender`; UnityEvent de [GestorEmergencia.cs](Assets/Scripts/Emergencia/GestorEmergencia.cs), `IniciarEmergencia`, configurado en `Emergencia`. |
| Extintor: Raycast y Particle System | Recoge el equipo, consume carga y proyecta espuma; el Raycast respeta paredes. | [InteraccionFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/InteraccionFICCT.cs), `Equipar`, `Descargar` y `DetenerDescarga`; objetos en `JugabilidadFICCT/Extintores`. |
| Fuegos pequeños y grandes | Los pequeños admiten extinción; los grandes requieren evitarlos. | [FocoIncendioFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/FocoIncendioFICCT.cs), `Descargar`; campos `grande` y `resistencia` del Inspector. |
| Crecimiento y propagación del fuego | Aumenta intensidad y activa focos predefinidos con controles de seguridad. | `Update` en [FocoIncendioFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/FocoIncendioFICCT.cs); `IniciarIncendio` y `Propagar` en [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs). |
| Humo progresivo | Emite partículas y aumenta la niebla ambiental. | Particle Systems de los focos y [HumoAmbiente.cs](Assets/Scripts/Emergencia/HumoAmbiente.cs), `Activar` y `Update`; densidad y duración configuradas en el Inspector. |
| Daño por humo de pie y agachado | Aplica una sola dosis localizada de 8 o 3 de vida por segundo. | [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `AplicarExposicionHumo`; [FocoIncendioFICCT.Expuesto](Assets/Scripts/FICCT/Jugabilidad/FocoIncendioFICCT.cs) y [ControladorPrimeraPersona.Agachado](Assets/Scripts/ControladorPrimeraPersona.cs). |
| Contacto con fuego y salud | Detecta al jugador sin formar una pared y aplica quemadura, efectos y muerte. | Inspector: `BoxCollider` Trigger del foco. [Fuego.cs](Assets/Scripts/Emergencia/Fuego.cs), `OnTriggerEnter`; [SaludJugador.cs](Assets/Scripts/Emergencia/SaludJugador.cs), `Prender`, `AplicarDanio` y `Perder`. |
| Bloqueo con NavMeshObstacle y Carve | Recorta temporalmente el área navegable de la salida principal. | Inspector: `NavMeshObstacle` de los focos grandes. [FocoIncendioFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/FocoIncendioFICCT.cs), `Encender`; [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `IntentarBloqueo` y `RetirarBloqueo`. |
| Recálculo de rutas | Descarta salidas bloqueadas y comprueba caminos completos por etapas, incluidas las escaleras. | [PersonaSimulacroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PersonaSimulacroFICCT.cs), `SolicitarRecalculo`, `ElegirRuta` y `RutaHaciaSalidaDisponible`; [PartidaFICCT.RutaCompleta](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs). |
| Señales mediante Shader Graph | Verde normal, verde pulsante de emergencia y rojo para salida bloqueada. | [SenalEvacuacion.shadergraph](Assets/FICCTJugabilidad/SenalEvacuacion.shadergraph) y [SenalFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/SenalFICCT.cs), `ActualizarEstado`, mediante `_Estado` y `MaterialPropertyBlock`. |
| Iluminación de emergencia | Apaga luces normales y activa balizas y respaldo. | [LucesAlarma.cs](Assets/Scripts/Emergencia/LucesAlarma.cs), `Activar` y `Update`; luces y eventos conectados en el Inspector de `Emergencia`. |
| Sistema de puntuación | Asigna valores por categoría, registra llegadas únicas y calcula la clasificación. | [MarcadorPuntajeFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/MarcadorPuntajeFICCT.cs), `Valor`, `Registrar` y `Clasificacion`; [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `RegistrarPersona`. |
| Punto de encuentro | Detecta jugador y NPC, acredita las llegadas y marca la zona segura. | [ZonaEncuentroFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/ZonaEncuentroFICCT.cs), `OnTriggerEnter`, `OnTriggerStay` y `Update`. Inspector: `JugabilidadFICCT/PuntoEncuentro`, con `BoxCollider` Trigger y `Rigidbody` cinemático. |
| Cronómetro, HUD y misiones | Muestra tiempo, salud, objetivos, rescates, evacuados, carga y puntaje. | [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `Update` y `Objetivo`; [HUDFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/HUDFICCT.cs), `Update`. Inspector: `HUD/HUDSimulacro`. |
| Victoria y derrota | Evalúa objetivos, zona segura, salud y límite de tiempo. | [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `RevisarVictoria`, `AlMorir` y `Terminar`. |
| Resultados y reinicio | Presenta el resumen final y recarga la escena con R o el botón. | [HUDFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/HUDFICCT.cs), `MostrarResultados`; [PartidaFICCT.cs](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs), `Reiniciar`; botones conectados en el Inspector. |
| Puertas y mamparas interactivas | Permite accionar accesos con E; durante la evacuación se abren los accesos no bloqueados. | [FICCTPuertaInteractiva.cs](Assets/Scripts/FICCT/FICCTPuertaInteractiva.cs) y [FICCTMampara.cs](Assets/Scripts/FICCT/FICCTMampara.cs), `Interactuar`; [PartidaFICCT.AbrirPuertasDeEvacuacion](Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs). |

## Tecnologías utilizadas

- **Unity 6.4 y C#** para escena, componentes y lógica.
- **Universal Render Pipeline (URP)** y **Shader Graph** para materiales, iluminación y señales.
- **Input System** para teclado, ratón y acciones del jugador.
- **AI Navigation, NavMesh y NavMeshAgent** para navegación y evitación de agentes; **NavMeshObstacle con Carve** para bloqueos dinámicos.
- **Particle System**, **Raycast** y **AudioSource** para fuego, humo, espuma, selección y sonidos.
- **Física 3D:** colliders sólidos, Trigger, Rigidbody cinemático y CharacterController.
- **Canvas, Unity UI y TextMesh Pro** para HUD y resultados.

## Origen del código

- **Base del docente:** los ocho scripts incluidos en `Assets/Scripts.zip`: `ControladorPrimeraPersona`, `LimiteEscenario`, `Fuego`, `GestorEmergencia`, `HumoAmbiente`, `LucesAlarma`, `PersonaEvacuando` y `SaludJugador`. Se reutilizan también los recursos base de fuego, alarma, persona, cámara e interfaz del proyecto proporcionado.
- **Ampliaciones sobre esa base:** agachado y comprobación de espacio; integración del daño y los resultados; apagado e intensidad del fuego; control de emergencia sin activaciones duplicadas; humo progresivo y zona segura; iluminación de respaldo y destinos alternativos para personas. `LimiteEscenario` conserva su función original.
- **Incorporaciones del proyecto:** recreación geométrica y mobiliario de la facultad, scripts de `Assets/Scripts/FICCT/`, coordinación de partida, interacciones, comportamientos, rescates, modelos humanos y animación procedural, puntajes, Decanato, HUD y Shader Graph de evacuación. Las herramientas de `Assets/Editor/FICCT/` preparan los recursos y objetos guardados en la escena.
- **Recursos de terceros:** paquetes de Unity y recursos de TextMesh Pro. La fuente Liberation Sans conserva su [licencia SIL Open Font License 1.1](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt). Los modelos humanos son geométricos y sus animaciones se implementan en C#; no se atribuyen al proyecto los paquetes ni los scripts originales del docente.

## Cómo ejecutar el proyecto

1. Clonar el repositorio:

   ```bash
   git clone https://github.com/yllbbtjqmss/SimulacroIncendioFICCT.git
   ```

2. En **Unity Hub**, agregar la carpeta clonada como proyecto y abrirla con **Unity 6000.4.9f1**. Esperar la importación de recursos, la resolución de paquetes y la compilación.
3. Abrir **`Assets/Scenes/FICCT236.unity`**.
4. Pulsar **Play** y hacer clic dentro de **Game** para controlar al jugador.
5. Activar un pulsador después de comenzar el incendio, ayudar a los tres heridos y acompañarlos al punto de encuentro sin perder toda la salud.

La escena final ya contiene el edificio, la navegación y la jugabilidad configurados: **no requiere reconstruir la facultad ni reinstalar la jugabilidad**. El ascensor forma parte del escenario, pero no es un medio de evacuación funcional; los desplazamientos entre niveles se realizan por las escaleras.
