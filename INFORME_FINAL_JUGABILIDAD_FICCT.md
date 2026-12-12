# Informe de integración y pruebas — FICCT

## Estado de entrega

**JUGABILIDAD Y ZIP APROBADOS:** 44/44 comprobaciones, repetidas 44/44 desde el EXE extraído en ventana normal, 0 excepciones capturadas y salida 0. Windows utiliza un build nativo real con actualización administrada Mono verificada; el cuarto BuildPipeline completo quedó interrumpido y reabrir el Editor requiere activar licencia. No se grabó video ni se afirma una partida manual continua.

## Alcance preservado

- Facultad existente: no se reconstruyó, redimensionó ni redistribuyó; no se ejecutaron generadores de arquitectura.
- Escena fuente `Assets/Scenes/FICCT236.unity` conservada. SHA256 original y actual: `e443bdcdabcc0a6e9a808e23362ee4a5bc183004a27557fb57a1df4eaa1d84b4`.
- La integración y el ejecutable usan una copia creada nativamente desde la escena en memoria. La escena abierta conserva su estado limpio y selección; las pruebas no la reemplazan ni guardan sobre ella.
- Se conservaron jugador, cámara, barra de vida, originales/prefabs/audio/Input Actions/NavMesh/encuentro/puertas y límites. No se añadieron paquetes, Reflection, segunda salud, segundo movimiento ni segundo gestor de emergencia.
- Respaldo base `Respaldos/Jugabilidad_Antes_20261212_045827/`; cada instalación de ensayo conserva además copia de recuperación e informes. No se eliminan respaldos.

## Implementación

`PartidaFICCT` coordina los estados Normal → Incendio → Alarma → Evacuación → Victoria/Derrota. `GestorEmergencia` conserva la activación de luces/sirena por UnityEvent; `SaludJugador` sigue siendo la única autoridad de salud. Los detalles y la matriz de los 23 requisitos están en `README.md`.

- Fuego pequeño/grande, crecimiento y propagación configurables, partículas/sonidos originales y extinción por descarga efectiva.
- Humo visual progresivo con daño localizado, una dosis por frame, 8/s de pie y 3/s agachado. C reduce altura/velocidad y comprueba espacio para incorporarse.
- Cinco pulsadores; alarma manual con misión y respaldo automático sin acreditar la misión; corte artificial y luces de emergencia.
- Cinco extintores recogibles, un único equipado, capacidad limitada, espuma y Raycast que no atraviesa paredes.
- 24 personas: 20 en actividad antes de alarma, tres heridos seguidores y un desorientado. NavMeshAgent original, velocidades variadas y registro único al llegar realmente al encuentro.
- Dos salidas existentes y bloqueo temporal por NavMeshObstacle Carve. Seguridad de actores/alternativa antes de bloquear, recálculo escalonado y señales independientes por MaterialPropertyBlock.
- Shader Graph URP real de 25 nodos con propiedades expuestas; no se escribió un shader manual para sustituirlo.
- HUD aditivo sobre el Canvas docente, objetivo contextual, tiempo/vida/carga/rescates/evacuados y resultados con reinicio R/botón.
- Instalador idempotente y validador, con respaldo/Undo y comprobación de firma serializada de Edificio/Exteriores.

## Evidencia ejecutada

### Compilación

`Tools/Verificar-FICCT.ps1` compila Runtime y Editor por separado con referencias/opciones reales de Unity. La iteración más reciente compiló sin errores ni advertencias C#. No es una prueba de Play.

### Instalación en Unity

`PruebasJugabilidadFICCT.PrepararCopia()` utiliza el Editor real 6000.4.9f1. Crea copia temporal a +1000 X, verifica 24 ubicaciones/rutas iniciales, dos salidas, referencias y segunda instalación sin duplicados; compara arquitectura antes/después y preservación de escena fuente.

