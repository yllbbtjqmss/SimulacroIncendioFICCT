# FICCT236 — reconstrucción completa según croquis textual definitivo

> **Corrección localizada de entrada/terraza P1:** usar **FICCT > Corregir solo Entrada PB y Terraza P1**, no reconstruir toda la facultad. Conserva P2–P4 y los objetos actuales. Medidas, pruebas nativas e instrucciones en [CORRECCION_ENTRADA_TERRAZA_P1_FICCT.md](CORRECCION_ENTRADA_TERRAZA_P1_FICCT.md).

> **Actualización 12/12/2026:** se corrigieron las ocho colisiones sanitario/columna de la ejecución `001609_848` y se reprodujo el generador real en el Editor abierto. Dos verificaciones finales aisladas: **12.239 comprobaciones, cero incidencias y 57 rutas NavMesh completas** por ejecución. No se instaló/guardó la reconstrucción ni se probó movimiento/Undo. Véase [CORRECCION_SANITARIOS_FICCT_20261212.md](CORRECCION_SANITARIOS_FICCT_20261212.md), que prevalece sobre los estados históricos de pruebas pendientes de este documento.

> **Fuente vigente: croquis digitales corregidos.** La revisión v2 implementa los cinco PNG de `Croquis_Digitales_FICCT_corregido.zip`, incluyendo PB con banco frontal fuera de docentes. Ver [CROQUIS_DIGITALES_FICCT_IMPLEMENTACION.md](CROQUIS_DIGITALES_FICCT_IMPLEMENTACION.md) para diferencias, respaldo, pruebas y límites. Las secciones históricas siguientes describen la implementación textual previa y no prevalecen sobre los dibujos nuevos. El menú de aplicación sigue siendo **FICCT > Reconstruir Facultad Completa Definitiva**.

## Revisión integral tras la ejecución 22:58:31

Se examinaron **las 118 incidencias reales y los 3.109 colliders exportados**, no sólo el primer error. El diagnóstico completo, causas, soluciones y detalle íntegro están en [ResumenRevisionIntegral.md](Respaldos/FICCT_20261211_225831_346/ResumenRevisionIntegral.md). La configuración de esa ejecución ya era válida.

Se corrigieron las 29 holguras hoja/jamba de vidrio, tres hojas de madera contra muros, los colliders inclinados de barandas contra doce apoyos y las dos esquinas de baranda de terraza. Los 32 mensajes repetidos de puertas detectaban esos mismos contactos. Se rectificaron las 40 muestras que cruzaban pilares u hojas abiertas, conservando la arquitectura. La circulación ahora usa **cápsula completa**, no sólo una caja a la altura del torso.

El menú prueba el candidato completo dentro del Editor, agrega resultados de todas las fases e intenta NavMesh aunque la geometría falle, para no ocultar la siguiente incidencia. **No acepta un candidato que falle ninguna fase.** Guarda informes detallados de geometría, navegación, muestras y log nativo antes de revertir. Hay un ensayo opcional **FICCT > Probar candidato definitivo sin sustituir** con el mismo pipeline y reversión incluso si pasa; no es un paso obligatorio.

La nueva regresión `Tools/Analizar-CandidatoFICCT.py` usa los tamaños locales, escalas, quaternions, centros y mallas del inventario real. Reproduce los mismos 46 pares físicos y las 40 muestras obstruidas originales. Su modelo explícito de correcciones prueba también barridos de puertas, estados/ángulos de mamparas y cápsula/apoyos; **no se presenta como una exportación nueva ni como PhysX exitoso**. El nuevo exportador incorpora vértices, triángulos y rutas únicas para contrastar la siguiente ejecución.

Respaldo de esta revisión: `Respaldos/RevisionIntegralCandidato_Antes_20261211_230130/`. Archivos actuales modificados: los tres Editor `GeneradorDefinitivoFICCT.cs`, `ValidadorDefinitivoFICCT.cs`, `ReconstruccionDefinitivaFICCT.cs` y este documento; nueva herramienta Python y diagnósticos derivados en el respaldo de la ejecución. Sin cambio del trazado, escenas, asset de configuración en disco, GUID ni sistemas del docente.

**Pendiente:** ejecutar la versión corregida en Unity; no se ha abierto otra instancia ni se afirma éxito nativo de PhysX, NavMesh, Undo/Redo o movimiento.

