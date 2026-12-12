# F4 — propuesta de cierre condicionado

**GO_F4_CONDITIONAL_CLOSEOUT_READY_FOR_REVIEW**: propuesta documental pendiente de aprobación; no es cierre aprobado. F4.8 permanece PENDING_FULL_REGRESSION y no se declara superada. Se propone trasladar su obligación a F7, sujeto a decisión explícita. Los resultados históricos FAIL, BLOCKED, INCONCLUSIVE y NOT_RUN permanecen inalterados.

| Fase | Estado y límites |
|---|---|
| F4.0 | Preparación y caracterización documentadas; referencias 9cb6c775 y f9c159fe. Conserva incertidumbres y exclusiones. |
| F4.1 | TargetMemory extraído e integrado en Basic/Ranged; regresión dirigida limitada al informe correspondiente. |
| F4.2 | Perception integrado con pruebas dirigidas Basic y variantes Ranged; sin inferir cobertura integral. |
| F4.3 | SpatialQueries integrado en Blink y Assassin; EA-09/13 y saturación pendientes. |
| F4.4 | EnemyLocalClock KEEP_AS_IS; cierre condicionado previo sin convertir incertidumbre causal Assassin en PASS. |
| F4.5 | Locomotion NO_EXTRACTION aprobada; conservar políticas específicas. |
| F4.6 | Combat NO_EXTRACTION aprobada; componentes especializados conservados. |
| F4.7 | States & Capabilities NO_EXTRACTION aprobada; EA-01 requiere decisión independiente. |
| F4.8 | Regresión integral pendiente; barrera general cerrada. |

Fuentes y alcance de cada resultado: informes ENEMY_AI_F4_BASELINE_REPORT, TARGET_MEMORY_REPORT, PERCEPTION_REPORT, SPATIAL_QUERIES_REPORT, LOCAL_CLOCK_REPORT, LOCOMOTION_REPORT, COMBAT_REPORT, STATES_CAPABILITIES_REPORT y REGRESSION_INFRASTRUCTURE_REPORT. Las evidencias y sus limitaciones prevalecen sobre este resumen.

## Coordinador híbrido: SUSPENDED_PENDING_VALIDATION

Implementa preflight y hashes protegidos, registro de propiedad, inventario independiente, limpieza selectiva conservadora, transición Play Mode, checkpoint con datos escalares y diagnóstico de frontera. Pasaron pruebas sintéticas acotadas de aislamiento, interrupción y consumidores 21–24; el 25 conserva timeout INCONCLUSIVE y resultado tardío separado. Las pruebas sintéticas no acreditan enemigos reales. El intento real BugCrawler pasó locomoción inicial y quedó BLOCKED por objeto ambiguo o protegido sin identificación; continuación y auditoría final NOT_RUN. Especializados y pruebas reales de reentrada siguen pendientes.

El registro de referencias se pierde con Domain Reload; SessionState contiene metadatos/checkpoint, no reconstruye propiedad. Checkpoint histórico no se ha invalidado; su estado efectivo actual no está acreditado. Recuperación automática y continuidad funcional no demostradas, reentrada sin revisión prohibida. Preservar instrumentación existente y todas las evidencias. La nueva sesión anterior quedó BLOCKED; no se presupone estado actual del Editor.

Alternativas revisadas: validadores individuales cubren parcialmente y requieren aislamiento; recuperación selectiva de escenarios históricos evita reescribir cobertura pero exige mantener protección y resolver limpieza y continuidad. Ninguna acredita regresión integral. Los detalles y evidencias permanecen en ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md.

## F5: elegibilidad propuesta, no iniciada

Tras aprobación, podrían iniciarse auditorías estáticas de rendimiento, asignaciones, consultas físicas, complejidad por frame, frecuencia, instanciación/destrucción de proyectiles, búsquedas globales y diseño de profiling; son observaciones, no optimizaciones autorizadas. Cualquier cambio de producción requiere hipótesis, medición reproducible y validaciones dirigidas específicas de comportamiento y seguridad antes de aprobarse. La deuda integral de F7 no desaparece. Ver ENEMY_AI_F4_DEFERRED_VALIDATION_REGISTER.md.

## F4.8-A.6.1 — archivo no operativo

Estado **SUSPENDED_PENDING_VALIDATION**. Se acepta exclusivamente preservar el código en la rama local `archive/enemy-ai-f4-8-hybrid`, sin autorizar ejecución ni eliminar protecciones. `CheckProtectedFiles` requiere 16 dependencias protegidas: los 15 archivos enumerados a continuación están ausentes del worktree de archivo; Prologue existe en la versión de HEAD pero su hash difiere de la referencia protegida `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`.

