# F6.6 — diseño de élites y boss; cierre de F6

**Dictamen: GO_F6_CONDITIONALLY_CLOSED.** El cierre no autoriza integrar los pilotos ni afirma que los personajes estén implementados. `baselineValid=false`.

## Estado actual

En la revisión de nombres de `Assets`, prefabs y scripts del laboratorio no se identificaron prefabs funcionales, controladores propios ni conjuntos de animaciones atribuibles de forma verificable a Forest Elite pesado, Forest Elite delgado o Rey Corteza. Esta comprobación no demuestra la ausencia de recursos bajo otros nombres. Los tres permanecen **por confirmar/diseñar**; no se asignan estadísticas ni requisitos narrativos.

## Arquitectura propuesta

Cada personaje debe tener su propia FSM y conjunto de capacidades, compuestos según necesidades confirmadas. La FSM gobierna fases, ejecución, interrupción y recuperación; una selección contextual o Utility AI selectiva puede elegir entre acciones realmente disponibles, usando únicamente percepción y memoria legítimas. Cada habilidad futura necesita condiciones de entrada, cooldown, cancelación, limpieza y retorno explícito a la FSM. Las fases y ventanas de vulnerabilidad deben tener señales y prioridades definidas, sin presuponer mecánicas concretas.

Reutilizar cuando proceda `Perception`, `TargetMemory` y `SpatialQueries`, respetando sus contratos y los riesgos de saturación EA-09/EA-13; estudiar `DamageableDummy` y el contrato de daño antes de extender resistencias configurables. Utilizar `EnemyLocalClock` y `ITimePulseTarget` cuando su contrato sea adecuado y validar animación, físicas, cooldowns y pausas conjuntamente. EA-01 sigue abierto: no se presupone compatibilidad temporal universal. `EnemyCombatCoordinator` es un piloto optativo limitado actualmente a `BasicEnemyMeleeAI`, no una solución de boss validada. Las transiciones narrativas deben integrarse mediante eventos o contratos del juego cuando existan requisitos confirmados; no bloquear la FSM en dependencias narrativas inventadas.

## Dependencias y requisitos previos

- Aprobar identidad, rol, fases y criterios de combate de cada personaje, junto con recursos de animación, hitboxes, efectos y comportamiento de interrupción.
- Definir disponibilidad y reglas de cada habilidad, vulnerabilidad y resistencia; mantener las decisiones visibles y justas, sin anticipar entradas ni usar información oculta.
- Validar geometría, accesibilidad de destinos, saturación de consultas, tiempos locales y limpieza al morir, cancelar o desactivar. Establecer pruebas con trayectorias independientes y rollback individual.
- Verificar compatibilidad de las dependencias reales antes de reutilizarlas; no introducir un controlador universal ni habilidades sin recursos y requisitos aprobados.

## Pilotos y validación trasladada a F7

- **Archer F6.1:** piloto táctico desactivado; falta comprobar cooldown con precisión, supresión previa al rearme y oscilaciones en combate con movimiento independiente. EA-01 permanece pendiente.
- **Champes F6.2:** control optativo de visión desactivado; pasó una prueba aislada de decisión con prefab real. Falta una secuencia completa de combate y regresión con la opción apagada.
- **Attack Slots F6.4:** piloto desactivado para Deku y Champes; concesión, liberación y alternancia pasaron pruebas dirigidas de transiciones. Falta combate autónomo prolongado, equidad bajo interrupciones/pausas y desactivar/reactivar el coordinador durante ataques. Una acción suspendida puede retener el permiso.
- **F6.3:** KEEP_UNCHANGED; las limitaciones de percepción y validación de posicionamiento permanecen. **F6.5:** perfiles documentados como objetivos de diseño, sin cambios de estadísticas.

Los parches F5 continúan separados y fuera de este cierre; no se infiere su integración. Las incidencias abiertas, incluidas EA-01, EA-09 y EA-13, no se cierran ni se consideran resueltas.
