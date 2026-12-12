# FICCT236 — correcciones localizadas 2

> **Actualización posterior:** la implantación del auditorio junto a LAB 46 descrita en este registro es incorrecta y queda sustituida por [la corrección del sector sur de ascensores](CORRECCION_SECTOR_SUR_FICCT.md): P1 terraza, P2/P3 oficinas, P4 salón auditorio. Use el nuevo menú. Las pruebas antiguas de este documento son históricas; el test de revisión 2 ahora deriva al sector sur.

## Reparación de compilación y menús

La ausencia de los dos menús se debía a `Assets/Scripts/FICCT/FICCTAuditorio.cs.meta`: su GUID tenía **33 caracteres**, no 32. `Editor.log` indicaba que Unity ignoraba ese asset. El archivo C# existía, con clase pública `FICCTAuditorio : MonoBehaviour`, namespace `FICCT`, nombre coincidente y sin condiciones de compilación. No hay asmdef/asmref en Assets; corresponde a `Assembly-CSharp`, referenciado desde `Assembly-CSharp-Editor`. Los namespaces y los dos métodos `MenuItem` estáticos sin parámetros son válidos y no necesitaron cambios.

Se corrigió únicamente ese GUID a uno válido y único; no se modificó ningún C# arquitectónico ni escena. Respaldo: `Respaldos/ReparacionMenu2_20261211_165839/`, con el meta anterior, verificador, respuestas de compilación, log y hashes de Assets.

También se corrigió `Tools/Verificar-FICCT.ps1`: antes enumeraba C# directamente del disco y usaba referencias de Editor para ambos pasos, sin comprobar que Unity hubiera importado las fuentes. Ahora valida GUID, exige inclusión de los scripts FICCT en las listas reales de Unity y utiliza su compilador, defines, referencias, analizadores y separación runtime/Editor desde `Library/Bee/artifacts/.../*.rsp`. Compila sólo a una carpeta temporal y enlaza Editor contra el runtime recién compilado, sin modificar Library. No ejecuta Unity ni ILPostProcessing.

Se reprodujeron exactamente ambos CS0246 con las listas anteriores. En una copia temporal de esas respuestas, incluyendo explícitamente el único script excluido, runtime y Editor compilaron sin errores. **Eso no demuestra todavía la reimportación por Unity:** al terminar esta reparación, su `.rsp` seguía sin incluir el archivo y el verificador normal lo señaló correctamente.

Para completar la comprobación, volver al **editor ya abierto**, usar **Assets > Refresh** y esperar la recompilación. Si fuera necesario, seleccionar `Assets/Scripts/FICCT/FICCTAuditorio.cs` y usar **Reimport**. Deben desaparecer los CS0246 y aparecer exactamente **FICCT > Aplicar Correcciones Arquitectónicas 2** y **FICCT > Validar Correcciones Arquitectónicas 2**, sin eliminar las herramientas anteriores. Después ejecutar `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Verificar-FICCT.ps1`; debe confirmar los dos ensamblados. No es necesario regenerar la facultad ni aplicar cambios de escena para comprobar que aparecen los menús.

## Reparación del hall y de los retornos diagonales

La primera ejecución real de **FICCT > Aplicar Correcciones Arquitectónicas 2** revirtió la operación porque los ocho `RetornoAchaflanado` chocaban con los montantes de aluminio de las oficinas. `Editor.log` y la reproducción independiente confirmaron una interpenetración física real de **0.0046 m** (SAT: 0.0045859 m) por piso y oficina: no era un falso positivo de cajas envolventes.

Se eliminan esos retornos. En lugar de tapar los bolsillos laterales con diagonales, se prolongan las oficinas hasta los cierres rectos ya existentes: muro norte de las aulas en `Z=1.90` y ventanal sur en `Z=-11.96`. Se retira el `ParedLateralBlanca` corto de cada oficina, se alargan su piso, techo y frente vidriado, y el hall queda como un rectángulo transitable sin rincones ciegos ni muros nuevos. Los ascensores, sus frentes, botoneras, mamparas, puertas de aulas y mobiliario no se mueven. La corrección se aplica sólo en P1–P4; PB no cambia.

