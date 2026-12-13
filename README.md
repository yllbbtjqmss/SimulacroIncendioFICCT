# Simulacro de incendio - FICCT

## Demostracion: nuevo pulsador junto al Decanato

Ya agregado y guardado en `Assets/Scenes/FICCT236.unity`: pulsador rojo con centro blanco, fuera de SalaDocentes PB, junto a `Acceso_Este`. Hierarchy: `JugabilidadFICCT/Pulsadores/Pulsador_Decanato_PB`. A 1–2 m, apuntar y pulsar E despues de iniciarse el incendio. Antes indica «Espera a que comience el incendio»; al activar muestra «¡Alarma activada!». Alcance 2,7 m. No reinstalar jugabilidad. Detalles/pruebas: [PULSADOR_DECANATO_FICCT.md](PULSADOR_DECANATO_FICCT.md). Se conservan los otros cinco pulsadores; no hay nuevo EXE/ZIP.

## Puntaje y Decanato (ampliacion lista para instalar)

**Requiere aplicar el menu localizado en Unity:** `FICCT > Instalar puntaje y Decanato (local)`, luego Ctrl+S. El puente del Editor denego acceso, por lo que no se afirma que esta ampliacion ya este aplicada a la escena. No reinstalar toda la jugabilidad.

Decano opcional (100), dos Docentes (80), 21 Estudiantes (50): maximo 1310. Solo se puntua en la llegada real al encuentro, una vez por persona. HUD y resumen final muestran total/desglose; R limpia todo. SalaDocentes PB se aprovecha como sector Decanato sin mover arquitectura ni mobiliario original. Conserva los 24 comportamientos anteriores y los tres heridos obligatorios.

Pruebas ejecutadas: nucleo puro 2071 PASS y compilacion Runtime/Editor desde disco con referencias Unity, sin errores. Pruebas nativas/HUD/NavMesh pendientes de permiso o ejecucion manual. Instrucciones completas, limites y archivos: **[PUNTAJE_DECANATO_FICCT.md](PUNTAJE_DECANATO_FICCT.md)**. No hay nuevo EXE/ZIP.

## Mejora visual de NPC (escena para Play)

Los 24 NPC de `Assets/Scenes/FICCT236.unity` tienen modelos humanos low poly construidos con geometria propia: cabeza facetada, cabello, cuello, ropa, brazos/manos, piernas y zapatillas. Hay siluetas masculinas/femeninas, seis tonos de piel, diferentes cabellos/ropas y ocho mochilas. Alturas configuradas: 1,55–1,85 m aproximadamente.

- Abrir esa escena y pulsar **Play**: la mejora ya esta aplicada; **no reinstalar** la jugabilidad.
- Para aplicarla a otra copia que ya tenga los 24 NPC: **FICCT > Actualizar solo modelos de NPC**, luego **Ctrl+S**. Solo modifica representacion visual, respalda el estado abierto en `Respaldos/NPC_Visual_*` y admite Undo; no abre escenas ni guarda automaticamente sobre cambios propios.
- **FICCT > Probar modelos de NPC (sin Play)** comprueba proporciones, apoyo del calzado y poses sobre clones temporales.
- **FICCT > Probar animacion NPC en Play (12 segundos)** ejecuta un ensayo corto y sale de Play automaticamente. Usa alarma/ayuda mediante las APIs existentes solo durante el ensayo; no guarda esos estados. Informe: `Evidencia/NPC/PlayAnimacion.txt`.

`AnimacionPersonaFICCT` solo lee la velocidad real del NavMeshAgent y el estado de ayuda: anima articulaciones al caminar/correr, respira en reposo y mantiene a los tres heridos agachados hasta recibir ayuda. Una solucion geometrica de piernas mantiene horizontales las suelas y evita el rebote flotante. Se conservan el collider y el script docente; solo se ocultan sus renderers antiguos.

**No se genero otro EXE/ZIP para esta mejora.** Los binarios anteriores no contienen estos modelos. Vista renderizada: `Evidencia/NPC/VistaModelos.png`. Las 44 pruebas historicas de jugabilidad permanecen intactas; no confundirlas con el ensayo visual corto.

