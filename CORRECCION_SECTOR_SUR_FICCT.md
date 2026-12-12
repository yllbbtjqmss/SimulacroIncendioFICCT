# FICCT236 — terraza, oficinas y salón auditorio junto a ascensores

## Implantación corregida

Se identifica el sector por las referencias confirmadas: mirando al extremo opuesto al corredor académico, ascensores/oficina B a la izquierda, abertura exterior enfrente y escaleras/barandas a la derecha. Es el **ventanal sur en Z=-12**, NO los módulos del corredor junto a LAB 46.

Coordenadas locales de cada nivel, con configuración actual:

- Ampliación: **X=1.50…9.70, Z=-35.40…-12.00**, superficie de 191.88 m² por nivel.
- Misma huella y alineación vertical en P1–P4. PB y su marquesina no se remodelan.
- Portal abierto desde el hall: X=2.00…5.80, Z=-12, altura libre 2.50 m. El paño restante cierra la oficina B: **no se abre esa oficina a la ampliación**.
- P1: terraza exterior abierta lateralmente, con barandas perimetrales. Está **cubierta por P2**, no es una azotea a cielo abierto.
- P2/P3: dos oficinas amplias por piso, con frentes de vidrio y puertas hacia una galería propia (unos 2.2 m útiles), más vestíbulo. No se cuentan como aulas ni sustituyen las ocho oficinas laterales A/B existentes.
- P4: vestíbulo de 3 m de fondo y salón auditorio de **8 × 20.4 m**. Centro `(5.6, 0, -25.2)` en el nivel, giro 180°. Entrada desde el vestíbulo en `(4, 0, -15)`, **no desde el corredor académico**. Proyección/tarima hacia el sur.
- Se mantienen 10 × 8 pupitres azules con valores actuales, separación regular y sin pasillo central, tarima baja con cuña accesible, telones rojos, pizarra, mesa de madera y dos sillas blancas a la derecha y atril a la izquierda.
- El fondo del auditorio es propio: ya no depende de dos módulos de aulas. Se limita la ampliación al ancho del núcleo y al fondo necesario para el mobiliario acordado.

## Implantación anterior que se retira

La escena guardada contiene el auditorio erróneo de P4 en `(5.6, 0, 33)`, con acceso desde el corredor cerca de LAB 46. Se elimina **ese recinto generado completo**, no LAB 46. Se restauran `ApoyoLaboratorios_2` y `_3` con el generador original de apoyos (galería/mobiliario/almacén), sin crear aulas ni laboratorios nuevos. Si ya existen, se conservan.

El auditorio exterior heredado `Edificio/Auditorio` queda intacto: no se confunde con el salón de P4 ni se remodela fuera del alcance autorizado.

## Exteriores y encuentros

- El mástil original en `(7, 2.6, -28)` atravesaría la terraza. Con autorización del usuario se trasladan **los tres mástiles y sus banderas juntos** 10 m hacia -X: X=-17/-10/-3, Z=-28. Se mantienen separación de 7 m, alturas, colores, orientación y apariencia. Siguen en la explanada de entrada; no se perfora la terraza.
- Se comprueba que los destinos no estén ocupados. Cualquier geometría ajena en la ampliación, portal o apoyos bloquea la aplicación, no se borra automáticamente.
- Losa nueva de 0.14 m: en P1 su cara inferior queda en Y=3.36, por encima de la marquesina existente (Y máximo=3.325). La marquesina no se corta, baja ni elimina.
- Los paños norte y cubiertas enrasan con el techo/core existente, sin atravesarlo. La cuña de tarima apoya sobre el piso; no reutiliza el prisma de escalera que quedaba enterrado en la losa.
- Se admiten sólo dos apoyos constructivos acotados en el validador: piso acabado del auditorio 5 mm dentro de su losa; encuentro de la losa con la viga testero existente. No se eximen puertas, rutas ni paredes.
- Es arquitectura aproximada para el simulador, no cálculo estructural ni certificación de evacuación. No se añaden pilares u obstáculos en PB. La evacuación real con agentes debe probarse después de hornear.

## Aplicación en Unity

1. Mantener abierta **Assets/Scenes/FICCT236.unity**, detener Play y usar **Assets > Refresh**. Esperar a que termine la compilación de los nuevos scripts.
2. Ejecutar **FICCT > Aplicar Correccion Sector Sur Ascensores**.
3. Confirmar el alcance. Antes de modificar, el menú respalda escena guardada, recursos generados, scripts FICCT y herramientas; guarda además la escena con los cambios manuales actuales.
4. Se usa un grupo Undo: ante excepción o error de validación se revierte sólo esta operación. En éxito se guarda la escena y se informa la carpeta de respaldo.
5. Ejecutar **FICCT > Validar Sector Sur Ascensores** y **FICCT > Validar Facultad** (incluye revisión 2 y sector sur).
6. Rehornear NavMesh cuando la inspección visual sea correcta; comprobar luego agentes y evacuación.

