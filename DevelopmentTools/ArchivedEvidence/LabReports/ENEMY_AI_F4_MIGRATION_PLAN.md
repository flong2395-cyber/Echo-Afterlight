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

## F4.5-A.3 — referencia operativa y caracterización futura

**GO_PROLOGUE_RETENTION_APPROVED_WITH_LIMITATIONS**: conservar Forest Assassin y Basic Melee (Deku), origen UNKNOWN_ORIGIN; referencia protegida de Prologue para próximas intervenciones Enemy AI 2.0 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. El hash histórico `20C7C3B6C94AD38B8F86B567B7FC057DE098D406C06A5A2774F2C921A12CA3DB` y la incertidumbre causal se preservan; Prologue sigue EXCLUDE. **GO_LOCOMOTION_ARCHITECTURE_READY** habilita únicamente preparar caracterización incremental de Basic/Ranged y Melee/Assassin según `ENEMY_AI_F4_LOCOMOTION_REPORT.md`, sin extracción ni inicio de F4.5-B. BurstTurret locomoción N/A; incidencias pendientes sin cambios.

## F4.5-B.1.6 — decisión del Grupo 1 y preparación acotada de B.2

**GO_LOCOMOTION_GROUP1_CONSOLIDATED_NO_EXTRACTION / NO_EXTRACTION_RECOMMENDED.** Se acepta `GO_LOCOMOTION_GROUP1_STATE_INTERACTIONS_CONDITIONAL_CLOSEOUT` sin alterar su REVIEW histórico ni los INCONCLUSIVE. BasicEnemyAI y RangedEnemyAI mantienen movimiento, consultas geométricas, orientación, combate, recuperación y retorno en sus controladores. La coincidencia textual de `MoveHorizontally` y casts no compensa dependencias, filtros parcialmente caracterizados y coste de regresión; no se autoriza Locomotion ni producción. Las limitaciones, hashes y la matriz contractual constan en `ENEMY_AI_F4_LOCOMOTION_REPORT.md` F4.5-B.1.6.

B.2 queda **preparada, no iniciada**: primero comparar estáticamente Melee (Deku, Champes, Plant) y ForestAssassin, sus máscaras, exclusiones, buffers, separación, epsilon y políticas de estado, reutilizando F4.1/F4.2/F4.4. Proponer pruebas dirigidas solo si una extracción concreta tiene beneficio demostrado y una incertidumbre puede cambiar la decisión; si no, KEEP_AS_IS. Preservar el cierre condicionado Assassin, EA-03, EA-09, EA-13 y demás incidencias. No repetir la batería del Grupo 1.

## F4.5-B.2 — decisión selectiva del Grupo 2

**GO_LOCOMOTION_GROUP2_CONSOLIDATED_NO_EXTRACTION / NO_EXTRACTION_RECOMMENDED.** El análisis de BasicEnemyMeleeAI (Deku, Champes, Plant) y ForestAssassinAI identifica diferencias en filtros, jerarquías, buffers, suelo, epsilon, estados y efectos de orientación. El coste de parametrizar y validar una abstracción supera la deduplicación demostrada; movimiento, decisiones y blink permanecen en sus controladores. Se reutilizan las evidencias existentes sin ejecutar Unity ni pruebas. La matriz y hashes están en `ENEMY_AI_F4_LOCOMOTION_REPORT.md` F4.5-B.2. La decisión del Grupo 1 permanece sin cambios.

F4.5-B.3 queda propuesta, **no iniciada**: revisión estática selectiva de los controladores restantes y de beneficios concretos antes de definir pruebas; no presupone una extracción. Se mantienen los cierres condicionados, limitaciones e incidencias existentes.

## F4.5-B.3 — decisión arquitectónica aprobada

**F4.5_LOCOMOTION_NO_EXTRACTION_APPROVED / GO_F4_5_LOCOMOTION_NO_EXTRACTION_APPROVED.** Los grupos 1 y 2 conservan NO_EXTRACTION_RECOMMENDED: la parametrización de filtros, buffers, exclusiones, umbrales, estado y efectos físicos no justifica la deduplicación. Los otros controladores mantienen contratos específicos de vuelo, superficie, BackJump y blink o locomoción N/A para BurstTurret; no se atribuyen nuevas pruebas F4.5 a los 14 prefabs. Los módulos consolidados y todas las limitaciones/incidencias se preservan. Detalle y matrices en `ENEMY_AI_F4_LOCOMOTION_REPORT.md` F4.5-B.3.

