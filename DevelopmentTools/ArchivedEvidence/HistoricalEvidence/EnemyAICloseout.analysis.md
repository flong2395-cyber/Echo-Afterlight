# Cierre de comprobaciones pendientes — 27/11/2026

Fuentes: `Logs/EnemyAIValidationCoordinator.log`, `Logs/EnemyAIValidationCoordinator.analysis.md` y la traza numérica `Logs/EnemyAICloseout.log`. La herramienta aislada compiló en Unity 6000.5.10f1 (`Editor.log:9813`, Tundra build success); la DLL de Editor de las 11:44:22 es posterior al script de las 11:43:55. No se modificó el coordinador compartido ni se repitió la batería completa.

## BurstTurret: velocidad

El prefab `EnemyProjectile` configura **6,000 unidades/s**, cuerpo cinemático, gravedad 0 e interpolación desactivada. `EnemyProjectile.FixedUpdate` mueve mediante `MovePosition`; no asigna la velocidad configurada a `Rigidbody2D.linearVelocity`. En seis disparos reales, la dirección inicial fue (0,9921, -0,1257), `linearVelocity` inicial y observado fue (0,0000, 0,0000), y el desplazamiento físico observado desde el segundo paso fue (0,1190, -0,0151) por 0,0200 s: **6,000 unidades/s**. En los primeros pasos aún no se había aplicado el primer `MovePosition`, por lo que se observó 0. En hasta ocho pasos por proyectil, `speed` permaneció en 6 y `localTimeScale` en 1.

La repetición del criterio original de muestreo registró respectivamente **6,988; 5,623; 5,508; 5,874; 6,089; 5,567 unidades/s**, todas dentro de la tolerancia original de 6 ± 1. Resultado aislado: **PASS** para los seis disparos y sus muestras físicas. No se ha confirmado un defecto de producción en este montaje.

El resultado anterior `velocidad=False` no guardó tiempos ni velocidades individuales; su causa concreta no puede recuperarse. Existe una limitación comprobada del validador: una sola medición de aproximadamente 0,1 s, calculada desde el instante de activación y observada entre pasos físicos de 0,02 s, produjo valores entre 5,508 y 6,988 aunque los pasos físicos medidos eran de 6,000. Esto muestra sensibilidad a la sincronización, pero no demuestra cuál fue la causa del INCONCLUSIVE histórico. No se modificó su criterio.

Dos intentos iniciales de la herramienta aislada quedaron INCONCLUSIVE: Unity permaneció en el fotograma 1 y la espera de limpieza expiró; las escenas se restauraron. Era un defecto del arnés aislado, no evidencia contra la torreta. La versión corregida solicita el bucle del editor y activa temporalmente la ejecución en segundo plano; el informe final confirma que se restauró a `False`.

## Recepción de daño pendiente

Se aplicó `DamageInfo(1, Vector2.right, 1, 0,2)` una vez por instancia aislada. Los tres casos aceptaron el daño, emitieron un evento, mostraron knockback y stagger y recuperaron el control tras 0,60 s. Deku entró además en `Hurt`.

| Prefab | Salud antes → después | Resultado |
|---|---|---|
| BasicEnemy | 30 → 29 | PASS |
| BasicEnemy_Melee / Deku | 30 → 29 | PASS |
| BlinkMelee | 4 → 3 | PASS |

Tras cada caso se destruyeron las raíces temporales y no se detectaron persistentes nuevos. La configuración de escenas y la escena activa se restauraron con PASS. Se observaron cuatro casos aislados con PASS y sus comprobaciones de limpieza; no se cambió producción ni prefabs.

## Clasificación individual de los 11 NOT_RUN anteriores

| Registro original | Clasificación | Resolución |
|---|---|---|
| BasicEnemy / recepción de daño | Escenario pendiente de implementación en el flujo central | Implementado y PASS en prueba aislada. |
| Deku / recepción de daño | Escenario pendiente de implementación en el flujo central | Implementado y PASS en prueba aislada. |
| Champes / recepción de daño | Escenario omitido durante la ejecución central | El validador específico ejecutado en la batería comprobó daño y pasó. |
| Plant / recepción de daño | Escenario omitido durante la ejecución central | El validador específico ejecutado en la batería comprobó daño y pasó. |
| RangedEnemy simple / sincronización de ráfaga | Mecánica no aplicable | La sincronización de ráfaga no está habilitada. |
| BurstTurret / recepción de daño y muerte | Mecánica no aplicable | El prefab y controlador no implementan DamageableDummy ni muerte. |
| BurstTurret / movimiento | Mecánica no aplicable | Es una torreta fija. |
| BurstTurret / recepción de daño genérica | Mecánica no aplicable | Duplicado genérico de una mecánica no implementada. |
| Forest Assassin / mecánicas específicas en rama genérica | Escenario pendiente de implementación en la rama genérica | El validador especializado ejecutado pasó su propia cobertura, sin afirmar equivalencia exacta. |
| BlinkMelee / recepción de daño | Escenario pendiente de implementación en el flujo central | Implementado y PASS en prueba aislada. |
| Forest Archer / mecánicas específicas en rama genérica | Escenario pendiente de implementación en la rama genérica | El validador especializado ejecutado pasó su propia cobertura, sin afirmar equivalencia exacta. |

## Consolidación y dictamen

Sin duplicar las comprobaciones: de los 132 registros de primer nivel anteriores, el INCONCLUSIVE de velocidad se sustituye por el PASS aislado y tres NOT_RUN de daño por los nuevos PASS. El consolidado es **124 PASS, 0 FAIL, 0 INCONCLUSIVE y 8 NOT_RUN históricos**, más dos PASS de restauración de la batería anterior. De los ocho NOT_RUN, cuatro son no aplicables, dos fueron omitidos en la rama central pero cubiertos por validadores especializados, y dos siguen sin implementarse en la rama genérica de Archer y Assassin, con cobertura especializada alternativa. No se cuentan las mecánicas no aplicables como PASS ni se suman nuevamente los resultados especializados ya registrados.

**Dictamen: cierre condicionado, no aprobación integral automática de la fase 2.** Las tres pruebas de daño y la velocidad aislada han pasado; no hay defectos de producción confirmados por estas ejecuciones. Quedan la causa irrecuperable del INCONCLUSIVE histórico, la sensibilidad y falta de trazas del capturador original, y la imposibilidad de garantizar que los escenarios especializados equivalgan a todos los genéricos marcados NOT_RUN. La cobertura y las condiciones concretas de las pruebas deben aceptarse explícitamente antes de declarar una validación integral. No se repitió toda la batería, ni se modificaron producción, controladores, prefabs o escenas originales, ni se hicieron commits o push.
