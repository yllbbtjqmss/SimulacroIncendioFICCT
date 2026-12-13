# Progreso del simulacro FICCT

## Punto de reanudación comprobado
- Respaldo completo: `Respaldos/Jugabilidad_Antes_20261212_045827/`.
- Commit base real: `9cb07be` (repositorio antes sin commits ni remoto).
- No existían scripts nuevos de jugabilidad ni archivos incompletos. Arquitectura y escena conservadas.
- Git no tenía identidad configurada; los commits del agente usan explícitamente `OpenCode <opencode@local.invalid>`, sin modificar identidad global.

## Tareas
- [x] Ultima peticion: UN pulsador junto a Acceso_Este del Decanato aplicado y guardado por Unity autorizado. Menu `FICCT > Agregar pulsador junto al Decanato` ejecutado dos veces: seis pulsadores, cinco originales intactos; firma de todos los componentes antiguos identica salvo lista de hijos Pulsadores. Centro (-2.86,1.40,7.4688), caja roja/centro blanco/boton/placa. Mensajes «Espera a que comience el incendio» / «¡Alarma activada!». No se ejecuto correccion de cinco colliders ni reinstalacion completa. Compilacion real de fuentes importadas Runtime/Editor sin errores/advertencias.
- [x] Ensayo Play real final del nuevo pulsador: **39/39 PASS, cero errores**, `Evidencia/Pulsadores/Play_20261212_110158_836/Resultado.json`. Caja/placa detectables, E tras pausa funciona, mensajes exactos, HUD, sirena/muestras, luces, **20/24 NPC ya en evacuacion** y repeticion estable. Captura real `AlarmaActivada.png`. Final nativo: fuera de Play, compilacion inactiva, escena guardada (`dirty=False`). Ver `PULSADOR_DECANATO_FICCT.md`. Sin EXE/ZIP.
- [x] Pulsadores: permiso MCP reautorizado por usuario; diagnostico nativo y primer Play real ejecutados. Cinco pulsadores/capas/Input habilitados. Fallo real confirmado al apuntar etiqueta ALARMA: Raycast golpeaba pared porque etiqueta quedaba fuera del trigger. Primer ensayo tambien no registro toque E tras pausa ni activo alarma; informe conservado.
- [x] Correccion escrita: trigger de cada pulsador cubre caja y etiqueta; entrada E por started en la accion Hold, solicitud consumida una sola vez y reseleccion al pulsar; mensajes exactos y explicacion antes de incendio. Sin cambios de arquitectura/NPC/Decanato/puntajes; instalador futuro actualizado solo en definicion de ese collider.
- [ ] Correccion de los cinco triggers anteriores SUSPENDIDA por la ultima peticion de conservarlos: NO ejecutar `CorreccionPulsadoresFICCT.Aplicar`. El codigo de entrada E/mensajes si fue compilado/importado y validado en las 38 pruebas del nuevo pulsador. Sin EXE/ZIP.
- [x] Correccion exclusivamente visual de Decanato: PlacaEscritorio eliminado de la escena guardada; unico DECANATO blanco sobre placa azul 85x20 cm sobre Acceso_Este de SalaDocentes. Instalador visual actualizado y menu `FICCT > Corregir solo rotulo del Decanato` con respaldo/Undo, sin reinstalar sistemas.
- [x] Comparacion con respaldo: 38493 documentos existentes identicos; cambios limitados al texto/placa/jerarquia de senalizacion, sin colliders ni referencias nuevas sin resolver. Runtime/Editor C# desde disco: ambos exitCode0 sin diagnosticos.
- [ ] Revision visual/importacion nativa de esta ultima correccion: puente sigue denegado (Connection revoked). Escena corregida en disco, sin forzar recarga ni sobrescribir el estado abierto del Editor. Ver `CORRECCION_ROTULO_DECANATO.md` para preservar cambios sin guardar.
- [x] Puntaje institucional: nucleo puro 50/80/100, datos separados del comportamiento, concesion en RegistrarPersona, HUD/resultados y perfiles formales escritos.
- [x] Instalador localizado de Decanato/roles, menus de validacion y ensayo Play, integracion al instalador general y documentacion en `PUNTAJE_DECANATO_FICCT.md`.
- [x] Nucleo de puntaje: 2071 pruebas C# reales PASS; suma 50→130→230, duplicados, maximo1310, reinicio, categorias, aleatorios. Runtime/Editor completos compilados desde disco con referencias Unity: ambos exitCode0 y sin diagnosticos. Fuentes nuevas agregadas explicitamente a rsp temporales, NO se afirma importacion Unity.
- [ ] Aplicar `FICCT > Instalar puntaje y Decanato (local)` en Unity y Ctrl+S; luego validar y probar Play. Puente Unity rechazado explicitamente (Connection revoked): no alterar permisos ni usar otra via para eludirlo. No se aplico esta ampliacion a la escena. Menus manuales listos; ver informe.
- [x] Mejora visual NPC: scripts de construccion low poly y animacion independiente guardados. No se cambia logica de evacuacion ni colliders.
- [x] Compilacion Runtime/Editor real sin errores; aplicacion nativa localizada y validacion completa aprobadas. Componentes de navegacion/logica/colliders identicos antes y despues; arquitectura intacta respecto al estado abierto del usuario.
- [x] Pruebas geometricas nativas: 1562 comprobaciones, cero errores (reposo/caminar/correr/agacharse, suelas, alturas, materiales y no duplicacion).
- [x] Vista GPU URP guardada en `Evidencia/NPC/VistaModelos.png`; escena guardada con modelos, conservando cambios previos del usuario y respaldo del estado abierto.
- [x] Ensayo final Play aprobado: 24 caminando, 18 corriendo, 24 con brazos animados; tres heridos agachados y se levantan al ayudar; cero errores. Informe `Evidencia/NPC/PlayAnimacion.txt`. Sin nuevo EXE/ZIP por peticion del usuario.
- Primer ensayo Play no aprobado: el temporizador de Editor conto carga/foco sin suficientes frames de simulacion (0 NPC moviendose). Se ajusta SOLO el arnes de prueba a tiempo simulado con watchdog y QueuePlayerLoopUpdate; sin debilitar umbrales ni cambiar jugabilidad.
- Segundo ensayo: 21 NPC caminando y 20 con brazos animados, cero excepciones; sin carrera/ayuda porque el arnes llamaba alarma antes del incendio y la API la rechazaba correctamente. Se corrige el orden SOLO en la prueba (IniciarIncendio antes de ActivarAlarma); se permite background durante el ensayo y se enfoca Unity. Se conservan informes fallidos como Intento1/Intento2.
- [x] Respaldo, auditoría y commit base.
- [x] Extensiones docentes compiladas y comprobadas dentro del player real.
- [x] Coordinador, fuego/humo/extintor/interacciones escritos; integración en copia creada.
- [x] 24 NPC, rescates y rutas escritos; posiciones iniciales con rutas comprobadas nativamente.
- [x] Shader Graph real importado y medido en GPU; HUD/resultados comprobados dentro del player.
- [x] Instalador y validador creados; segunda instalación sin duplicados y arquitectura sin cambios en copia.
- [x] Compilación real y pruebas nativas/partida: 44/44 PASS en el player actualizado.
- [x] Build Windows nativo 3 + actualización Mono con opciones PLAYER reales; ejecutable probado.
- [x] ZIP, hashes/CRC y prueba del EXE extraído: 44/44 nuevamente en ventana normal.
- [x] README, guion de video e informe preparados; commits de implementación reales.
- [ ] Nuevo BuildPipeline completo tras activar licencia válida del Editor (bloqueo externo, no ocultarlo).
- [ ] Video: guion listo, no grabado; recorrido manual continuo no certificado.