Proyecto educativo de evacuación en primera persona, basado en los scripts del docente y en la facultad existente. **Unity 6.4: 6000.4.9f1, URP, Input System y AI Navigation ya incluidos.** No requiere assets de pago ni paquetes nuevos.

**Estado verificado:** el player Windows actualizado aprobó **44/44 comprobaciones**, sin excepciones y con salida 0 (`Evidencia/Partida_20261212_070503.json`). Incluye Carve real, recálculo, colores GPU, tres rescates, victoria/derrotas y reinicios. Arquitectura y escenas fuente preservadas. Véase la procedencia Mono y la incidencia de licencia del Editor más abajo; no se afirma un cuarto BuildPipeline completo ni un video grabado.

**Para presentar ahora:** descomprimir `Builds/EntregaFICCT_20261212_070939.zip` y ejecutar `SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe`. ZIP de 91.043.603 bytes, 341 archivos verificados; su copia extraída aprobó nuevamente 44/44 en ventana normal (`Evidencia/Partida_20261212_071037.json`). No hace falta abrir Unity para usarlo.

## Abrir y jugar

**Tras el reinicio del entorno, el Editor solicita activación de licencia.** Para abrirlo de nuevo, iniciar sesión y activar una licencia válida en Unity Hub. No se modificaron licencias ni se intentó eludir esta comprobación. El ejecutable Windows ya construido no necesita Unity Hub para jugar.

1. Abrir esta carpeta desde Unity Hub con **6000.4.9f1**.
2. Abrir `Assets/Scenes/FICCT236.unity` y esperar a que termine la compilación.
3. Ejecutar **FICCT > Instalar Jugabilidad Completa**. El menú pide guardar los cambios actuales, crea respaldo y configura el juego sin llamar a generadores arquitectónicos. Sólo es necesario instalar una vez; repetirlo no duplica objetos.
4. Ejecutar **FICCT > Validar Jugabilidad Completa**. Comprueba referencias/configuración; no sustituye una partida real.
5. Presionar Play. La partida comienza automáticamente. **No ejecutar Reconstruir Facultad** para instalar jugabilidad.

El instalador no abre otra escena automáticamente ni sobrescribe cambios sin guardar. Usa Undo y conserva respaldo. Los ocho scripts del docente mantienen sus nombres y referencias serializadas; las extensiones aditivas se documentan abajo.

## Ejecutable Windows

Ejecutable probado: `Builds/SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe`.

**Procedencia del ejecutable actual:** último BuildPipeline nativo exitoso (iteración 3) con actualización de `Assembly-CSharp.dll` Mono compilada usando sus opciones PLAYER reales y los source generators de Unity. La DLL nativa original coincidía byte a byte con la salida original del compilador, comprobado antes de actualizar; se conserva en respaldo. `ACTUALIZACION_MONO.json` registra hashes y alcance. La cuarta compilación completa fue interrumpida por el reinicio; no se presenta este hotfix como un nuevo BuildPipeline terminado. El informe de partida determina si la actualización está aprobada.

Entregar **toda la carpeta**, incluidos `UnityPlayer.dll`, `SimulacroIncendioFICCT_Data` y demás archivos, no únicamente el EXE. La evidencia y las limitaciones se registran en `INFORME_FINAL_JUGABILIDAD_FICCT.md`, `PROGRESO_JUGABILIDAD_FICCT.md` y `Evidencia/`.

Menú de generación: **FICCT > Generar ejecutable Windows del simulacro**. Construye una copia integrada de la escena actual en `Assets/FICCTJugabilidad/Build/FICCT236.unity`, sin guardar sobre la escena abierta, y usa esa copia como única escena del ejecutable. Su nombre inicial es FICCT236. El menú de instalación configura además la lista global Windows con `Assets/Scenes/FICCT236.unity` primero y conserva `Escenario.unity` segundo. Se usa el perfil/plataforma Windows x86-64 y las APIs de build compatibles con Unity 6.

Si falta soporte Windows: Unity Hub > Installs > 6000.4.9f1 > Add modules > Windows Build Support (Mono). No es necesario instalar IL2CPP para esta entrega Mono.

## Controles

