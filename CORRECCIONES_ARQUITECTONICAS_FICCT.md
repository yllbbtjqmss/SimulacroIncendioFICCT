# Corrección localizada del núcleo FICCT236

## Reparación de intersecciones y Undo tras los dos intentos fallidos

Se revisó `Editor.log`: ambos intentos reportaron 862/874 verificaciones, los mismos 12 errores de mamparas y las advertencias de botoneras durante la reversión. La excepción de `Aplicar()` era la consecuencia de esos errores, no su causa.

**Causa geométrica comprobada:** el collider del prefab `Aula_11/Puerta/HojaAbierta_180` ocupa X [-1.460,-1.390] y Z [1.270,2.330] en el piso. La mampara anterior, situada en Z=1.4, cruzaba esa hoja de madera con su puerta 1 cerrada (configuraciones A/C). La separación necesaria calculada por SAT era 0.160 m. En B, la madera también invadía el paso izquierdo, cuyo ancho conservador era 1.238 m: no alcanzaba 1.3 m. Las aulas 21/31/41 repiten esa disposición. No se trataba simplemente de un falso positivo de Bounds; el validador anterior ya utilizaba ComputePenetration. Su mensaje agregado no identificaba el objeto responsable y su caja de paso no medía el ancho real.

Se ajustaron **sólo la nueva mampara y sus retornos**, sin mover la puerta original ni tocar las aulas: Z=0.65, X=0.40 con la configuración actual. El desplazamiento lateral conserva también la señal existente de escaleras; el retorno izquierdo deja lugar a la manija original del aula. Continúan las cuatro hojas, sus bisagras alternadas, vidrio, perfiles, paneles superiores, manijas y apertura inicial B. Las manijas nuevas tienen su propia envolvente de colisión.

**Anchos calculados para hojas de 0.85 m a 90°:** par izquierdo, abertura geométrica 1.680 m (cota verificada conservadora 1.678 m); par derecho, aproximadamente 1.600 m de recorrido recto libre incluyendo el retorno (cota conservadora 1.598 m). La cota incluye un volumen de paso desde el extremo de las hojas abiertas hasta 0.30 m hacia el corredor, no sólo una sección favorable del vidrio. No se redujo el mínimo de 1.300 m. Estos valores son del cálculo independiente: Unity volverá a medir los colliders realmente generados y mostrará `[FICCT PASO]` por piso/configuración/par.

El nuevo comprobador `GeometriaMamparasFICCT.cs` aplica A/B/C/D a las hojas reales, sincroniza transforms en cada estado, usa las poses de cada collider para ComputePenetration, distingue componentes de la misma hoja, mide intervalos libres con una sonda física y comprueba el recorrido con cápsula. Considera altura/radio del CharacterController y del tipo de agente de NavMesh Surface. La medición es conservadora, con muestreo de 4 mm y refinamiento de bordes; no suma tolerancias para alcanzar 1.3 m. Sólo se toleran contactos numéricos de hasta 0.5 mm, muy inferiores a las holguras físicas del diseño. Finalmente se restaura el estado previo de apertura —B durante la aplicación—, incluso si falla la validación.

**Causa Undo:** se registraban las raíces antes de terminar sus jerarquías y se añadían luego hijos sin registrar, especialmente las botoneras. Ahora cada jerarquía se completa y se registra, incluidos todos sus hijos/componentes, en un bloque `finally`: RegisterCreatedObjectUndo, RegisterFullObjectHierarchyUndo y SetTransformParent para enlazarla al padre existente. No se añaden más hijos después de registrarla. Se vacían los registros pendientes antes de revertir. Las nuevas raíces quedan registradas también si la construcción se interrumpe.

La lectura de la escena **guardada** no encontró residuos `BotoneraCentral_*`, `ZonaAscensoresCorregida` ni `MamparaAccesoPasillo`. No se ha podido inspeccionar directamente el estado nativo del editor abierto. Al ejecutar el menú se buscan además restos en memoria, incluso sin padre: sólo se retiran, tras respaldo y aviso, botoneras con metadatos del generador o con su firma completa de geometría. Los contenedores conocidos se reemplazan sin duplicarlos. No se borran objetos desconocidos por su nombre solamente.

Respaldo previo a esta reparación: `Respaldos/ReparacionMamparasUndo_Antes_20261211_145828/`, incluyendo el log y hashes de los archivos previos. No se editó externamente ninguna escena.

