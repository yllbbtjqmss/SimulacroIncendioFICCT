# Progreso del simulacro FICCT

## Punto de reanudación comprobado
- Respaldo completo: `Respaldos/Jugabilidad_Antes_20261212_045827/`.
- Commit base real: `9cb07be` (repositorio antes sin commits ni remoto).
- No existían scripts nuevos de jugabilidad ni archivos incompletos. Arquitectura y escena conservadas.
- Git no tenía identidad configurada; los commits del agente usan explícitamente `OpenCode <opencode@local.invalid>`, sin modificar identidad global.

## Tareas
- [x] Respaldo, auditoría y commit base.
- [x] Extensiones docentes escritas, compiladas con opciones reales (falta certificar partida).
- [x] Coordinador, fuego/humo/extintor/interacciones escritos; integración en copia creada.
- [x] 24 NPC, rescates y rutas escritos; posiciones iniciales con rutas comprobadas nativamente.
- [x] Shader Graph real generado/importado sin errores; HUD/resultados implementados (prueba visual pendiente).
- [x] Instalador y validador creados; segunda instalación sin duplicados y arquitectura sin cambios en copia.
- [ ] Compilación real y pruebas nativas/partida.
- [ ] Build Windows, prueba del ejecutable, ZIP.
- [ ] README, guion de video e informe/commits finales.

## Pruebas realizadas hasta este punto
- Consulta nativa inicial: Unity 6000.4.9f1, fuera de Play, escena única FICCT236, sin cambios pendientes.
- Compilación Runtime/Editor con `Tools/Verificar-FICCT.ps1`: sin errores, advertencias de APIs obsoletas.
- Primer ensayo nativo de instalación detectó `new NavMeshPath()` en inicializador de MonoBehaviour (24 excepciones). Corregido: creación en Awake. El primer informe NO cuenta como éxito limpio.
- Copia integrada generada en `Assets/FICCTJugabilidad/Build/FICCT236.unity`, sin modificar la escena original. Falta repetir ensayo tras la corrección y probar comportamiento real.

## Siguiente tarea
Implementar y ejecutar la prueba automatizada dentro del player/Play, repetir instalación nativa, construir Windows y corregir cualquier fallo. No ejecutar generadores ni sobrescribir la escena abierta.
