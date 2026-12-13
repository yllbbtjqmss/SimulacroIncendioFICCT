# Correccion visual localizada del Decanato

Aplicada al archivo guardado `Assets/Scenes/FICCT236.unity`. No se controlo ni se forzo la recarga del Editor: Unity MCP sigue respondiendo `Connection revoked`.

## Cambios
- Eliminado COMPLETAMENTE `FICCT236/JugabilidadFICCT/DecanatoPB_FICCT/PlacaEscritorio`, incluido GameObject, RectTransform, TMP y MeshRenderer. Su texto era `OFICINA DEL DECANO` + `FICCT`.
- Reutilizado `RotuloPuertaDecanato` como texto blanco pequeno con una sola palabra: **DECANATO**. Agregado un hijo `PlacaAzulDecanato` de **0,85 x 0,20 x 0,012 m**, utilizando `Assets/FICCTGenerado/Materiales/Azul.mat` sin modificar ese material.
- Ubicacion: sobre el marco de `FICCT236/Edificio/PlantaBaja/SalaDocentes/Acceso_Este`, mirando hacia el pasillo. Centro del texto en coordenadas locales de esa puerta: **(0, 2,46, -0,111) m**; coordenadas de escena aproximadas **(-2,889, 2,46, 6,293832)**. La placa permanece en la jerarquia aditiva de Decanato, no modifica la puerta.
- Ningun collider agregado, eliminado o editado. Sin movimientos de muebles/puerta/oficina ni cambios en datos de puntuacion, NPC, NavMesh, misiones o HUD.

## Archivos
- Modificados: `Assets/Scenes/FICCT236.unity`, `Assets/Editor/FICCT/InstaladorDecanatoFICCT.cs` (solo sustituye la creacion de los dos textos por la placa discreta), `PROGRESO_JUGABILIDAD_FICCT.md`.
- Nuevo: `Assets/Editor/FICCT/RotuloDecanatoFICCT.cs` y su `.meta`. Comparte el mismo diseno con instalaciones futuras y ofrece un menu exclusivamente visual, con respaldo del estado abierto y Undo; no reinstala nada.
- Nuevo: `Tools/Verificar-RotuloDecanato.py`; documentacion y evidencia en este archivo y `Evidencia/RotuloDecanato/`.
- La comprobacion C# utiliza la herramienta existente `Tools/Compilar-PuntajeFICCT.py`, que actualiza su informe general en `Evidencia/Puntaje/CompilacionDesdeDisco.json`; no cambia codigo ni configuracion de puntajes.

## Verificaciones realmente ejecutadas
- Comparacion del YAML antes/despues: **38.493 documentos existentes identicos**. Solo se eliminan los cuatro documentos del texto interior, se ajustan tres documentos de senalizacion/jerarquia y se agregan cuatro documentos exclusivamente visuales para el fondo azul. Sin referencias locales NUEVAS sin resolver; un unico texto DECANATO. Informe: `Evidencia/RotuloDecanato/ValidacionEscena.json`.
- Compilacion completa Runtime y Editor por separado desde disco con Roslyn/referencias Unity: **exitCode 0**, sin diagnosticos. No equivale a importacion ni renderizado ejecutados en el Editor.
- Respaldo previo: `Respaldos/RotuloDecanato_20261212_095454_797/AntesRotulo.unity`; se conserva tambien el instalador anterior.
- Pendiente: inspeccion visual/importacion nativa en el Editor, cuyo permiso de automatizacion fue denegado. No se afirma prueba Play ni captura inexistentes.

## Revisar en Unity
1. Fuera de Play, usar **Assets > Refresh** y esperar compilacion.
2. Si no hay cambios propios sin guardar, volver a abrir `Assets/Scenes/FICCT236.unity` para ver la version corregida en disco.
3. Si hay cambios propios SIN guardar, **no descartarlos ni recargar por la fuerza**: ejecutar **FICCT > Corregir solo rotulo del Decanato** en la escena abierta y luego Ctrl+S. El menu respalda antes ese estado abierto, conserva el resto y admite Undo.
4. En Hierarchy, buscar `RotuloPuertaDecanato`, seleccionarlo y pulsar F en Scene View; revisar el frente de la puerta de SalaDocentes. Buscar `PlacaEscritorio` no debe devolver objetos.
5. Play para revisar el acceso normalmente. No ejecutar instalacion completa, reconstrucciones, bake NavMesh ni herramientas de puntaje para esta correccion.