| Acción | Control |
|---|---|
| Caminar | W/A/S/D o flechas |
| Mirar | Ratón |
| Correr | Shift (no disponible agachado) |
| Agacharse | Mantener C; no se incorpora si hay un obstáculo encima |
| Interacción contextual única | E |
| Descargar extintor | Mantener clic izquierdo |
| Pausa/liberar cursor | Escape; Escape de nuevo continúa |
| Reiniciar desde resultados | R o botón REINICIAR SIMULACRO |

Se reutiliza `InputSystem_Actions.inputactions`. Las acciones Crouch/Interact/Attack tienen referencias propias hacia **ese mismo asset**, no un segundo sistema de entrada. Las puertas y mamparas conservan su lógica de apertura; al existir el selector central dejan de consumir E por su cuenta.

## Partida y misiones

- Inicio normal: 100 de vida, actividad de personas y luces normales, sin daños.
- A los **10 segundos** se inicia el incendio. El cronómetro empieza entonces.
- Activar un pulsador con E hace sonar la alarma, cambia iluminación/señales y comienza la evacuación.
- Si no se activa un pulsador, la alarma automática actúa **30 segundos después del fuego**. **No acredita la misión**; se puede activar un pulsador después.
- Ayudar con E a **tres personas heridas**, en sectores distintos. Siguen al jugador mediante NavMesh; cuentan como rescatadas sólo al llegar al encuentro.
- Una persona adicional desorientada necesita E para orientarse, pero **no cuenta como uno de los tres rescates**.
- Las salidas virtuales usan la entrada existente y la salida hacia plaza. Un bloqueo temporal con fuego grande y Carve obliga a escoger la alternativa disponible.
- Victoria: jugador vivo en el encuentro, tres rescatados realmente llegados y pulsador completado.
- Derrota: salud cero o límite de **8 minutos** desde el incendio. Un NPC lento por sí solo no provoca derrota.
- Los resultados congelan tiempo, daño, propagación e interacciones; muestran vida, rescates, evacuados y misión. Reiniciar recarga la escena y restaura todo.

Los tiempos, capacidades y dificultad están expuestos en `JugabilidadFICCT/PartidaFICCT`, sus focos y los componentes asociados.

## Fuego, humo y extintor

- Focos pequeños: partículas, sonido espacial, luz, quemadura; resistencia inicial de **2,5 segundos de descarga efectiva**.
- Focos grandes: mayor intensidad/humo y obstáculos dinámicos; no los apaga el extintor portátil.
- Crecimiento inicial de 25 s, propagación posterior cada 12 s y máximo de seis focos activos, configurables.
- Humo visual: partículas y niebla progresiva limitada para mantener visibilidad.
- Daño localizado: **8 vida/s de pie, 3 vida/s agachado**, una sola dosis aunque se solapen zonas. La niebla ambiental sola no hace daño. El encuentro es seguro.
- Quemadura: conserva los **20 vida/s** y efectos originales del docente.
- Extintor: E para recoger, 20 s de capacidad, Raycast desde cámara que respeta paredes y espuma desde la boquilla. Sólo se equipa uno; agotado permite recoger otro.
- Al apagar un foco se detienen llama/luz/audio/daño y Carve. El humo restante termina por su vida de partículas. Un foco usado no se reenciende por propagación.

## Personas y navegación

Hay **24 personas activas**: 20 normales, tres rescatables y una desorientada. Se reutiliza `Persona.prefab`; la plantilla anterior se conserva inactiva. Las personas se distribuyen en cinco niveles, hacen pausas/desplazamientos y evacúan a velocidades de 1,8–3,4 m/s.

Se comprueban destinos con SamplePosition/CalculatePath. Las rutas de plantas altas se recorren por etapas reales: punto intermedio de PB, interior de la salida, exterior y encuentro. La consulta directa larga desde P2–P4 hasta el extremo norte no resulta completa en el NavMesh existente; la segmentación mantiene comprobación PathComplete en cada tramo, sin cambiar/hornear NavMesh ni teletransportar personas. Las puertas no bloqueadas se abren al evacuar y se revisan de forma escalonada. No se crean ascensores funcionales ni enlaces de navegación que los utilicen.