El primer ensayo descubrió un `NavMeshPath` creado desde inicializador de MonoBehaviour. Se corrigió moviéndolo a Awake y se añadió captura de excepciones que invalida el ensayo si ocurre cualquier error nativo.

### Windows real

Dos builds registrados hasta ahora: `BuildResult.Succeeded`, cero errores. Ambos registraron 485 advertencias, principalmente de variantes `ConvGeneric.compute` del paquete IA ya presente. El puente MCP informa fallo de comando al capturar advertencias, pero se conserva el resultado exitoso real de BuildPipeline y el EXE; no se suprime ni falsifica esa discrepancia.

Ensayo 1: `Builds/Pruebas/Partida_20261212_053543.json`. Aprobó incendio, daño real, agachado, extintor, alarma/luces, 20 NPC en actividad, seguimiento y llegada real de tres rescatables, victoria/derrotas y ambos reinicios. Falló movimiento, bloqueo/alternativa/señales y render GPU. Por ello NO se consideró completado.

Ensayo 2: `Builds/Pruebas/Partida_20261212_054347.json`. Aprobó incorporarse tras soltar C. Confirmó input de movimiento correcto pero desplazamiento insuficiente a FPS altos; la causa es minMoveDistance=0.001. Confirmó rechazos del bloqueo al reproyectar agentes sobre escaleras. El material de control GPU no se incluyó en build y la prueba abortó (shader null). Se corrigieron las causas; falta registrar el resultado de la siguiente ejecución.

Prueba GPU nativa aislada de Editor, después de inicializar el renderer: `Respaldos/Jugabilidad_GPU_Nativa_Caliente.json`. Colores leídos desde RenderTexture: estado 0 `(0.004, 0.118, 0.024)`, estado 1 `(0.110, 1.000, 0.427)`, estado 2 `(1.000, 0.067, 0.043)`. El grafo genera los colores requeridos; se conservan PNG en `Respaldos/Jugabilidad_GPU/` y `Evidencia/`. La escena fuente quedó limpia e intacta. Los players posteriores también aprobaron esta comprobación GPU.

Ensayo 3: `Builds/Pruebas/Partida_20261212_054751.json`. Aprobó movimiento (1.1205 m en 0.35 s), control GPU y los tres colores de Shader Graph, además de rescates/resultados/reinicios. El diagnóstico de rutas reveló consultas largas incompletas desde P2–P4 a la salida norte en el NavMesh preexistente, incluso sin fuego. Los dos tramos pasando por PB son completos para los 24 NPC (`Respaldos/Jugabilidad_RutasSegmentadas.json`). Se añadió un punto intermedio navegable de PB con etapas recorridas realmente y validadas, sin cambiar arquitectura ni NavMesh. Los dos ensayos aprobados posteriores certifican Carve y recálculo corregidos.

**Límite de la evidencia:** estas partidas son pruebas automatizadas dentro del player real con PhysX, Input System, NavMesh y GPU; aceleran propagación/tiempo y teletransportan sólo al jugador para preparar casos. Los NPC recorren rutas reales. No equivalen a una partida manual continua ni a video grabado.

### Resultado aprobado del player actualizado

`Builds/Pruebas/Partida_20261212_070503.json`: **44 aprobadas de 44**, errores vacíos y exitCode 0. Copia íntegra versionada en `Evidencia/`.

