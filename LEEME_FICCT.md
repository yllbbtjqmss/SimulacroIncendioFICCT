# FICCT – UAGRM, módulo 236: primera etapa

> **Correcciones arquitectónicas:** para actualizar la escena existente sin reconstruirla, use **FICCT > Aplicar Correcciones Arquitectónicas**. Consulte `CORRECCIONES_ARQUITECTONICAS_FICCT.md` antes de confirmar; detalla respaldo, alcance y ajustes de las cuatro puertas.

## Estado de esta entrega

Se añadieron scripts reales al proyecto existente, **no un proyecto nuevo**. La escena, los materiales, las texturas y los prefabs se construyen **en modo edición al ejecutar el menú**. No se construyen en `Start` ni desaparecen al salir de Play.

El usuario ya ejecutó la generación inicial y reportó **588/588 verificaciones correctas** durante su revisión en primera persona. `Assets/Scenes/FICCT236.unity` ya existe. **Las correcciones arquitectónicas posteriores aún no se han ejecutado ni probado aquí dentro de Unity.** No se inició otra instancia sobre este proyecto.

Se comprobó por separado el código runtime y de Editor con Roslyn C# 9 y las DLL locales del proyecto Unity 6000.4.9f1, sin errores de compilador. Esto **no garantiza** la importación, la ejecución del generador, la ausencia de errores en Unity ni la jugabilidad. Las advertencias CS0649 proceden de los campos privados originales que Unity rellena mediante serialización.

## Empezar en Unity

1. Vuelva al editor abierto y espere la importación/compilación. Si el menú no aparece, enfoque Unity y revise **Window > General > Console**. No abra otro editor sobre la misma carpeta.
2. Salga de Play. Seleccione **FICCT > Generar Facultad Completa**. Responda al aviso para guardar cualquier escena que tenga cambios propios.
3. Espere a que termine. El resultado se guarda y queda abierto en **`Assets/Scenes/FICCT236.unity`**. También puede abrirlo con doble clic desde Project.
4. Seleccione **FICCT > Validar Facultad**. La consola muestra los errores concretos y un resumen de verificaciones estructurales. Cero errores estructurales no equivale a aprobar la jugabilidad.
5. Presione Play y haga las pruebas de la sección siguiente. Inicio predeterminado: corredor del cuarto piso, mirando hacia +Z. Movimiento original: **WASD/flechas**, **ratón**, **Shift** para correr. Para liberar el cursor, detenga Play desde el editor.
6. Cuando la geometría esté revisada, use **FICCT > Hornear NavMesh de la facultad** y después **FICCT > Comprobar rutas NavMesh**. El horneado opcional al generar está desmarcado para facilitar la primera revisión y no bloquearla con un cálculo adicional.

El menú de generación vuelve a construir una escena limpia, no agrega otro edificio sobre el anterior. Si `FICCT236.unity` existe, solicita confirmación y copia su versión guardada y los recursos generados a `Respaldos/FICCT_FECHA_HORA/`. Guarde primero las ediciones manuales que quiera incluir en ese respaldo. Los materiales/prefabs ya existentes en la carpeta generada se reutilizan, no se sobrescriben.

## Pruebas necesarias en Play

- Entrar y salir de **las 28 aulas**, en especial por el paso posterior entre sillas, puerta y corredor. Las hojas están abiertas de antemano, pegadas a la pared exterior del aula; no hay sistema de interacción de puertas en esta etapa.
- Verificar frente local +Z, pizarra a la derecha, escritorio docente a la izquierda, sillas mirando al frente y una única puerta lateral derecha posterior. Hay dos bloques de cinco mesas; con la configuración inicial son 30 puestos por aula.
- Revisar los seis laboratorios 41–46: 30 computadoras de estudiantes y una docente en cada uno, sin equipos generales de estudiantes en pisos inferiores. Los racks del CPD son servidores, no un laboratorio adicional.
- Bajar desde piso 4 a PB y subir otra vez, por ambos tramos y sus descansos; comprobar techos, altura libre, barandas y transiciones de las rampas. Los peldaños visibles no tienen collider: el collider es una malla inclinada continua.
- Entrar a ambos baños de cada piso superior; no buscar ese par de baños en PB.
- Visitar los balcones de pisos 1 y 2, comprobar su vista exterior y no poder atravesar las barandas. Piso 3 no tiene balcón de descanso.
- Salir por la entrada principal y por la salida alternativa del extremo norte; bajar sus rampas y llegar al punto de encuentro virtual.
- Recorrer plazuela, auditorio y cancha; comprobar límites, ausencia de caídas accidentales, materiales sin magenta, textos legibles y rendimiento en el equipo real.
- Si modifica arquitectura o mobiliario, vuelva a validar y hornear. La comprobación de rutas informa caminos completos/incompletos desde aulas, descansos y salidas al encuentro; **no mueve un personaje ni prueba el CharacterController**.
- Cierre y vuelva a abrir la escena guardada para confirmar que los objetos, referencias y datos de navegación persisten.

