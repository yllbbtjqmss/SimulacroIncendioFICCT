# Puntaje institucional y Decanato — estado real

## Implementacion

Se conserva la poblacion de 24 y su comportamiento original: **20 normales + 3 heridos + 1 desorientado**. La categoria institucional es independiente:

| Categoria | Cantidad prevista al instalar | Valor |
|---|---:|---:|
| Decano | 1 (el desorientado existente) | 100 |
| Docente | 2 (normales existentes de PB) | 80 |
| Estudiante | 21 (incluidos los tres heridos originales) | 50 |

Maximo **1310**. El Decano necesita orientacion con E y luego evacua con la logica existente. Es una oportunidad opcional; NO cambia los requisitos de victoria ni sustituye a los tres heridos obligatorios.

El puntaje se concede exclusivamente desde `PartidaFICCT.RegistrarPersona`, tras la validacion existente de alarma, llegada y unicidad. Se rechazan actores ajenos a la partida. No se puntua al encontrar/ayudar, ni se vuelve a sumar por el mismo ID. Se guarda bandera transitoria `YaPuntuada`, desglose y total; el resultado se congela al finalizar y todo se reinicia al recargar la escena.

HUD: tres lineas compactas debajo del estado, fuera de las notificaciones centrales. Resultados: puntaje y desglose tanto en victoria como derrota, mas clasificacion por porcentaje del maximo (<40 %, 40 %, 70 %, 90 %).

## Oficina localizada

El instalador reutiliza la **SalaDocentes PB**, su mesa administrativa, silla y puerta existentes SIN moverlos ni modificar sus colliders. Delimita visualmente un sector mediante alfombra, rotulo DECANATO en el acceso, placa en escritorio, computadora y una silla de visita del prefab original. No crea tabiques ni otros ambientes, no reconstruye pisos ni hornea NavMesh.

La silla nueva conserva collider y tiene un unico NavMeshObstacle Carve local. Se buscan posiciones libres/navegables para el Decano y un docente; el segundo permanece en su ubicacion razonable de PB. Si faltan muebles/puerta, posiciones seguras o rutas, el menu cancela y revierte mediante Undo: no adivina geometria. Todo lo nuevo queda bajo `JugabilidadFICCT/DecanatoPB_FICCT`, fisicamente dentro de SalaDocentes, para conservar intacta la jerarquia arquitectonica.

Visuales: Decano masculino, saco oscuro, camisa clara, corbata, cabello corto oscuro e insignia; docentes con ropa sobria, credencial y gafas. Se conservan las animaciones low poly. **No se recibio una imagen adjunta accesible** en esta tarea: el aspecto se basa en los rasgos descritos, no se afirma parecido fotografico.

## Aplicar y verlo en Unity

**Esta ampliacion esta escrita y compilada desde disco, pero NO se aplico a la escena abierta:** el puente de Unity devolvio `Connection revoked`. No se alteraron sus permisos, licencias ni la escena para eludirlo.

1. En el Unity ya abierto, detener Play y usar **Assets > Refresh**; esperar la compilacion. No abrir otra instancia.
2. Abrir `Assets/Scenes/FICCT236.unity` y conservar cualquier cambio propio.
3. Ejecutar **FICCT > Instalar puntaje y Decanato (local)**. Guarda una copia del estado abierto en `Respaldos/Decanato_*/AntesDecanato.unity`; admite Undo. No reinstala incendios, HUD completo, jugador ni evacuacion.
4. Si aparece un error de espacio/ruta, leer Console: la operacion se revierte, sin reconstruir nada. Si se completa, **Ctrl+S**.
5. Ejecutar **FICCT > Validar puntaje y Decanato**. Comprueba referencias, poblacion, cantidades, HUD y ausencia de duplicados sin modificar la escena. Es una validacion estatica, no certifica Carve en Play. Para comprobar idempotencia ejecutada puede repetirse la instalacion localizada (siempre con respaldo) o usarse el menu existente **FICCT > Probar instalacion de jugabilidad en copia nativa**, que ejecuta dos instalaciones sobre copia y compara arquitectura/cantidad de objetos.
6. Pulsar **Play**. Ver PUNTAJE 0/1310 en el HUD.
7. El instalador completo tambien incluye la ampliacion para instalaciones futuras; NO es necesario ejecutarlo en esta escena ya jugable.

## Comprobarlo jugando

