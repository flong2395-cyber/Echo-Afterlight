# Personalidades de combate — F6.5

Niveles propuestos de diseño: 1 instintiva, 2 reactiva, 3 táctica, 4 adaptativa, 5 estratégica. No miden dificultad ni rendimiento. «Futuro» indica intención por diseñar, no una funcionalidad comprometida. Los pilotos experimentales están desactivados por defecto; no se asignan perfiles nuevos ni se cambian estadísticas. KEEP_UNCHANGED en todos los casos.

| Nombre visible | Nombre técnico / controlador | Personalidad y nivel objetivo | Capacidades actuales | Experimental | Limitaciones y futuro |
|---|---|---|---|---|---|
| Seed | Sin prefab o controlador identificado | Pasivo, instintivo; 1 | No acreditadas | — | Existencia y comportamiento por confirmar; futuro: definir interacción pasiva. |
| BugCrawler | `BugCrawler` / `BugCrawlerAI` | Instintivo; 1 | Locomoción, pausas y giros variables | — | Sin táctica colectiva acreditada; futuro: reacción ambiental si se justifica. |
| Basic Enemy | `BasicEnemy` / `BasicEnemyAI` | Reactivo; 2 | Patrulla, percepción, persecución y ataque | — | Reacciones sujetas a percepción y memoria existentes; futuro: ampliar respuesta contextual tras validación. |
| Deku | `BasicEnemy_Melee` / `BasicEnemyMeleeAI` | Agresivo; 2 | Persigue, ataca cuerpo a cuerpo y se recupera | F6.4 permisos colectivos optativos | Sin coordinación activa por defecto; futuro: validar presión en grupos. |
| Plant | `BasicEnemy_Plant` / `BasicEnemyMeleeAI` | Territorial; 2 | Patrulla, persecución y ataque circular | Puede usar opciones compartidas F6.2/F6.4, apagadas | No existe límite territorial específico acreditado; futuro: diseñar territorio. |
| Flying Enemy | `FlyingEnemy`, `FlyingEnemy02`, `FlyingEnemy03` / `FlyingEnemyAI` | Hostigador; 2 | Vuelo, persecución, distancia mínima y retorno | — | Durante gracia visual sigue posición actual; futuro: memoria visual validada. |
| Champes | `BasicEnemy_Melee_Champes` / `BasicEnemyMeleeAI` | Disciplinado; 3 | Lanza, persecución, ataque y recuperación | F6.2 ataque con visión; F6.4 permisos | Pilotos apagados; objetivo disciplinado no equivale a táctica validada en combate completo. Futuro: validar uso del alcance y grupos. |
| Ranged Enemy | `RangedEnemy` / `RangedEnemyAI` | Ofensivo; 3 | Proyectiles, distancia preferida, percepción y última posición conocida | — | No hay garantía de posicionamiento óptimo; futuro: evaluar adaptación sin seguimiento oculto. |
| Ranged Enemy Triple | `RangedEnemy_Triple` / `RangedEnemyAI` | Supresión ofensiva; 3 | Variante de ráfaga y posicionamiento compartido | — | Supresión es intención de diseño, no coordinación de grupo acreditada; futuro: validar ritmo y cobertura. |
| Burst Turret | `BurstTurret` / `BurstTurretAI` | Control de zona; 2 | Detección y ráfagas desde posición fija | — | Sin reposicionamiento; futuro: variantes de cobertura si se diseñan. |
| Blink Melee | `BlinkMelee` / `BlinkMeleeAI` | Impredecible; 3 | Patrulla, persecución, teletransporte y ataque | Parche F5 preexistente en laboratorio, no integrado en producción | La imprevisibilidad no implica anticipación; destino y percepción requieren validación. Futuro: opciones perceptibles. |
| Forest Archer | `BasicEnemy_ForestArcher` / `ForestArcherAI` | Prudente; 3 | Disparo, BackJump, recuperación y controles geométricos | F6.1 decisión táctica desactivada; parche F5 separado | Validación de oscilación y cooldown pendiente; no integra EnemyLocalClock (EA-01). Futuro: completar F7. |
| Forest Assassin | `BasicEnemy_ForestAssassin` / `ForestAssassinAI` | Oportunista; 3 | Persecución, teletransporte, ataque y recuperación | Parche F5 preexistente en laboratorio, no integrado en producción | Percepción y selección oportunista limitadas; futuro: validar información visible y destinos. |
| Forest Elite pesado | Sin prefab o controlador identificado | Dominante; 4 | No acreditadas | — | Futuro: definir capacidades, recursos y comportamiento. |
| Forest Elite delgado | Sin prefab o controlador identificado | Ágil; 4 | No acreditadas | — | Futuro: definir capacidades, recursos y comportamiento. |
| Rey Corteza | Sin prefab o controlador identificado | Estratégico; 5 | No acreditadas | — | Futuro: diseñar encuentros y decisiones estratégicas. |

Los controladores de Blink y Assassin presentes en el laboratorio contienen experimentos F5 previos: no se consideran equivalentes a una integración en producción. Los niveles 3–5 expresan objetivos, incluso cuando la implementación actual solo cubre parte de la personalidad. La identificación de elementos futuros se limita a los prefabs y scripts revisados, no acredita ausencia en otros recursos del proyecto.