Respaldo privado relativo al proyecto: `Logs/F48A6PreservationBackup`; se verificaron 76 archivos frente a hashes previos. Su ubicación es local, no permanente ni garantía de publicación. Para F7: conservar el respaldo y originales, cotejar hashes, establecer acceso controlado a las 16 dependencias sin incluirlas en el commit, auditar entorno y aislamiento, resolver checkpoints sin fabricar propiedad y validar antes de ejecutar. La barrera general permanece cerrada.

- `Evidencias/EnemyAI/F45ContactCalibration2.validator.cs.txt`
- `Evidencias/EnemyAI/F45ContactInitial.validator.cs.txt`
- `Evidencias/EnemyAI/F45B11Slope.evidence.txt`
- `Evidencias/EnemyAI/F44B21Initial.evidence.txt`
- `Evidencias/EnemyAI/F44B21Retest.evidence.txt`
- `Evidencias/EnemyAI/F44B3Initial.evidence.txt`
- `Evidencias/EnemyAI/F44B3Retest.evidence.txt`
- `Evidencias/EnemyAI/F44B3ZeroClock.evidence.txt`
- `Evidencias/EnemyAI/F44B41Events.evidence.txt`
- `Evidencias/EnemyAI/F44B41Fallback.evidence.txt`
- `Evidencias/EnemyAI/F44B41Initial.evidence.txt`
- `Evidencias/EnemyAI/F44B42Causal.evidence.txt`
- `Evidencias/EnemyAI/F44B4Initial.evidence.txt`
- `Evidencias/EnemyAI/F44B4Retest.evidence.txt`
- `Evidencias/EnemyAI/F45B1Initial.evidence.txt`


## F4.8-A.6.2 — preservación exacta bloqueada

Los 12 blobs normalizados se reemplazaron en el índice aislado con `git hash-object -w --no-filters` y `git update-index --cacheinfo` modo 100644; 46/46 SHA256 coinciden con el manifiesto. El commit no se realizó: `git diff --cached --check` devolvió 2 e identificó problemas fuera de las evidencias portables autorizadas, incluido código fuente. La salida completa sin modificar está en `Logs/F48A62WhitespaceCheck.log`, SHA256 `52B736A557CA95F7B00E1FA4662C757E1029C52BB4FC660CA0BD56F1FD87D617`; no se presenta la comprobación como satisfactoria. WHITESPACE_EXCEPTION_ACCEPTED_FOR_HISTORICAL_EVIDENCE cubre únicamente whitespace de evidencias portables, no las demás advertencias. Rama no operativa SUSPENDED_PENDING_VALIDATION, índice de archivo con 46 entradas. Se detiene para revisión.

- `Assets/Editor/EnemyAIValidationCoordinator.cs`: 2437 trailing whitespace
- `Evidencias/EnemyAI/F48A1365OperationalRecovery.evidence.txt`: 1 trailing whitespace
- `Evidencias/EnemyAI/F48A137FreshSession.evidence.txt`: 1 trailing whitespace
- `Evidencias/EnemyAI/F48CleanupFinalIndependent.evidence.txt`: 6 trailing whitespace
- `Evidencias/EnemyAI/F48CleanupInitialFailure.portable.evidence.txt`: 10 trailing whitespace
- `Evidencias/EnemyAI/F48CleanupInitialIndependent.evidence.txt`: 6 trailing whitespace
- `Evidencias/EnemyAI/F48CleanupInterruptionIndependent.evidence.txt`: 3 trailing whitespace
- `Evidencias/EnemyAI/F48CleanupInterruptionRetryPartial.evidence.txt`: 2 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-001746-2023.evidence.txt`: 2 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-002150-8342.evidence.txt`: 12 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-002535-0434.portable.evidence.txt`: 4 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-002820-8974.portable.evidence.txt`: 3 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-003943-9707.portable.evidence.txt`: 3 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-004201-3416.evidence.txt`: 2 trailing whitespace
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-171003-9299.portable.evidence.txt`: 4 trailing whitespace
- `Evidencias/EnemyAI/F48PlayModeFinalIndependent.evidence.txt`: 6 trailing whitespace
- `Evidencias/EnemyAI/F48PlayModeInterruptInitialPartial.evidence.txt`: 2 trailing whitespace

### Doce archivos normalizados y repuestos

- `Assets/Editor/EnemyAIValidationCoordinator.cs`
- `Evidencias/EnemyAI/F48A1365OperationalRecovery.evidence.txt`
- `Evidencias/EnemyAI/F48A137FreshSession.evidence.txt`
- `Evidencias/EnemyAI/F48CleanupFinalIndependent.evidence.txt`
- `Evidencias/EnemyAI/F48CleanupInitialIndependent.evidence.txt`
- `Evidencias/EnemyAI/F48CleanupInterruptionIndependent.evidence.txt`
- `Evidencias/EnemyAI/F48PlayModeFinalIndependent.evidence.txt`
- `Evidencias/EnemyAI/F48CleanupInitialFailure.portable.evidence.txt`
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-002535-0434.portable.evidence.txt`
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-002820-8974.portable.evidence.txt`
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-003943-9707.portable.evidence.txt`
- `Evidencias/EnemyAI/F48CoordinatorSynthetic-20261204-171003-9299.portable.evidence.txt`


