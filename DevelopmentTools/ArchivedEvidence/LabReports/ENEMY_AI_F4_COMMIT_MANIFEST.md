# Enemy AI 2.0 — F4.0 Manifiesto de consolidación

**Actualización F4.0-B.2:** Animator clasificado **INCLUDE** dentro del alcance validado en Unity; procedencia histórica desconocida. Dictamen: **GO**, sujeto a autorización para crear el commit. Añadir individualmente al manifiesto `Evidencias/EnemyAI/F4AnimatorCompare.evidence.txt` y `Evidencias/EnemyAI/F4ArcherValidation.evidence.txt`. Para resultados y límites, véase `ENEMY_AI_F4_BASELINE_REPORT.md`. Las tres copias `.evidence.txt` allí enumeradas sustituyen a los `.log` ignorados.

Instantánea previa a los tres documentos F4, 2026-12-01: rama `main`, HEAD `01b995f60043751ce30f4598a84036311565d8b4` (`feat: add Forest Assassin and Archer, restore Unity 6.5 compilation`), igual a `origin/main` según referencias locales; no se ha consultado remoto. Índice vacío. `git diff` rastreado: 3 archivos, 323 inserciones y 38 eliminaciones; no incluye archivos sin seguimiento. Avisos de conversión LF→CRLF para los dos scripts modificados. Los tres documentos F4 son nuevas incorporaciones propuestas a este manifiesto.

## Diferencias rastreadas respecto a HEAD

| Archivo | Diferencia y tratamiento propuesto |
|---|---|
| `Assets/Scripts/Gameplay/ForestArcherAI.cs` | `IsDestinationFree`: centro de bounds relativo al cuerpo y exclusión del soporte bajo la caja. Cambio de producción preexistente que forma parte del árbol probado; revisión explícita para preservar la línea base, no atribuirlo a F4.0. |
| `Assets/Art/EnemyAnimations/Forest/ForestArcher/Animations/ForestArcher.controller` | Reordenación y regeneración de fileID de estados y máquina; nombres, clips y referencias internas se conservan en el diff observado. Es asset de producción preexistente; revisar dependencias y procedencia antes de incluirlo. No afirmar equivalencia completa sólo por YAML. |
| `Assets/Editor/ForestArcherPlayModeValidator.cs` | Diagnósticos, trazas, cancelación, limpieza y restauración ampliadas; conservar como parte de herramientas de la línea base. |

## Nuevos sin seguimiento: incluir tras revisión

- Informes: `AUDITORIA_ENEMY_AI.md`, `VALIDACION_ENEMY_AI.md`, `ESTABILIZACION_ENEMY_AI.md`, `ENEMY_AI_F4_ARCHITECTURE.md`, `ENEMY_AI_F4_MIGRATION_PLAN.md` y este manifiesto.
- Infraestructura en `Assets/Editor/`: `EnemyAIValidationCoordinator.cs`, `EnemyAIInfrastructureSelfTest.cs`, `EnemyAICompilationRequest.cs`, `EnemyAICloseoutValidator.cs`, `EnemyAIPhase3Coverage.cs` y el `.meta` correspondiente a cada archivo.
- Validadores especializados en `Assets/Editor/`: `ChampesPlayModeValidator.cs`, `PlantPlayModeValidator.cs`, `ForestAssassinPlayModeValidator.cs`, `ForestArcherBackJumpRegression.cs` y sus respectivos `.meta`. El validador de Archer ya figura entre los modificados rastreados.
- Evidencia persistente sin seguimiento: `Evidencias/EnemyAI/EnemyAIValidationCoordinator.analysis.md` y `Evidencias/EnemyAI/EnemyAICloseout.analysis.md`.
- Evidencia persistente **ignorada**, necesaria para sostener el detalle de las ejecuciones documentadas: `Evidencias/EnemyAI/EnemyAIValidationCoordinator.log`, `Evidencias/EnemyAI/EnemyAICloseout.log` y `Evidencias/EnemyAI/EnemyAIPhase3Coverage.log`. La regla `.gitignore:24` excluye `*.log`; una futura consolidación debe incluirlos explícitamente con `git add -f` o acordar una representación persistente equivalente, comprobando contenido y correspondencia. No se ha añadido nada al índice.

## Excluir de una futura consolidación

Salidas regenerables bajo `Logs/`, informes parciales `*.partial`/`*.partial.log`, archivos de solicitud y estado de ejecución transitorios, `Library/`, `Temp/`, cachés y proyectos de verificación temporales. No excluir las tres evidencias persistentes identificadas arriba por su extensión. No se ha eliminado ningún archivo.

No se identifican cambios ajenos a Enemy AI 2.0 en la salida de Git no ignorada; esto es clasificación por rutas y contenido revisado, no prueba de autoría. Los archivos ignorados no se han inventariado exhaustivamente y pueden contener trabajo ajeno; no incorporarlos masivamente. No hay prefabs ni escenas modificados en el estado observado. Antes de consolidar, revisar diff completo, GUID `.meta`, evidencia y procedencia del Animator y del cambio de producción; preparar un índice explícito y verificar `git diff --cached`. No se ha realizado commit ni push.

## Vigencia F4.0-D.1

Este manifiesto describe el commit anterior `9cb6c775c1f2f2e8154ee177dbff2258f533b06b`; sus inventarios, bloqueos y dictámenes son históricos. El manifiesto individual para el segundo punto de recuperación y sus exclusiones está en `ENEMY_AI_F4_READINESS_REPORT.md`. Las evidencias `.evidence.txt` ya versionadas sustituyen las copias `.log` ignoradas; no se propone `git add -f`.