El bloqueo sólo se activa si la alternativa es alcanzable. Tras Carve, rutas parciales/inválidas o una salida marcada bloqueada provocan selección de otra ruta. No se rehornea NavMesh por frame. Los rescatables siguen por rutas reales y no se teletransportan como mecánica. El encuentro registra identificadores una sola vez y detiene/desactiva agentes llegados para liberar circulación.

## Shader Graph obligatorio

Recurso: `Assets/FICCTJugabilidad/SenalEvacuacion.shadergraph`, URP Unlit, generado con nodos estándar de la versión instalada: Property, Saturate, Subtract, Lerp, Time, Sine, Multiply y Add. **No es un archivo .shader manual.**

Propiedades: `_ColorNormal`, `_ColorEmergencia`, `_ColorBloqueado`, `_IntensidadEmisiva`, `_Estado`, `_VelocidadParpadeo`. Estado 0: verde tenue constante; 1: verde intenso pulsante; 2: rojo de advertencia. `SenalFICCT` usa MaterialPropertyBlock para cambiar únicamente el estado de su propia salida. El color/intensidad/parpadeo se calculan en el grafo.

## Código y referencias de los 23 requisitos

El código de juego nuevo está en `Assets/Scripts/FICCT/Jugabilidad/`. El código exclusivo de Editor está en `Assets/Editor/FICCT/`.

| # | Requisito | Implementación | Estado de comprobación |
|---|---|---|---|
| 1 | Primera persona | ControladorPrimeraPersona + CharacterController/cámara originales | Compilado; prueba de partida registrada aparte |
| 2 | Fuego/humo/propagación | Fuego, HumoAmbiente, FocoIncendioFICCT, PartidaFICCT | Implementado; validar con informe nativo |
| 3 | Fuego.wav/Alarma.wav | AudioSources originales y eventos | Recursos conectados; audio en prueba de partida |
| 4 | Alarma/emergencia | GestorEmergencia + PartidaFICCT | Implementado, separado de ignición |
| 5 | Salud/humo/agachado | SaludJugador, controlador, exposición única | Implementado; no segunda salud |
| 6 | Extintor | InteraccionFICCT + ObjetivoFICCT + prefab propio | Implementado |
| 7 | Pequeño/grande | FocoIncendioFICCT.grande/resistencia | Implementado |
| 8 | Mínimo veinte personas | 20 normales + 3 heridos + 1 desorientado | Instanciados en copia nativa |
| 9 | Actividad previa | PersonaSimulacroFICCT.ActividadNormal | Implementado |
| 10 | Evacuación variada | PersonaEvacuando + agentes + dos salidas | Rutas iniciales comprobadas; partida aparte |
| 11 | Desorientado | TipoPersonaFICCT.Desorientada | Implementado |
| 12 | Tres rescates con E | Ayudar/SeguirJugador/registro único | Implementado |
| 13 | Pulsador | ObjetivoFICCT.Pulsador + misión del coordinador | Cinco pulsadores conectados |
| 14 | Bloqueo Carve | Foco grande de bloqueo + obstáculo original | Implementado; prueba dinámica aparte |
| 15 | Recálculo | ElegirRuta/SolicitarRecalculo/CalculatePath | Implementado |
| 16 | Shader Graph | SenalEvacuacion.shadergraph + SenalFICCT | Importado; prueba GPU aparte |
| 17 | Luces emergencia | LucesAlarma + rellenos/balizas/respaldo | Conectado |
| 18 | Dos salidas | SalidaFICCT principal/plaza | Rutas iniciales nativas comprobadas |
| 19 | Encuentro | PuntoEncuentroVirtual + ZonaEncuentroFICCT | Conectado, registro único |
| 20 | Tiempo/contadores/misión | PartidaFICCT + HUDFICCT | Implementado |
| 21 | Éxito/fracaso/resultados | Terminar + panel HUD | Implementado |
| 22 | Reinicio | Recarga de escena + Build Settings | Implementado; prueba posterior a ambos finales aparte |
| 23 | Límites | LimiteEscenario original | Conservado sin modificaciones |

**Implementado no significa automáticamente probado en Play.** La evidencia definitiva y cualquier limitación pendiente se encuentran en el informe y en `PROGRESO_JUGABILIDAD_FICCT.md`; no se deben presentar como aprobadas pruebas que no figuren allí.