## Corrección de configuración heredada (11/12/2026)

La cancelación original ocurría en el predicado combinado de `FICCTPlanoDefinitivo.Comprobar()`, **antes** de crear el respaldo. Por eso el diálogo imprimía `Respaldo:` vacío. Ahora la confirmación y el respaldo preceden a la validación/migración de parámetros; los fallos de precondiciones anteriores al respaldo lo indican explícitamente.

### Evidencia y límite del diagnóstico histórico

El único asset de configuración es `Assets/FICCTGenerado/Configuracion.asset` (GUID `970b718e275346e4782a31a0396840c0`), con script GUID `36e1595ef06fb7743851323a00080902`. Las referencias de la escena apuntan a ese asset. El YAML sólo guarda campos heredados: `anchoAula=8`, `largoAula=10`, `alturaInterior=3.2`, `separacionPisos=3.5`, `grosorPared=0.2`, `anchoPasillo=3`, `anchoPuerta=1.1`, `altoPuerta=2.15`, `sillasPorMesa=3`, posición antigua del auditorio `(-24,0,40)`, giro 0, piso inicial 4 y bake 0. No guarda `moduloAcademico`, las otras dimensiones definitivas ni versión.

**No sería correcto afirmar que 3.2/3.5 provocaron este rechazo**: son campos diferentes y el plano definitivo no los consulta. Superponer este YAML real sobre los inicializadores C# actuales da una configuración válida. Por tanto, el archivo por sí solo **no reproduce** el fallo ocurrido en la memoria del Editor. El log anterior no imprimió los valores; no se puede identificar retrospectivamente su parámetro exacto con esa evidencia.

El prototipo introdujo `moduloAcademico=11.2` antes de cambiarlo a `12.5`. Una recarga de scripts puede conservar el valor cargado anterior, aunque el inicializador cambie y el YAML todavía omita el campo. **11.2 está fuera de [12.5,14] y reproduce el rechazo**, pero esa reproducción es un escenario de recarga, **no una medición confirmada de la ejecución del usuario**. También se prueban campos ausentes cargados a cero. No se ha accedido al serializador nativo ni a la memoria de Unity desde la verificación externa.

### Migración automática en el mismo menú

- Se captura el asset cargado completo **antes** de modificarlo y se registra cada valor, su presencia/ausencia en disco y todos los rechazos concretos.
- `versionDefinitiva=0` identifica assets sin migrar. La migración trabaja en una **copia**, no sobre el asset original.
- Campos ausentes con valores inválidos/cero/no finitos reciben los iniciales definitivos: ancho 24.8, frente 14, hall 14, módulo 12.5, servicios 8, altura 3.4, entrepiso 3.8, pasos 1.45/0.9, etc. **No se convierten las proporciones antiguas.**
- Se conservan valores cargados válidos, incluidos cambios aún no guardados y el material configurable de puertas. El valor conocido del prototipo v0 `moduloAcademico=11.2` se migra a 12.5 también si está guardado explícitamente.
- Si la altura personalizada válida requiere más entrepiso y éste no estaba guardado, se calcula altura+0.4 (por ejemplo 3.5→3.9), dentro del dominio existente. Si ambos eran explícitos e incompatibles, se rechazan sin sobrescribirlos.
- Personalizaciones explícitas inválidas, versiones futuras y valores inválidos en v1 **no se corrigen silenciosamente**: se diagnostican y la operación se cancela con respaldo. No se han ampliado rangos ni tolerancias.
- Sólo después de validar la copia se actualiza el **mismo asset/GUID**, con Undo en el grupo de reconstrucción. Se marca v1 y se continúa la reconstrucción existente, sin otros menús ni dimensiones manuales.
- Ante fallo se recupera la configuración cargada anterior y su estado dirty; si algún guardado escribió el asset, se restauran sus bytes previos desde la transacción **dentro de Unity**. No se toca su `.meta`. La arquitectura y las comprobaciones de colisiones/NavMesh conservan el flujo anterior.

En cada nuevo respaldo quedan `Configuracion_Cargada_Antes.json`, `DiagnosticoConfiguracion.txt`, `MigracionConfiguracion.txt`, `Configuracion_Candidata.json` y, ante fallo, `FalloReconstruccion.txt`. El diagnóstico anterior a migrar proporciona el **valor realmente cargado en esa ejecución**, sin tener que repetir el error ni editar dimensiones.

