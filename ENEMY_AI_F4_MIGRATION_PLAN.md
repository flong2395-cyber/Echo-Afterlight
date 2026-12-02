# Enemy AI 2.0 — F4.0 Plan de migración

**Actualización F4.0-C.3.1:** `GO_SPATIAL_QUERIES_CHARACTERIZED` limitado a envoltorios de llamadas con buffers y políticas conservados, conforme a `ENEMY_AI_F4_CHARACTERIZATION.md`. EA-09 se reprodujo en montajes sintéticos; EA-09 y EA-13 permanecen P2 provisionales, con correcciones independientes. El GO caracteriza la frontera y no autoriza comenzar F4.1, F4.3 ni modificar producción.

**Actualización F4.0-C.3:** Spatial Queries queda `PARTIAL_SPATIAL_QUERIES_CHARACTERIZED`; EA-13 se reproduce con prefabs alineados artificialmente y mantiene P2 provisional, sin demostrar incidencia en escenas reales. Antes de F4.3 completar los casos pendientes de geometría y EA-09 y aplicar los criterios de `ENEMY_AI_F4_CHARACTERIZATION.md`. Cualquier corrección de EA-13 va en intervención separada; no se autoriza iniciar una extracción.

**Actualización F4.0-C.2.2:** Perception cuenta con `GO_PERCEPTION_CHARACTERIZED` limitado a las primitivas y condiciones de `ENEMY_AI_F4_CHARACTERIZATION.md`; no autoriza ejecutar F4.1 ni F4.2. El NO-GO siguiente es el dictamen histórico de F4.0, anterior al commit de línea base y a las caracterizaciones. EA-13 P2 se investigará en F4.0-C.3; cualquier corrección se tramitará por separado. F4.2 debe preservar el comportamiento actual, incluida saturación, y superar las regresiones específicas de la caracterización.

## Dictamen: NO-GO para iniciar F4.1 de extracción

La línea base observada existe, pero todavía depende de cambios sin consolidar, incluidos dos archivos de producción y evidencias `.log` ignoradas. Además faltan caracterizaciones dirigidas para contratos que se extraerían. GO condicionado a: revisar y preservar el conjunto exacto del manifiesto, incluidas las evidencias ignoradas; fijar una referencia recuperable identificada sin incorporar cambios ajenos; inventariar campos y overrides del primer controlador; y ejecutar una línea base reproducible con resultados, restauración y limitaciones registrados. La consolidación mediante commit requiere autorización independiente. EA-01 sigue pendiente, pero no bloquea una extracción que conserve exactamente la exclusión de Archer.

## Secuencia y puertas

1. **F4.1 Target Memory, piloto Basic**: caracterizar primero adquisición, pérdida, ruido, posición recordada y caducidad; extraer sólo almacenamiento y operaciones con semántica demostrada. No fusionar políticas de Ranged por similitud. Conservar fachada y parámetros.
2. **Perception**: extraer observaciones y filtros utilizados por el piloto; integrar Ranged sólo después de comparar sus reglas. Mantener la adquisición actual y orden de evaluación.
3. **Spatial Queries**: extraer una operación caracterizada cada vez, empezando por la que requiera el piloto. Perception puede seguir usando sus consultas originales hasta entonces. No sustituir por buffers ni alterar orden, máscaras o resultados bajo el pretexto de modularizar. Las pruebas de saturación preceden a cualquier cambio en buffers de Blink/Assassin.
4. **Enemy Local Clock**: ya es un colaborador existente; primero fijar su contrato y caracterizar sus consumidores, después únicamente desacoplar su acceso si hace falta. Se sitúa tras percepción/consultas para no cambiar prematuramente la semántica temporal transversal; todos los módulos conservan la misma fuente de tiempo durante las etapas anteriores. Archer y torreta conservan tiempo global.
5. **Locomotion**, por familia y controlador; no generalizar desplazamiento horizontal, vuelo, adherencia, blink o salto como una misma política.
6. **Combat**, por estrategia y controlador, con eventos y efectos intactos.
7. **States y Capabilities**, al final y sólo donde resulte útil: encapsular coordinación sin imponer FSM común ni añadir habilidades. Migrar un controlador por vez y mantener una ruta de reversión verificable.

El orden coincide con el propuesto, con la salvedad de que el reloj ya está extraído; la dependencia temporal obliga a preservar y probar su contrato desde el principio. Consultas específicas pueden permanecer en su controlador hasta tener pruebas; ninguna etapa exige abstraer todas las variantes.

## Aceptación y regresión por módulo

En cada etapa: compilar, verificar referencias/serialización y overrides antes/después, ejecutar pruebas dirigidas y validadores aplicables del controlador y sus variantes, comparar secuencia y tiempos con la referencia, comprobar limpieza/restauración y ejecutar la batería completa antes de cerrar la etapa. Ningún FAIL nuevo; INCONCLUSIVE o NOT_RUN nuevos bloquean el cierre hasta resolver o justificar y aprobar alcance. No sumar los cuatro PASS de fase 3 a los 124 como si fueran la misma batería. Conservar informes, versión de Unity, configuración y resultados; diferencia inesperada implica detener y revertir la extracción aislada.

