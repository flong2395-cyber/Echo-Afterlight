# Enemy AI 2.0 — registro de pendientes y límites

Este registro conserva riesgos y resultados no resueltos; no autoriza cambios ni reabre fases. El cierre es condicionado y la regresión F7 es representativa, no exhaustiva.

| Asunto | Estado residual y límite |
|---|---|
| F4.8 híbrido | `SUSPENDED_PENDING_VALIDATION`; aislamiento, recuperación y reentrada no acreditados. El usuario acepta como limitación residual el bloqueo de apertura/compilación segura para integrar los candidatos. No se ejecutó ni recuperó en el cierre. |
| EA-01 | Decisión de diseño pendiente: Forest Archer usa `UnityEngine.Time` y no implementa el reloj local ni las interfaces de Time Pulse/Magnetic Pull aplicables a otros enemigos. La interacción real con habilidades temporales no quedó validada; no se modificó el reloj. |
| EA-02 y EA-04 | Consultas que devuelven arrays son riesgos potenciales de asignación; no hay impacto de rendimiento cuantificado. |
| EA-03, EA-07 y EA-08 | Permanecen límites de cobertura en eventos de animación Assassin, daño/suelo durante BackJump y configuraciones/cancelación de Archer. Los PASS acotados no cubren todos los casos. |
| EA-05 y EA-11 | Pooling y búsquedas globales son cuestiones de arquitectura/rendimiento no justificadas por una medición comparable. |
| EA-06 | Acoplamiento y responsabilidades concentradas: deuda técnica; las extracciones de F4 conservaron políticas específicas. |
| EA-09 y EA-13 | Saturación de buffers espaciales y de percepción reproducida en geometría sintética bajo condiciones concretas; incidencia y frecuencia en escenas reales no acreditadas. |
| EA-10 y EA-12 | Permanecen límites de cobertura de Animator/ráfaga Triple y combinaciones de capas, triggers y orden en línea de visión de Archer. |
| Tiempo y habilidades | Persisten NOT_RUN e INCONCLUSIVE históricos para escalas, ramas de ráfaga y habilidades integradas; la regresión representativa no los sustituye. |
| Blink | La seguridad del teletransporte observado se comprobó respecto a Echo en suelo abierto; no cubre geometrías con obstáculos. |
| Resultados históricos | Conservar el FAIL de cadencia a 5 unidades del piloto Archer F6.1 y los BLOCKED, INCONCLUSIVE y NOT_RUN originales con su evidencia. FT-02 observó comportamiento posterior en escenarios distintos, sin reescribirlos. |
| Rendimiento | `baselineValid=false`; no se atribuye mejora medida ni se afirma una comparación nativa válida. |
| Prologue | Su archivo de trabajo y dos instancias preexistentes se preservan; el hash estable durante las intervenciones no demuestra origen ni corrección visual de los cambios previos. |

Las pruebas de muerte de F7 usaron daño directo como estímulo; Archer se destruyó tras la muerte, mientras los otros enemigos comprobados reaparecieron. El manifiesto de experimentos identifica los respaldos individuales y la evidencia; ningún estado pendiente se transforma en PASS por aparecer aquí.
