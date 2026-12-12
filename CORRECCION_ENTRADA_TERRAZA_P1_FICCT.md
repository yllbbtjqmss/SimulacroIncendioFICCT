# Corrección localizada: entrada PB y terraza P1

## Aplicación, sin reconstruir la facultad

En el Editor actual, fuera de Play y después de compilar:

1. Opcional: **FICCT > Probar correccion localizada Entrada y Terraza P1**. Trabaja sobre una copia de la arquitectura actual, con PhysX y NavMesh aislados; no instala cambios.
2. Aplicar con **FICCT > Corregir solo Entrada PB y Terraza P1** y confirmar respaldo. **No usar la reconstrucción completa para aplicar este ajuste.**
3. El menú guarda un respaldo del estado actual, modifica sólo los objetos autorizados, compara los componentes protegidos, valida PhysX/circulación, construye NavMesh nuevo y consulta sus rutas. Si algo falla, revierte el grupo Undo y recupera los datos NavMesh anteriores.
4. Si supera las pruebas, guarda desde Unity la corrección local. Se puede revertir con **Edit > Undo / Ctrl+Z**, grupo `FICCT solo Entrada PB y Terraza P1`. Tras una reversión deliberada, guardar desde Unity si se quiere conservarla.

**No se ejecutó el menú de instalación sobre la escena abierta desde las herramientas externas.** Las pruebas nativas de esta entrega trabajaron sobre copias temporales de la arquitectura existente y sobre el generador futuro. La escena en disco permanece idéntica a la del respaldo previo.

Unity dejó la escena marcada `dirty=True` tras las recargas. No se descartó esa marca. Una copia adicional guardada nativamente con `saveAsCopy:true` (`EscenaAbierta_TrasPruebas.unity`) coincide **byte por byte** con la escena previa: SHA256 `36903428ed7dac66333200fe0189fec4baa2c3cc6fa375d8032fa736e6e98b45`. No hay diferencias serializadas en la facultad abierta.

## Tres paredes eliminadas

Son los tres objetos `Muro` de `FICCT236/Edificio/PlantaBaja/ParedesCompartidas`, identificados por geometría, no sólo por su nombre repetido:

| Cerramiento | Centro real X/Y/Z (m) | Tamaño aproximado X/Y/Z (m) |
|---|---|---|
| Lateral exterior del espacio del banco de Docentes | −12,300 / 1,700 / 2,466960 | 0,200 / 3,400 / 4,933920 |
| Frente exterior izquierdo del banco de Docentes | −7,600 / 1,700 / 0,100 | 9,200 / 3,400 / 0,200 |
| Frente exterior derecho, ante los cuatro bancos | +7,650 / 1,700 / 0,100 | 9,300 / 3,400 / 0,200 |

Se eliminan sus GameObjects completos, incluidos renderers y colliders; no se desactivan ni se sustituyen por otro cierre. El muro frontal verdadero de Docentes y sus paredes, accesos, interior y dimensiones se conservan.

El generador omite exactamente esos paños. Conserva sus referencias de junta al segmentar, para no cambiar accidentalmente la longitud de los muros reales de Docentes.

## Recorte medido, no distancia inventada

Se consultó la escena real mediante el puente activo de Unity. El centro/plano del muro frontal de Docentes está en **Z=4,933920 m**. El nuevo borde de la losa P1 se alinea a ese plano.

- Terraza anterior, entre planos del ambiente: Z=0,100000…9,333334; profundidad **9,233334 m**.
- Terraza corregida: Z=4,933920…9,333334; profundidad **4,399414 m**.
- **Reducción de profundidad de la terraza: 4,833920 m.**
- La losa física antes comenzaba en Z=0: se retiran **4,933920 m** de su franja frontal. Su extremo posterior Z=14 no cambia porque esa misma pieza continúa bajo las oficinas P1.

Se ajustan en sitio:

- La primera `Losa` de `Piso_1/Estructura`, conservando ancho, Y, material y collider. Se recalculan UV según metros para no estirar la cerámica.
- El primer `Techo` de `PlantaBaja/Estructura`, que es la cara inferior de esa losa: mismo recorte, evitando una lámina flotante en la franja retirada.
- Las tres barandas de `Piso_1/TerrazaFrontal`: la frontal retrocede y las laterales se acortan. Postes, barras, pasamanos y barreras físicas quedan dentro del nuevo límite. Se conservan sus objetos y materiales.
- Seis bancos y la mesa, sólo en Z; se conserva el banco izquierdo del fondo en Z=8,12, así como tamaños, orientación, orden y la franja central de circulación. Se mantienen los siete bancos y la única mesa.
- Cuatro luminarias cuadradas que quedaban delante del nuevo límite se desplazan al interior. Las pizarras, puertas de vidrio y demás elementos que ya cabían no se mueven.
- Sólo el auxiliar `Interior_Terraza` de navegación pasa al centro de la superficie restante.

La cubierta alta de P1 y la estructura de P2 permanecen completas: la terraza y la entrada siguen cubiertas desde arriba. No se modifica ningún parámetro global, la longitud del edificio ni las columnas estructurales. Los cinco croquis permanecen intactos; esta instrucción localizada prevalece únicamente para la entrada y el borde frontal de terraza.

La herramienta mide la pared existente antes de operar. Si no la reconoce inequívocamente o difiere del plano vigente, cancela conservando las ediciones manuales; no desplaza la sala ni adivina medidas.

## Protección de P2, P3, P4 y elementos existentes

