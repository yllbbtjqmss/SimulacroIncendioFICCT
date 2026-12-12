# Corrección integral de la ejecución FICCT_20261212_001609_848

## Resultado vigente

**8 errores originales identificados, reproducidos con PhysX y corregidos.** El generador corregido se ejecutó realmente en Unity **6000.4.9f1**, dentro del Editor ya abierto, sin iniciar otra instancia ni sustituir la facultad abierta. Las dos verificaciones finales consecutivas dieron **12.239 comprobaciones arquitectónicas, 0 incidencias y 57 rutas NavMesh completas** cada una. Esto NO equivale a haber instalado/guardado la reconstrucción ni a haber probado el movimiento del jugador.

Evidencia principal:

- Antes de corregir: `Respaldos/PruebaNativaAislada_20261212_003017_664/`.
- Primera verificación final: `Respaldos/PruebaNativaAislada_20261212_003453_038/`.
- Repetición final: `Respaldos/PruebaNativaAislada_20261212_003554_563/`.
- Recuperación previa y transcripciones IPC: `Respaldos/SanitariosCroquis_Antes_20261212_002129/`.

## Diagnóstico completo

Se contrastaron `InformeValidacion.txt/.json`, inventario completo de colliders, muestras de circulación, `InformeNavMesh.txt`, logs de ejecución/cancelación/resultado, configuración antes/candidata, diagnóstico/migración de parámetros, procedencia de croquis, LEEME y snapshots del respaldo indicado; también el segmento correspondiente de `Editor.log`.

La ejecución original realizó **11.560 comprobaciones**, exportó **3.220 colliders** y **7.545 muestras de circulación en 149 zonas**. Sólo registró estas ocho incidencias geométricas:

| Nivel | Baños afectados | Centro de los lavamanos (X, Y, Z), metros |
|---|---|---|
| P1 | Hombres y mujeres | (−11,8 / +11,8; 4,6; 83,8) |
| P2 | Hombres y mujeres | (−11,8 / +11,8; 8,4; 83,8) |
| P3 | Hombres y mujeres | (−11,8 / +11,8; 12,2; 83,8) |
| P4 | Hombres y mujeres | (−11,8 / +11,8; 16,0; 83,8) |

En cada baño era el **tercer lavamanos**, de 0,45 × 0,25 × 0,60 m. Intersectaba una `ColumnaModularAlineada` de 0,30 × 3,40 × 0,30 m, situada en X=±11,9, Z=83,6. PhysX informó **0,250008 m de penetración** por par.

**Una causa de programación repetida ocho veces:** el bucle sanitario `yMin + 1 + i*1.1` ignoraba la retícula estructural que se construía después. Las pruebas externas anteriores tampoco incluían ese encuentro sanitario/columna.

No se encontraron incidencias adicionales de circulación ni reglas heredadas que explicaran esta cancelación. La configuración antes/candidata era idéntica, válida y versión 1; no hubo migración. El layout sigue siendo versión 2. El bake NavMesh original ya había terminado con todas sus rutas completas.

## Solución efectiva, sin cambiar los croquis

1. `FICCTPlanoDefinitivo.ColumnasModulares()` es ahora la fuente compartida de la retícula, respetando exactamente las coordenadas anteriores y `ZColumna()`.
2. `Lavamanos()` coloca los sanitarios en la misma pared exterior, manteniendo orden, mínimo de 1,10 m entre centros y límites del baño. Evita el volumen de cada columna con **5 cm de holgura constructiva**, calculada con los tamaños reales. Si no caben, rechaza la generación: no mueve habitaciones ni omite colliders.
3. Con la configuración actual, sólo el tercer lavamanos de cada baño superior pasa de **Z=83,8 a Z=84,1**, conservando X/Y/tamaño/collider. Su espejo se alinea a la nueva Z. Los otros 17 lavamanos y los 27 inodoros no cambian.
4. El validador añade comprobaciones explícitas de los **25 lavamanos, 27 inodoros, espejos y 100 columnas modulares**, sus colliders, posiciones, límites y separación. Conserva la prueba general de todas las interpenetraciones, todos los barridos y todos los estados A–D.
5. Las consultas usan el `PhysicsScene` de la raíz. Los buffers crecen si se llenan: no se truncan contactos. Se conservan `SyncTransforms`, `ComputePenetration` y el umbral físico de **1 mm**, sin excepciones generales nuevas.
6. La generación compartida sitúa cada primitiva/grupo en la escena de su padre antes de emparentarlo. Permite probar en preview sin crear objetos permanentes en la facultad abierta.
7. Se añadió el ensayo **FICCT > Probar candidato en escena fisica aislada**. Construye el generador real en una preview scene con PhysX propio y una escena auxiliar vacía para creaciones transitorias. Cierra ambas al terminar, sin guardar ni usar Undo. Unity no permite `CreateScene(LocalPhysicsMode)` fuera de Play; los intentos iniciales fallidos del arnés están conservados, no contados como pruebas arquitectónicas exitosas.
8. El ensayo copia los ajustes públicos del NavMeshSurface original, nunca sus datos horneados. Construye con colliders reales y registra los nuevos datos a **+1000 X**. Un control negativo verifica que las **58 consultas** (57 orígenes y destino) no encuentran navegación previa allí. Luego consulta las mismas rutas de producción y elimina sus datos temporales.