El dominio original tiene 16 parámetros y la condición `entrepisoDefinitivo-alturaDefinitiva >= 0.3999`. Se conservan todos; ahora se rechazan además NaN e infinitos y se listan todos los parámetros/rangos fallidos, en lugar del mensaje genérico.

Respaldo de esta corrección: `Respaldos/CorreccionConfiguracionDefinitiva_Antes_20261211_225007/` (código, assets/metas, escenas, herramientas, documento, Editor.log y hashes de Assets).

Pruebas de esta corrección:

- `Tools/Verificar-FICCT.ps1`: **Runtime y Editor compilan con las listas `.rsp` reales ya importadas**, sin agregar fuentes ni ejecutar Unity. No es la compilación provisional de la entrega anterior.
- `Tools/Comprobar-Definitiva.py`: lee el YAML real y ejecuta **las clases C# reales de configuración, migración y plano**, con tipos mínimos externos. **174 aserciones de configuración/migración** cubren v0, campos ausentes/cero, escenario 11.2, límites de los 16 parámetros, NaN/infinito, relación de alturas, personalizaciones válidas/invalidas, idempotencia y versiones. Conserva las ocho pruebas de distribución y segmentación: **2.542 aserciones arquitectónicas, 6.496 cajas y 556.216 comparaciones**.
- Esas pruebas no sustituyen el serializador nativo, el diagnóstico de la memoria real ni la ejecución del menú. Undo/rollback de Unity, geometría construida, PhysX, NavMesh y movimiento siguen pendientes en el Editor abierto.

Archivos modificados en esta corrección: `Assets/Scripts/FICCT/FICCTConfiguracion.cs`, `Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs` (sólo validación), `Assets/Editor/FICCT/ReconstruccionDefinitivaFICCT.cs`, `Tools/Comprobar-Definitiva.py` y este documento. Sin scripts nuevos ni cambios de distribuciones, generador geométrico, escenas, configuración en disco, GUID o scripts del docente.

## Ejecutar en la instancia actual de Unity

1. **Assets > Refresh** y esperar a que se importen los nueve scripts nuevos y termine la compilación.
2. **FICCT > Reconstruir Facultad Completa Definitiva**.
3. El menú abre `Assets/Scenes/FICCT236.unity` como escena única, después de pedir guardar los cambios actuales, para no mezclar las consultas físicas/NavMesh con escenas aditivas. No se escribe una escena abierta desde herramientas externas ni se inicia otra instancia.
4. Confirmar el alcance. La misma operación respalda, construye, valida, hornea NavMesh, comprueba rutas y guarda la arquitectura editable. No se necesitan los menús de corrección anteriores.
5. **FICCT > Revision arquitectonica por piso** permite ver cada nivel en planta y entrar en vistas de hall, biblioteca, terraza y auditorio. **FICCT > Validar Facultad** reconoce la versión definitiva y usa sus nuevas reglas.

**Estado de esta corrección:** el usuario ejecutó la versión previa del menú y falló antes de construir. Se corrigió la gestión de configuración; **la versión corregida todavía no se ha ejecutado en Unity** desde estas herramientas. No se afirma éxito de PhysX, Undo, NavMesh ni movimiento real.

## Sistema de coordenadas y único trazado activo

Una persona en la explanada mira hacia +Z al entrar. **−X es plaza; +X estacionamiento; +Z fondo; Y arriba.** No se gira el edificio para cambiar los exteriores.

La única configuración activa está en `Assets/FICCTGenerado/Configuracion.asset`, clase `FICCTConfiguracion`. `FICCTPlanoDefinitivo` deriva de ella todos los ambientes, números, lados, aberturas, extremos de puertas y orientaciones. Los campos incompatibles de croquis antiguos se mantienen serializados pero ocultos por compatibilidad, y no intervienen en el plano definitivo.

Proporciones iniciales, **NO mediciones reales**:

- Rectángulo: **24.8 × 86 m**, cinco niveles. Altura interior 3.4 m, entrepiso 3.8 m.
- Sector frontal: Z=0…14; hall/escaleras/ascensores: Z=14…28.
- Cuatro módulos académicos de 12.5 m: Z=28…78. Servicios posteriores hasta Z=86.
- Corredor uniforme: 3.92 m con hojas de 0.85 m; se deriva del armazón de cuatro hojas y no ensancha localmente con retornos.
- Las aulas quedan a izquierda/derecha del corredor. Las puertas alternan entre extremo alejado/próximo al hall según cada par del croquis; el interior se orienta independientemente del lado para mantener la pizarra opuesta.
- La estructura, terraza y auditorio se inscriben en el mismo rectángulo. No existe `SectorSurAscensores`, un auditorio exterior, una ampliación suspendida, una cancha inventada ni los módulos de apoyo que reemplazaban LAB 47/48.

