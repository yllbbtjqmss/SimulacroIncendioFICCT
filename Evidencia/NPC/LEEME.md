# Evidencia de la mejora visual NPC

- `Aplicacion.txt`: aplicacion localizada nativa, arquitectura identica al estado abierto y componentes de navegacion, logica y colliders identicos antes/despues.
- `PruebasModelos.txt`: 1562 comprobaciones geometricas en Unity 6000.4.9f1; clones temporales, alturas/calzado/poses/materiales/idempotencia; cero errores.
- `VistaModelos.png`: render URP nativo de seis modelos copiados de la escena (no imagen generada externamente).
- `PlayAnimacion.txt`: ultimo ensayo de animacion en Play real; leer su campo `correcto` para conocer el resultado, no dar por aprobadas pruebas fallidas.
- Resultado final aprobado: `correcto=True`, 24 caminando, 18 corriendo, 24 con brazos sincronizados, heridos agachados y levantados tras ayudar, cero errores.
- `PlayAnimacion_Intento1.txt` y `PlayAnimacion_Intento2.txt`: fallos conservados del arnes (foco/temporizador y alarma previa a incendio, respectivamente). Se corrigio el arnes, no se debilitaron las verificaciones.

Compilacion separada Runtime/Editor ejecutada con `Tools/Verificar-FICCT.ps1`: sin errores ni advertencias C#. Los scripts tambien fueron importados/cargados por el Editor abierto. Transcripciones IPC y respaldo del estado abierto en `Respaldos/NPC_*`.

El ensayo visual corto no certifica una partida completa ni reemplaza la evidencia historica de 44 pruebas. Los sistemas de jugabilidad y su suite no se modificaron. No se creo nuevo EXE/ZIP.