## Pruebas realizadas hasta este punto
- Consulta nativa inicial: Unity 6000.4.9f1, fuera de Play, escena única FICCT236, sin cambios pendientes.
- Compilación Runtime/Editor con `Tools/Verificar-FICCT.ps1`: sin errores, advertencias de APIs obsoletas.
- Primer ensayo nativo de instalación detectó `new NavMeshPath()` en inicializador de MonoBehaviour (24 excepciones). Corregido: creación en Awake. El primer informe NO cuenta como éxito limpio.
- Copia integrada generada en `Assets/FICCTJugabilidad/Build/FICCT236.unity`, sin modificar la escena original. Falta repetir ensayo tras la corrección y probar comportamiento real.
- Se añadió `PruebaPartidaFICCT.cs`: prueba automatizada del player con Input System/PhysX/NavMesh/GPU, victoria, derrota y recargas. Todavía NO se declara pasada.
- Commit de implementación: extensiones docentes y componentes runtime registrados; consultar `git log` para el hash vigente.
- Build Windows iniciado mediante `Tools/UnityFICCT_BuildJugabilidad.cs.txt`, transcripción prevista `Respaldos/Jugabilidad_BuildWindows.json`. El comando nativo repite primero la instalación en copia. No lanzar un segundo build mientras el primero siga activo.
- README y guion de video creados. El video NO se ha grabado.