**Archivos de esta reparación:** modificados `FICCTObjetos.cs`, `GeneradorMamparas.cs`, `GeneradorZonaAscensores.cs`, `ValidadorCorreccionesFICCT.cs`, `CorreccionesArquitectonicasFICCT.cs`, `FICCTMampara.cs` y este documento; añadidos `GeometriaMamparasFICCT.cs` y `Tools/Comprobar-GeometriaMamparas.py`. Se revisaron pero no fue necesario cambiar `GeneradorEdificio.cs`, `ValidadorFICCT.cs`, `FICCTConfiguracion.cs` ni `FICCTElemento.cs`.

**Pruebas realizadas:** comprobación C# con Roslyn/DLL locales sin errores, reproducción de la interferencia con la instancia de prefab leída de la escena en los cuatro pisos, 3840 pruebas OBB con colliders del entorno y 24 combinaciones A–D/ancho/ángulo. Las cotas mínimas verificadas en los extremos configurables 0.8–0.9 m y 85–90° superan 1.43 m. Ejecutable de la regresión: `python Tools/Comprobar-GeometriaMamparas.py`, sin dependencias externas y de sólo lectura.

**Pendiente en Unity:** volver a ejecutar Aplicar Correcciones Arquitectónicas, comprobar los nuevos mensajes, probar A/B/C/D, tránsito desde ambos pares a aulas/escaleras, Undo y Redo (verificando que regresan/restauran las jerarquías sin advertencias), guardar y reabrir. No se ha ejecutado aquí la herramienta ni probado PhysX/Undo dentro del editor; las pruebas independientes no los sustituyen. No regenere toda la facultad. Conserve el NavMesh Surface y vuelva a hornear NavMeshFICCT **después** de una aplicación y revisión correctas.

## Archivos

Nuevos en `Assets/Editor/FICCT/`: `CorreccionesArquitectonicasFICCT.cs` (menú, respaldo y aplicación localizada), `GeneradorZonaAscensores.cs`, `GeneradorMamparas.cs` y `ValidadorCorreccionesFICCT.cs`. Nuevo en `Assets/Scripts/FICCT/`: `FICCTMampara.cs`, para seleccionar A–D desde Inspector. También este documento.

Modificados: `GeneradorEdificio.cs`, `GeneradorMateriales.cs`, `ValidadorFICCT.cs`, `FICCTConfiguracion.cs`, `FICCTElemento.cs` y `LEEME_FICCT.md`. Los valores nuevos del enum se añadieron al final para conservar los metadatos ya serializados. No se editó directamente `FICCT236.unity` ni ningún script del docente, material existente, paquete o ajuste del proyecto.

## Aplicar en el editor abierto

1. Detenga Play y espere a que Unity importe los scripts nuevos.
2. Abra y active `Assets/Scenes/FICCT236.unity`.
3. Seleccione **FICCT > Aplicar Correcciones Arquitectónicas**.
4. Lea y confirme el alcance: se guardan sus cambios actuales, pero las ediciones manuales **dentro de los sectores reemplazados** se sustituyen. Quedan respaldadas.
5. Al terminar, la escena se guarda en modo edición. Ejecute **FICCT > Validar Facultad** y revise la consola.

**No necesita regenerar el edificio completo.** El generador completo también fue actualizado para mantener estas correcciones en generaciones futuras. No use la regeneración completa para esta revisión si quiere conservar otras ediciones manuales.

La validación antigua de 588/588 corresponde al escenario previo. El validador actualizado incorpora más requisitos; antes de aplicar esta corrección es normal que informe que faltan sus elementos nuevos.

## Alcance exacto

| Sector | Planta baja | Pisos 1–4 |
| --- | --- | --- |
| Dos ascensores reubicados y alineados verticalmente | Sí | Sí |
| Una pared gris continua para los dos ascensores | Sí | Sí |
| Dos botoneras juntas en el centro, a 1.2 m | Sí | Sí |
| Indicadores de piso sobre las puertas | Sí | Sí |
| Oficinas laterales nuevas | **No** | Una izquierda y una derecha |
| Mampara académica de cuatro hojas | **No** | Una por piso |

Se eliminan exclusivamente las raíces de los letreros cuyo texto sea `PB / ESCALERAS ↓ · NO USAR ASCENSORES` o `NO USAR EN INCENDIO`, incluyendo sus hijos. Los letreros actuales no tienen soportes separados; cualquier soporte hijo exclusivo se elimina con su raíz. No se busca ni elimina señalización por el mero hecho de ser verde o roja. Se conservan, entre otros, la señal de salida principal de PB, las señales de escaleras, baños, aulas y los indicadores de piso.