## Cambios mínimos a scripts existentes

- `ControladorPrimeraPersona.cs`: acción Crouch, altura/cámara suave, velocidad reducida y comprobación de espacio para incorporarse. minMoveDistance=0 evita descartar movimientos pequeños a FPS altos (fallo descubierto en player real). Conserva campos, movimiento, mirada, carrera y teletransporte originales.
- `SaludJugador.cs`: API `AplicarDanio`, `VidaActual`, `EstaMuerto`, evento `AlMorir`, bloqueo final de daño y bandera de gestión externa. Conserva quemadura, barra, rojo, partículas y audio. R original permanece para escenas sin coordinador y recarga por nombre.
- `Fuego.cs`: estado consultable, `Apagar`, intensidad configurable, bloqueo de daño y limpieza de contacto al desactivarse. Conserva Encender y quemadura.
- `GestorEmergencia.cs`: modo manual opcional y protección contra doble activación. El modo automático original sigue por defecto en escenas no instaladas. En el simulacro los listeners sólo activan sirena y luces.
- `HumoAmbiente.cs`: densidad consultable, zona segura y restauración; no aplica daño por su cuenta.
- `LucesAlarma.cs`: referencias a luces normales/luminarias y respaldo; corte de luz artificial mediante componentes y MaterialPropertyBlock. Conserva sus cinco balizas.
- `PersonaEvacuando.cs`: destino alternativo público y comprobación de agente válido; conserva rebote y Evacuar.
- `LimiteEscenario.cs`: **sin modificaciones**.
- `FICCTPuertaInteractiva.cs`/`FICCTMampara.cs`: API de interacción y cesión de E al selector central cuando existe; comportamiento previo conservado fuera del simulacro.

No se usa Reflection para campos privados. El instalador utiliza SerializedObject y referencias públicas de Unity.

## Pruebas y recuperación

- `FICCT > Probar instalacion de jugabilidad en copia nativa`: clona en una escena temporal, desplaza a +1000 X para separar navegación/física, verifica rutas/referencias/idempotencia y firma serializada de arquitectura. No prueba todavía una partida.
- El Development Player admite `-ficct-autotest -ficct-report "ruta/resultado.json"`. La prueba usa Input System, PhysX, NavMesh, rendering, rescates y recarga reales. Sus tiempos de propagación se aceleran; teletransporta sólo al jugador para preparar casos, nunca a los NPC como seguimiento. No confundir esto con haber realizado un recorrido manual completo.
- `Tools/Verificar-FICCT.ps1` sólo compila; no se presenta como éxito de Play.
- `Tools/Ejecutar-PruebasJugadorFICCT.ps1` lanza el player y conserva JSON/log y SHA256 del EXE/runtime. `-ConVentana` usa una ventana normal en lugar de batchmode; `-Ejecutable "ruta.exe"` permite verificar una copia extraída del ZIP.
- `Tools/Empaquetar-JugabilidadFICCT.py --informe "ruta.json"` rechaza informes fallidos, binarios diferentes del probado y código runtime posterior al build. Incluye documentación/evidencia, comprueba CRC y hashes al extraer; la prueba de la copia extraída se registra por separado.
- Backups y transcripciones en `Respaldos/`, fuera de Git. El respaldo base es `Respaldos/Jugabilidad_Antes_20261212_045827/`.
- Las pruebas guardan una copia de recuperación de la escena abierta, nunca sobreescriben su archivo. El menú de instalación usa Undo/rollback.

## Git y entrega

No hay remoto configurado. Se conserva el commit base `9cb07be` y los commits reales de jugabilidad. Los commits del agente identifican a OpenCode; no falsifican identidad ni fechas. No se ejecutó push.

```powershell
git status
git log --oneline -5
# Sólo después de crear/confirmar TU repositorio remoto:
git remote add origin URL_DE_TU_REPOSITORIO
git push -u origin main
```

Library, Temp, Logs, Obj, Builds, respaldos y cachés están excluidos. Para la presentación, seguir `GUION_VIDEO_FICCT.md`. El guion no implica que se haya grabado un video.