| Etapa | Estado |
|---|---|
| F4.5-A | CLOSED |
| F4.5-B.1 | CLOSED_WITH_ACCEPTED_LIMITATIONS |
| F4.5-B.2 | CLOSED_NO_EXTRACTION |
| F4.5-B.3 | ARCHITECTURE_DECISION_APPROVED |
| F4.5-C | N/A_NO_EXTRACTION |
| F4.5-D | N/A_NO_INTEGRATION |
| F4.5-E | PENDING_CONSOLIDATION |
| F4.5-F | PENDING_COMMIT_AND_SYNC |

C/D son N/A, no PASS ni implementación. F4.5-E se propone sin iniciarla: integridad y hashes, inventario de validadores/documentos/evidencias originales y derivadas, privacidad/secretos/whitespace, manifiesto INCLUDE/EXCLUDE/REVIEW y verificación de compilación/frescura cuando proceda. Una prueba de infraestructura solo si aparece una discrepancia o cambio que la justifique; no repetir una batería funcional por cierre administrativo.

## F4.5-E — consolidación con revisión pendiente

**REVIEW_F4_5_LOCOMOTION_COMMIT_MANIFEST.** F4.5-C/D siguen N/A y la decisión NO_EXTRACTION_RECOMMENDED permanece vigente. `ENEMY_AI_F4_LOCOMOTION_COMMIT_MANIFEST.md` inventaría y clasifica documentación, validadores, `.meta` y evidencias; la evidencia original F45B1Initial contiene ruta personal y queda REVIEW hasta resolver su inclusión mediante una decisión independiente. Original F45B11Slope EXCLUDE con derivada existente verificada; Prologue y 11 originales F4.4 siguen EXCLUDE. No se ejecutó Unity ni se preparó el índice. F4.5-F permanece pendiente.

## F4.5-E.1 — manifiesto resuelto

**GO_F4_5_LOCOMOTION_READY_TO_COMMIT_WITH_ACCEPTED_LIMITATIONS.** La evidencia F45B1Initial original permanece EXCLUDE; su copia derivada portable, verificada por reconstrucción byte a byte, pasa a INCLUDE. Se acepta sin convertir en PASS la limitación histórica de ocho salidas de auditoría sin hash de fuente incorporado. Manifiesto: 88 INCLUDE, 14 EXCLUDE, 0 REVIEW; trazabilidad y hashes en `ENEMY_AI_F4_LOCOMOTION_COMMIT_MANIFEST.md`. F4.5-F sigue pendiente; no se ha preparado el índice ni realizado commit.

## F4.6-A — auditoría arquitectónica de Combat

**GO_COMBAT_ARCHITECTURE_NO_EXTRACTION_RECOMMENDED / NO_EXTRACTION_RECOMMENDED.** El análisis de nueve controladores y 14 prefabs conserva `DamageableDummy`, `MeleeWeaponHitbox`, `EnemyProjectile`, `EnemyContactDamage`, relays y contratos temporales existentes. Las diferencias de ventanas, consultas, daño, dirección, interrupciones y reloj no justifican `Combat.cs` ni clase base universal. Matriz, evidencias, incidencias y límites en `ENEMY_AI_F4_COMBAT_REPORT.md`. F4.6-B queda sin iniciar: solo diseñar caracterización diferencial mínima si aparece una extracción concreta con beneficio acreditado; no repetir una batería general. No se modificó producción.

## F4.6-B — decisión arquitectónica aprobada de Combat

**F4.6_COMBAT_NO_EXTRACTION_APPROVED / GO_F4_6_COMBAT_NO_EXTRACTION_APPROVED.** Componentes especializados y políticas de los controladores conservan sus contratos; no se recomienda módulo común ni se autorizan cambios de producción. La matriz, justificación, evidencia e incertidumbres constan en `ENEMY_AI_F4_COMBAT_REPORT.md` F4.6-B.