La corrección no llama al generador completo. Sólo admite una lista explícita de componentes a cambiar: tres paredes, losa/intradós, barandas, transformaciones de los muebles/luminarias necesarios, ficha de terraza y punto auxiliar de navegación. El NavMeshSurface conserva su configuración y recibe datos nuevos después de validar.

Los restantes **66.862 componentes** del candidato local se compararon serializados, sin diferencias. Esto incluye los pisos superiores, columnas, Docentes, bancos PB, rampa, banderas, plaza, estacionamiento y arquitectura restante. La instancia original del Editor, jugador, HUD y emergencia no se clonan para ejecutar gameplay ni se modifican; el ensayo compara además sus componentes originales y sus once referencias críticas.

Inventario nativo antes/después: **3.219 → 3.216 colliders**, exactamente tres eliminados. Los únicos 16 colliders con propiedades geométricas modificadas pertenecen a la losa/intradós y a las barandas/muebles de terraza.

| Piso protegido | Colliders idénticos antes/después |
|---|---:|
| P2 | 693 |
| P3 | 714 |
| P4 | 766 |

**2.173 colliders superiores idénticos**, comprobados también frente al generador actualizado. No cambian ventanas, fachada, oficinas, aulas/laboratorios, baños, pasillos, escaleras, ascensores ni auditorio.

## Pruebas ejecutadas

En Unity **6000.4.9f1**, instancia ya abierta, sin otro proceso Unity:

- Copia de la arquitectura actual en preview scene con PhysX propio; se ejecutó la misma cirugía localizada que utiliza el menú.
- **12.486 comprobaciones nativas, cero incidencias**: geometría completa, distribución, todos los sanitarios/columnas, barridos de puertas, estados A–D de mamparas, apoyos, escaleras y circulación.
- Comprobaciones nuevas: rayos libres ante los bancos PB y por el lateral abierto; ausencia de los tres colliders; ningún renderer/collider de terraza fuera del nuevo frente; losa e intradós recortados; cubierta alta conservada; bancos/mesa apoyados sobre losa real.
- Segunda aplicación local sobre el mismo candidato: **cero paredes eliminadas, cero muebles desplazados y 66.938 componentes sin cambios**. No duplica ni vuelve a recortar.
- Bake NavMesh real con los ajustes existentes y registro aislado a +1000 X. **57 rutas completas**, con 58 consultas negativas previas para descartar contaminación por navegación anterior.
- Generador actualizado ejecutado y validado por separado: **12.486 comprobaciones, cero incidencias y 57 rutas completas**; no reaparecen las paredes y los colliders de P2–P4 coinciden exactamente con la arquitectura actual.

El primer ensayo de desarrollo detectó ocho restos visuales en barras/pasamanos laterales: se corrigió su eje longitudinal Z, sin relajar la validación. No están presentes en los ensayos finales.

Complementarias, fuera de Unity (no se presentan como PhysX): compilación Runtime/Editor con `.rsp` reales; 176 aserciones de configuración; 2.542 arquitectónicas; 49.312 de croquis/mobiliario/puertas en ocho configuraciones; 6.816 cajas de tabiques y 612.992 comparaciones. Auditoría de escena/recursos/configuración/metas originales y comparación independiente de inventarios nativos.

### Evidencia

- Respaldo previo: `Respaldos/EntradaTerraza_Antes_20261212_041002/` (escenas, recursos, código/metas, herramientas, log y hashes).
- Ensayo local limpio: `Respaldos/PruebaNativaAislada_20261212_042116_356/`.
- Repetición final con el código de cierre: `Respaldos/PruebaNativaAislada_20261212_042638_009/`, nuevamente 12.486 pruebas y cero incidencias, con idempotencia y 57 rutas completas.
- Generador futuro limpio: `Respaldos/PruebaNativaAislada_20261212_042158_837/`.
- Cada ensayo contiene informes de validación, colliders, muestras, navegación y preservación. El local añade `CorreccionLocal.txt`, `IdempotenciaLocal.txt`, `CollidersAntesCorreccion.json` y `RegresionEntradaTerraza.json`.

**Pendientes manuales:** confirmar el menú de instalación local, inspección visual en el Editor, recorrido real en Play e interacción, Undo/Redo y guardar/reabrir la corrección instalada. No se afirma haber probado esas fases sobre la escena abierta.

## Archivos

Modificados:

- `Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs`
- `Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/FICCTObjetos.cs` (acceso interno al recalculado UV existente)
- `Assets/Editor/FICCT/ValidadorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/ReconstruccionDefinitivaFICCT.cs`
- `Tools/Comprobar-Definitiva.py`
- `Tools/Comprobar-CroquisFICCT.py`
- `RECONSTRUCCION_DEFINITIVA_FICCT.md` (enlace al ajuste localizado)

Añadidos:

- `Assets/Editor/FICCT/CorreccionEntradaTerrazaFICCT.cs` y `.meta`
- `Tools/UnityFICCT_InspeccionarEntrada.cs.txt`
- `Tools/UnityFICCT_ProbarEntradaLocal.cs.txt`
- `Tools/Comprobar-EntradaTerrazaFICCT.py`
- Este documento y los informes de Respaldos.

Se creó únicamente la caché UV necesaria para la losa de profundidad 9,066 m (`CuboUV_24.800_0.200_9.066.asset`, más su meta). No se sobrescribieron materiales, prefabs, mallas anteriores, escena ni configuración. No se modificaron scripts originales del docente. Las fuentes y la caché son cambios efectivos; la instalación en escena queda deliberadamente bajo la confirmación del usuario.