La ampliación se cancela de forma segura si no se reconocen los cierres norte/sur, la pose o los acabados originales de las oficinas, o si hay tabiques duplicados. Respaldo previo a esta reparación: `Respaldos/ReparacionHall2_Antes_20261211_171349/`.

## Estado de entrega

Implementadas las herramientas y los generadores. **No se ha ejecutado el menú en Unity ni se ha modificado externamente la escena.** No se abrió otra instancia del editor. No se cambiaron scripts del docente, paquetes, ProjectSettings, recursos existentes ni `Escenario.unity`.

Respaldo inicial: `Respaldos/Correcciones2_Antes_20261211_161655/`, con escena, recursos, scripts y `SHA256_Inicial.csv`. Se compararon los 361 archivos iniciales de Assets/Packages/ProjectSettings: sólo cambiaron los ocho C# de la lista de modificados; los demás conservaron su hash.

## Aplicar en el editor abierto (sin regenerar)

1. Detener Play, esperar la importación/compilación y activar `Assets/Scenes/FICCT236.unity`.
2. Ejecutar **FICCT > Aplicar Correcciones Arquitectónicas 2**. No usar la regeneración completa ni volver a aplicar la primera corrección para esta ronda.
3. Leer el alcance y confirmar. La herramienta respalda la escena guardada y recursos en `Respaldos/FICCT_<fecha>/`, añade copia de scripts y guarda otra copia de la escena con los cambios manuales que estaban en memoria (`FICCT236_ConCambiosManuales.unity`).
4. Se aplica en un grupo Undo. Se comparan objetos protegidos y se ejecuta la validación general, incluida la revisión 2. Ante errores se revierte ese grupo y no se guarda la geometría nueva. Los recursos nuevos creados pueden permanecer; los recursos preexistentes se reutilizan, no se sobrescriben.
5. Tras un resultado correcto se guarda la escena. Ejecutar **FICCT > Validar Correcciones Arquitectónicas 2** y **FICCT > Validar Facultad** para repetir las comprobaciones.
6. Revisar visualmente y en Play. Finalmente ejecutar **FICCT > Hornear NavMesh de la facultad** y comprobar las rutas de los agentes. Se conservan NavMeshSurface y sus ajustes; el NavMesh anterior queda desactualizado hasta volver a hornear.

La herramienta puede repetirse: sustituye sus frentes/hall/interior y el núcleo de escaleras sin acumular copias. La segunda aplicación conserva el acceso del auditorio creado por la primera. Esta repetición, Undo y Redo **todavía deben comprobarse dentro de Unity**.

## Alcance arquitectónico