| Etapa | Estado |
|---|---|
| F4.6-A | CLOSED |
| F4.6-B | CLOSED_NO_EXTRACTION |
| F4.6-C | N/A_NO_EXTRACTION |
| F4.6-D | N/A_NO_INTEGRATION |
| F4.6-E | PENDING_CONSOLIDATION |
| F4.6-F | PENDING_COMMIT_AND_SYNC |

C y D son N/A, no PASS ni implementación. F4.6-E queda preparada, no iniciada: integridad frente a HEAD y exclusiones, documentos, referencias a evidencias, privacidad/secretos, whitespace y manifiesto INCLUDE/EXCLUDE/REVIEW. Sin cambios de producción o validadores no se propone una regresión funcional completa.

## F4.6-E — consolidación documental en curso

F4.6-A CLOSED; B CLOSED_NO_EXTRACTION; C N/A_NO_EXTRACTION; D N/A_NO_INTEGRATION; E consolidación en curso; F PENDING_COMMIT_AND_SYNC. No se ejecutan pruebas en este cierre documental; la regresión integral permanece prevista en F4.8. El manifiesto de consolidación y sus hashes figuran en `ENEMY_AI_F4_COMBAT_COMMIT_MANIFEST.md`.

## F4.7-A — auditoría de States & Capabilities

**GO_STATES_CAPABILITIES_ARCHITECTURE_NO_EXTRACTION_RECOMMENDED / NO_EXTRACTION_RECOMMENDED.** Nueve controladores y 14 prefabs revisados estáticamente; las diferencias de FSM, interrupción, lifecycle, relojes, Animator y pull no justifican máquina, gestor o interfaz universal. EnemyLocalClock y capacidades existentes se preservan. EA-01 sigue como decisión independiente no aprobada; Archer y Turret no declaran las interfaces de los controladores compatibles, sin inferir inmunidad deliberada. Inventarios, evidencias y límites en `ENEMY_AI_F4_STATES_CAPABILITIES_REPORT.md`. F4.7-B queda propuesto como consolidación documental reducida, no iniciado; sin candidato concreto no se propone batería funcional.

## F4.7-B — decisión arquitectónica aprobada

**F4.7_STATES_CAPABILITIES_NO_EXTRACTION_APPROVED / GO_F4_7_STATES_CAPABILITIES_NO_EXTRACTION_APPROVED.** Se conservan estados, lifecycle y políticas de capacidades en los controladores y las abstracciones existentes; no se recomienda módulo o interfaz universal. **EA-01: DESIGN_DECISION_REQUIRED**, independiente de modularización y sin políticas de gameplay aprobadas. Matrices, evidencia y límites en `ENEMY_AI_F4_STATES_CAPABILITIES_REPORT.md` F4.7-B.

| Etapa | Estado |
|---|---|
| F4.7-A | CLOSED |
| F4.7-B | CLOSED_NO_EXTRACTION |
| F4.7-C | N/A_NO_EXTRACTION |
| F4.7-D | N/A_NO_INTEGRATION |
| F4.7-E | PENDING_CONSOLIDATION |
| F4.7-F | PENDING_COMMIT_AND_SYNC |
| F4.8 | PENDING_FULL_REGRESSION |

C/D son N/A, no PASS ni implementación. F4.7-E se propone sin iniciarla: integridad y exclusiones, documentos y evidencia reutilizada, privacidad/secretos, whitespace de rastreados y nuevos y manifiesto INCLUDE/EXCLUDE/REVIEW. La regresión integral se reserva para F4.8.

## F4.7-E — consolidación documental en curso

F4.7-A CLOSED; B CLOSED_NO_EXTRACTION; C N/A_NO_EXTRACTION; D N/A_NO_INTEGRATION; E consolidación en curso; F PENDING_COMMIT_AND_SYNC; F4.8 PENDING_FULL_REGRESSION. EA-01 permanece DESIGN_DECISION_REQUIRED. No se ejecutan pruebas en este cierre documental; manifiesto y hashes en `ENEMY_AI_F4_STATES_CAPABILITIES_COMMIT_MANIFEST.md`.