## Distribución resultante del plano

| Nivel | Aulas | Oficinas superiores | Baños | Frente |
|---|---|---:|---|---|
| PB | Ninguna | No aplica | Docentes | Entrada abierta, sala docentes, bancos |
| P1 | 11–17 | 4 | Hombres/mujeres | Terraza integrada, cubierta y abierta a tres lados |
| P2 | 21–27 | 6 | Hombres/mujeres | Cuatro oficinas con pasillo central |
| P3 | 31–38 | 6 | Hombres/mujeres | Cuatro oficinas con pasillo central |
| P4 | 41–48, todos laboratorios | 2 | Hombres/mujeres | Salón auditorio completo |

**30 aulas: 22 normales y ocho laboratorios.** El auditorio no es aula. Números impares a la derecha, pares a la izquierda; en P1/P2 el espacio del octavo número es descanso posterior izquierdo.

- Mampara académica únicamente en P2/P3/P4. P1 queda totalmente abierto hacia las aulas, sin hojas, montantes ni retornos en ese punto.
- Ascensores y oficinas laterales forman un frente coherente hacia el hall en el lado derecho. PB no tiene esas oficinas. Dos botoneras centrales por nivel y dos paneles de corcho con avisos en PB.
- Cuatro conexiones de escaleras a la izquierda, con huecos reales en losas y techos, descansos, columna y barandas. No se construye subida desde P4. Persiana enrollable sólo en P1/P2/P3, con pasos libres bajo las láminas.
- P1 incorpora dos oficinas frontales antes de la terraza, acceso central de vidrio, pizarras, bancos sin respaldo, mesa de estudio, barandas, lámparas, mural y basurero amarillo. Su mobiliario se separa del descanso posterior cercano a baños.
- P2/P3 incorporan cuatro oficinas frontales y acceso de vidrio desde hall; material de sus puertas individuales configurable.
- Desconocidos permanecen cerrados y sin interiores inventados. El sanitario interior de los baños es aproximado.

## Planta baja

Se reemplaza la planta baja anterior, no se conservan sus ambientes incorrectos como relleno:

- Entrada sin puertas convencionales ni grandes hojas de vidrio; rampa verde, columnas rectangulares oscuras y cuatro bancos paralelos a la derecha, más banco izquierdo asociado a docentes.
- Sala docentes frontal izquierda con accesos hacia pasillo y escaleras. Guardia entre escaleras y galería de descanso.
- Caja con mostrador, ventanilla, rejas horizontales y televisor. Galería de descanso a su izquierda.
- Biblioteca grande, detrás de ambas, acceso por su pared derecha desde galería hacia estacionamiento: reja exterior de dos hojas abiertas, vidrio interior, aluminio y letrero. Estantes/libros/mesas de estudio aproximados.
- Dos descansos independientes posteriores, con puertas respectivamente hacia fondo y galería derecha.
- Comedor a la izquierda y tienda vidriada a la derecha, con vitrina, productos y refrigerador. Pasillo posterior y banco.
- Ambiente desconocido posterior izquierdo y baños docentes a la derecha.
- **Abertura posterior izquierda real y sin puerta/reja**, únicamente entre comedor y recinto cerrado. Rampa hacia plaza, sin borrar el resto de paredes izquierdas.
- Galería derecha techada, con columnas regulares y sin pared exterior continua. Rampa discreta a estacionamiento para resolver los 35 cm entre pavimento exterior y PB.

## Salón auditorio

Ocupa el frente completo de P4 dentro del rectángulo, equivalente a terraza/oficinas de pisos inferiores. **Escenario a +X, lado del estacionamiento.** El interior gira 90°; su único acceso de vidrio permanece en la pared del hall, Z=14 y X=0. No se añade vestíbulo ni segunda puerta de madera. No se coloca junto a LAB 46 ni al fondo cerca de baños.

