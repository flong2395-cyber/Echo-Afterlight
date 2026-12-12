# F6.3 — evaluación de posicionamiento

- ForestAssassinAI: KEEP_UNCHANGED. Orden de candidatos y comprobaciones de aterrizaje existentes; selección alternativa requiere justificar percepción del objetivo y consecuencias geométricas. El archivo del laboratorio conserva el experimento F5 preexistente, no es la referencia de producción.
- BlinkMeleeAI: KEEP_UNCHANGED. Mantiene separación y comprueba destino de teletransporte; una nueva selección basada en posición actual sin percepción adicional no satisface la restricción de información. Conserva experimento F5 previo, no representa producción.
- RangedEnemyAI y Triple: KEEP_UNCHANGED. Ya existe banda de distancia preferida/mínima y persecución de última posición conocida al perder visión. No se demuestra una mejora adicional sin ajustar distancias o alterar movimiento.
- FlyingEnemyAI: KEEP_UNCHANGED. Mantiene distancia mínima y usa movimiento con comprobación espacial; sigue posición actual durante la gracia de visión. Cambiar esa limitación existente requiere diseñar y validar memoria, fuera de una mejora acotada de posicionamiento.

Sin cambios de comportamiento, parámetros nuevos ni consultas físicas adicionales. Sin pruebas de Play Mode F6.3; no se ha demostrado seguridad ni ausencia de oscilaciones en escenarios completos. EA-09 y EA-13 permanecen pendientes.