## F4.8-A — preparación estática de regresión integral

**REVIEW_F4_8_VALIDATOR_ADAPTATION_REQUIRED.** Matriz de 14 prefabs, nueve controladores, línea base F2 y plan de B/C en `ENEMY_AI_F4_FULL_REGRESSION_PLAN.md`. Antes de ejecutar, adaptar y verificar el aislamiento de escenas y limpieza, con Prologue protegida; preservar evidencias y no guardar escenas automáticamente. F4.8-B/C no iniciadas; no se ejecutaron Unity ni pruebas. D consolidará evidencias y E requerirá autorización de sincronización. EA-01 y las demás incidencias continúan pendientes.

## F4.8-A.1 — adaptación de aislamiento parcial

**PARTIAL_F4_8_ISOLATION_ADAPTATION.** Preflight de hashes y escenas incorporado al coordinador; una barrera cerrada impide ejecutar incluso su autoprueba mientras faltan propiedad de objetos, limpieza y auditoría independiente, protección de restauración y verificación de especializados. No se ha compilado ni ejecutado. Alcance y pasos pendientes en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`; A.2, A.3, B y C no iniciadas.

## F4.8-A.1.1 — registro de propiedad

**PARTIAL_F4_8_OBJECT_OWNERSHIP_REGISTRY.** Registro Editor e integración inicial del coordinador documentados en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`. La barrera continúa cerrada; no se ha compilado ni ejecutado. Faltan descubrimiento de indirectos, continuidad tras recarga, integración de especializados y protección de limpieza/restauración antes de cualquier batería. F4.8-A.1.2 no iniciada.

## F4.8-A.1.1.1 — contrato conservador de propiedad

**GO_F4_8_OBJECT_OWNERSHIP_REGISTRY_READY_WITH_CONSERVATIVE_LIMITATIONS.** Descubrimiento periódico conservador y bloqueo ante pérdida de continuidad implementados sin ejecución ni compilación; la barrera general sigue cerrada. A.1.2 queda por iniciar; especializados reservados para A.1.4. Detalles y límites en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.2 — limpieza selectiva parcial

**PARTIAL_F4_8_SELECTIVE_CLEANUP.** Implementados elegibilidad, bloqueo de jerarquías mixtas y seguimiento de Destroy diferido; siguen pendientes garantías ante cambios de jerarquía, errores parciales e interrupciones. La barrera permanece cerrada; A.1.3 y A.1.4 no iniciadas. No se compiló ni ejecutó.

## F4.8-A.1.2.1 — cierre conservador de limpieza

**GO_F4_8_SELECTIVE_CLEANUP_READY_WITH_CONSERVATIVE_LIMITATIONS.** Las solicitudes sobre objetos vivos se bloquean sin Destroy; interrupciones exigen revisión. No se acredita limpieza efectiva. La barrera general permanece cerrada; A.1.3 no iniciada, sin compilación ni pruebas.

## F4.8-A.1.2.2 — estrategia operativa de limpieza

**GO_F4_8_OPERATIONAL_CLEANUP_STRATEGY_READY.** Se propone combinar escena temporal exclusiva, salida controlada de Play Mode y auditoría independiente, con bloqueo de objetos ambiguos y verificación de Prologue. La limpieza actual no es operativa para objetos vivos. Plan reducido y riesgos en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`; no se implementa ni ejecuta la estrategia.

## F4.8-A.1.3 — implementación híbrida parcial

**PARTIAL_F4_8_HYBRID_ISOLATION.** Auditoría independiente y comprobaciones de frontera/final añadidas estáticamente; falta limpieza operativa, atribución de jerarquías y continuidad verificable. La barrera general continúa cerrada. Sin compilación ni pruebas; especializados pendientes de A.1.4.

## F4.8-A.1.3.1 — piloto sintético validado

**GO_F4_8_HYBRID_ISOLATION_PILOT_VALIDATED** únicamente para el piloto: compilación, limpieza de objetos sintéticos, A/B/C y repetición D/E con auditoría independiente. Evidencias, hashes y limitaciones en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`; resultados iniciales INCONCLUSIVE y la interrupción por límite de uso se conservan. Implementación híbrida general parcial y barreras cerradas; no se ejecutaron validadores funcionales de enemigos.