## Arquitectura aproximada y configurable

Este escenario se basa en la descripción del encargo, **no es un plano medido de la FICCT**. Las salidas, el punto de encuentro y las rutas son adaptaciones del videojuego y **no instrucciones oficiales de evacuación**.

En la configuración inicial, el edificio tiene aproximadamente **19.4 m de ancho, 63.6 m de largo y 17.5 m hasta el techo**. La unidad corresponde aproximadamente a un metro. El eje longitudinal es **Z**, el final del corredor está en **+Z** y el ingreso en **-Z**.

| Nivel | Ala oeste (sin rotar) | Ala este (rotada 180°) | Otros ambientes |
| --- | --- | --- | --- |
| PB | Recepción, oficinas, CPD, galería | Galerías y espacios comunes | Entrada cubierta, dos salidas virtuales |
| 1 | 11–14 | 15–17 + descanso | Dos baños al norte |
| 2 | 21–24 | 25–27 + descanso | Dos baños al norte |
| 3 | 31–34 | 35–38 | Dos baños al norte; sin descanso |
| 4 | 41–44 | 45–46 + apoyo técnico | Seis laboratorios; dos baños al norte |

La distribución por alas es una decisión funcional, no una afirmación sobre la posición real de las aulas. Al rotar un aula se rota todo su contenido: su puerta local sigue en **X=+4, Z=-4.1**, la pizarra sigue sobre **Z=+5**, y el mobiliario conserva el croquis.

El núcleo de escalera está al suroeste, con dos tramos de 6 m de desarrollo y 2.2 m de ancho por conexión. Las losas del núcleo **se dividen alrededor del hueco**, no atraviesan las rampas. Tras aplicar las correcciones, dos ascensores decorativos se integran en el frente este de la zona común, con un frente por planta, no diez ascensores independientes. Tienen botoneras centrales y oficinas laterales sólo en pisos 1–4, junto con las mamparas académicas. Al caminar hacia los baños (+Z), hombres quedan a la izquierda (-X) y mujeres a la derecha (+X).

El auditorio adicional está separado del volumen principal, al oeste, con posición y giro configurables; no cuenta como una de las 28 aulas. Está conectado por suelo exterior transitable. La plazuela se sitúa al este; el estacionamiento al suroeste y la cancha más al este. No se afirma que estas posiciones sean exactas.

**FICCT > Configurar dimensiones y generación** selecciona `Assets/FICCTGenerado/Configuracion.asset`. Puede cambiar dimensiones y regenerar. Rangos del diseño: aulas 8–11 × 10–13 m, pasillo 3–5 m, paredes 0.15–0.25 m, altura interior mínima 3.2 m, separación vertical mínima altura interior + 0.2 m y máxima 4.2 m, puertas 1.1–1.4 × 2.15–2.4 m. El auditorio debe permanecer en la zona oeste reservada con al menos 2 m de separación del edificio. Si aumenta dimensiones, revise la circulación y el exterior; los muebles conservan su escala universitaria y las coordenadas del croquis.

## Archivos añadidos

En `Assets/Editor/FICCT/`:

- `GeneradorFICCT.cs`: menús, respaldo, configuración, construcción y guardado.
- `GeneradorEdificio.cs`: niveles, losas, corredores, PB, galerías, ascensores, fachada y auditorio.
- `GeneradorAulas.cs`: arquitectura local, abertura real, ventanas y disposición interior.
- `GeneradorMobiliario.cs`: prefabs reutilizables de mesa, silla, computadora, banca, puerta, ventilador, panel LED y árbol.
- `GeneradorEscaleras.cs`: tramos, descansos, barandas y mallas persistentes de colisión inclinada.
- `GeneradorBanos.cs`, `GeneradorExteriores.cs`, `GeneradorMateriales.cs`, `GeneradorIluminacion.cs`.
- `GeneradorIntegracion.cs`: copia del jugador/HUD, remapeo de sus referencias, puntos y preparación de emergencia.
- `ValidadorFICCT.cs`: cantidades, numeración, ubicación de puertas/pizarras, grupos, referencias, aberturas y ausencia de Missing Scripts.
- `NavegacionFICCT.cs`: horneado persistente y comprobación independiente de caminos.
- `FICCTObjetos.cs`: funciones compartidas de geometría, instancias, señalización y barandas.

En `Assets/Scripts/FICCT/`:

- `FICCTConfiguracion.cs`: dimensiones y opciones editables.
- `FICCTElemento.cs`: metadatos y puntos visibles mediante gizmos al seleccionarlos; no genera arquitectura durante Play.