| Módulo | Aceptación y pruebas específicas previas y posteriores |
|---|---|
| Target Memory | Mismo objetivo y última posición por instancia; adquisición, pérdida, destrucción, expiración, ruido, recuperación y respawn con tiempos y secuencia equivalentes; dos enemigos independientes y ausencia de Player. |
| Perception | Mismos límites y prioridad: distancias a ambos lados del umbral, dirección, ruido, visión con muro, triggers, hijos, capas y varios colliders; pérdida y recuperación; frecuencia y reloj equivalentes. |
| Spatial Queries | Comparar punto, forma y orden de resultados con suelo, pared, borde, plataformas y colliders propios; salto con apoyo y daño en aire; blink con destino ocupado y más de 16 colliders, registrando saturación sin redefinir política. |
| Enemy Local Clock | Misma progresión y fechas de cooldown con escala normal, ralentización, pausa, cambios repetidos y restauración; dos instancias, daño/animación, Update y FixedUpdate; Archer y torreta sin cambio. |
| Locomotion | Posición, velocidad, orientación y transiciones comparables en patrulla, persecución, bordes y obstáculos; salto y aterrizaje, blink válido/fallido, vuelo y adherencia según aplique; daño, interrupción y respawn. |
| Combat | Cadencia, origen, número de proyectiles e impactos, deduplicación, hitbox y ventanas; evento normal, ausente y duplicado como caracterización, cancelación antes del disparo y posterior recuperación, daño/muerte durante ataque; ráfaga y Animator ausente/desactivado. Los casos sin contrato acordado registran comportamiento, no inventan un PASS. |
| States y Capabilities | Comparar secuencia y prioridad de estados, entradas/salidas, interrupción/reanudación, muerte y respawn; Time Pulse/Magnetic Pull sólo para receptores existentes y aislamiento entre instancias. EA-01 requiere aprobación separada. |

Los escenarios EA-03/07/09/10/12 aún no están completamente cubiertos: implementar primero las pruebas relevantes a cada extracción y conservar las incertidumbres no afectadas. No se afirma que la cobertura propuesta ya exista. Perfilar antes de optimizar asignaciones, pooling o frecuencia.

## Actualización F4.0-C.4 — conservación del reloj

GO limitado a proteger `EnemyLocalClock` existente mediante regresión, sin crear otro reloj ni requerir refactorización. Antes de cualquier cambio temporal, comparar escalas e independencia, ciclo de vida, temporizadores locales frente a esperas globales, Animator, recuperación melee, telégrafo Blink y mínimo 0,01 del proyectil. La integración completa de habilidades y todas las combinaciones no se han probado en esta intervención; EA-01 sigue pendiente. Detalle y evidencia: `ENEMY_AI_F4_CHARACTERIZATION.md`, sección F4.0-C.4. No se inicia F4.1.

## Vigencia F4.0-D.1

El NO-GO y las condiciones de la preparación original son históricos: el punto `9cb6c775c1f2f2e8154ee177dbff2258f533b06b` ya consolidó aquella línea base y los cuatro contratos cuentan con GO limitado en `ENEMY_AI_F4_CHARACTERIZATION.md`. Esto no autoriza F4.1: el segundo punto de recuperación, la revisión de campos y overrides y los criterios de regresión aplicables siguen siendo puertas previas. El manifiesto actual figura en `ENEMY_AI_F4_READINESS_REPORT.md`.

## Actualización F4.1-D — TargetMemory

La extracción e integración en Basic y Ranged tienen regresión conjunta dirigida y dictamen `GO_F4_1_TARGET_MEMORY_READY_TO_COMMIT`, limitado a la cobertura de `ENEMY_AI_F4_TARGET_MEMORY_REPORT.md`. El commit propuesto aún requiere autorización; no se inicia F4.2. Preservar políticas, fallback, serialización, estados y fuentes temporales; completar regresiones adicionales según el alcance de cada fase posterior. EA-01 y correcciones EA-09/EA-13 permanecen independientes.

## Actualización F4.2-D — Perception

La regresión conjunta de Basic y las dos variantes Ranged y la ráfaga Triple posterior a reaparición se documentan en `ENEMY_AI_F4_PERCEPTION_REPORT.md`; dictamen `GO_F4_2_PERCEPTION_READY_TO_COMMIT` limitado a los escenarios ejecutados. El commit propuesto aún requiere autorización; no se inicia F4.3. Preservar capacidades y filtros, políticas de los controladores y el comportamiento actual de EA-13; correcciones funcionales independientes.

## Actualización F4.3-E — SpatialQueries

Cierre aprobado con BlinkMeleeAI y ForestAssassinAI como consumidores. La regresión dirigida y sus limitaciones constan en `ENEMY_AI_F4_SPATIAL_QUERIES_REPORT.md`; EA-09/EA-13 continúan P2 provisionales y sus correcciones son independientes. BasicEnemyAI, RangedEnemyAI y BugCrawlerAI se posponen a evaluaciones e integraciones independientes. Prologue queda fuera de la consolidación. El manifiesto propuesto requiere autorización; no se inicia F4.3-F ni F4.4.

## F4.4-C — decisión contractual

GO_F4_4_B_CONDITIONAL_CLOSEOUT acepta la cobertura funcional Assassin y su incertidumbre causal residual documentada, sin alterar su dictamen histórico PARTIAL. EnemyLocalClock KEEP_AS_IS; EA-01, EA-02, EA-03, EA-09 y EA-13 siguen pendientes. Ataques/ráfagas Ranged bajo escala y activación integrada de habilidades NOT_RUN. Esta consolidación no inicia F4.4-D ni F4.5.