## F4.8-A.1.3.2 — coordinador híbrido parcial

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Cinco casos sintéticos pasaron por el coordinador; la interrupción es simulada. La limpieza de objetos vivos del flujo general y los especializados siguen bloqueados. Compilación, repeticiones, hashes y límites en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.3.3 — limpieza y reinicios parciales

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Uno, dos y tres ciclos sintéticos sin scripts y bloqueo ambiguo verificados. Interrupción real observada; restauración automática INCONCLUSIVE, recuperación manual auditada. Reinicios con scripts siguen bloqueados; barrera general cerrada. Evidencias y limitaciones en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.3.4 — frontera Play Mode parcial

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Pasaron escenarios delimitados A/B/C/E y repetición de interrupción real; se conserva D inicial INCONCLUSIVE con recuperación manual. `RequestScene` aún bloquea MonoBehaviour y no hay checkpoint/reentrada de los reinicios generales. Barrera funcional cerrada; evidencias y límites en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.3.5 — checkpoint parcial

**PARTIAL_F4_8_HYBRID_COORDINATOR_INTEGRATION.** Checkpoint compartido conectado a los cinco consumidores, con auditoría y reentrada sintética. Cuatro recorridos pasaron; `Add` conserva INCONCLUSIVE inicial y timeout de repetición, seguido de informe tardío satisfactorio. Persisten pruebas pendientes sobre interrupciones, fallo de auditoría, duplicación de notificación y continuidad real de reconstrucción. La barrera funcional sigue cerrada; detalles y hashes en `ENEMY_AI_F4_REGRESSION_INFRASTRUCTURE_REPORT.md`.

## F4.8-A.1.3.6 — validación dirigida pendiente

Reanudación: preflight superado, BugCrawler inició y su primera medición pasó; la frontera posterior bloqueó por propiedad ambigua. Recuperación segura, continuación real, pruebas negativas y auditoría final pendientes. No se abrió la barrera general.

La infraestructura compiló con acumuladores serializados. El preflight bloqueó el intento exclusivo de BugCrawler por una escena sin ruta o sucia; no se descartó ni guardó trabajo. La validación real, las tres pruebas negativas y la auditoría posterior siguen pendientes. Barrera general cerrada; consultar evidencia y hash en el informe de infraestructura.

## F4.8-A.4 — propuesta pendiente de aprobación

Se propone cierre condicionado de la modularización, con F4.8 PENDING_FULL_REGRESSION aplazada a F7 y coordinador SUSPENDED_PENDING_VALIDATION. No constituye aprobación ni altera resultados históricos. F5 podría comenzar con auditoría y planificación estáticas tras aprobación; cambios de producción requieren validaciones dirigidas. Referencias: ENEMY_AI_F4_CONDITIONAL_CLOSEOUT_REPORT.md, ENEMY_AI_F4_DEFERRED_VALIDATION_REGISTER.md y ENEMY_AI_F4_PRESERVATION_MANIFEST.md.


## F4.9 — cierre condicionado

F4_CONDITIONALLY_CLOSED. F4.0–F4.7 quedan cerradas dentro de su alcance acreditado; F4.8 continúa PENDING_FULL_REGRESSION y se traslada a F7. La infraestructura híbrida experimental permanece SUSPENDED_PENDING_VALIDATION en el commit local 553e31fda652c8b7c3dd249d2c89e8920e656d0d; su recuperación requiere las dependencias protegidas, control de acceso, integridad y validación de aislamiento. La excepción WHITESPACE_EXCEPTION_ACCEPTED_FOR_ARCHIVAL_PRESERVATION se limita al commit de archivo. El respaldo conserva 75/75 archivos con referencias históricas verificadas y un manifiesto histórico sin SHA256 externo retrospectivo; su referencia actual no acredita el pasado. Las incidencias EA y resultados INCONCLUSIVE/NOT_RUN permanecen abiertos; no se afirma cobertura funcional total. F5 puede autorizarse inicialmente como auditoría estática, sin iniciarse aquí; cualquier modificación futura de producción requiere validación dirigida. La regresión integral se realizará en F7.