Se conservan sin reconstruir aulas, seis laboratorios, baños, escaleras, balcones, fachada, mobiliario anterior, plazuela, cancha, estacionamiento, jugador y HUD. En PB se conservan también `Entrada`, `Oficinas`, `CPD` y `EspaciosComunes`. Durante la aplicación se comparan objetos y componentes de esos sectores protegidos con su estado anterior; una alteración provoca la cancelación y deshacer de la corrección. Los scripts del docente no se editan y el gestor automático de emergencia permanece deshabilitado.

### Ubicación adoptada

El frente corregido utiliza el sector este del núcleo común que antes cerraba `Losas_SinCerrarHuecoEscalera/VentanalCoreEste`, no los balcones de descanso. La fachada principal, marquesina y entrada de PB no se desplazan.

Con las medidas actuales, el frente de puertas queda en **X=6.3 m**, centrado en **Z=-5 m**, mirando hacia **-X**, a la zona común. Se reservan **3.4 m de profundidad hacia +X** hasta el límite de la losa existente (X=9.7). Así hay interior real detrás de las puertas de oficina y no se construye sobre el vacío. Los cuatro elementos superiores están en el mismo plano, en el orden visual oficina izquierda / ascensor 1 / ascensor 2 / oficina derecha. Los ascensores de PB se alinean con ellos, sin oficinas nuevas.

La pared gris central mide 5.6 m y es una sola pieza por nivel. Los ascensores siguen siendo decorativos cerrados, con dos hojas beige cada uno. Las botoneras están en X local -0.17 y +0.17 del frente compartido, entre las puertas, no en sus extremos.

Las oficinas miden inicialmente 3.2 × 3.4 m; tienen abertura real, hoja de vidrio abierta, manija, vidrio superior fijo, letrero, mesa, silla, archivador y una computadora administrativa. Estas computadoras **no son equipamiento de estudiantes ni laboratorios adicionales**.

### Acceso académico

La mampara se coloca en **X=0.40, Z=0.65 m local de cada piso superior** con las medidas iniciales, separada de las hojas existentes de las aulas y del letrero de escaleras. Cuatro hojas de 0.85 m y perfiles/holguras ocupan aproximadamente **3.92 m**. Sólo se adapta el vestíbulo entre Z=0.65 y Z=2, conectándolo con el corredor de 3 m. El desplazamiento X se recalcula según ancho de hoja/pasillo. No se mueven aulas ni se estrechan las hojas para forzarlas dentro del corredor.

Se conserva la losa existente. No hay umbral ni collider invisible de ancho completo. Los perfiles y vidrios superiores tienen colisión fija; cada hoja tiene colliders de cuerpo y manija que giran con su propio pivote. El material nuevo `VidrioAccesos` es transparente URP, neutro y de baja opacidad; no cambia el vidrio existente de aulas ni de la entrada de PB.

## Cambiar la apertura desde Inspector

Seleccione `Edificio/Piso_N/MamparaAccesoPasillo`, componente **FICCT Mampara**:

- `TodasCerradas`: A.
- `ParIzquierdoAbierto`: B, estado inicial.
- `ParDerechoAbierto`: C.
- `AmbosParesAbiertos`: D.
- `Angulo Apertura`: 85–90°.

Bisagras 1/3 izquierdas; 2/4 derechas. Todas abren hacia la zona común, en sentidos alternados. Los pivotes interiores están separados por el perfil central y holguras, para evitar el cruce de las hojas 2/3. Las manijas están en el extremo contrario de cada hoja.

Los campos `Ancho Hoja`, `Altura Hoja` y las referencias de pivotes describen la geometría generada: no cambie sólo esos datos para redimensionar las piezas. Para cambiar medidas, use **FICCT > Configurar dimensiones y generación**, edite los campos nuevos de mamparas/oficinas y vuelva a aplicar la corrección localizada. La reaplicación restablece el par izquierdo abierto y reemplaza los ajustes de esos sectores, previa confirmación y respaldo. También puede editar sus piezas individualmente; esas ediciones permanecen hasta la siguiente reaplicación.

No hay interacción por teclado ni automatización de apertura durante el juego.

## Respaldo, repetición y cambios manuales

Antes de modificar los generadores se creó:

`Respaldos/CorreccionesArquitectonicas_Antes_20261211_143331/`

Contiene los scripts anteriores, la escena con su `.meta`, recursos generados, guía anterior y hashes iniciales. La escena no se editó externamente mientras Unity estaba abierto.

Cada aplicación desde el menú crea además `Respaldos/FICCT_FECHA_HORA/` con la escena guardada previamente, recursos y scripts. `FICCT236_ConCambiosManuales.unity` conserva el estado que acaba de guardarse desde memoria, antes de reemplazar sectores. Mantenga el `.meta` de la escena original al restaurar una de sus copias.

Sectores reemplazados: los diez `Ascensores/Ascensor_N/Frente_Piso_N`, las nuevas `ZonaAscensoresCorregida`, las nuevas `MamparaAccesoPasillo`, el antiguo `VentanalCoreEste` superior y las raíces de los dos textos señalados. No se borran otros sectores ni geometría desconocida. Si se detectan escalas, dimensiones de losa incompatibles, frentes ausentes/duplicados o colliders ajenos dentro de la zona reservada para oficinas, se cancela en vez de adivinar qué eliminar.

La herramienta reemplaza las mismas raíces, no acumula otras nuevas. Los cambios están agrupados en Undo; si hay un fallo de validación, se revierten los cambios de escena de esa operación. Si usa Undo después de una aplicación exitosa, recuerde guardar nuevamente la escena. Los materiales nuevos creados pueden permanecer aunque se deshaga la geometría; no se eliminan recursos automáticamente.

## Validación y pruebas pendientes

La validación nueva comprueba distribución por nivel, ocho oficinas, diez frentes, pared gris compartida, alineación vertical, botoneras centrales, indicadores, cuatro mamparas, cuatro hojas únicas por mampara, pares, bisagras, manijas, vidrio, perfiles, colliders y pasos abiertos. Prueba las cuatro configuraciones reales y **restaura la apertura anterior en finally**. Conserva las verificaciones anteriores de aulas, baños y Missing Scripts.

La prueba inicial de 432 verificaciones consideraba hojas y perfiles pero omitía el prefab original de la puerta de aula; fue insuficiente para detectar la interferencia del vestíbulo. La regresión ampliada descrita al principio incluye ese collider real y reproduce el fallo antes de comprobar el ajuste. La comprobación C# no produjo errores; las advertencias CS0649 corresponden a campos originales serializados por Unity. No se ha afirmado una ejecución correcta de esta reparación dentro del editor.

**Queda pendiente ejecutar el menú y probar realmente:**

- Comparar los cinco niveles: PB sin oficinas laterales ni mampara académica nueva; dos oficinas y mampara en cada piso superior.
- Mirar de frente los ascensores: dos botoneras juntas en el centro, pared continua, dos hojas por puerta e indicadores legibles. Revisar que no haya restos en la ubicación anterior.
- Entrar a las ocho oficinas y verificar paredes, vidrio, iluminación existente y mobiliario, sin huecos al exterior.
- En modo edición, probar A/B/C/D desde Inspector y guardar. En Play, comprobar que las hojas cerradas bloqueen y que ambos pares abiertos sean transitables sin cruces ni enganches. Dejar B al terminar la revisión.
- Pasar del corredor a las escaleras y viceversa en los cuatro pisos; comprobar también los accesos de aulas cercanos y los balcones de P1/P2.
- Revisar entrada de PB y exteriores para confirmar que no cambiaron. Cerrar y reabrir la escena para comprobar persistencia.

**Sí debe volver a hornear NavMesh** si ya existía: oficinas, perfiles y puertas cambian sus obstáculos. Use **FICCT > Hornear NavMesh de la facultad**, y después **FICCT > Comprobar rutas NavMesh**. Hornee con la apertura que vaya a utilizar. Si cambia la apertura posteriormente, vuelva a hornear; no se implementó navegación dinámica de puertas. No se modifica ni elimina automáticamente el NavMesh anterior: al aplicar se muestra una advertencia si existe.

No se añadieron personajes, rescates, extintores funcionales, misiones ni sistemas nuevos de incendio.
# Registro histórico — sustituido por reconstrucción definitiva

Use **FICCT > Reconstruir Facultad Completa Definitiva**. Las correcciones descritas abajo pertenecen a croquis anteriores y no deben ejecutarse sobre la versión definitiva. Consulte [la documentación vigente](RECONSTRUCCION_DEFINITIVA_FICCT.md).