Inicialmente 10 × 8 pupitres universitarios azules, un solo bloque, paso uniforme 1.45 m entre filas y 0.9 m entre columnas. Valores configurables; se limita el número de filas si no cabe con circulación perimetral. No existe pasillo central ancho. La paleta individual del prefab tiene un desplazamiento de 0.105 m que se tiene en cuenta al muestrear el paso entre filas.

Tarima baja 0.18 m por defecto con cuña, pizarra/proyección al centro, telones rojos, una mesa larga a la derecha desde los asistentes, sillas blancas y atril inclinado a la izquierda. Cortinas azul marino en las ventanas frontales, split y luminarias cuadradas. `PantallaDesplegadaOpcional` y `TelonCerradoOpcional` quedan editables e inicialmente inactivos; no generan un ambiente adicional.

## Puertas, materiales y exteriores

- **E**, mirando una puerta a menos de 2.5 m, abre/cierra su hoja. No se modifica el controlador del docente.
- En una mampara, **E** recorre D→A→B→C→D; estados también configurables en Inspector. Se conservan los valores serializados del componente previo, con etiquetas claras A–D. Cuatro pivotes y bisagras alternadas; hojas con colisiones reales.
- Las puertas de recintos desconocidos se mantienen bloqueadas. Madera abierta junto a la pared, sin invadir mesas. Hojas móviles con obstáculos NavMesh de carving; el horneado usa el agente existente y excluye los obstáculos móviles del mallado estático.
- Prefabs existentes reutilizados para mesas, sillas, equipos, pupitres y árboles. Banco nuevo `BancoListonesDefinitivo`, sin respaldo, madera y soportes metálicos.
- Materiales existentes conservados. Nuevos materiales propios para pared, cerámica de juntas finas y corcho; no se reescriben materiales editados por el usuario. UV del piso según metros, sin estirar una textura sobre todo el edificio.
- Plaza a −X con vegetación, bancas, senderos/pavimento. Autos a +X delante/centro; motos a +X detrás con cubierta metálica. Sin edificios universitarios importantes ni canchas de ubicación desconocida.
- Tres mástiles alineados a X=−7/0/7 y Z=−9 en la explanada, con alturas, colores y separación uniforme. Ninguno atraviesa losas o fachadas.

## Protección, transacción y Undo

Respaldo previo a esta implementación:

`Respaldos/ReconstruccionDefinitiva_Antes_20261211_215553/`

Incluye C# y metas, escenas, recursos generados, herramientas, Packages, ProjectSettings, log y hashes. No se ha modificado externamente ninguna escena ni script del docente.

Al ejecutar el menú se crea **otro respaldo del estado actual**, incluyendo cambios manuales guardados y el código vigente. Después:

1. Construye una raíz candidata inactiva sin tocar la arquitectura anterior.
2. Registra la jerarquía completa, incluso ante excepción durante construcción.
3. Reserva inactiva la arquitectura anterior e instala el candidato dentro de un grupo Undo.
4. Conserva las MISMAS instancias de jugador, HUD, cámara, salud y emergencia; compara sus componentes serializados protegidos. Sólo adapta pose inicial, límites, puntos y posiciones de luces/foco; mantiene incendio automático/foco desactivados.
5. Valida el candidato, hornea un NavMesh nuevo y consulta rutas desde las 30 aulas, oficinas, biblioteca, terraza, auditorio y accesos de escaleras hasta encuentro. No copia datos sobre el asset NavMesh anterior.
6. Sólo después elimina las raíces arquitectónicas antiguas por Undo y guarda la escena. Ante fallo recupera todo el grupo y vuelve a registrar los datos NavMesh previos. Materiales/mallas nuevos de caché pueden permanecer como recursos no usados; no se borran archivos arbitrariamente.

El jugador comienza en PB mirando al fondo. Se conservan InputActions, carrera, cámara, salud, barra de vida, derrota, alarma, humo, audio y referencias de emergencia. El punto de encuentro existente se reutiliza y mueve a la plaza para no romper referencias de agentes. Los puntos antiguos referenciables se identifican como heredados, no se duplican en cada ejecución. Los puntos definitivos se reemplazan como un conjunto.

Los menús anteriores están en **FICCT > Heredado**, bloqueados con un aviso. No pueden regenerar por accidente la distribución de 28 aulas ni el anexo sur. El código histórico queda únicamente por compatibilidad y recuperación de respaldos.

## Validación y límites reales