## Archivos de implementación nuevos
- `Assets/Scripts/FICCT/Jugabilidad/`: PartidaFICCT, FocoIncendioFICCT, InteraccionFICCT, ObjetivoFICCT, PersonaSimulacroFICCT, SalidaFICCT, ZonaEncuentroFICCT, SenalFICCT, HUDFICCT, PruebaPartidaFICCT.
- `Assets/Editor/FICCT/InstaladorJugabilidadFICCT.cs`, `PruebasJugabilidadFICCT.cs`.
- `Assets/FICCTJugabilidad/`: Shader Graph, material de señal, extintor, materiales de ropa/espuma y referencias a las acciones originales; copia integrada para build.
- Tools: generador del Shader Graph, comandos IPC de instalación/build, lanzador de pruebas del player.
- Originales modificados aditivamente: controlador, salud, fuego, gestor, humo, luces y persona. LimiteEscenario intacto. Puertas/mamparas ceden E al selector central.

## Reanudación: primer player real
- Commit runtime: `b80a027`; base `9cb07be`.
- Build nativo: Succeeded, 0 errores, 485 advertencias (principalmente ConvGeneric del paquete IA existente), 247439292 bytes. El puente señaló fallo por advertencias pese al resultado real de BuildPipeline.
- Ejecutado player Windows con GPU real. Informe: `Builds/Pruebas/Partida_20261212_053543.json`; log adyacente.
- Aprobó: 24 agentes/20 en actividad, C, incendio/crecimiento/propagación, daño 8.00/s frente a 3.00/s agachado, recogida/E/alarma, sirena/luces, Raycast/espuma, extinción pequeña/resistencia grande, dos rutas iniciales, desorientado, tres seguidores y llegadas, victoria/derrotas, contador único y ambos reinicios.
- FALLARON cinco comprobaciones: movimiento WASD, Carve real (ruta 8.004 m antes/después), alternativa, señales independientes y colores GPU (negros). No se declara finalizado.
- Cambios posteriores aún NO incluidos en ese EXE: clearance del agachado, exclusividad E en resultados, bloqueo seguro/reintentos, reserva de foco, propagación sin actores cercanos y no reingreso de evacuados; validador robusto/APIs actuales.
- No quedaron builds ni pruebas ejecutándose al retomar. Se conservan cambios de configuración generados por Unity; se revisarán antes de commit.
- Auditoría intermedia ejecutada: escenas fuente, generadores y LimiteEscenario idénticos al respaldo; 273 GUID válidos y únicos (`Respaldos/Jugabilidad_AuditoriaIntermedia.json`).
- Consulta nativa: escena fuente limpia/fuera de Play; jugador (0, 0.05, 3), sin contacto arquitectónico inicial; Move contiene WASD; cámara activa y Shader Graph soportado/sin errores de importación. Faltaba detalle runtime para diagnosticar el desplazamiento.
- Compilación separada Runtime/Editor de la segunda iteración: sin errores ni advertencias C#. Build nativo de iteración 2 en curso, salida `Respaldos/Jugabilidad_BuildWindows_Iteracion2.json`.
- Iteración 2 agrega motivo de rechazo del bloqueo, duración desde su activación real, reintentos acotados en prueba, verificación de incorporarse y exclusividad E final, control cian de render y RenderRequest URP explícito. No se debilitaron umbrales de Carve/color/movimiento.
- Build iteración 2: Succeeded, 0 errores, 485 advertencias, 247444464 bytes. Player `Partida_20261212_054347.json`: falló, no entrega aprobada. Confirmó C/soltar C y demás casos hasta bloqueo; abortó en creación del control GPU porque Shader.Find devolvió null (shader de control excluido del build).
- Diagnóstico confirmado de movimiento: input (0,1), contacto sólo Below, desplazamiento 0.1219 m; `minMoveDistance=0.001` original descarta desplazamientos submilimétricos a FPS altos. Corrección mínima en Awake: minMoveDistance=0.
- Rechazos de bloqueo identificaron consultas desde escaleras. Iteración 3 consulta CalculatePath del agente vinculado, evitando reproyección a otro polígono/piso; conserva PathComplete y protección de actores/alternativa. Añade material de control GPU en Resources para inclusión real y habilita agentes en Start después de NavMeshSurface.
- Auditoría ampliada de referencias terminada: ninguna referencia NUEVA sin resolver. Hay 13 referencias preexistentes no localizadas por escaneo de .meta (principalmente ajustes URP); se conservan, no se inventan GUID. Evidencia `Respaldos/Jugabilidad_AuditoriaReferencias.json`.
- Build 3 generado: Succeeded, 0 errores, 485 advertencias, 247463472 bytes. Player 3 en ejecución; lanzador ahora registra SHA256 del EXE y Assembly-CSharp.dll junto al JSON para vincular evidencia y binarios.
- Prueba GPU aislada en Editor completada con RenderRequest tras inicialización: normal verde tenue (0.004,0.118,0.024), emergencia verde (0.110,1,0.427), bloqueo rojo (1,0.067,0.043); PNG y transcripción en Respaldos. No sustituye aún el player GPU.
- Commits adicionales reales: `87b9a5d` instalador/recursos; ajustes serializados de Unity en commit separado. Herramienta de ZIP exige informe aprobado y hashes runtime coincidentes, verifica CRC y cada archivo extraído.
- Player 3 `Partida_20261212_054751.json`: movimiento YA PASA (1.1205 m/0.35 s), control GPU cian y Shader Graph GPU YA PASAN, seguimiento/victoria/derrotas/reinicios/exclusividad E pasan. Persistían bloqueo/Carve/señales y un test de variación que consultaba antes de elegir rutas.
- Diagnóstico nativo adicional sobre datos ORIGINALES: desde P2–P4 la consulta directa a la alternativa resulta incompleta incluso sin incendio; todos los tramos NPC→PB y PB→alternativa son completos. `Respaldos/Jugabilidad_RutasSegmentadas.json` conserva resultados (el puente marca advertencia por duplicación temporal de superficie al abrir copia; se descartó esa copia, sin guardar fuente).
- Solución efectiva: un punto de navegación aditivo en PB (0,0,12), con validación y recorrido real por etapas. NO se modificó/horneó NavMesh, ni arquitectura, ni se aceptaron rutas parciales. Seguidores pueden usar PB si falla una consulta larga. El test de evacuación espera elección real, no confunde rutas de actividad previa con evacuación.
- Build 4 en curso: incluye esa corrección, espuma no reducida por escala de boquilla, trigger de quemadura ajustado al ancho real de las llamas de bloqueo y pruebas de alarma automática/sin misión + misión posterior.
- Auditoría final de archivos/referencias terminó: 275 GUID válidos/únicos, escenas/generadores/límites intactos y cero referencias nuevas sin resolver.
- Log del player 3 revisado: sin `Failed to create agent`, excepciones ni errores; la habilitación diferida tras NavMeshSurface eliminó los 24 avisos iniciales.
- Reinicio del servidor interrumpió build 4 y cerró Unity/los workers. Instalación 4 SÍ dejó informe limpio `Respaldos/Jugabilidad_Nativa_20261212_055521/InstalacionYReferencias.txt`, pero NO produjo BuildWindows.txt ni actualizó runtime (DLL sigue siendo build 3, 05:47:32). No se confunde instalación con build terminado.
- Fuente FICCT236 después del reinicio: mismo SHA256 original. Sin procesos Unity/player/build supervivientes. Se reabrió el mismo proyecto con Unity 6000.4.9f1 (nuevo PID inicial 24600), sin restaurar ni sobrescribir escenas; hay que esperar inicio/puente, comprobar escena y reejecutar SOLO build pendiente.
- Bloqueo externo confirmado: la nueva apertura solicita activación válida (`No valid Unity Editor license found`). El Editor no llegó a abrir el proyecto/puente. No se alteraron licencias ni se elude la activación. BuildPipeline completo 4 queda pendiente de licencia.
- Recuperación legítima del player: compilación con `.rsp` PLAYER real (UNITY_STANDALONE_WIN/DEVELOPMENT_BUILD, SIN UNITY_EDITOR), Roslyn/source generators instalados. DLL nativa 3 original era idéntica a la salida Bee (SHA256 C9F284...513F); respaldo completo DLL/PDB antes de actualizar en `Respaldos/Jugabilidad_HotfixMono_20261212_070032/`. Se actualizó sólo el ensamblado Mono del juego en el build existente; NO se afirma nuevo build completo. Registro `ACTUALIZACION_MONO.json` dentro del build.
- Compatibilidad en PartidaFICCT: crea únicamente el paso PB aditivo al iniciar si la copia anterior no lo serializaba y valida SamplePosition/altura. No modifica arquitectura ni datos NavMesh. No duplica sistemas.
- Player actualizado ejecutándose con pruebas reales; nueva compilación separada Runtime/Editor también pasó sin errores/advertencias. Auditoría final ampliada en ejecución por el meta de Resources autogenerado por Unity.
- Primer intento Mono rechazado por el player al deserializar nivel (`Position out of bounds`), sin llegar a emitir JSON: añadir un campo Transform serializado no es compatible con ese nivel binario. NO se entregó ni empaquetó. Se corrigió a propiedad con caché privada no serializada que encuentra/crea sólo el punto aditivo. Se restauró exclusivamente nuestra DLL base respaldada antes de recompilar. Segundo hotfix en `Respaldos/Jugabilidad_HotfixMono_20261212_070452/`; el player YA deserializa, inicia y pasa controles/recogida en prueba; esperar el informe completo.
- RESULTADO APROBADO: `Partida_20261212_070503.json`, 44/44, 0 errores, exitCode 0. Carve real 8.004→33.347 m, recálculo, señales independientes, GPU, 3 rescates, victoria/derrotas, reinicios y alarma automática/manual posterior PASS. Evidencia íntegra y hashes copiados a `Evidencia/`. Runtime SHA256 `04770D6E6BEEB1FA9642270E285D2AAE67EAC3A79A92726305E6D3834CCCE01C`.
- Auditoría final posterior a recursos de prueba/reinicio: 279 GUID válidos/únicos y cero referencias nuevas sin resolver; fuente/arquitectura intactas. Copia versionable en `Evidencia/`. Compilación separada Runtime/Editor de la fuente definitiva después de la propiedad compatible: sin errores/advertencias.
- ZIP creado y validado CRC + SHA256 de cada archivo extraído: `Builds/EntregaFICCT_20261212_070939.zip`, 341 archivos, 91043603 bytes, SHA256 `ca58a60eed8197cbbd4a3726cbd187bde6ff6410c2b93455eddb2a9e53b5069c`. El EXE extraído se está probando mediante `-ConVentana` (sin batchmode), desde `Builds/VerificacionZIP_20261212_070939/SimulacroIncendioFICCT/`.
- CIERRE: copia extraída con ventana normal aprobó 44/44, 0 errores, salida 0 (`Partida_20261212_071037.json`). Se revalidaron CRC y los 341 hashes DESPUÉS de jugar. Misma DLL runtime y EXE. Evidencia posterior y cierre en el repositorio; ZIP no modificado.

