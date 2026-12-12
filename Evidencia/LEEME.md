# Evidencia real

- `BuildWindows.txt`: resultado del tercer BuildPipeline Windows completo, antes del reinicio.
- `InstalacionYReferencias.txt`: cuarto ensayo nativo de instalación/referencias/rutas por etapas, completado antes de la interrupción del build.
- `Estado_0.png`, `Estado_1.png`, `Estado_2.png`: muestras GPU del Shader Graph real en escena aislada de Editor, después de inicializar el renderer. No son un video ni una partida manual.
- `Partida_20261212_070503.json`: informe íntegro del player actualizado: 44/44 comprobaciones, sin errores. El archivo `.ejecucion.json` registra exitCode 0 y SHA256 del EXE/runtime.
- `ACTUALIZACION_MONO.json`: procedencia del hotfix Mono, hashes de fuentes/base/runtime y referencia al informe aprobado. No confundirlo con un cuarto BuildPipeline completo.
- `Jugabilidad_AuditoriaFinal.json`: escenas/generadores/límites intactos, 279 GUID únicos/válidos y ninguna referencia NUEVA sin resolver. Las referencias preexistentes no localizadas se listan sin ocultarlas.
- `Partida_20261212_071037.json` y `.ejecucion.json`: segunda aprobación 44/44 desde el EXE extraído del ZIP, en ventana normal sin batchmode; mismos hashes y exitCode 0.
- `ZIP_Verificacion.json`: nombre/tamaño/SHA256 del paquete, CRC correcto, 341 archivos comprobados después de ejecutar la copia extraída. Esta evidencia posterior se versiona en el repositorio; el ZIP anterior no se modifica.

Las transcripciones extensas, logs y respaldos se conservan localmente en `Respaldos/` y `Builds/Pruebas/`, excluidos de Git.