El validador definitivo comprueba conteos, numeración, uso, rectángulo, puertas alternadas, pizarras opuestas, PCs, mamparas, pupitres, lados de exteriores, duplicados y referencias. Llama a `Physics.SyncTransforms()` antes de consultar. Comprueba colliders reales con `ComputePenetration`, incluyendo puertas abiertas/cerradas y los cuatro estados de mamparas, suelo, apoyos, huecos de escaleras y rutas muestreadas entre filas.

Los tabiques compartidos se construyen una sola vez y a tope; los marcos se alojan en los huecos. No se añaden tolerancias generales para ocultar solapes. Se omiten sólo uniones internas dentro del MISMO mueble o de la MISMA hoja (por ejemplo tirador y hoja), nunca una habitación ni sus contactos con terceros. Las rampas son cuñas con base en cota de apoyo, no prismas enterrados en losas. Los errores incluyen rutas completas, centros, tamaños, escalas y profundidad física.

El respaldo de cada ejecución contiene `CollidersCandidato.json`, con los colliders reales incluso si la validación aborta. No convierte Bounds de mallas en una afirmación de éxito PhysX.

### Comprobaciones ejecutadas fuera de Unity

- `python Tools/Comprobar-Definitiva.py`: compila y ejecuta el **C# real del plano** con tipos matemáticos mínimos, en **ocho configuraciones, 2.542 aserciones**; verifica distribución, numeración, puertas, orientación, columnas sin atravesar tabiques y huella. Comprueba aparte **6.496 cajas de tabiques/huecos y 556.216 pares**, sin cruces mayores de 1 mm. No ejecuta el generador nativo de Unity ni sus prefabs; estas cifras no son un resultado PhysX.
- Compilación provisional de runtime/editor separados con el compilador de Unity y copias temporales de respuestas, agregando las fuentes nuevas sólo a esas copias. No se presenta como importación exitosa.
- El verificador estricto `Tools/Verificar-FICCT.ps1` sigue exigiendo inclusión en las listas reales `.rsp`. **Actualización tras Refresh del usuario: ambos ensamblados ya compilan con esas listas reales.** No se modificó Library ni se falsearon sus listas.
- **209 `.meta`** comprobados con GUID válidos de 32 hexadecimales y únicos. Runtime FICCT sin dependencia de `UnityEditor`; un solo `MenuItem` de reconstrucción definitiva. Hashes de escenas y scripts originales del docente sin cambios respecto al respaldo.

### Pendiente dentro de Unity

Importación final, ejecución efectiva del menú, PhysX de todos los colliders construidos, visuales/materiales, Undo/Redo, repetir sin duplicados, guardar/reabrir, horneado/rutas y movimiento real. Un plano matemático correcto no garantiza que un prefab o un collider nativo coincida con él; por eso estas validaciones no se desactivan.

No se declara esta facultad un levantamiento real ni una certificación de seguridad/evacuación. El modelo tiene aproximaciones explícitas de dimensiones, mobiliario y sanitarios para un simulador educativo.

## Archivos

Nuevos (más sus nueve `.meta`):

- `Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs`
- `Assets/Scripts/FICCT/FICCTAmbienteDefinitivo.cs`
- `Assets/Scripts/FICCT/FICCTEdificioDefinitivo.cs`
- `Assets/Scripts/FICCT/FICCTPiezaDefinitiva.cs`
- `Assets/Scripts/FICCT/FICCTPuertaInteractiva.cs`
- `Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/ReconstruccionDefinitivaFICCT.cs`
- `Assets/Editor/FICCT/ValidadorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/InspeccionDefinitivaFICCT.cs`
- `Tools/Comprobar-Definitiva.py`
- Este documento.

Actualizados: `Assets/Scripts/FICCT/FICCTConfiguracion.cs`, `FICCTMampara.cs`; en `Assets/Editor/FICCT/`: `FICCTObjetos.cs`, `GeneradorMobiliario.cs`, `GeneradorFICCT.cs`, `ValidadorFICCT.cs`, `NavegacionFICCT.cs`, `CorreccionesArquitectonicasFICCT.cs`, `CorreccionesArquitectonicas2FICCT.cs`, `CorreccionesSectorSurFICCT.cs`, `ValidadorRevision2FICCT.cs`, `ValidadorSectorSurFICCT.cs`; avisos en los cuatro documentos históricos.