## F4.8-A.6.3 — archivo local preservado

**GO_F4_ARCHIVE_LOCALLY_PRESERVED_WITH_ACCEPTED_LIMITATIONS**. Commit local `553e31fda652c8b7c3dd249d2c89e8920e656d0d`, padre `35c42b67ccf52539c048f564c0df768c7db77b21`, rama `archive/enemy-ai-f4-8-hybrid`: 46 archivos y 46/46 blobs SHA256 coincidentes. **WHITESPACE_EXCEPTION_ACCEPTED_FOR_ARCHIVAL_PRESERVATION**: `git diff --cached --check` devolvió 2, sin PASS; salida real `Logs/F48A62WhitespaceCheck.log`, SHA256 `52B736A557CA95F7B00E1FA4662C757E1029C52BB4FC660CA0BD56F1FD87D617`. Las 2504 incidencias de formato corresponden a archivos archivados y respaldados; no se alteraron sus bytes. Índice de archivo vacío; Git muestra modificación aparente de `Assets/Editor/EnemyAIValidationCoordinator.cs` por normalización de finales de línea aunque sus bytes de disco y commit son idénticos. Rama SUSPENDED_PENDING_VALIDATION, no operativa por 16 dependencias protegidas y sin autorizar ejecución. F4.8 sigue pendiente. Sin push.


## F4.8-A.7.2 — separación experimental

GO_F4_EXPERIMENTAL_CHANGES_SAFELY_SEPARATED_WITH_ACCEPTED_LIMITATIONS. Se restauró individualmente 1 archivo rastreado y se trasladaron 45 archivos sin seguimiento, verificados por SHA256, a la ubicación privada fuera del proyecto indicada en el manifiesto. Se preservaron 21 exclusiones, los tres logs, el archivo y el respaldo histórico. BACKUP_DOCUMENT_VERSION_DIFFERENCE_ACCEPTED; BACKUP_MANIFEST_HISTORICAL_TRACEABILITY_LIMITATION_ACCEPTED: 75/75 archivos con referencias históricas verificados; el manifiesto histórico se registró externamente desde esta fecha, sin atribuirle verificación retrospectiva. La rama sigue SUSPENDED_PENDING_VALIDATION y conserva WHITESPACE_EXCEPTION_ACCEPTED_FOR_ARCHIVAL_PRESERVATION, limitaciones de finales de línea y dependencias protegidas. F4.8 sigue pendiente.


## F4.9 — cierre condicionado

F4_CONDITIONALLY_CLOSED. F4.0–F4.7 quedan cerradas dentro de su alcance acreditado; F4.8 continúa PENDING_FULL_REGRESSION y se traslada a F7. La infraestructura híbrida experimental permanece SUSPENDED_PENDING_VALIDATION en el commit local 553e31fda652c8b7c3dd249d2c89e8920e656d0d; su recuperación requiere las dependencias protegidas, control de acceso, integridad y validación de aislamiento. La excepción WHITESPACE_EXCEPTION_ACCEPTED_FOR_ARCHIVAL_PRESERVATION se limita al commit de archivo. El respaldo conserva 75/75 archivos con referencias históricas verificadas y un manifiesto histórico sin SHA256 externo retrospectivo; su referencia actual no acredita el pasado. Las incidencias EA y resultados INCONCLUSIVE/NOT_RUN permanecen abiertos; no se afirma cobertura funcional total. F5 puede autorizarse inicialmente como auditoría estática, sin iniciarse aquí; cualquier modificación futura de producción requiere validación dirigida. La regresión integral se realizará en F7.
