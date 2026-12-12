# Reconstrucción basada en croquis digitales corregidos

> **Actualización 12/12/2026:** las ocho colisiones de lavamanos/columnas se reprodujeron en PhysX y se corrigieron sin alterar los croquis. Dos pruebas finales del generador real en escenas físicas aisladas del Editor abierto: **12.239 comprobaciones, 0 incidencias y 57 rutas NavMesh completas** por ejecución. Instalación/guardado, movimiento y Undo/Redo siguen pendientes. Diagnóstico y evidencia: [CORRECCION_SANITARIOS_FICCT_20261212.md](CORRECCION_SANITARIOS_FICCT_20261212.md). Los estados de pruebas externas siguientes son históricos.

## Fuente examinada

Se abrieron visualmente los cinco PNG de `Croquis_Digitales_FICCT/` y se leyeron los SVG de P1–P4 y `LEEME.txt`. Se comprobó por SHA256 que los cinco PNG coinciden exactamente con `Croquis_Digitales_FICCT_corregido.zip` adjuntado en Descargas. El PNG de PB **no** coincide con la versión del ZIP digital anterior: se usó exclusivamente el corregido, sin recuperar el antiguo SVG de PB.

Prioridad aplicada: instrucciones actuales → croquis digitales corregidos → referencias visuales disponibles → versiones anteriores. Los dibujos dicen expresamente **«no está a escala»** y el LEEME indica que los símbolos del auditorio no fijan el número de asientos. No se interpretaron píxeles como metros oficiales. Se respetan la organización espacial, los lados, la secuencia y ubicación relativa de ambientes, los accesos y el mobiliario indicado; las dimensiones físicas siguen siendo aproximaciones configurables para circulación.

**Fotos reales:** no se localizaron archivos fotográficos identificables del edificio entre los adjuntos encontrados. Los ZIP relacionados contienen croquis, no fotografías del edificio. No se afirma haber visto fotografías reales. Se conservaron los acabados y detalles descritos por la usuaria: paredes claras, cerámica gris, columnas blancas/grises, ascensores grises, madera/metal, pizarras, vidrio y fluorescentes. No se inventó una fachada a partir de fotos ajenas.

## Diferencias corregidas en el plano común

| Sector | Aplicación de la referencia digital |
|---|---|
| PB, docentes | La pared frontal se retranquea y deja una franja abierta. Para la corrección se toma la relación del PNG entre línea negra Y=1157, frente Y=1237 y encuentro con gradas Y=1010, dentro del sector frontal físico. El banco izquierdo se coloca en esa franja, **fuera del volumen cerrado**, y no se vuelve a crear un banco interior de docentes. |
| PB, administración | Galería de descanso y caja comparten las líneas frontal/posterior como en el dibujo. Guardia queda entre gradas y galería. Se ajustan división y accesos de caja/galería, manteniendo mostrador y ventanilla. |
| PB, fondo | Los descansos posteriores y comedor/tienda quedan contiguos, sin el antiguo hueco intermedio de dos metros. Descanso izquierdo accede por el fondo cerca del lateral oeste; derecho por la galería. Se incorpora el frente vidriado posterior indicado para comedor/tienda, con acceso funcional. |
| PB, recintos posteriores | Recinto desconocido y baños docentes tienen puertas enfrentadas hacia el pequeño pasillo entre ambos, no dos puertas frontales inventadas. Se conserva la abertura libre hacia plaza, sin puerta ni collider de cierre. |
| P1/P2, fondo | Descanso izquierdo abierto, **dos ventanas laterales, dos mesas y tres bancos**, en la secuencia dibujada. Se prolonga hasta la línea frontal del baño. El pequeño recinto derecho se retranquea lateralmente para dejar acceso al baño de mujeres. |
| P1–P4, baños | Puertas de madera en la pared **frontal**, próximas al corredor, como las marcas violetas de los SVG. Se adaptan los sanitarios aproximados para que no invadan esos accesos. |
| P1–P4, recinto cerrado | Puerta en su pared oeste/lateral izquierda. En P1/P2 recinto pequeño central con dos ventanas posteriores a los lados; en P3/P4 ocupa el sector derecho del corredor posterior y queda una ventana al lado izquierdo. |
| P1, frente | Terraza integrada y techada, dos oficinas anteriores al hall, dos pizarras en la pared interior. Tres bancos a la izquierda; a la derecha dos bancos independientes y mesa con un banco a cada lado, **no en dos grupos laterales inventados**. |
| Vidrios frontales | El acceso de terraza y los accesos frontales de P2/P3/P4 usan cuatro hojas y armazón integrado según los segmentos dibujados. Se elimina el dintel duplicado que de otro modo superpondría vidrio/marcos. Estas puertas **no** son mamparas académicas de P1. |
| Aulas | PB sin aulas; P1 11–17; P2 21–27; P3 31–38; P4 laboratorios 41–48. Se conservan las posiciones alternadas de puertas indicadas por las marcas violetas, con pizarras al extremo opuesto. |
| P2/P3 | Cuatro oficinas frontales, dos a cada lado del corredor; sus accesos individuales siguen discretos/configurables porque el propio croquis dice «por confirmar». No se presentan como mediciones confirmadas. |
| P4 | Auditorio frontal dentro del rectángulo, escenario a +X/parqueo, asientos hacia la derecha. Se conservan 80 pupitres iniciales: el LEEME define la cantidad dibujada como ilustrativa. Sin vestíbulo ni segunda puerta añadidos. |

