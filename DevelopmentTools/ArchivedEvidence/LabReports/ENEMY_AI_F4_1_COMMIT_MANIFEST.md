# F4.1-D — Manifiesto de consolidación

Estado propuesto: **GO_F4_1_TARGET_MEMORY_READY_TO_COMMIT**, sin preparar índice ni crear commit. Base `f9c159fe2e217f17d0724fd3355a18ff126e93da`. Mensaje: `refactor: extract shared enemy target memory`.

## INCLUDE

Rutas explícitas; todas pertenecen a la extracción, sus validadores o evidencias:

- `Assets/Editor/BasicMemoryIntegrationValidation.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/BasicMemoryIntegrationValidation.cs.meta` — identidad Unity del script correspondiente.
- `Assets/Editor/EnemyAIPerceptionCharacterization.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/EnemyAIPerceptionClosure.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/EnemyAITargetMemoryCharacterization.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/EnemyAITargetMemoryClosure.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/EnemyAITargetMemoryDynamic.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/EnemyAIValidationCoordinator.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/RangedMemoryIsolationValidation.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/RangedMemoryIsolationValidation.cs.meta` — identidad Unity del script correspondiente.
- `Assets/Editor/TargetMemoryModuleValidation.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/TargetMemoryModuleValidation.cs.meta` — identidad Unity del script correspondiente.
- `Assets/Editor/TripleRespawnValidation.cs` — prueba dirigida o adaptación de acceso por reflexión.
- `Assets/Editor/TripleRespawnValidation.cs.meta` — identidad Unity del script correspondiente.
- `Assets/Scripts/Gameplay/BasicEnemyAI.cs` — integración de memoria en controlador autorizado.
- `Assets/Scripts/Gameplay/RangedEnemyAI.cs` — integración de memoria en controlador autorizado.
- `Assets/Scripts/Gameplay/TargetMemory.cs` — módulo común por instancia.
- `Assets/Scripts/Gameplay/TargetMemory.cs.meta` — identidad Unity del script correspondiente.
- `ENEMY_AI_F4_1_COMMIT_MANIFEST.md` — manifiesto individual.
- `ENEMY_AI_F4_MIGRATION_PLAN.md` — actualización de puertas y límites.
- `ENEMY_AI_F4_TARGET_MEMORY_REPORT.md` — contrato, comparación y resultados.
- `Evidencias/EnemyAI/F41BasicCombat.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41BasicMemoryClosure.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41BasicMemoryDynamic.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41BasicMemoryLifecycle.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41BasicMemoryLifecycleDamage.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41BasicMemoryUnit.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41JointMemoryClosure.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41JointMemoryDynamic.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41JointMemoryUnit.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41JointRegression.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41RangedCombat.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41RangedIsolation.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41RangedMemoryClosure.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41RangedMemoryDynamic.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41RangedMemoryUnit.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41TargetMemory.evidence.txt` — resultado persistente de la fase indicada.
- `Evidencias/EnemyAI/F41TripleRespawn.evidence.txt` — resultado persistente de la fase indicada.

## SHA-256 de evidencias F4.1