| Comprobación real | Resultado |
|---|---|
| WASD mediante Input System | 1.1202 m en 0.35 s, input (0,1), contacto sólo Below |
| C y soltar C | Agachado y retorno a altura 1.8 m |
| Actividad normal | Los 20 NPC normales se desplazaron |
| Incendio automático, crecimiento y propagación | PASS |
| Daño de humo de pie/agachado | 8.002357 / 3.000267 vida por segundo |
| Extintor con E, Raycast, espuma, consumo | PASS |
| Fuego pequeño se apaga / grande resiste | PASS / PASS |
| Pulsador con E, sirena y emergencia | PASS |
| Alarma automática sin acreditar misión / misión posterior | PASS / PASS |
| Dos rutas iniciales, velocidades y salidas variadas | PASS |
| Bloqueo seguro y Carve geométrico real | Ruta de 8.003999 a 33.34739 m |
| Recálculo hacia alternativa y señales independientes | PASS |
| Control cian y Shader Graph sobre GPU | PASS; normal (0.004,0.114,0.024), emergencia (0.102,0.996,0.404), bloqueo (0.996,0.063,0.039) |
| E desorientado y tres rescatables seguidores | PASS |
| Llegadas únicas / tres rescates reales | PASS; se registraron 21 evacuados en la comprobación de llegada y 3/3 rescates al finalizar |
| Victoria, congelación de resultados e interacción exclusiva | PASS |
| Reinicio R tras victoria / botón tras derrota | PASS / PASS |
| Derrota por tiempo / por salud | PASS / PASS |
| Excepciones capturadas | 0 |

SHA256 EXE: `93C19F9E7C681845D34407807D33B6438E781DD34C4D8895EBDF2C6FB083711D`.
SHA256 runtime probado: `04770D6E6BEEB1FA9642270E285D2AAE67EAC3A79A92726305E6D3834CCCE01C`.

## Auditoría de archivos

### Incidencia externa y recuperación del player

El reinicio del servidor cerró Editor y workers durante el build 4. La instalación nativa 4 sí terminó y pasó rutas por etapas/idempotencia/arquitectura (`Respaldos/Jugabilidad_Nativa_20261212_055521/InstalacionYReferencias.txt`), pero no existe un resultado exitoso de BuildPipeline 4.

Al reabrir Unity 6000.4.9f1 apareció `No valid Unity Editor license found. Please activate your license.` No se alteraron archivos de licencia, cuentas, permisos ni comprobaciones del Editor. Es necesario activar una licencia válida en Unity Hub para continuar abriendo/reconstruyendo con el Editor.

Para no perder el ejecutable válido, se actualizó exclusivamente su ensamblado Mono del juego con el compilador/source generators y `.rsp` PLAYER Windows Development que Unity había generado. Antes de tocarlo se comprobó igualdad SHA256 entre la DLL original de Bee y la entregada por Unity: `C9F2841459CEA9CAD492EDF268CCBDD1F7560600077229E6F4E0067A68A2513F`; por tanto, ese ensamblado del proyecto no había recibido una transformación binaria posterior distinta. Se conservó DLL/PDB original en `Respaldos/Jugabilidad_HotfixMono_20261212_070032/`. No se recompilaron escenas, shaders, motor ni paquetes, ni se usan opciones de Editor dentro del player.

La compatibilidad con la copia anterior crea únicamente el nuevo punto navegable PB al iniciar si falta; valida su NavMesh y no modifica arquitectura. Fuente/instalador completos siguen preparados para un build nativo normal después de activar licencia.

Un primer intento de actualización reveló una incompatibilidad al añadir un Transform serializado a la clase del nivel binario; el player lo rechazó antes de jugar. Se conservó ese log, no se empaquetó, se restauró la DLL base respaldada y el punto se convirtió en propiedad/caché no serializada. Sin cambiar el archivo del nivel, el siguiente player vuelve a cargar y ejecutar pruebas. El resultado completo posterior es el que determina la entrega, no ese intento fallido.

**Clasificación honesta:** build nativo 3 + hotfix administrado Mono, no un cuarto build completo certificado. `ACTUALIZACION_MONO.json` conserva fuentes/hashes. Su prueba posterior sí aprobó 44/44; se conserva el intento fallido para no ocultar el historial.

### Preservación