- **Oficinas, pisos 1–4:** se retiran sólo `FrenteBlancoConAbertura`, los frentes de revisión 2 anteriores y el tabique lateral corto que dejaba un bolsillo vacío. Se agregan dos paños de vidrio transparente con perfiles simples que llegan a los cierres norte/sur existentes; el piso y el techo se prolongan con la misma ampliación. Se mantienen puerta de vidrio, panel superior, letrero azul, mobiliario y posición del frente. Ninguna oficina lateral nueva en PB.
- **Hall, pisos 1–4:** sin retornos achaflanados ni muros de relleno. El pasillo queda alineado y transitable hasta los cierres rectos; los antiguos bolsillos laterales pasan a formar parte de las oficinas, no del recorrido. No se mueven los dos ascensores ni sus frentes, botoneras o indicadores. Las mamparas académicas permanecen en su posición corregida (Z=0.65).
- **Auditorio, piso 4:** la escena guardada no tiene uno allí: sólo existe `Edificio/Auditorio` exterior, en PB. Se sustituyen exclusivamente `Piso_4/ApoyoLaboratorios_2` y `_3`; se conservan las 28 aulas, incluidos los seis laboratorios. El auditorio exterior y su entorno se dejan intactos deliberadamente.
- **Nuevo auditorio:** aproximadamente 8 × 20.4 m, centro local del piso `(5.6, 0, 33)`, entrada lateral vidriada en `(1.6, 0, 24.8)`, hojas abiertas hacia dentro. Frente hacia +Z, 10 filas × 8 pupitres azules con paleta de escritura, pasos regulares 0.78/1.05 m y sin división central. Circulación posterior y lateral; tarima de 0.18 m con rampa, pizarra/proyección, telones rojos, una mesa oscura a la derecha con dos sillas blancas y un atril de madera a la izquierda. Piso/paredes claros, paneles LED y aire acondicionado decorativo.
- **Si ya existe auditorio en memoria:** no se reubica ni reconstruye su entrada. Se conservan estructura, piso y acceso reconocidos, y sólo se reemplaza mobiliario conocido. Se admite recinto rectangular, escala unitaria, frente local +Z y acceso lateral oeste con raíz `AccesoVidrio`, `Acceso` o `Entrada`. Otras geometrías/accesos cancelan de forma segura: no se adivina dónde moverlos. No se borran laboratorios para hacer sitio.
- **Escaleras:** se sustituye únicamente `Edificio/Escaleras`, incluidas las ediciones manuales que hubiera dentro de esa jerarquía (aviso previo y respaldo). Ocho tramos frontales en cuatro conexiones, ancho 2.2 m, desarrollo de 5 m por tramo, pendiente aproximada 19.29°, descanso intermedio de 1.5 m y barandas simples. Se mantiene el hueco de losas y se añaden franjas de descanso junto al hall.
- **Rejillas:** sólo pisos 1, 2 y 3; paños laterales metálicos y reja enrollable levantada, con abertura inferior de 2.35 m. Los colliders siguen los paños reales: no hay caja invisible cerrando todo el acceso.

Las dimensiones son aproximaciones para este simulador, no un levantamiento arquitectónico ni una certificación normativa de evacuación.

## Configuración y protección

`Assets/Scripts/FICCT/FICCTConfiguracion.cs` añade filas/columnas, separación y altura de tarima. La distribución reduce filas/columnas si no caben con circulación perimetral; no desplaza el acceso. La configuración existente no se reescribe. Los campos antiguos de ubicación del auditorio exterior quedan por compatibilidad, pero el generador completo ya no lo crea: genera el del cuarto piso.

Se comprueban jerarquía, niveles, losas y ausencia de geometría ajena en los módulos antes de construir. Se comparan los componentes serializados de aulas/laboratorios, PB, baños, descansos, mamparas, ascensores, elementos conservados de oficinas, exteriores, integración y NavMeshSurface. Las jerarquías nuevas se registran completas para Undo, incluso ante una excepción durante construcción. La geometría desconocida no se elimina para forzar la validación.

## Pruebas realizadas y límites

- `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Verificar-FICCT.ps1`: compilación Roslyn de runtime/editor sin errores. Sólo advertencias CS0649 sobre campos serializados preexistentes del docente; no se tocaron esos scripts.
- `python Tools/Comprobar-Revision2.py`: reproduce primero los ocho cruces retorno/montante con la profundidad real y después comprueba **2,556,242** pares OBB y **1,368** puntos de apoyo, sin incidencias. Incluye todos los perfiles de los frentes vidriados (no sólo los paños), la ampliación de oficinas hasta los cierres, el barrido ancho del hall, los 80 asientos, las escaleras, las rejillas y las puertas. Además verifica que el nuevo piso/techo de cada oficina sólo se apoya en los cierres, losas, vigas de fachada y columna existentes: cualquier otro collider enterrado en el bolsillo lateral haría fallar la prueba. Combina los BoxCollider serializados en la escena y las instancias del prefab PuertaMadera; no carga todos los demás prefabs ni MeshCollider originales. Comprueba también la holgura de la manija decorativa original del laboratorio 46 y las cotas de oficina con los extremos configurables.
- `python Tools/Comprobar-GeometriaMamparas.py`: 3,840 pares OBB y 24 combinaciones A–D/ancho/ángulo, correctos. Se ajustó el fixture para no comparar una mampara hipotética contra otra copia de sí misma cuando la escena ya contiene la primera corrección; se mantienen los obstáculos ajenos reales.
- El validador Unity llama a `Physics.SyncTransforms()` antes de consultar y usa `Physics.ComputePenetration`, no sólo `Bounds`. Comprueba apoyo y muestrea un volumen central de 0.66 m de ancho desde 0.75 hasta 1.90 m sobre los pies. Revisa **todos** los perfiles nuevos de las oficinas, las puertas, los muebles, el vidrio, las rejillas, el auditorio y las rutas del hall ampliado. Los contactos internos de una misma reja se excluyen por conjunto; no se excluye ninguna reja ajena ni ningún perfil de oficina. Los mensajes incluyen piso, ruta completa, posición, centro del collider y profundidad de penetración. Reutiliza además la prueba de cápsula/configuraciones A–D de las mamparas.

