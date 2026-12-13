# Pulsador junto al Decanato — adicion localizada

## Ya aplicado y guardado

Escena: `Assets/Scenes/FICCT236.unity`.

Objeto: `FICCT236/JugabilidadFICCT/Pulsadores/Pulsador_Decanato_PB`.

Esta sobre la pared fija exterior, a la derecha del marco de `Edificio/PlantaBaja/SalaDocentes/Acceso_Este` al mirar desde el pasillo. Centro a **1,40 m** del suelo; posicion mundial **(-2,8600; 1,4000; 7,4688)**. Es un pulsador rojo cuadrado de 28 cm, con centro blanco, boton rojo visible y placa superior **ALARMA DE INCENDIOS**. No es un extintor ni gabinete.

Se agrego UN unico objeto interactivo al grupo existente. La instalacion se ejecuto dos veces y se conservaron exactamente seis pulsadores: cinco originales intactos mas este nuevo. Firma nativa de todos los componentes existentes, excluida unicamente la lista de hijos del grupo Pulsadores, identica antes/despues. No se movieron puerta, muebles o NPC; no se modificaron Decanato, puntajes, NavMesh ni condiciones de resultado.

La unica fisica nueva es un BoxCollider **trigger** en capa **Default (0)** que cubre la caja y su placa. Los cubos visuales no tienen colliders. No hay otro gestor de emergencia ni otro sistema de interaccion: usa `ObjetivoFICCT` tipo Pulsador y la misma seleccion por Raycast (`~0`, `QueryTriggerInteraction.Collide`), E y coordinador existentes. Alcance **2,7 m** desde la camara; una pared real sigue bloqueando la seleccion.

## Probar manualmente ahora

1. Fuera de Play, esperar que termine la compilacion y abrir `Assets/Scenes/FICCT236.unity`. Ya esta guardado: **no reinstalar toda la jugabilidad**.
2. Play y clic en Game para darle foco. Desde el inicio, avanzar por el pasillo y buscar la puerta del **DECANATO** a la izquierda, antes de llegar al hall central. El pulsador esta inmediatamente a su lado, fuera de la oficina.
3. Situarse a 1–2 m, apuntar la mira a la caja roja o su placa. Debe aparecer **[E] Activar alarma**.
4. Antes del incendio aparece **Espera a que comience el incendio**. No se cambia esta condicion de juego.
5. Esperar el incendio automatico (configuracion actual: 10 segundos desde el inicio) y dar un toque a E. Debe aparecer **¡Alarma activada!**, sonar la sirena, activarse luces y evacuacion y mostrar **PULSADOR: COMPLETADO**.
6. Mantener o repetir E no duplica la emergencia ni la mision. Si la alarma automatica ya sono (30 segundos despues del incendio), pulsar E aun permite completar la mision pendiente.
7. Esc pausa/reanuda; durante pausa y resultados no se activa. No hace falta mantener E aunque el asset original declare Hold: la interaccion captura el inicio de la pulsacion.

Menu idempotente y localizado: **FICCT > Agregar pulsador junto al Decanato**. Si ya existe, informa y no duplica ni reconfigura los cinco anteriores. Conserva respaldo del estado abierto y Undo. Respaldo de la aplicacion real: `Respaldos/PulsadorDecanato_20261212_105020_324/AntesAgregar.unity`.

## Pruebas y alcance

- Compilacion Runtime/Editor separada con opciones reales importadas de Unity: sin errores ni advertencias C#.
- Aplicacion nativa autorizada y guardado correctos; segunda ejecucion sin duplicados. `Evidencia/Pulsadores/InstalacionDecanato.txt`.
- **Ensayo Play real final aprobado: 39/39, cero errores**, `Evidencia/Pulsadores/Play_20261212_110158_836/Resultado.json`. Incluye seis pulsadores detectables, etiqueta del nuevo interactiva, alcance, pared real, pausa, bloqueo previo al incendio, E real tras reanudar, mensajes exactos, HUD/mision, sirena reproduciendose y avanzando muestras, luces, **NPC en evacuacion (20 de 24 ya con ruta o desplazandose)** y pulsacion repetida estable. La captura `AlarmaActivada.png` muestra el nuevo pulsador, confirmacion, PULSADOR COMPLETADO y estado EVACUANDO. El ensayo anterior de 38/38 queda conservado en `Play_20261212_105046_535`; no se oculta ningun intento.
- La prueba usa Raycast/HUD y E inyectada por Input System, sin llamar directamente a Seleccionar/EjecutarSeleccion/ActivarAlarma. Se teletransporta solo al jugador para preparar casos y todos los cambios de prueba se descartan al salir de Play. No equivale a partida manual completa ni escucha humana del audio. No se repitio la suite historica de 44 pruebas, ajena a esta adicion puntual.
- Estado final nativo confirmado: escena FICCT236, fuera de Play, sin compilacion activa y `dirty=False` (guardada).
- Primer ensayo anterior a las correcciones conservado en `Play_20261212_101827_285`: no aprobado; no se cuenta como exito. Detecto el fallo de E tras pausa y mensajes anteriores. Diagnostico adicional: los letreros de los cinco pulsadores originales quedaban fuera de sus triggers; para conservarlos, esta ultima adicion NO aplica la correccion de esos cinco colliders. Apuntar la caja roja de los originales sigue siendo la forma correcta de usarlos.

Archivos de la adicion: `Assets/Editor/FICCT/PulsadorDecanatoFICCT.cs` (+ meta), escena, mensajes de alarma en `InteraccionFICCT.cs`/`PartidaFICCT.cs`, adaptacion del ensayo `PruebaPulsadorFICCT.cs` y comando `Tools/UnityFICCT_AgregarPulsadorDecanato.cs.txt`. La captura fiable de E y los arneses de pruebas proceden de la tarea inmediatamente anterior, que se habia interrumpido. No se hizo EXE, ZIP ni push.
