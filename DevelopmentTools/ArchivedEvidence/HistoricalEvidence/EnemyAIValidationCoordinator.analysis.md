# Enemy AI — informe de la batería del 27/11/2026

Informe original y evidencia completa: `Logs/EnemyAIValidationCoordinator.log`. Unity 6000.5.10f1; compilación previa correcta y DLL de Editor posterior al coordinador. Los 14 prefabs se seleccionaron y los cuatro validadores anteriores terminaron.

## Recuento y duración

El informe contiene **132 registros de comprobaciones de primer nivel**: 121 ejecutados (120 PASS, 0 FAIL, 1 INCONCLUSIVE) y 11 NOT_RUN. Incluyen arranque, movimiento y los cuatro resultados agregados de validadores; no son 132 escenarios independientes. Además hay dos PASS de restauración. Los 11 mensajes PASS internos del validador Forest Archer se conservan en el informe original y no se suman de nuevo a los totales.

La suma de los 14 tiempos de caso es 147,15 s; los cuatro validadores añadieron 92,45 s, para 239,60 s acumulados. Desde la creación del primer informe parcial a las 11:27:05 hasta la escritura final a las 11:31:11 transcurrieron aproximadamente 246 s; este intervalo no incluye necesariamente toda la preparación anterior al primer resultado.

| Controlador / prefab | PASS | FAIL | INCONCLUSIVE | NOT_RUN | Duración central |
|---|---:|---:|---:|---:|---:|
| BasicEnemyAI / BasicEnemy | 8 | 0 | 0 | 1 | 3,72 s |
| BasicEnemyMeleeAI / Deku | 7 | 0 | 0 | 1 | 9,15 s |
| BasicEnemyMeleeAI / Champes | 7 | 0 | 0 | 1 | 16,89 s |
| BasicEnemyMeleeAI / Plant | 7 | 0 | 0 | 1 | 42,44 s |
| BugCrawlerAI / BugCrawler | 9 | 0 | 0 | 0 | 3,70 s |
| RangedEnemyAI / RangedEnemy | 12 | 0 | 0 | 1 | 7,70 s |
| RangedEnemyAI / Triple | 13 | 0 | 0 | 0 | 13,31 s |
| BurstTurretAI / BurstTurret | 7 | 0 | 1 | 3 | 5,93 s |
| FlyingEnemyAI / FlyingEnemy | 10 | 0 | 0 | 0 | 11,39 s |
| FlyingEnemyAI / FlyingEnemy02 | 10 | 0 | 0 | 0 | 11,33 s |
| FlyingEnemyAI / FlyingEnemy03 | 10 | 0 | 0 | 0 | 11,46 s |
| ForestAssassinAI / ForestAssassin | 3 | 0 | 0 | 1 | 2,51 s |
| BlinkMeleeAI / BlinkMelee | 10 | 0 | 0 | 1 | 5,12 s |
| ForestArcherAI / ForestArcher | 3 | 0 | 0 | 1 | 2,50 s |

Los validadores existentes aportaron otros cuatro PASS: Forest Archer 28,77 s; Forest Assassin 12,84 s; Champes 18,90 s; Plant 31,94 s. La tabla no los duplica. Champes observó cinco ataques con un evento de daño cada uno y al menos 1,9 s entre inicios. Forest Archer registró, entre otras pruebas, cadencia y disparos en ambos sentidos; los valores completos constan en el registro original.

## Resultado pendiente y atribución

- **BurstTurretAI, velocidad de proyectil — INCONCLUSIVE; causa indeterminada.** Se capturaron seis proyectiles y pasaron origen y dirección, pero `velocidad=False`. El template configura 6 unidades/s y la prueba admite 1 unidad/s de tolerancia. El informe no conserva velocidades individuales, tiempos de muestra ni la razón de ausencia o fallo de cada muestra: no permite atribuir el resultado a producción ni al montaje. La falta de trazas es una limitación concreta del validador. La ráfaga de tres, intervalos y cooldown sí recibieron PASS.
- **FAIL:** ninguno registrado; no hay fallos que atribuir como defectos de producción o del validador. Los PASS se limitan a las condiciones realmente observadas.
- **NOT_RUN:** cinco registros de recepción de daño en BasicEnemy, Deku, Champes, Plant y Blink; los validadores independientes de Champes y Plant sí ejercitaron daño. Dos registros genéricos de mecánicas de Forest Assassin y Forest Archer se delegaron a sus validadores existentes, ambos PASS. Cuatro registros son no aplicables: sincronización de ráfaga del RangedEnemy simple y tres comprobaciones de movimiento/daño de la torreta fija sin DamageableDummy. No se ha ejecutado daño a BasicEnemy, Deku o Blink en esta batería.

No constan excepciones, timeouts, errores de consola ni paradas por contaminación en el tramo de esta batería (`Editor.log` desde la línea 8464) ni en el informe. Los errores históricos anteriores del registro no se atribuyen a ella. El coordinador registró PASS en restauración inicial y final de escenas; el informe no contiene una comprobación independiente de ausencia final de todos los objetos persistentes tras el último validador, por lo que no se afirma más que la evidencia registrada.
