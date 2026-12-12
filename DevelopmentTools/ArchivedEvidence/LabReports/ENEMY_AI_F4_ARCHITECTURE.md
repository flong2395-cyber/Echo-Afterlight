# Enemy AI 2.0 — F4.0 Arquitectura

Fecha: 2026-12-01. Preparación estática; no se ha ejecutado Unity en esta fase. La fase 3 queda cerrada como estabilización de la línea base observada: 124 PASS de fase 2, cuatro PASS complementarios de fase 3, sin defecto de producción confirmado. Los ocho NOT_RUN históricos y las limitaciones conservan la interpretación de `VALIDACION_ENEMY_AI.md` y `ESTABILIZACION_ENEMY_AI.md`.

## Diagnóstico y límites

`BasicEnemyAI` y `RangedEnemyAI` mezclan percepción, memoria, movimiento, ataque y presentación; ambos repiten detección, ruido, búsqueda y temporizadores, aunque sus políticas no son necesariamente equivalentes. Assassin y Blink duplican partes de selección y comprobación de destino; Archer tiene su propia geometría de salto. Varios controladores adquieren Player por etiqueta. No se presupone que los filtros, el orden de consultas ni las frecuencias coincidan. BugCrawler, vuelo y torreta requieren políticas propias.

Dependencias observadas: prefab → controlador → `DamageableDummy` y eventos de daño/muerte; controlador → relay de animación → controlador → `MeleeWeaponHitbox` o `EnemyProjectile` → `PlayerHealth`; también existe `EnemyContactDamage`. `EssencePowerAbility` consume la recompensa. Física 2D, Animator, capas, escena y orden de Update/FixedUpdate son dependencias efectivas. `EnemyLocalClock` ya existe en `IDamageable.cs` y lo usan Basic, BasicMelee, Ranged, Blink, BugCrawler, Flying y Assassin; Archer y BurstTurret usan tiempo global. No se propone crear un segundo reloj ni cambiar a quién afecta.

## Composición propuesta

El controlador existente permanece como fachada y dueño de estado, ciclo de vida y campos serializados; delega gradualmente a colaboradores por instancia. Interfaces pequeñas describen datos y operaciones efectivamente compartidos, no una FSM, sensor o motor universal obligatorio. Las políticas y prioridades siguen en cada arquetipo. El Brain de la auditoría es una posible evolución, no requisito de la primera extracción; configuración compartida opcional sólo tras demostrar compatibilidad de overrides. Estado mutable nunca se comparte entre instancias.

| Límite | Contrato a preservar | Dependencias y riesgos |
|---|---|---|
| Target Memory | objetivo actual, última posición conocida, expiración y reinicio según controlador; adquisición y búsqueda siguen en su dueño hasta caracterizarlas | percepción y reloj; objetivo destruido, pérdida/reaparición y memoria obsoleta |
| Perception | observación y filtros, rangos, ruido, dirección, visibilidad y cadencia originales; no decide transiciones | objetivo, física y tiempo; falso positivo por capas, triggers u orden |
| Spatial Queries | operaciones geométricas parametrizadas; devolver mismos resultados, orden, filtros y límites | Physics2D, colliders, máscaras; suelo de apoyo, saturación y geometrías de salto/blink |
| Enemy Local Clock | misma instancia por enemigo, escalado, avance y reinicio existentes; ningún nuevo receptor de habilidades | `IDamageable.cs`, habilidades, Animator, Update/FixedUpdate; pausas y cooldowns |
| Locomotion | comandos y resultados por familia, velocidades, dirección, contacto, salto y tiempos originales | física, consultas, reloj, daño; knockback y suelo |
| Combat | inicio, ventana, cancelación, cadencia y finalización; mismo relay, origen y daño | estados, reloj, Animator, hitbox/proyectil, salud; disparos o impactos duplicados |
| States y Capabilities | transiciones/prioridades y sus interrupciones por controlador; capacidades sólo donde ya existen | todos los anteriores, muerte/respawn, habilidades; no imponer semántica uniforme |

La serialización es contrato: conservar GUID y tipo del MonoBehaviour, nombres y tipos de campos, valores por defecto, referencias y overrides de prefab/escena. Por ejemplo Archer serializa `target`, rangos, tiempos, `projectileTemplate`, `projectileSpawnPoint`, `obstructionMask`, parámetros de salto, Animator y nombres de estados; Assassin añade velocidades, distancias, `worldLayerMask`, hitbox y configuración de blink. El inventario completo de campos y overrides debe capturarse para cada controlador antes de tocarlo; estos ejemplos no son exhaustivos. Mantener campos en la fachada inicialmente; cualquier traslado exige migración explícita y comparación de valores, referencias y overrides, no confiar únicamente en nombres equivalentes. Conservar también GUID de scripts, eventos de clips y parámetros/estados de Animator.

## EA-01 — decisión pendiente de aprobación

Archer no declara `ITimePulseTarget` ni `IMagneticPullTarget` y usa `UnityEngine.Time.time`. No se ha establecido que deba responder a Time Pulse o Magnetic Pull ni probado su interacción real. Diseño debe decidir por separado si cada habilidad lo afecta y, en caso afirmativo, especificar escala temporal, movimiento/knockback, animación, ataque, salto, muerte y restauración. Alternativas: conservar la exclusión actual o definir una integración explícita con pruebas. Ninguna está aprobada; no implementar cambios relacionados ni presentar EA-01 como defecto confirmado. La decisión bloquea sólo una posible integración de Archer, no obliga a modificar el reloj existente.

## Vigencia F4.0-D.1

Preparación e inventario originales de F4.0: sus referencias a validaciones pendientes describen ese momento. Las caracterizaciones posteriores y sus límites constan en `ENEMY_AI_F4_CHARACTERIZATION.md`; el estado y manifiesto actuales en `ENEMY_AI_F4_READINESS_REPORT.md`. No se amplía con ello la frontera de extracción.

## Vigencia F4.5-B.3 — Locomotion

La propuesta general de composición de F4.0 es histórica y no implica extraer cada límite. `F4.5_LOCOMOTION_NO_EXTRACTION_APPROVED` conserva las políticas y operaciones de locomoción en sus controladores; F4.5-C y F4.5-D son N/A, sin implementación ni integración. Los módulos consolidados y las limitaciones funcionales no cambian. Alcance, matrices y justificación: `ENEMY_AI_F4_LOCOMOTION_REPORT.md`, sección F4.5-B.3.

## Vigencia F4.6-B — Combat

La composición propuesta en F4.0 no exige extraer cada responsabilidad. `F4.6_COMBAT_NO_EXTRACTION_APPROVED` conserva las políticas ofensivas en sus controladores y los componentes especializados existentes; F4.6-C/D son N/A, sin extracción ni integración. La matriz, las evidencias y limitaciones se encuentran en `ENEMY_AI_F4_COMBAT_REPORT.md`, sección F4.6-B.

## Vigencia F4.7-B — States & Capabilities

La propuesta de composición F4.0 no exige un gestor para cada límite: `F4.7_STATES_CAPABILITIES_NO_EXTRACTION_APPROVED` conserva estados, lifecycle y políticas en sus controladores e interfaces/componentes existentes. F4.7-C/D son N/A, sin extracción ni integración. EA-01 continúa DESIGN_DECISION_REQUIRED, independientemente de modularización. Matrices y límites: `ENEMY_AI_F4_STATES_CAPABILITIES_REPORT.md`, sección F4.7-B.
