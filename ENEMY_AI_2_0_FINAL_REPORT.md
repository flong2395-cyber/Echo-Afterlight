# Enemy AI 2.0 — informe final

**Dictamen funcional: GO_F7_FT_03_REPRESENTATIVE_REGRESSION_COMPLETED. Cierre condicionado**, sujeto a la preservación y sincronización documental verificadas en la intervención de cierre. No equivale a una regresión exhaustiva, a una garantía de rendimiento ni a la integración de los experimentos. El usuario acepta el bloqueo operativo de integración asociado a F4.8 como limitación residual. Los resultados históricos FAIL, BLOCKED, INCONCLUSIVE y NOT_RUN conservan su alcance y no se convierten en PASS.

## Evolución F1–F7

| Fase | Resultado y alcance |
|---|---|
| F1 | Auditoría de nueve controladores, responsabilidades y riesgos EA; las hipótesis estáticas no son mediciones ni defectos funcionales demostrados. Fuente: `AUDITORIA_ENEMY_AI.md`. |
| F2 | Línea base histórica: 124 PASS, 0 FAIL, 0 INCONCLUSIVE y ocho NOT_RUN históricos, además de dos PASS de restauración. Se mantienen los criterios y excepciones de `VALIDACION_ENEMY_AI.md`; no se suman ejecuciones distintas. |
| F3 | Estabilización de la línea base y cuatro PASS complementarios para Assassin y Archer; no se sustituyeron automáticamente los NOT_RUN históricos. Ver `ESTABILIZACION_ENEMY_AI.md`. |
| F4 | TargetMemory y Perception integrados en Basic/Ranged; SpatialQueries en Blink/Assassin. EnemyLocalClock se mantiene; locomoción, combate y estados conservan sus políticas específicas. F4 se cerró condicionalmente; F4.8 híbrido permanece suspendido, sin convertir sus pruebas sintéticas en regresión integral. |
| F5 | Auditoría estática y experimentos de optimización; sin integración de las tres optimizaciones ni rendimiento acreditado. `baselineValid=false`; no existe baseline comparativa válida. |
| F6 | Champes F6.2 y piloto táctico Archer F6.1 permanecen experimentales, desactivados por defecto. Attack Slots y las demás optimizaciones siguen fuera de producción. Se conservan las decisiones KEEP_UNCHANGED y los resultados de alcance limitado, incluido el FAIL histórico de cadencia a 5 unidades con el piloto Archer. |
| F7 | FT-01/FT-02 ejercitaron Champes y Archer con prefabs reales y, después, Echo completo de `GameplayPersistent`; no existe prefab independiente de Echo en el proyecto. Su integración permanece bloqueada. FT-03 y su ejecución complementaria cubrieron representativamente nueve controladores y catorce prefabs de la base estable en escenarios acotados, sin regresiones relevantes observadas. |

## Regresión representativa F7

La ejecución parcial de FT-03 observó Basic, BugCrawler, Ranged, Triple y BurstTurret, y movimiento y muerte/respawn en tres Flying. Los seis prefabs inicialmente NOT_RUN se ejecutaron después con los cuatro controladores estables temporalmente restaurados y verificados frente a producción: Deku, Champes, Plant, Forest Assassin, Blink Melee y Forest Archer. El complemento observó daño por contacto para las tres variantes Flying con colliders habilitados y sin exclusión de colisión entre sus capas. En las ejecuciones registradas no se observaron excepciones.

Se observaron ataques y daño a Echo en los seis casos; Blink se comprobó sin solapamiento con Echo en suelo abierto y con intervalos de teletransporte próximos al cooldown de tres segundos. Archer disparó, efectuó BackJump y Recovery; tras daño letal fue destruido. Para las comprobaciones de muerte se aplicó daño directo al enemigo: no equivale a validar todos los ataques de Echo. No se cubrieron exhaustivamente obstáculos, geometrías, máscaras, eventos, estados, saturación, habilidades temporales ni todas las combinaciones de combate.

La correspondencia de los catorce prefabs con producción se verificó por SHA-256. Los controladores estables sustituidos temporalmente se cotejaron con producción y luego se restauraron desde copias verificadas; el laboratorio restaurado compiló y volvió a su escena. La batería parcial anterior se ejecutó en el laboratorio experimental, cuyos cinco controladores evaluados coincidían con producción tras normalizar finales de línea: no se acredita equivalencia exhaustiva del entorno completo. No se atribuye a producción una compilación que no se realizó.

## Estado de producción y límites

No se integraron Champes F6.2, Archer F6.1, Attack Slots ni las tres optimizaciones F5. El coordinador de producción registra callbacks con `InitializeOnLoad` y validadores dependientes de estado de sesión; la ausencia de solicitudes visibles no garantiza su inactividad durante una apertura/compilación. Este bloqueo queda aceptado como residual, sin recuperar F4.8.

`Prologue.unity` y el coordinador presentaban cambios de trabajo previos y quedan fuera del commit de cierre. En la comprobación de preservación, Prologue conservaba SHA-256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`; su igualdad no valida visualmente ni reatribuye las instancias existentes. EA-01 y las demás limitaciones constan en `ENEMY_AI_2_0_DEFERRED_REGISTER.md`; los experimentos y respaldos, en `ENEMY_AI_2_0_EXPERIMENTAL_MANIFEST.md`.
