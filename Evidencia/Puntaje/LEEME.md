# Puntaje / Decanato: evidencia y limites

- `NucleoPuntaje.txt`: 2071 comprobaciones ejecutadas sobre el C# real, sin Unity.
- `CompilacionDesdeDisco.json`: dos ensamblados completos compilados con Roslyn/referencias Unity; exitCode 0. Fuentes nuevas agregadas explicitamente, no importacion nativa.
- El intento de acceso al Editor fue rechazado con `Connection revoked. Go to Unity Editor > Project Settings > AI > Unity MCP to change approval.` Transcripcion original: `Respaldos/Puntaje_EstadoInicial.json`.
- **No existen aun informes nativos de esta ampliacion.** `ValidacionEditor.txt` y `PlayPuntaje.json` solo se generaran si el usuario ejecuta los menus correspondientes en Unity; leer su resultado, no asumir exito.

Ver `PUNTAJE_DECANATO_FICCT.md`. El permiso denegado se respeto. No se aplicaron automaticamente componentes ni objetos a la escena, ni se inicio otro Editor, ni se genero EXE/ZIP.