No se alteraron ambientes, accesos, orientación, escaleras, ascensores ni mobiliario explícito de los cinco croquis corregidos. Se mantienen PB docentes/banco exterior, aulas 11–17/21–27/31–38, laboratorios 41–48, terraza P1, oficinas, auditorio frontal mirando +X, P1 sin mampara académica y P2–P4 con cuatro hojas.

## Pruebas realmente ejecutadas

### Nativas, en la instancia abierta

- Reproducción previa: **11.549 pruebas arquitectónicas, los mismos ocho errores y las mismas profundidades**. No aparecen las 11 comprobaciones del jugador porque el candidato aislado es arquitectónico.
- Candidato corregido inicial: `PruebaNativaAislada_20261212_003234_895/`, **12.239 pruebas, cero incidencias**, 57 rutas completas.
- Dos ejecuciones finales consecutivas: carpetas `003453_038` y `003554_563`, mismo resultado limpio; incluyen `RutasNavMesh.json` con estado y esquinas de las 57 rutas.
- Cada ejecución final compara **66.090 componentes serializados** de la escena original antes/después y comprueba aparte **11 referencias reales de controlador/cámara/InputActions/salud/HUD**, sin modificarlas.
- Cada candidato contiene **3.219 colliders**: 3.184 cajas, 28 mallas y siete cápsulas. Falta únicamente el CharacterController original, que no se clona ni se mueve. PhysX revisa las mallas, no cajas que las sustituyan.
- Las **7.545 muestras/149 zonas**, barridos de puertas, apoyos/escaleras y estados de mamparas permanecen activos. Las muestras antes/después son idénticas.
- Bake real: agente 0, radio 0,30 m, altura 1,80 m, pendiente 45°, escalón 0,75 m y voxel 0,075 m.

### Regresión externa complementaria, NO PhysX

- `Tools/Verificar-FICCT.ps1`: Runtime y Editor compilan por separado usando las listas `.rsp` reales de Unity.
- `Tools/Comprobar-Definitiva.py`: **176** aserciones de configuración/migración y **2.542** arquitectónicas, ocho configuraciones; **6.840** cajas de tabiques y **615.104** comparaciones.
- `Tools/Comprobar-CroquisFICCT.py`: **49.264** aserciones incluyendo ahora sanitarios, columnas y encuentros con el barrido de puertas en las ocho configuraciones.
- `Tools/Comprobar-SanitariosNativosFICCT.py`: contrasta las dos exportaciones nativas sin recolocar nada. SAT de cajas/mallas encuentra ocho pares antes y cero después; conserva conteos, tamaños y transformaciones salvo los ocho desplazamientos de Z indicados. Verifica 1.000 comparaciones sanitario/columna entre ambos inventarios, igualdad de muestras y los 57 resultados nativos de navegación. Su revisión externa de cápsulas contra cajas NO sustituye el soporte/mallas/PhysX nativos ni modela las siete cápsulas de la escena.
- Auditoría de **440 archivos originales de Assets**: sólo difieren los cinco C# listados abajo; recursos, escena, configuración, scripts del docente y metas intactos. **234 GUID válidos y únicos**. Los diez archivos fuente de croquis conservan sus hashes.