## Siguiente tarea
Ultima peticion COMPLETADA: UN pulsador nuevo en pared exterior junto a Acceso_Este del Decanato PB, aplicado/guardado y probado en Play autorizado (39/39, NPC evacuando 20/24). Segunda ejecucion no duplica: seis en total, cinco originales sin cambios. Escena final fuera de Play y guardada. Proximo paso exacto del usuario: Play, clic en Game, ir a puerta Decanato izquierda del pasillo, apuntar al nuevo pulsador a 1–2 m y pulsar E despues de iniciarse incendio. Ver `PULSADOR_DECANATO_FICCT.md`. No ejecutar correccion de los cinco pulsadores ni instalador completo, tocar puntajes/NPC/Decanato o regenerar arquitectura. Sin EXE/ZIP ni push.

## Ampliacion de puntaje/Decanato (ultima tarea)
- Categoria institucional independiente de los comportamientos existentes. Asignacion prevista: desorientado = Decano opcional100, dos normales PB = Docentes80, resto21 = Estudiantes50. Maximo1310; tres heridos y victoria originales sin cambios.
- Oficina como sector visual de SalaDocentes PB: reutiliza mesa, silla y puerta existentes; agrega alfombra, rotulos, PC y una visita con collider/Carve local, todo bajo JugabilidadFICCT. No modifica generadores ni arquitectura original; menu con respaldo/Undo/rollback y validaciones de espacio/ruta.
- Concesion unica desde RegistrarPersona al llegar, datos transitorios por NPC, desglose, HUD nuevo, resumen victoria/derrota y clasificacion. No se puntua por ayudar, no se duplican puntos, reinicio limpia modelo/banderas.
- Pruebas reales NO Unity: 2071 PASS sobre codigo C# puro y compilacion completa Runtime/Editor separada desde disco con Roslyn/referencias reales (sin diagnosticos). La herramienta original de verificacion de fuentes importadas se detuvo por metas/importacion pendientes; no se debilito. Herramienta nueva explicita que incorpora fuentes desde disco y NO certifica importacion/Play.
- Primer arnes .NET incluyo DLL nativas por error (CS0009); corregido para referenciar solo ensamblados administrados necesarios. Se ejecuto nuevamente y paso; los errores no se ocultaron.
- Herramientas nuevas: `Tools/Probar-PuntajeFICCT.py`, `PruebasNucleoPuntajeFICCT.cs.txt`, `Compilar-PuntajeFICCT.py`. Evidencia `Evidencia/Puntaje/`.
- Pendientes explicitos: aplicar menu y comprobar nativamente roles/duplicados, HUD/resultados, rutas, Carve, colisiones y oficina; ensayo preparado 50→130→230 con llegada caminada tras Warp solo de preparacion. NO se declara ejecutado. Imagen del decano no accesible/no adjunta; aspecto construido segun descripcion, sin afirmar parecido a foto.