- Esperar incendio y activar un pulsador. Acercarse a los tres heridos, E y acompanarlos al encuentro: cada estudiante aporta 50 solo cuando llega.
- Los dos docentes evacuan como NPC normales: 80 al llegar cada uno. No requieren una nueva mision.
- Buscar al Decano en SalaDocentes PB, orientarlo con E durante la alarma y dejar que llegue al encuentro: 100. Interaccion muestra su valor, sin concederlo anticipadamente.
- Revisitar la zona o esperar OnTriggerStay no duplica puntaje. Victoria/derrota muestran el total obtenido hasta ese instante. R reinicia y vuelve a cero.
- Pueden llegar otros estudiantes mientras juegas: por eso el total manual no necesariamente sera exactamente 230.

## Pruebas efectivamente ejecutadas

- **2071 comprobaciones PASS** sobre el codigo C# real de `MarcadorPuntajeFICCT`, sin Unity: valores, suma 50→130→230, duplicados incluso cambiando categoria, IDs invalidos, maximo 1310, reinicio, clasificaciones y 1000 registros aleatorios contrastados con un modelo independiente. `python Tools/Probar-PuntajeFICCT.py`; informe `Evidencia/Puntaje/NucleoPuntaje.txt`.
- **Runtime y Editor compilados por separado, exitCode 0 y sin diagnosticos C#**, con Roslyn/referencias reales de Unity. Las fuentes nuevas se agregaron explicitamente a copias temporales de los rsp, porque aun no estan importadas: esto NO equivale a compilacion/importacion ejecutada por Unity. `python Tools/Compilar-PuntajeFICCT.py`; informe `Evidencia/Puntaje/CompilacionDesdeDisco.json`.
- Intento de consulta nativa: rechazado por permisos (`Connection revoked`). NO se reintento ni se uso otra via de control del Editor.
- Inspeccion del YAML guardado confirma SalaDocentes PB y mesa/silla originales; no sustituye PhysX/NavMesh reales.

## Pendiente de ejecutar en Unity

No se certifican aun apertura/importacion sin errores, aplicacion efectiva de 1 Decano/2 Docentes, idempotencia nativa, ubicacion/colisiones, Carve, circulacion, HUD/resumen o llegadas reales con puntaje. Los menus estan preparados para verificarlos.

**FICCT > Probar puntaje en Play (escenario controlado)** valida primero y pide guardar. Prepara un estudiante, un docente y el Decano a 8 m del encuentro con Warp SOLO como preparacion, detiene temporalmente a los demas y deja caminar realmente a los tres al encuentro. Comprueba 50→130→230, ayuda sin puntaje, registro lejano rechazado, duplicados, HUD, derrota, reinicio y presentacion de victoria. Comprueba tambien rutas de los 24 y ambas salidas tras Carve de la nueva silla. Sale de Play automaticamente y solo entonces produce `Evidencia/Puntaje/PlayPuntaje.json`. No acredita una partida manual continua ni cumplimiento real de misiones en el ensayo visual de victoria.

La suite historica de 44 pruebas no se modifico; queda pendiente repetirla tras instalar esta ampliacion. Se conserva el EXE/ZIP anterior, SIN estos cambios. No se genero otro build ni se hizo push. Esta ampliacion agrega campos serializados/componentes: cuando se apruebe visualmente, generar un BuildPipeline completo; NO reemplazar solo la DLL del ejecutable antiguo con el hotfix Mono anterior.

## Archivos

Nuevos Runtime, en `Assets/Scripts/FICCT/Jugabilidad/`: `MarcadorPuntajeFICCT.cs` (modelo puro), `DatosPersonaFICCT.cs` (categoria/bandera), `OficinaDecanoFICCT.cs` (referencias locales), `PruebaPuntajeFICCT.cs` (ensayo explicito).

Nuevos Editor: `Assets/Editor/FICCT/InstaladorDecanatoFICCT.cs` (instalacion segura localizada), `PruebasDecanatoFICCT.cs` (validacion de duplicados/referencias y Play; la ejecucion doble idempotente se puede comprobar con la prueba de copia nativa existente).

Modificados: `PartidaFICCT.cs` (concesion y totales), `HUDFICCT.cs` (texto y resumen), `InteraccionFICCT.cs` (descripcion del rol/valor), `AnimacionPersonaFICCT.cs` (identificador visual del perfil, sin cambiar animacion), `ModelosNPCFICCT.cs` (atuendos formales y reconstruccion solo cuando cambia perfil), `InstaladorJugabilidadFICCT.cs` (integracion/validacion). Nuevas herramientas en `Tools/`: `Probar-PuntajeFICCT.py`, `PruebasNucleoPuntajeFICCT.cs.txt`, `Compilar-PuntajeFICCT.py`. Documentacion/evidencia actualizadas.