### Estado conservado y límites

El archivo `Assets/Scenes/FICCT236.unity` conserva SHA256:

`c4e41a896c94a0ecb4531998f8f1ac9b76d27864f812844044eadb2e1f4ec3ed`

La escena abierta aparece al final con `dirty=True`; no se ha descartado esa marca ni guardado sobre su archivo. Se obtuvo desde Unity una **copia de recuperación con `SaveScene(..., saveAsCopy:true)`**, `EstadoAbierto_TrasPruebas.unity`, que coincide byte por byte con el archivo previo: **33.227 bloques YAML, cero bloques añadidos/eliminados/modificados**. La marca no corresponde a diferencias serializadas observables; no se atribuye a una edición arquitectónica del usuario ni se fuerza su limpieza. Cada ensayo final conserva el dirty que encuentra a su entrada.

El arnés se adaptó tras comprobar las restricciones reales del Editor; sus errores de preparación y desconexiones por recarga de dominio están en las transcripciones. No se cambiaron permisos ni paquetes, no se usó Reflection bloqueada y no se reintentaron automáticamente comandos de resultado incierto. Las carpetas con fallo de preparación NO son evidencia de éxito.

**Pendientes:** ejecución final del menú que instala/adapta sistemas/guarda, movimiento en Play (incluyendo interacción E y emergencia), inspección visual de las cinco plantas, Undo/Redo de la transacción completa, guardar/reabrir el resultado y reconstrucción instalada repetida sin duplicados. El ensayo aislado sí repite generación y validación; no prueba la instalación ni el rollback transaccional de esos cambios. No se han localizado fotografías del edificio; no se afirma haberlas contrastado.

## Archivos modificados/añadidos

Código existente:

- `Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs`
- `Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/ValidadorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/ReconstruccionDefinitivaFICCT.cs`
- `Assets/Editor/FICCT/FICCTObjetos.cs`
- `Tools/Comprobar-Definitiva.py`
- `Tools/Comprobar-CroquisFICCT.py`

Herramientas nuevas (fuera de Assets; los `.cs.txt` no se importan como scripts):

- `Tools/Comprobar-SanitariosNativosFICCT.py`
- `Tools/Unity-FICCT-IPC.py`
- `Tools/UnityFICCT_ConsultarEstado.cs.txt`
- `Tools/UnityFICCT_ConsultarAislamiento.cs.txt`
- `Tools/UnityFICCT_ProbarAislado.cs.txt`
- `Tools/UnityFICCT_RespaldarEstadoAbierto.cs.txt` (copia puntual de recuperación de esta revisión)

Documentación: este informe, `RECONSTRUCCION_DEFINITIVA_FICCT.md` y `CROQUIS_DIGITALES_FICCT_IMPLEMENTACION.md`. Diagnósticos y transcripciones quedan en Respaldos. No hay commits nuevos.

## Aplicar

1. En el mismo Editor, detener Play y esperar a que termine la compilación; si fuera necesario usar **Assets > Refresh**. No abrir otra instancia ni copiar escenas desde fuera.
2. Opcional: **FICCT > Probar candidato en escena fisica aislada** para repetir el ensayo sin instalación.
3. Ejecutar **FICCT > Reconstruir Facultad Completa Definitiva** y confirmar el respaldo. Es el menú de aplicación vigente; no usar correcciones heredadas ni modificar dimensiones.
4. Revisar el informe de la nueva ejecución, luego las cinco plantas con **FICCT > Revision arquitectonica por piso**. Probar movimiento/interacción, Undo/Redo y guardar/reabrir desde Unity.

Para reproducir la auditoría independiente ya ejecutada:

```powershell
python Tools/Comprobar-SanitariosNativosFICCT.py --antes Respaldos/PruebaNativaAislada_20261212_003017_664 --despues Respaldos/PruebaNativaAislada_20261212_003554_563
```

El cliente IPC descubre el puente **ya activo** correspondiente al PID del proyecto y el esquema de `Unity_RunCommand`; se identifica como cliente externo real, respeta autorización y falla si Unity deniega o requiere aprobación. No inicia Unity ni altera su configuración de seguridad.
