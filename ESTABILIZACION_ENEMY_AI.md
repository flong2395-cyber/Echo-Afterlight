# Enemy AI 2.0 — estabilización y línea base

## Dictamen

Se recomienda cerrar la fase 3 como **estabilización de la línea base observada**, aceptando las limitaciones indicadas abajo. No se ha confirmado un defecto de producción que exija corrección en los escenarios ejecutados. Esto no certifica todos los estados, configuraciones ni condiciones posibles; EA-01 requiere una decisión de diseño y los demás riesgos no desaparecen por haber pasado las pruebas. No se ha iniciado la modularización.

## Evidencia y regresión

- Línea base consolidada de fase 2: **124 PASS, 0 FAIL, 0 INCONCLUSIVE y 8 NOT_RUN históricos**, más dos PASS de restauración. Se mantienen los criterios y el cómputo de `VALIDACION_ENEMY_AI.md`; no se suman pruebas ya contabilizadas ni se convierte N/A en PASS.
- Los ocho NOT_RUN históricos comprenden cuatro mecánicas no aplicables, dos ramas omitidas con comprobación especializada de Champes y Plant, y dos ramas genéricas sin implementar para Archer y Assassin. Las últimas tienen cobertura especializada y complementaria, pero no se ha demostrado una equivalencia completa con una rama genérica. Se conservan como registros históricos.
- Los validadores especializados de Archer y Assassin pasaron en la batería. Archer cubre, entre otros, distancia, cadencia, salto y cancelación previa al evento; Assassin cubre patrulla, persecución, blink, hitbox, daño y muerte/reaparición. El detalle y criterios originales están en `VALIDACION_ENEMY_AI.md` y en los informes conservados.
- BurstTurret: velocidad configurada 6,000 u/s; seis disparos observados por pasos físicos de 0,020 s dieron 6,000 u/s. El muestreo original dio 5,508–6,988 u/s dentro de su tolerancia 6 ± 1. La causa exacta del antiguo INCONCLUSIVE es irrecuperable; la captura de un único intervalo es sensible a la sincronización. No se cambió el criterio.
- Daño aislado: BasicEnemy 30→29, Deku 30→29 y Blink 4→3, con reacción y recuperación observadas. Son los tres PASS que sustituyeron sus NOT_RUN en el consolidado, no resultados adicionales.

Los informes originales y análisis se han copiado a `Evidencias/EnemyAI/`, fuera de `Logs/`, que está ignorado por Git. Incluyen el detalle individual, valores esperados, evidencias y límites de la batería y el cierre. Son archivos nuevos sin seguimiento y deben conservarse junto con este informe y `VALIDACION_ENEMY_AI.md` para una línea base reproducible; no se ha creado ningún commit.

## Cobertura complementaria de fase 3

Se examinaron las ramas genéricas y los validadores especializados: Archer es estacionario y Assassin patrulla y detecta por distancia; imponerles una misma patrulla o percepción no sería equivalente. Se añadieron pruebas aisladas de transiciones faltantes en `Assets/Editor/EnemyAIPhase3Coverage.cs`, sin cambiar los criterios anteriores.

Ejecución observada en Unity 6000.5.10f1, independiente de la batería completa:

| Comprobación | Resultado y evidencia |
|---|---|
| Assassin: detección, pérdida y patrulla | PASS: Idle, Patrol y Chase observados; tras alejar el objetivo volvió a Idle y retomó movimiento. |
| Assassin: daño y recuperación | PASS: daño aceptado, Hurt observado y recuperación a Idle. |
| Archer: detección y bloqueo visual | PASS: reposo fuera de rango, Attack al acercar objetivo, Idle ante muro y ningún proyectil durante el bloqueo observado. |
| Archer: recuperación | PASS: Attack y proyectil después de retirar el muro. |
| Aislamiento y restauración | PASS en limpieza de ambos escenarios, sin raíces persistentes nuevas; PASS en restauración de escenas, escena activa y ejecución en segundo plano. |

Estos cuatro PASS son **complementarios** al consolidado de fase 2, no reemplazan automáticamente los dos NOT_RUN históricos ni prueban equivalencia exhaustiva. La pared aislada no cubre todas las máscaras, triggers u órdenes de colisión; las transiciones observadas no abarcan todas las condiciones temporales. Ejecución repetible desde `Tools > Echo Afterlight > Enemy AI > Run Phase 3 Coverage`; resultado detallado en `Evidencias/EnemyAI/EnemyAIPhase3Coverage.log` y en `Logs/EnemyAIPhase3Coverage.log` tras ejecutar.

La herramienta compiló en la instancia existente: `Editor.log` registró `Tundra build success` y `Assembly-CSharp-Editor.dll` se actualizó después del script. La compilación es evidencia de compatibilidad para esta instalación; la revisión de código por sí sola no prueba el comportamiento de otras configuraciones. No se repitió la batería completa.

## Reclasificación de EA-01 a EA-12

Las afirmaciones estructurales proceden de inspección estática; los PASS son observaciones de los montajes descritos, no garantías generales.

