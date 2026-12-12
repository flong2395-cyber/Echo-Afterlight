# Enemy AI 2.0 — manifiesto experimental

Ninguno de los seis candidatos siguientes se integró en producción. Su conservación no constituye aprobación de rendimiento, validación exhaustiva ni autorización para activarlos.

| Candidato | Contenido preservado | Estado y rollback |
|---|---|---|
| Champes F6.2 | Comprobación opcional `requireVisibleTargetToStartAttack` en `BasicEnemyMeleeAI`, por defecto `false`; propuesta de activación solo en Champes. | Validado funcionalmente en escenarios FT-02; integración bloqueada. Original del controlador y prefab en `FT02/rollback`. |
| Forest Archer F6.1 | Piloto táctico y `ForestArcherTactics`, por defecto desactivado; propuesta de activación solo en su prefab. | Validado funcionalmente en escenarios FT-02; integración bloqueada. Original del controlador y prefab en `FT02/rollback`; retirar también la política nueva si se hubiera incorporado. EA-01 sigue abierto. |
| Attack Slots | Opción desactivada y `EnemyCombatCoordinator`; evidencia F6.4 de cola y liberación dentro de su montaje. | Experimental, sin integración. Original estable de `BasicEnemyMeleeAI` en `FT02/rollback`; el componente adicional no existe en producción y se retiraría por separado si se incorporase. |
| Forest Assassin F5 | Sustitución experimental de array temporal; patch, candidato y original independientes. | Experimental; sin integrar ni atribuir mejora medida. Rollback en `F5_FT_02_Experimental/original`. |
| Forest Archer F5 | Optimización experimental de consultas/buffers y patch incremental. | Experimental; no confundir con el piloto táctico F6.1. Original y patches individuales en `F5_FT_02_Experimental`; equivalencia y rendimiento no acreditados integralmente. |
| Blink Melee F5 | Sustitución experimental del array de candidatos; patch, candidato y original independientes. | Experimental; sin integrar ni atribuir mejora medida. Rollback en `F5_FT_02_Experimental/original`. |

## Respaldo verificable

Respaldo local independiente fuera de `Assets`: `E:/Development/Echo Afterlight - Profiling Results/ENEMY_AI_2_0_FINAL_BACKUP_20261212/`. Contiene 334 archivos: fuentes y metadatos experimentales, propuestas y rollback FT-02, respaldos de sustitución temporal FT-03, resultados funcionales, políticas, parches F5 y evidencias históricas conservadas. `SHA256_MANIFEST.txt` identifica cada copia; SHA-256 del manifiesto: `A6478AEC51DFFC9C645CA72ADA929360D40E69968AA6FA9B117560A7783CA74C`. Cada copia se comparó con su fuente al crearla. Es una copia local: no se afirma que esté publicada por el commit documental.

Las rutas de evidencia seleccionadas del respaldo son `LabEvidence/F7_FT02_RESULTS.txt`, `LabEvidence/F7_FT02_COOLDOWN_RESULTS.txt`, `LabEvidence/FT03_LAB_PARTIAL_RESULTS.txt`, `FT03_Complementary/RESULTS.txt` y `FT03_Complementary/BLINK_COOLDOWN.txt`. El fallo histórico F6.1 a 5 unidades se conserva en `LabEvidence/ENEMY_AI_F6_1_PLAYMODE_RESULTS.txt`. Los archivos originales y el laboratorio permanecen en sus ubicaciones; no se recuperó F4.8 ni se modificaron controladores, escenas o prefabs de producción en el cierre.