**No se ejecutaron Unity/PhysX, importación de assets, guardado posterior al menú, CharacterController, Undo/Redo ni agentes NavMesh.** El cálculo independiente no sustituye esas pruebas; no garantiza todas las posiciones posibles del jugador ni toda interpenetración visual.

## Revisión manual obligatoria

- Mirar oficinas de ambos lados en los cuatro pisos: vidrio visible/transparente, perfiles y rótulos conservados; entrar y salir sin rozar las hojas. Confirmar PB sin oficinas laterales añadidas.
- Recorrer hall → mampara → corredor y ambos ascensores; verificar que no quedan retornos diagonales, que las esquinas norte/sur son transitables y que los frentes rectos de las oficinas llegan a los cierres sin dejar huecos ni invadir aulas/ventanales.
- En P4, entrar al auditorio por el vidrio, pasar por detrás y por ambos laterales hasta el frente y subir la rampa de tarima. Revisar orientación, separación uniforme y ausencia de corredor central; comprobar una mesa/dos sillas blancas a la derecha y atril a la izquierda mirando hacia el frente.
- Subir y bajar PB ↔ 4 por todos los tramos, girar en cada descanso, comprobar altura libre, colisiones/barandas y paso bajo las tres rejillas. Probar también caminando y corriendo.
- Verificar 28 aulas/seis laboratorios, puertas originales, baños, balcones, jugador/HUD, alarma y exteriores.
- Fuera de Play, probar Undo y Redo, revisar consola y jerarquías; repetir el menú para descartar duplicados. Guardar/reabrir y volver a validar. Hornear NavMesh al final y comprobar evacuación entre pisos y salida exterior.

## Archivos creados

- `Assets/Editor/FICCT/CorreccionesArquitectonicas2FICCT.cs`
- `Assets/Editor/FICCT/GeneradorHallAscensores.cs`
- `Assets/Editor/FICCT/GeneradorAuditorioPiso4.cs`
- `Assets/Editor/FICCT/ValidadorRevision2FICCT.cs`
- `Assets/Scripts/FICCT/FICCTAuditorio.cs`
- Sus cinco `.meta`.
- `Tools/Comprobar-Revision2.py`
- `CORRECCIONES_ARQUITECTONICAS_2_FICCT.md` (este documento).

## Archivos modificados

- `Assets/Editor/FICCT/GeneradorZonaAscensores.cs`
- `Assets/Editor/FICCT/GeneradorEscaleras.cs`
- `Assets/Editor/FICCT/GeneradorEdificio.cs`
- `Assets/Editor/FICCT/GeneradorMateriales.cs`
- `Assets/Editor/FICCT/GeneradorMobiliario.cs`
- `Assets/Editor/FICCT/ValidadorFICCT.cs`
- `Assets/Scripts/FICCT/FICCTConfiguracion.cs`
- `Assets/Scripts/FICCT/FICCTElemento.cs` (valores del enum agregados al final, sin renumerar los existentes).
- `Tools/Comprobar-GeometriaMamparas.py`
# Registro histórico — sustituido por reconstrucción definitiva

La arquitectura y menús de este registro son heredados y están bloqueados. La distribución vigente de 30 aulas, ocho laboratorios y frente integrado se implementa mediante [RECONSTRUCCION_DEFINITIVA_FICCT.md](RECONSTRUCCION_DEFINITIVA_FICCT.md).