| ID | Clasificación | Evidencia y acción pendiente |
|---|---|---|
| EA-01 | Decisión de diseño pendiente; limitación de cobertura | Archer no implementa las interfaces de Time Pulse y Magnetic Pull y usa `Time.time`. No se ha probado su interacción real con esas habilidades ni establecido que deba responder a ellas. Decidir contrato antes de modificarlo. |
| EA-02 | Riesgo potencial de rendimiento | Archer usa consultas físicas que devuelven arrays. Las asignaciones son visibles estáticamente; no hay perfilado que demuestre impacto. Medir antes de optimizar. |
| EA-03 | Riesgo de configuración y cobertura | Assassin depende del evento de animación para abrir hitbox. La ruta configurada y un impacto pasaron; eventos ausentes, duplicados o alterados no se validaron. Mantener el contrato de clips y eventos. |
| EA-04 | Riesgo potencial de rendimiento | Basic usa `OverlapBoxAll`; la asignación está identificada, sin evidencia de impacto medido. Perfilar antes de cambiar. |
| EA-05 | Decisión de arquitectura; riesgo potencial | Los proyectiles se instancian y destruyen sin pool. La ausencia de pool no demuestra defecto ni necesidad de optimización; medir cargas reales. |
| EA-06 | Deuda técnica confirmada | Basic y Ranged concentran responsabilidades y presentan acoplamiento. Los escenarios ejecutados no muestran un fallo funcional atribuible a ello. Separar progresivamente conservando contratos. |
| EA-07 | Riesgo residual y limitación de cobertura | Pasaron regresiones de daño durante BackJump y recuperación con suelo; no cubren todas las caídas sin suelo, descensos o máscaras. No se confirma defecto en lo observado. |
| EA-08 | Riesgo de configuración y cobertura | Archer canceló el ataque al cruzar el mínimo y solo disparó tras recuperación en el caso probado. Falta validar eventos ausentes o configuraciones alternativas. |
| EA-09 | Riesgo potencial y deuda técnica | Assassin y Blink usan buffers de 16 resultados; no se ha ensayado saturación por más de 16 colisiones. Evaluar con un escenario específico antes de decidir cambios. |
| EA-10 | Riesgo de configuración y cobertura | La ráfaga Triple normal pasó; Animator desactivado o estado ausente no se han probado. La sincronización depende de su configuración. |
| EA-11 | Decisión de diseño y riesgo potencial | Se busca Player por etiqueta. No se han medido costes ni validado múltiples jugadores o ausencia prolongada. Mantener semántica y medir antes de modificar. |
| EA-12 | Riesgo residual de línea de visión | Archer filtra triggers e hijos y usa el primer collider válido; una pared directa bloqueó el disparo y al retirarla se recuperó. No se han cubierto todas las combinaciones de capas, aliados, triggers y orden. |

No se reclasifica ninguna incidencia como defecto funcional confirmado por esta evidencia. La corrección preexistente de `ForestArcherAI.IsDestinationFree` forma parte del árbol probado: ajusta la caja y excluye el suelo de apoyo; sus regresiones pasaron, pero no prueban todas las geometrías.

## Estado de Git y procedencia

Revisión sobre HEAD `01b995f60043751ce30f4598a84036311565d8b4`; no había cambios preparados. Al inicio de esta fase ya estaban modificados `Assets/Scripts/Gameplay/ForestArcherAI.cs`, el controlador Animator `Assets/Art/EnemyAnimations/Forest/ForestArcher/Animations/ForestArcher.controller` y `Assets/Editor/ForestArcherPlayModeValidator.cs`. Se preservaron sin nuevas modificaciones en esta fase.

También estaban sin seguimiento `AUDITORIA_ENEMY_AI.md`, `VALIDACION_ENEMY_AI.md`, el coordinador, los validadores de Champes, Plant, Archer y Assassin, la regresión de BackJump, las herramientas de compilación, autovalidación y cierre y sus `.meta`. Esta fase añade el validador complementario y su `.meta`, este informe y las copias de evidencias. Los archivos sin seguimiento y los cambios previos no forman parte de HEAD: una regresión reproducible requiere conservarlos todos. No se ha hecho commit ni push.

## Propuesta para fase 4 — sin implementar

1. Congelar esta línea base, contratos serializados, GUID, capas, eventos y resultados; ampliar primero las pruebas de saturación, ausencia de eventos y geometrías de EA-03/07/09/10/12. Resolver con diseño la semántica de EA-01. Dependencias: prefabs, Animator, reloj local y relays.
2. Separar gradualmente adquisición de objetivo y primitivas de percepción, manteniendo políticas específicas de distancia, ruido y línea de visión. Riesgo: convertir reglas distintas en una detección común y alterar filtros o tiempos.
3. Extraer políticas de movimiento y evaluación de destino por familia, conservando física, límites, dirección y semántica de cada blink o salto. Riesgo: variar consultas, suelo de apoyo o sincronización de FixedUpdate.
4. Aislar estrategias ofensivas de contacto, melee y proyectiles, preservando origen, cadencia, cancelación y eventos de animación. Dependencias: `DamageableDummy`, `EnemyProjectile`, Animator y reloj; riesgo de impactos o disparos duplicados.
5. Migrar un controlador por vez y mantener explícitos sus estados, daño, muerte y reaparición. Ejecutar su validador especializado, escenarios generales aplicables y limpieza antes de avanzar; después repetir la batería completa. Proteger serialización y referencias existentes.
6. Medir cargas representativas antes de proponer pooling, buffers o cambios de frecuencia. No justificar optimizaciones por la estructura estática solamente.

Las etapas son una propuesta de orden, no una afirmación de equivalencia entre controladores ni autorización para alterar producción en esta fase.
