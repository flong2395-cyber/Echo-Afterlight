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
