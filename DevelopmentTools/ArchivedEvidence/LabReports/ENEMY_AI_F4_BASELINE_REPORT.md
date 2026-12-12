# Enemy AI 2.0 — F4.0-B Consolidación

## Dictamen actualizado F4.0-B.2: GO para crear el commit, sujeto a autorización

La ruta personal de `VALIDACION_ENEMY_AI.md:131` se sustituyó por `.` (raíz del proyecto). La búsqueda de rutas personales, correos y patrones comunes de credenciales en candidatos textuales no detectó otros casos evidentes; no garantiza ausencia de información sensible. La validación F4.0-B.2 permite clasificar el Animator **INCLUDE dentro del alcance comprobado**. No se ha preparado el índice ni creado commit.

Estado: `main`, HEAD `01b995f60043751ce30f4598a84036311565d8b4`, igual a `origin/main` local, sin consulta remota; índice vacío. Diff rastreado: 3 archivos, 323 inserciones y 38 eliminaciones. `git diff --check` no detectó errores; Git advierte conversión LF a CRLF en dos scripts. El cambio de producción de Archer y el Animator son preexistentes y forman parte del árbol observado, no cambios de esta intervención. No se identificaron cambios ajenos entre los candidatos no ignorados; la autoría no se deduce de Git status.

## Manifiesto definitivo propuesto: incluir individualmente

```text
Assets/Art/EnemyAnimations/Forest/ForestArcher/Animations/ForestArcher.controller
Assets/Scripts/Gameplay/ForestArcherAI.cs
Assets/Editor/ForestArcherPlayModeValidator.cs
Assets/Editor/ChampesPlayModeValidator.cs
Assets/Editor/ChampesPlayModeValidator.cs.meta
Assets/Editor/EnemyAICloseoutValidator.cs
Assets/Editor/EnemyAICloseoutValidator.cs.meta
Assets/Editor/EnemyAICompilationRequest.cs
Assets/Editor/EnemyAICompilationRequest.cs.meta
Assets/Editor/EnemyAIInfrastructureSelfTest.cs
Assets/Editor/EnemyAIInfrastructureSelfTest.cs.meta
Assets/Editor/EnemyAIPhase3Coverage.cs
Assets/Editor/EnemyAIPhase3Coverage.cs.meta
Assets/Editor/EnemyAIValidationCoordinator.cs
Assets/Editor/EnemyAIValidationCoordinator.cs.meta
Assets/Editor/ForestArcherBackJumpRegression.cs
Assets/Editor/ForestArcherBackJumpRegression.cs.meta
Assets/Editor/ForestAssassinPlayModeValidator.cs
Assets/Editor/ForestAssassinPlayModeValidator.cs.meta
Assets/Editor/PlantPlayModeValidator.cs
Assets/Editor/PlantPlayModeValidator.cs.meta
AUDITORIA_ENEMY_AI.md
VALIDACION_ENEMY_AI.md
ESTABILIZACION_ENEMY_AI.md
ENEMY_AI_F4_ARCHITECTURE.md
ENEMY_AI_F4_MIGRATION_PLAN.md
ENEMY_AI_F4_COMMIT_MANIFEST.md
ENEMY_AI_F4_BASELINE_REPORT.md
Evidencias/EnemyAI/EnemyAICloseout.analysis.md
Evidencias/EnemyAI/EnemyAIValidationCoordinator.analysis.md
Evidencias/EnemyAI/EnemyAIValidationCoordinator.evidence.txt
Evidencias/EnemyAI/EnemyAICloseout.evidence.txt
Evidencias/EnemyAI/EnemyAIPhase3Coverage.evidence.txt
```

Los `.meta` de los archivos ya rastreados no están modificados y permanecen en HEAD. La inclusión de producción preexistente es necesaria para representar el árbol probado, sujeta a revisión del diff; no implica modificarla ahora.

## Exclusiones individuales y temporales

Se preservan pero se excluyen los originales ignorados `Evidencias/EnemyAI/EnemyAIValidationCoordinator.log`, `Evidencias/EnemyAI/EnemyAICloseout.log` y `Evidencias/EnemyAI/EnemyAIPhase3Coverage.log`, sustituidos en el manifiesto por copias idénticas `.evidence.txt`. `git check-ignore -v` identifica para cada uno `.gitignore:24:*.log`. No se cambió la regla ni se habilitó seguimiento global de Logs. Excluir también salidas regenerables de `Logs/`, solicitudes `.request`, informes `.partial`, `Library/`, `Temp/` y proyectos de verificación temporales; no se ha hecho inventario exhaustivo de ignorados ni se propone incorporarlos.

## Integridad SHA-256

Se comparó cada original con su copia en `Evidencias/EnemyAI/`; los hashes coinciden por pareja:

| Base del archivo `.log` / `.evidence.txt` | SHA-256 |
|---|---|
| EnemyAIValidationCoordinator | `DBC64BAA3D1D9BA64F437A327AF6B0909A51D9C008BE23C235EA621A7E57BFA2` |
| EnemyAICloseout | `679A4ACE7D27805AD2677D7A86AC8F30F5F1A6A1F8F033EC3E2EC5FFB449F1C1` |
| EnemyAIPhase3Coverage | `CE38AC258CC7F5D5A27F8280F7FCBAD07050E682A5CAE5AAE79EE50C35E87018` |