- `Evidencias/EnemyAI/F41BasicCombat.evidence.txt` — `178FE579D473362FE7E9518A66D94EA2B5325E55AF841DE5BE15DE5E5EDBE25D`.
- `Evidencias/EnemyAI/F41BasicMemoryClosure.evidence.txt` — `93EF7E10A34108BE6025AACE0119D92FCD68C9EA7E2F70C7259AEAE1184B529E`.
- `Evidencias/EnemyAI/F41BasicMemoryDynamic.evidence.txt` — `8E12A774D137F59651017FBF3DAC896A5D74E2654AF27201EB5E43E3ACDA73B9`.
- `Evidencias/EnemyAI/F41BasicMemoryLifecycle.evidence.txt` — `CB10F554BD4A2E47B4B76330A705BFC4FAC4A04309F20D76CF3168B415CBE6B7`.
- `Evidencias/EnemyAI/F41BasicMemoryLifecycleDamage.evidence.txt` — `343099F9712243F93FA80B271D01EDEB6ACB0A0F5A1DCBFEE787EF89017EE936`.
- `Evidencias/EnemyAI/F41BasicMemoryUnit.evidence.txt` — `9223415626036086F949BFDEFAF9D42306A80F414CF16BB9C67AF78B91CD5CC2`.
- `Evidencias/EnemyAI/F41JointMemoryClosure.evidence.txt` — `A17E75D461C7AF477DB08D9B853E968194107AA75CD13CCA8B430A2BF3651C8D`.
- `Evidencias/EnemyAI/F41JointMemoryDynamic.evidence.txt` — `534187DA6BDF5C103C156302F985B615D0926402854BD7B93D940A42BC08DF9B`.
- `Evidencias/EnemyAI/F41JointMemoryUnit.evidence.txt` — `DF6E15F0238A657DAAAE2B283A05A9E846BF323653596B89BCEE6D6085F49CD4`.
- `Evidencias/EnemyAI/F41JointRegression.evidence.txt` — `BAF544CE65ED6864700B1A675A35352AA49868F2CA6D423998EBB35A9A7AD8A9`.
- `Evidencias/EnemyAI/F41RangedCombat.evidence.txt` — `4B8A8AFA90D8768F01C13D4697EC92FDC2AAE1C0291754D6AFE5185AB8549D1D`.
- `Evidencias/EnemyAI/F41RangedIsolation.evidence.txt` — `3292AB1DA412CE0C35CAE6082E8A3FC429F62DE7ABA8BE00A1102D79DDB67372`.
- `Evidencias/EnemyAI/F41RangedMemoryClosure.evidence.txt` — `2ADA6DCAB17242BCED4FB08C47501BBCBAF62450B3CAA0E3D6DE7DF758565E1B`.
- `Evidencias/EnemyAI/F41RangedMemoryDynamic.evidence.txt` — `F57D6D443FDBB67A452F47D60B506551CE773AA5FFBF37A9D2B408D7C6FDBEB5`.
- `Evidencias/EnemyAI/F41RangedMemoryUnit.evidence.txt` — `9576661ECEEAE01748B2057D607EF165C8ADA731BCCB201D2C797B34450B5811`.
- `Evidencias/EnemyAI/F41TargetMemory.evidence.txt` — `9576661ECEEAE01748B2057D607EF165C8ADA731BCCB201D2C797B34450B5811`.
- `Evidencias/EnemyAI/F41TripleRespawn.evidence.txt` — `05994B74E280C7AEAD1FC9EA3F5B9F3364E314271196AAA38713A1D6E6064064`.

## EXCLUDE

- `Logs/`, incluidos registros originales, archivos `.partial` y solicitudes `.request`: temporales o copias locales; las evidencias persistentes listadas son las versionables.
- `Library/`, `Temp/`, `UserSettings/`, `RecoveryBackups/`, `.codex-forest-archer-verify/`, proyectos IDE generados y demás ignorados: cachés, estado local o artefactos generados.
- Originales `Evidencias/EnemyAI/EnemyAICloseout.log`, `EnemyAIPhase3Coverage.log`, `EnemyAIValidationCoordinator.log`: ignorados; las copias históricas ya están versionadas.

## REVIEW

Ningún candidato pendiente identificado; revisar cualquier cambio nuevo antes de preparar el índice. EA-01 y eventuales correcciones EA-09/EA-13 son independientes.

## Verificaciones

Diff de producción revisado: solamente TargetMemory nuevo y delegaciones en Basic/Ranged; sin otros controladores, EnemyLocalClock, prefabs, Animator, escenas o configuración funcional modificados. Los scripts nuevos disponen de sus `.meta`. Escaneo heurístico de secretos y rutas personales en candidatos: sin coincidencias; no garantiza ausencia absoluta. `git diff --check` sin errores, con avisos de conversión de fin de línea. Índice vacío; no se hizo commit ni push.