Plaza **−X**, estacionamiento **+X**, fondo **+Z**, cinco niveles, treinta aulas, oficinas superiores **4/6/6/2**, ascensores y escaleras alineados. La geometría rectangular no se amplía. No se desplaza un piso entero para invertir lados. Se conservan los interiores de aulas, computadoras únicamente en laboratorios, barandas, gradas, rejillas P1–P3 y sistemas del videojuego.

## Implementación y protección

`FICCTPlanoDefinitivo` es la fuente de ambientes, aberturas y ahora también del mobiliario explícito de los croquis (`mobiliarioCroquis`). `GeneradorDefinitivoFICCT` consume esas fichas y deja objetos/prefabs editables, con materiales compartidos. El edificio generado se identifica como **trazado v2**; no se reemplaza la versión de configuración v1 ni se alteran dimensiones guardadas arbitrariamente.

El mismo menú **FICCT > Reconstruir Facultad Completa Definitiva** verifica los hashes de los PNG antes de aplicar el trazado y copia las referencias a su nuevo respaldo, junto con `FuenteCroquis.txt`. Conserva construcción candidata, Undo, rollback de configuración, conservación de instancias/referencias del jugador/HUD/emergencia, informes físicos persistentes y pruebas de todas las rutas NavMesh antes de sustituir/guardar.

La ventana **FICCT > Revision arquitectonica por piso** ahora muestra también el PNG corregido del piso seleccionado y permite abrirlo. Usa una textura temporal fuera de Assets; no modifica ni importa las imágenes originales, ni altera la escena al mostrar la referencia.

Respaldo previo de esta implementación:

`Respaldos/CroquisDigitalesCorregidos_Antes_20261211_235458/`

Incluye escenas/metas, recursos generados, scripts/metas, herramientas, cinco croquis y SVG/LEEME, log y hashes. La escena abierta **no se ha sobrescrito externamente**. Los scripts originales del docente no se modificaron.

## Pruebas y límites

- `Tools/Verificar-FICCT.ps1`: compilación Runtime/Editor separadas con las listas reales `.rsp` de Unity; no se añaden fuentes ni se abre otra instancia.
- `Tools/Comprobar-Definitiva.py`: ejecuta las clases C# reales de configuración y plano con tipos matemáticos mínimos, leyendo el asset actual y el asset v0 real respaldado para regresiones. **176 aserciones** de configuración/migración y **2.542** arquitectónicas en ocho configuraciones; segmentación de **6.840 cajas y 615.104 pares**, sin cruces >1 mm en el modelo de tabiques/huecos. El intercambio CSV float se normaliza a resolución 0.1 mm para no inventar discontinuidades entre una misma coordenada exportada y recalculada; no cambia el umbral físico nativo de 1 mm.
- `Tools/Comprobar-CroquisFICCT.py`: contrasta referencias SVG, números, puertas, separación banco/docentes, secuencias y cantidades de muebles; comprueba las cajas de esos muebles contra tabiques y entre sí, y hojas en siete posiciones con sus pivotes, espesores, giros y jambas. **4.844 aserciones** en ocho configuraciones. Detectó un roce posible hoja/pizarra del descanso en el caso de ancho mínimo; se separó la pizarra sin cambiar el acceso ni el mobiliario señalado.
- Genera cinco **SVG del plano C# derivado** y `ResultadoCroquis.json` en `%LOCALAPPDATA%/Temp/opencode/RevisionCroquisFICCT/`. Son planos externos de revisión, **no capturas de Unity** y no prueba de que todos los prefabs/colliders nativos coincidan con el modelo.
- **234 GUID válidos y únicos**; hashes de escenas, configuración, prefabs/materiales y scripts originales del docente intactos respecto al respaldo. Sólo cambiaron los seis C# listados dentro de Assets. El perímetro frontal de PB conserva los dos tramos dibujados y deja libre el acceso central, sin puertas; el mural se separó del nuevo acceso de docentes.
- El informe histórico de la ejecución del usuario `Respaldos/FICCT_20261211_231945_248/` registra 11.033 comprobaciones sin incidencias y rutas completas **para el trazado anterior**. Se conserva como evidencia histórica; **no se atribuye ese resultado a esta revisión digital**.

La revisión nueva **todavía no se ha ejecutado dentro de Unity desde estas herramientas**. Quedan pendientes sus colliders/prefabs reales, PhysX/cooking, NavMesh, inspección visual frente a croquis, Undo/Redo, repetición/guardado/reapertura y movimiento real. Los chequeos nativos están implementados y permanecen habilitados; se corrigieron los recorridos para usar un par abierto de las nuevas puertas de cuatro hojas, no para atravesar el montante central.

Para aplicar: **Assets > Refresh**, esperar compilación, y **FICCT > Reconstruir Facultad Completa Definitiva**. No se requieren otros menús de corrección ni dimensiones manuales. El ensayo sin sustituir sigue siendo opcional, no un paso obligatorio.

## Archivos de esta revisión

Modificados:

- `Assets/Scripts/FICCT/FICCTPlanoDefinitivo.cs`
- `Assets/Scripts/FICCT/FICCTEdificioDefinitivo.cs`
- `Assets/Editor/FICCT/GeneradorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/ValidadorDefinitivoFICCT.cs`
- `Assets/Editor/FICCT/ReconstruccionDefinitivaFICCT.cs`
- `Assets/Editor/FICCT/InspeccionDefinitivaFICCT.cs`
- `Tools/Comprobar-Definitiva.py`
- `RECONSTRUCCION_DEFINITIVA_FICCT.md`

Nuevos: `Tools/Comprobar-CroquisFICCT.py` y este documento. No se añadieron scripts C# ni GUID nuevos. Los PNG/SVG originales permanecen intactos.