## Cierre de mejora visual NPC
- Nuevos: `AnimacionPersonaFICCT.cs`, `ModelosNPCFICCT.cs`, `PruebasModelosNPCFICCT.cs`, `PruebaAnimacionNPCPlayFICCT.cs`, materiales/mesh propios en `Assets/FICCTJugabilidad/ModelosNPC/`, comandos reproducibles `Tools/UnityFICCT_*VisualNPC.cs.txt` y evidencia `Evidencia/NPC/`.
- Modificados: instalador/validador (incluyen modelo humano tanto en instalaciones nuevas como existentes), README y este progreso. La escena ya tenia cambios del usuario al retomar; se conservaron y respaldaron antes de modificar SOLO los modelos.
- El modelo visible no tiene colliders; Cuerpo/Cabeza antiguos solo ocultan renderer. Se mantienen NavMeshAgent, PersonaEvacuando y PersonaSimulacroFICCT originales con sus referencias/parametros; API de salud/fuego/misiones/evacuacion y suite original intactas.
- Se usaron primitivas/geometria propia sin paquetes ni assets de terceros. Solucion de piernas geometrica para suelas horizontales y apoyo; animacion ligada a velocidad horizontal real, respiracion sin rebote de los pies.
- Pruebas aprobadas: compilacion separada Runtime/Editor; validacion completa nativa; firma arquitectonica y serializacion funcional iguales antes/despues; 1562 verificaciones geometricas; render URP; ensayo final Play de 12 segundos simulados. Intentos fallidos del arnes conservados, no contados como exitos.