`Tools/Auditar-JugabilidadFICCT.py` compara con el respaldo base. Resultado final: escenas, generadores y límites originales intactos; **279 GUID válidos/únicos; cero referencias nuevas sin resolver**. El escaneo encontró 13 referencias preexistentes no resueltas por .meta (mayoría ajustes URP); se documentan y conservan, no se sustituyen por GUID inventados. `Evidencia/Jugabilidad_AuditoriaFinal.json` conserva el resultado completo. El aumento de metadatos incluye recursos de control y cachés de prueba generadas por Unity; las cachés pesadas siguen excluidas de Git.

Unity actualizó algunos ajustes serializados URP, build/ProBuilder, preloaded Input Actions y la caché de fuente fallback TMP durante importación/build. No son cambios de arquitectura y se revisan antes del commit; no se descartan a ciegas.

## Entregables y uso

- Código/recursos y commits locales reales en rama `main`; base `9cb07be`, runtime `b80a027`, instalación/recursos en commit posterior (`git log`). Sin remoto y sin push.
- Windows: `Builds/SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe`, entregar la carpeta completa.
- ZIP final: `Builds/EntregaFICCT_20261212_070939.zip`, verificación completa descrita abajo.
- `README.md`, este informe, `PROGRESO_JUGABILIDAD_FICCT.md`, `GUION_VIDEO_FICCT.md`.
- Video: guion preparado, **no grabado**.

### Pasos exactos para el docente/alumno

1. Activar una licencia válida desde Unity Hub si el Editor la solicita; abrir proyecto con Unity **6000.4.9f1** y esperar compilación. Para presentar sin Editor, usar directamente el EXE completo.
2. Abrir únicamente `Assets/Scenes/FICCT236.unity`, fuera de Play.
3. Ejecutar **FICCT > Instalar Jugabilidad Completa** una vez; guardar cualquier cambio propio cuando Unity lo solicite. El menú conserva respaldo.
4. Ejecutar **FICCT > Validar Jugabilidad Completa**.
5. Play: WASD/ratón, Shift correr, C mantenida para agacharse, E contextual, clic mantenido para descargar, Esc pausa.
6. Activar pulsador, ayudar a tres heridos, acompañarlos al encuentro y llegar vivo. El desorientado es adicional. R o botón desde resultados reinicia.
7. Para ejecutar sin Editor, abrir el EXE de la carpeta completa descomprimida. No hacen falta menús de instalación en el ejecutable.

No ejecutar Reconstruir Facultad ni otros generadores para instalar este juego.

## Cierre de entrega y reproducción

- **ZIP:** `Builds/EntregaFICCT_20261212_070939.zip`, 91.043.603 bytes, 341 archivos.
- **SHA256 ZIP:** `ca58a60eed8197cbbd4a3726cbd187bde6ff6410c2b93455eddb2a9e53b5069c`.
- CRC correcto y todos los archivos extraídos coinciden con su manifiesto SHA256; ver `Evidencia/ZIP_Verificacion.json`.
- Se lanzó el EXE **desde la carpeta descomprimida**, sin batchmode y con ventana normal. Informe `Evidencia/Partida_20261212_071037.json`: **44/44, 0 errores, exitCode 0**; hashes EXE/runtime idénticos a los probados antes de empaquetar.
- El ZIP contiene documentación/evidencia del corte previo al ensayo de extracción. La comprobación adicional posterior, este cierre y el registro de ZIP están versionados en `Evidencia/` y en este informe del repositorio; no se altera el ZIP ya verificado.
- Scripts, recursos y herramientas están en commits locales reales. No hay remoto configurado ni se hizo push.
- **Pendientes externos explícitos:** activar licencia válida para volver a abrir el Editor y realizar un nuevo BuildPipeline completo; grabar el video a partir del guion. La ejecución del juego entregado no depende de abrir Unity ni de activar el Editor.
- **No se certifica:** recorrido manual continuo, escucha humana del audio, rendimiento en otro equipo ni un video inexistente. Sí se certifican las comprobaciones automatizadas reales detalladas y su repetición en el player extraído.
