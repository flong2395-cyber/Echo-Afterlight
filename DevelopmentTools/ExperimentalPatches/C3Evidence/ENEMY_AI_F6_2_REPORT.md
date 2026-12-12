# F6.2 — decisiones y validación

- Deku: KEEP_UNCHANGED. La FSM ya persigue, ataca, recupera y comprueba visibilidad; no se identificó un cambio justificable sin alterar agresividad o tiempos.
- Champes: opción `requireVisibleTargetToStartAttack`, desactivada por defecto, en BasicEnemyMeleeAI compartido. En persecución, evita iniciar ataque durante la gracia de visión si el objetivo está oculto; usa la consulta existente. Conserva alcance, hitbox, recuperación y reloj. No se modifican prefabs.
- Plant: KEEP_UNCHANGED. Comparte FSM móvil con Deku; una restricción territorial adicional impondría límites de persecución sin una configuración o comportamiento de referencia validado.
- Forest Assassin: KEEP_UNCHANGED. El controlador de laboratorio conserva su experimento F5 previo, separado de F6.2; no se propone una decisión nueva basada en información de objetivo sin una percepción visual validada. Producción sin modificar.

Play Mode: prefab real Champes, escenario temporal con objetivo y pared. Decisión invocada directamente durante persecución: piloto desactivado y objetivo oculto => Attack; activado y oculto => Chase; activado y visible => Attack. PASS acotado a la decisión. No se ha validado una secuencia completa de combate ni los prefabs Deku/Plant/Assassin en esta intervención.