El menú nuevo requiere la revisión 2 previa de hall/escaleras. En una repetición reemplaza exclusivamente los cuatro sectores sur generados y el salón auditorio, incluidos cambios manuales dentro de ellos: el diálogo lo advierte. Reconoce tanto las banderas originales como la fila ya trasladada; **no acumula desplazamientos**.

`Aplicar Correcciones Arquitectónicas 2` se ha actualizado: si la revisión 2 ya está aplicada, remite a esta corrección sin reconstruir escaleras/mamparas. En una primera aplicación incorpora también la implantación sur correcta. Las generaciones completas futuras usan el mismo sector sur; no es necesario ni recomendable regenerar esta escena.

## Protección

El menú localizado compara los objetos/componentes serializados existentes antes/después, salvo las raíces sustituidas, listas de hijos que necesariamente cambian y las posiciones autorizadas de banderas/mástiles. Las poses de niveles, materiales, colores y componentes de banderas siguen protegidos. Se conservan las 28 aulas, seis laboratorios (incluido LAB 46), puertas, baños, balcones, mamparas A–D, ocho oficinas A/B, ascensores, escaleras/rejillas, PB/marquesina, gameplay y parámetros/datos de NavMeshSurface. No se modifica `Escenario.unity` ni scripts del docente.

El respaldo previo a editar las herramientas es `Respaldos/SectorSur_Antes_20261211_174527/`, con escena y hashes de Assets. El menú genera su propio respaldo al aplicar, incluyendo el estado manual actual.

## Pruebas y límites

### Reparación del fallo de las 18:03:32 — losa y acabado de P4

`Editor.log` identifica el par completo: `FICCT236/Edificio/Piso_4/SectorSurAscensores/LosaAmpliacion` contra `FICCT236/Edificio/Piso_4/Auditorio/Piso`. **Penetración PhysX: 0.005000 m.** No interviene una cubierta, muro, columna ni una losa de otro nivel.

| Collider | Centro global | Dimensiones efectivas | Intervalo vertical |
| --- | --- | --- | --- |
| LosaAmpliacion | `(5.6, 13.93, -23.7)` | `(8.2, 0.14, 23.4)` | `13.86…14.00` |
| Auditorio/Piso | `(5.6, 14.005, -25.2)` | `(8, 0.02, 20.4)` | `13.995…14.015` |

Los centros y profundidad constan en el log; las dimensiones se reconstruyen con las cajas unitarias del generador, sus escalas y los TRS de nivel/padres de la escena guardada. El auditorio gira 180°, sin cambiar sus dimensiones. El acabado está completamente contenido en planta dentro de la losa y aloja sus 5 mm inferiores en ella: es el apoyo previsto y documentado, no un obstáculo a la circulación.

**Causa:** el clasificador anterior sólo reconocía el apoyo cuando `A=Piso, B=LosaAmpliacion`. Unity consulta también en el orden inverso al recorrer primero el sector, por lo que rechazaba la misma unión. La prueba OBB ya calculaba los 5 mm, pero su bucle comprobaba únicamente auditorio → sector, con una clasificación independiente que no reproducía ese defecto de orden.

**Corrección:** reconocimiento simétrico del par, exigiendo los dos componentes concretos de P4 en sus jerarquías, poses, escalas, tamaños y centros locales previstos. No se permite una excepción por nombres genéricos ni por Bounds similares. Se conserva el límite anterior de **0.006 m** para este apoyo; se sigue calculando la penetración física. Se amplían los diagnósticos con tamaño local del BoxCollider, centro local, escala local/global y tamaño de Bounds.

No se modifica ningún generador, posición, dimensión o acabado del auditorio; tampoco la losa, el piso ni su continuidad. P1–P4 y la distribución interior quedan intactos. El menú, respaldo, Undo y reversión automática siguen siendo los mismos. Respaldo antes de esta reparación: `Respaldos/ReparacionApoyoLosaSur_Antes_20261211_180720/`, con el log del fallo y hashes de Assets.

La nueva regresión ensaya ambos órdenes, el clasificador defectuoso anterior, colliders alterados, escalas compensadas, objetos homónimos ajenos, apoyos de otros niveles y penetraciones excesivas. Lee las matrices reales de los niveles/padres de la escena guardada y confirma la huella contenida y las cotas del suelo. No ejecuta PhysX.