También: este documento y `Tools/Verificar-FICCT.ps1`, una verificación opcional de C# sin abrir Unity. Se ejecuta con `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Verificar-FICCT.ps1`; requiere un SDK local de .NET y los `.csproj`/DLL del proyecto ya disponibles. No instala dependencias y escribe su salida en la carpeta temporal de OpenCode.

Al ejecutar el menú se crean `Assets/FICCTGenerado/{Materiales,Texturas,Prefabs,Mallas}` y la configuración. Si hornea, se añade `Navegacion/NavMeshFICCT.asset`. Todo es editable y usa recursos compartidos URP. No se crea un objeto por baldosa/adoquín. Las luminarias son geometría emisiva; sólo se usan un sol con sombras y cinco luces de relleno sin sombras, además de balizas preparadas y apagadas. Los espejos son representaciones metálicas, no reflejos planos en tiempo real.

## Conservación del trabajo del docente

**Ningún archivo original del docente fue modificado.** Los generadores propios y sus metadatos sí se actualizaron para las correcciones posteriores. Se inspeccionaron `Assets/Scripts`, `Scenes`, `Prefabs`, `Materiales`, `Audio`, `_Recovery`, `Packages` y `ProjectSettings`. Se conservan `Escenario.unity`, `_Recovery/0.unity`, prefabs, materiales, audios y ajustes originales. No se cambiaron paquetes, Build Settings ni el pipeline.

Dependencias existentes utilizadas: **URP 17.4.0**, **Input System 1.19.0**, **AI Navigation 2.0.16**, **uGUI 2.0.0**, TextMesh Pro y Visual Scripting (esta última ya es importada por `PersonaEvacuando.cs`). No hay paquetes nuevos ni recursos externos descargados.

Se conservan sin editar los ocho scripts originales:

- `ControladorPrimeraPersona`: movimiento, carrera, mirada y teletransporte.
- `LimiteEscenario`: mismo comportamiento; sus Bounds se amplían sólo en la copia del jugador de la escena nueva.
- `SaludJugador`: referencias originales del HUD, partículas, sonido de quemadura y derrota, remapeadas a las copias de la nueva escena.
- `Fuego`, `HumoAmbiente`, `LucesAlarma`, `GestorEmergencia`: preparados con referencias, sin incendio automático durante el recorrido.
- `PersonaEvacuando`: se reutiliza el prefab original como plantilla **inactiva**, con `NavMeshAgent` y encuentro asignado. Sólo se debe activar sobre NavMesh ya horneado. La población y la orden colectiva `Evacuar()` quedan para la siguiente etapa.

En `Emergencia`, **`GestorEmergencia` está deshabilitado**; el foco de fuego y la plantilla de persona están inactivos. Al habilitar el gestor en una prueba deliberada, su comportamiento original espera cinco segundos y dispara los eventos preparados de fuego, humo, luces y sirena. No haga esa prueba antes de revisar el recorrido. La tecla R de derrota conserva el comportamiento del docente por índice de escena: para usarla en una compilación, agregue `FICCT236.unity` a la lista de escenas del Build Profile. No se alteró esa lista automáticamente.

Git estaba sin archivos de proyecto versionados (carpetas originales aparecían como untracked). No se hicieron commits, resets, limpiezas ni descartes. El respaldo inicial está en **`Respaldos/FICCT_Antes_20261211_122719/`**: `Originales.zip`, manifiesto `SHA256.csv` y `GitInicial.txt`. Está fuera de Assets para no importar duplicados.

## Pendientes explícitos

- Ejecutar la corrección localizada en el editor, comprobar su importación y corregir cualquier incidencia que reporte Unity. La generación inicial ya fue ejecutada por el usuario.
- Revisión visual, pruebas reales de puertas/escaleras/colisiones, rendimiento y ajuste fino en el equipo de destino.
- Hornear y revisar NavMesh; luego comprobar agentes reales con `PersonaEvacuando`, no sólo caminos calculados.
- Ajustar iluminación con pruebas reales; no se hornearon lightmaps ni se midieron FPS.
- Misiones, uso de extintor, población completa, interacción de puertas, resultados finales y flujo completo del simulacro quedan fuera de esta primera fase. La derrota original se conserva, no es una nueva pantalla de resultados.
# Distribución definitiva vigente

Use **FICCT > Reconstruir Facultad Completa Definitiva** después de **Assets > Refresh**. La distribución de 30 aulas y ocho laboratorios sustituye los croquis anteriores de este documento. Consulte [RECONSTRUCCION_DEFINITIVA_FICCT.md](RECONSTRUCCION_DEFINITIVA_FICCT.md) para alcance, respaldo, herramientas y pruebas pendientes. Los menús antiguos están bloqueados como heredados.
