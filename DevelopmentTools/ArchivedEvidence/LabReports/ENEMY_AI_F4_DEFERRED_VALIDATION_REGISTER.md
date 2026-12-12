# F4 — registro propuesto de validación aplazada a F7

Pendiente de aprobación. F4.8 no superada. Ninguna fila constituye PASS por existir en este registro. Conservar evidencia original, resultado, versión/assembly, parámetros, fecha y limitaciones; no sumar repeticiones como cobertura independiente.

| Obligación F7 | Alcance mínimo | Estado |
|---|---|---|
| Regresión de prefabs | P01 Basic, P02 Melee, P03 Champes, P04 Plant, P05 BugCrawler, P06 Ranged, P07 Triple, P08 BurstTurret, P09–P11 Flying variantes, P12 Assassin, P13 Blink, P14 Archer. Contratos y N/A en ENEMY_AI_F4_FULL_REGRESSION_PLAN.md. | PENDING |
| Controladores | Basic, BasicMelee, BugCrawler, Ranged, BurstTurret, Flying, ForestAssassin, BlinkMelee, ForestArcher; no inferir variantes por controlador. | PENDING |
| Módulos | TargetMemory, Perception, SpatialQueries y EnemyLocalClock: pruebas unitarias y de integración aplicable, políticas y compatibilidad por consumidor. | PENDING |
| Aislamiento | Propiedad causal, escenas exclusivas, callbacks, activos/inactivos, objetos y componentes, DDOL, proyectiles y hitboxes; preservar objetos ajenos y detenerse ante ambigüedad. | PENDING |
| Restauración | Configuración completa de escenas, activa, identidades verificables, tiempos globales, hashes y estado tras éxito, fallo, excepción, timeout, interrupción y recarga. | PENDING |
| Tiempo | Escalas 1/0,5/0,25/0 e independencia; Ranged ataque/ráfaga bajo escala y activación integrada de habilidades siguen NOT_RUN; respetar mínimos propios de proyectil y salud. | PENDING |
| Espacial | Filtros, buffers y saturación; EA-09/EA-13, sin extrapolar orden o escenas reales de montajes sintéticos. | PENDING |
| Historia | Mantener BLOCKED BugCrawler, INCONCLUSIVE de recuperación/Assassin y demás originales; evaluar cada NOT_RUN obligatorio y registrar resultados nuevos por separado. | PENDING |
| Incidencias | EA-01 DESIGN_DECISION_REQUIRED; EA-02, 03, 05, 07, 08, 09, 10, 12 y 13 pendientes según informes; clasificar relevancia y decisión sin asumir corrección. | PENDING |

Aceptar F7 solo con cobertura aplicable y resultados revisados, ningún FAIL nuevo sin resolver, INCONCLUSIVE y NOT_RUN obligatorios evaluados, integridad protegida y limpieza/restauración independiente demostradas. Una excepción o cierre condicionado requiere decisión explícita y no reescribe la historia.


## F4.9 — cierre condicionado

F4_CONDITIONALLY_CLOSED. F4.0–F4.7 quedan cerradas dentro de su alcance acreditado; F4.8 continúa PENDING_FULL_REGRESSION y se traslada a F7. La infraestructura híbrida experimental permanece SUSPENDED_PENDING_VALIDATION en el commit local 553e31fda652c8b7c3dd249d2c89e8920e656d0d; su recuperación requiere las dependencias protegidas, control de acceso, integridad y validación de aislamiento. La excepción WHITESPACE_EXCEPTION_ACCEPTED_FOR_ARCHIVAL_PRESERVATION se limita al commit de archivo. El respaldo conserva 75/75 archivos con referencias históricas verificadas y un manifiesto histórico sin SHA256 externo retrospectivo; su referencia actual no acredita el pasado. Las incidencias EA y resultados INCONCLUSIVE/NOT_RUN permanecen abiertos; no se afirma cobertura funcional total. F5 puede autorizarse inicialmente como auditoría estática, sin iniciarse aquí; cualquier modificación futura de producción requiere validación dirigida. La regresión integral se realizará en F7.