- `python Tools/Comprobar-SectorSur.py`: **1,106,576 comparaciones OBB, 471 puntos de apoyo y 0 incidencias** tras incluir ambos sentidos auditorio/sector y la regresión específica del apoyo de 5 mm. Geometría propuesta contra BoxCollider de la escena guardada y puertas de madera instanciadas. Incluye portal, galería, terraza, oficinas, puertas, asientos, tarima/cuña, encuentro auditorio/vestíbulo, apoyos contra LAB 46, marquesina y destinos de banderas. Reproduce también el cruce histórico de los ocho chaflanes para no perder esa regresión.
- `python Tools/Comprobar-GeometriaMamparas.py`: **4,224 pares OBB y 24 estados A–D**, sin penetraciones en las poses corregidas.
- `python Tools/Comprobar-Revision2.py` remite a la prueba del sector sur cuando detecta el generador nuevo: no debe aprobar una implantación antigua junto a LAB 46.
- El test no carga todos los prefabs ni todas las mallas originales; el mobiliario usa envolventes conservadoras y la rampa una cuña/volumen conservador. No equivale a PhysX ni garantiza todos los recorridos posibles.
- `Tools/Verificar-FICCT.ps1`: **runtime y Editor compilados por separado sin errores con las listas `.rsp` reales de Unity**, que ya incluyen los tres scripts nuevos. No se agregaron fuentes artificialmente ni se alteraron esas listas. Esto sustituye la comprobación provisional de la entrega inicial; no ejecuta el menú ni PhysX.
- **200 `.meta` con GUID válidos y únicos** en la comprobación posterior al intento del usuario. Frente al respaldo inmediatamente anterior a esta reparación, el único asset existente modificado es `Assets/Editor/FICCT/ValidadorSectorSurFICCT.cs`; generadores, configuración, escenas y scripts del docente permanecen idénticos por SHA256. También se actualizaron el test `Tools/Comprobar-SectorSur.py` y este documento. SHA256 de `FICCT236.unity`: `90437163A64B722DD4BA312C7CD0D1D811A23E1F5EE7B579873366402D7EF11C`.
- El usuario ejecutó la versión anterior del menú en Unity y ésta revirtió por el fallo documentado arriba. **La versión reparada todavía no se ha ejecutado en Unity.** Pendientes: PhysX tras la reparación, Undo/Redo, guardado/reapertura posterior, movimiento real y NavMesh. La escena no se edita externamente; los cambios arquitectónicos se aplican únicamente desde el menú.

## Revisión visual obligatoria

- Mirando al sur desde los ascensores: portal amplio enfrente; oficina B sigue a la izquierda y escaleras a la derecha, sin desplazamientos.
- P1: terraza abierta, sin huecos para mástiles; barandas continuas. P2/P3: oficinas con galería propia y puertas que no la invaden.
- P4: entrar desde hall → vestíbulo → vidrio del salón, no por el corredor de laboratorios. Confirmar 80 asientos con los valores actuales, orientación, separación, tarima/cuña, cortinas, mesa/sillas y atril.
- LAB 46 sigue donde estaba, independiente y equipado. Los dos módulos posteriores vuelven a ser apoyos; no quedan letreros ni puertas del auditorio anterior en esa línea.
- Revisar desde exterior la alineación de los cuatro niveles, los tres mástiles equidistantes y la marquesina intacta. Revisar también la vista desde la entrada principal bajo la ampliación.
- Recorrer todos los accesos en Play, probar Undo/Redo, repetir el menú sin duplicados/desplazamientos acumulativos, guardar/reabrir, revalidar y probar evacuación con NavMesh rehecho.

## Archivos de esta corrección

Nuevos: `Assets/Editor/FICCT/GeneradorSectorSurFICCT.cs`, `CorreccionesSectorSurFICCT.cs`, `ValidadorSectorSurFICCT.cs` y sus `.meta`; `Tools/Comprobar-SectorSur.py`; este documento.

Actualizados: `Assets/Editor/FICCT/GeneradorAuditorioPiso4.cs`, `GeneradorEdificio.cs`, `GeneradorExteriores.cs`, `GeneradorHallAscensores.cs`, `CorreccionesArquitectonicas2FICCT.cs`, `ValidadorRevision2FICCT.cs`, `ValidadorFICCT.cs`; `Assets/Scripts/FICCT/FICCTElemento.cs` (tipos añadidos al final, sin renumerar los serializados); `Tools/Comprobar-Revision2.py`; aviso en `CORRECCIONES_ARQUITECTONICAS_2_FICCT.md`.
# Registro histórico — sustituido

La ampliación sur de este documento **ya no corresponde al croquis definitivo**. No aplicar sus menús. Use [la reconstrucción integral dentro de un solo rectángulo](RECONSTRUCCION_DEFINITIVA_FICCT.md), con 30 aulas y auditorio frontal P4 orientado hacia el estacionamiento. El registro se conserva para respaldos y diagnóstico.