La búsqueda textual de patrones habituales de credenciales y rutas personales es heurística, no garantiza ausencia de secretos. Referencias a solicitudes y archivos parciales en código son rutas operativas, no archivos a incluir. Los informes históricos que mencionan `.log` siguen describiendo los originales; las copias anteriores preservan su contenido.

## Auditoría Animator F4.0-B.1

Único Animator modificado respecto a HEAD: `Assets/Art/EnemyAnimations/Forest/ForestArcher/Animations/ForestArcher.controller`. El `.meta` no está modificado: GUID del asset `e1e1a05a9a99aac41adc949283d536ce`, objeto principal `fileID: 9100000`. El prefab `Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab:138` referencia ese par. Los GUID de clips y sus `fileID: 7400000` son referencias a otros assets, no identificadores locales regenerados. Los anclajes YAML siguientes son fileID locales de subobjetos, distintos del GUID del asset:

| Objeto | HEAD → árbol actual |
|---|---|
| Idle | `3581673360310320938` → `1650704391451110063` |
| Attack | `-7899488137169113439` → `-7355994966201447729` |
| BackJump | `-2266291011185433719` → `-7516604670469857381` |
| Recovery | `-1899542370903513940` → `-3435572178979143895` |
| Hurt | `-4184988654943165447` → `1600052333724595190` |
| Death | `4239638038848209895` → `-5542620109460459875` |
| Base Layer, máquina | `7452390969339060696` → `8567539416146383349` |

La comparación por nombre muestra iguales asociaciones de clip, orden de estados, posiciones, configuración y default Idle; referencias locales `m_State`, `m_DefaultState` y `m_StateMachine` apuntan a los nuevos anclajes. No se observan cambios funcionales en el YAML comparado; sí hay cambio estructural de identidad serializada y orden de objetos. La búsqueda textual de ambos juegos de IDs y GUID en `Assets`, `ProjectSettings` y `Packages`, incluyendo prefabs, escenas, controllers, clips, scripts y `.meta`, encontró sólo las referencias internas actuales, el `.meta` y el prefab citado. No demuestra ausencia de referencias generadas dinámicamente, contenido binario o externo. No se detectaron referencias textuales rotas, pero no se garantiza resolución ni equivalencia en Unity.

`Assets/Editor/ForestArcherBuilder.cs:56` elimina y recrea el controller, lo que podría explicar IDs nuevos; no hay evidencia de que se ejecutara para este cambio. `VALIDACION_ENEMY_AI.md:174` lo registra como preexistente; `ESTABILIZACION_ENEMY_AI.md` confirma que se preservó. La procedencia histórica sigue desconocida; no es un defecto funcional demostrado.

## Validación F4.0-B.2

En la instancia existente de Unity 6000.5.10f1 se importó una copia temporal de HEAD con GUID independiente y se comparó con el controller actual mediante `AnimatorController` y `AssetDatabase`: `EQUAL=True` y el Animator del prefab Archer apunta al controller actual. Resultado detallado: `Evidencias/EnemyAI/F4AnimatorCompare.evidence.txt`. Ambas versiones tienen una capa, una máquina, Idle predeterminado, cero parámetros, seis estados con los mismos clips resueltos, cero transiciones, condiciones, behaviours, máquinas hijas y Blend Trees. Exit Time y duración no aplican al no existir transiciones. Se comprobaron los campos de estado y capa registrados en la evidencia; el diff YAML complementa la comparación. Los seis clips resolvieron rutas no vacías; la búsqueda estática de referencias se describe arriba. No demuestra equivalencia para contenido externo al proyecto ni todas las propiedades o situaciones posibles.

El único prefab con referencia directa hallada es `BasicEnemy_ForestArcher.prefab`. En el árbol actual pasaron el validador específico (nueve escenarios, incluyendo cancelación y restauración de escenas) y las nueve regresiones BackJump. Extractos: `Evidencias/EnemyAI/F4ArcherValidation.evidence.txt`. No se ejecutó una comparación funcional con HEAD ni la batería general. La evidencia apoya equivalencia funcional **en los escenarios y propiedades comprobados**, no universal.

SHA-256 antes y después idéntico para controller (`45AE7A22FDFC9CE48339D20DD6130D92DFE7DF4D5CB17C48F88B02ED8EE9711A`) y prefab (`FEE3CBCC55DC88F296ED1A641A293510F97EF1D51D7468E7D2D29F22CB44FD3E`); `git status` no mostró nuevos cambios rastreados. No se compararon hashes de todos los recursos originales, por lo que esa comprobación no es exhaustiva. La copia y el comparador temporales fueron retirados. La inclusión conserva el árbol probado; no implica que regenerar IDs fuera necesario. **INCLUDE** en este alcance.

Mensaje propuesto: `test: consolidate Enemy AI validation baseline and F4 plan`. Tras resolver los puntos del dictamen, verificar explícitamente los archivos y el diff del índice antes de crear cualquier commit con autorización. No se ha hecho commit ni push.
