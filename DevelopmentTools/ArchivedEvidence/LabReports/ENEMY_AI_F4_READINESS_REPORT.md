# Enemy AI 2.0 — F4.0-D.1: preparación del segundo punto de recuperación

**GO_F4_BASELINE_READY_TO_COMMIT**, limitado a crear un commit local de consolidación previa autorización; no autoriza F4.1. Auditoría realizada sin ejecutar Unity ni repetir pruebas. Las evidencias son resultados existentes, no una nueva ejecución.

## Git e integridad

- Rama `main`; HEAD `9cb6c775c1f2f2e8154ee177dbff2258f533b06b`, igual al punto anterior; índice vacío. Referencia local `origin/main` = `01b995f60043751ce30f4598a84036311565d8b4`; HEAD va un commit por delante y cero detrás **según esa referencia**, sin fetch ni comprobación de remoto actual.
- Respecto al punto anterior solo hay documentos rastreados modificados y archivos nuevos enumerados abajo; ningún archivo rastreado eliminado. `git diff --check` sin errores, con avisos de conversión LF/CRLF. Los archivos sin seguimiento se auditaron aparte del diff.
- No hay cambios rastreados en `Assets/`, `Packages/` ni `ProjectSettings/`; los únicos nuevos bajo `Assets/` son las herramientas Editor y sus `.meta` enumerados. Por tanto no aparecen diferencias en scripts de producción, `EnemyLocalClock`, prefabs, Animator, clips, escenas ni configuración funcional. No se modificaron ni revirtieron recursos.
- Escaneo de candidatos mediante patrones de rutas personales, claves privadas, credenciales comunes y asignaciones sensibles: sin coincidencias. Es un análisis heurístico, no garantía absoluta. Los diez scripts nuevos tienen `.meta` con GUID sintácticamente válidos y sin colisiones con los `.meta` bajo `Assets/`.

## Contratos y límites

| Contrato | Estado y frontera |
|---|---|
| Target Memory | GO: almacenamiento y operaciones caracterizadas; adquisición, decisiones, tiempos y políticas quedan en controladores. |
| Perception | GO limitado a primitivas, preservando orden, filtros y truncamiento; frecuencia física exacta y combinaciones no exhaustivas. |
| Spatial Queries | GO limitado a envoltorios específicos con buffer, orden y políticas originales; geometrías sintéticas y cobertura de escenas limitada. |
| EnemyLocalClock | GO para conservar/proteger el reloj; activación integrada por entrada real del jugador, todas las combinaciones y esperas de muerte no ejecutadas. |

F2 registra 124 PASS y F3 cuatro PASS complementarios; no se suman ni se presentan como resultados F4. Las evidencias F4 distinguen PASS, FAIL, INCONCLUSIVE, NOT_RUN, N/A y OBSERVED cuando corresponden. En particular `F4TargetMemoryDynamicFirst` conserva dos INCONCLUSIVE; las evidencias First registran ejecuciones previas, no se suman a las posteriores. El proyectil inicialmente inactivo no prueba movimiento; se conserva como histórico y la ejecución corregida aporta la observación válida. OBSERVED no equivale automáticamente a PASS. Ver caracterización para estados, límites y resultados individuales; no se afirma cobertura exhaustiva ni ausencia universal de defectos. No se ha autenticado criptográficamente el origen histórico ni reconstruido una ejecución.

EA-01 es decisión de diseño pendiente. EA-09 P2 provisional reproduce limitaciones de buffers en geometría sintética; no demuestra teletransporte inseguro completo en gameplay. EA-13 P2 provisional se reproduce con geometría sintética y colliders de prefabs reales alineados artificialmente; incidencia en escenas reales desconocida. Correcciones funcionales independientes. El reloj local permite 0; `EnemyProjectile` limita a 0,01 y `DamageableDummy` aplica su propio mínimo 0,01: conservar diferencias.

## Integridad de evidencias

Las tres copias F2/F3 versionadas coinciden con sus originales ignorados: `EnemyAICloseout` SHA-256 `679A4ACE7D27805AD2677D7A86AC8F30F5F1A6A1F8F033EC3E2EC5FFB449F1C1`; `EnemyAIPhase3Coverage` `CE38AC258CC7F5D5A27F8280F7FCBAD07050E682A5CAE5AAE79EE50C35E87018`; `EnemyAIValidationCoordinator` `DBC64BAA3D1D9BA64F437A327AF6B0909A51D9C008BE23C235EA621A7E57BFA2`. Las tres ya están en el commit anterior. Los SHA siguientes identifican los ficheros F4 nuevos; cuando consta original se comparó contenido íntegro con el archivo de `Logs/`. Los originales de primeras ejecuciones no encontrados quedan sin comparación, no invalidados. Los hashes no demuestran autoría ni resultados por sí solos.

| Evidencia F4 nueva | SHA-256 | Original actual idéntico |
|---|---|---|
| `Evidencias/EnemyAI/F4EnemyLocalClockFirst.evidence.txt` | `34B0941D3969DB734B95F3D65C0F1CF94E003A132314051AC4077D9E3511799E` | no localizado / inventario independiente |
| `Evidencias/EnemyAI/F4EnemyLocalClockPending.evidence.txt` | `3DB0F383A2B6A5F0003E234EC6574CBC0AFA4C2651D0D7D7B4C887D8AA147186` | Logs/EnemyAILocalClockPending.txt |
| `Evidencias/EnemyAI/F4EnemyLocalClockProjectile.evidence.txt` | `17164A357EF0ACDD2724446E96EB5D9277F6B7FF3BF0D6F81C8E89FEE19A90BF` | Logs/EnemyAILocalClock.txt |
| `Evidencias/EnemyAI/F4Perception.evidence.txt` | `B15A22D2C92660219273912110664B43E864037A5A52391CF32F4A5E0755F444` | Logs/EnemyAIPerception.txt |
| `Evidencias/EnemyAI/F4PerceptionClosure.evidence.txt` | `39D294744B2084693AAC408262996F2CE2D3F3AD7983DB1F3F47CD98F239C4D5` | Logs/PerceptionClosure.txt |
| `Evidencias/EnemyAI/F4PerceptionClosureFirst.evidence.txt` | `E31FFAAE1CEE18764A4A0AC8CB1C041E213BEAAAD8935BA45D20046AF0D84D27` | no localizado / inventario independiente |
| `Evidencias/EnemyAI/F4PerceptionFirst.evidence.txt` | `49382739F758ACFD9DF1DFB3702DE3522AB0A5859652F38C35AF98F923A72185` | no localizado / inventario independiente |
| `Evidencias/EnemyAI/F4SpatialClosure.evidence.txt` | `C90964C20E7174D2A6ADFBCC15B51A8697B2A93681705903E351F4B1207B13EB` | Logs/EnemyAISpatialClosure.txt |
| `Evidencias/EnemyAI/F4SpatialClosureFirst.evidence.txt` | `E815B18D41093B61815714941FB5E74D4B989A54804449B5D5FB208BCFE077CC` | no localizado / inventario independiente |
| `Evidencias/EnemyAI/F4SpatialRepresentative.evidence.txt` | `498C6CB73FCC168E350FB527A36C97B2F3B2206E7F6B99D3BD57846FA517F19C` | Logs/EnemyAISpatialRepresentative.txt |
| `Evidencias/EnemyAI/F4SpatialRepresentativeFirst.evidence.txt` | `E9A73E5C4F350E1CF62F7568842B5ADC9C01807D898D344E8C8E1A55A1B1C1B1` | no localizado / inventario independiente |
| `Evidencias/EnemyAI/F4SpatialSceneInventory.evidence.txt` | `6FBD41027ABFDF496FF0CAFA377F3E148CC275B7680411B5163432D71F668B5E` | Logs/EnemyAISpatialScenes.txt |
| `Evidencias/EnemyAI/F4SpatialStaticInventory.evidence.md` | `4AB25739685A6CC128666E47AAC3E199BB517492265B1DDFA40F783C8F7C5ED4` | no localizado / inventario independiente |
| `Evidencias/EnemyAI/F4TargetMemory.evidence.txt` | `9223415626036086F949BFDEFAF9D42306A80F414CF16BB9C67AF78B91CD5CC2` | Logs/EnemyAITargetMemory.txt |
| `Evidencias/EnemyAI/F4TargetMemoryClosure.evidence.txt` | `3A836468DA3683402642485D2E1B47568400008DAD73B14B7A968E311F6A6E0C` | Logs/MemoryClosure.txt |
| `Evidencias/EnemyAI/F4TargetMemoryDynamic.evidence.txt` | `AC1A250D87B23B808931BBA5134D742F815F71570F1DBF6C75F0E464327C4715` | Logs/EnemyAITargetMemoryDynamic.txt |
| `Evidencias/EnemyAI/F4TargetMemoryDynamicFirst.evidence.txt` | `248849A48FBA59434A5FD1DC22F344DDF9E366BA45C8527F88CB80B44BFCC7CB` | no localizado / inventario independiente |

No se encontraron hashes idénticos entre evidencias F4 nuevas; esto no descarta escenarios solapados. Las referencias de documentación se comprobaron por existencia, incluidos nombres abreviados resueltos en sus directorios; las afirmaciones antiguas se marcaron explícitamente como históricas, sin cambiar resultados.

## Manifiesto individual propuesto

**INCLUDE** — todos los archivos siguientes pertenecen a la caracterización, sus decisiones o este informe:

- `Assets/Editor/EnemyAILocalClockCharacterization.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAILocalClockCharacterization.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAILocalClockPending.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAILocalClockPending.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAIPerceptionCharacterization.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAIPerceptionCharacterization.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAIPerceptionClosure.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAIPerceptionClosure.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAISpatialClosure.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAISpatialClosure.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAISpatialRepresentative.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAISpatialRepresentative.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAISpatialSceneInventory.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAISpatialSceneInventory.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAITargetMemoryCharacterization.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAITargetMemoryCharacterization.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAITargetMemoryClosure.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAITargetMemoryClosure.cs.meta` — identidad Unity del validador correspondiente.
- `Assets/Editor/EnemyAITargetMemoryDynamic.cs` — herramienta dirigida de caracterización Editor.
- `Assets/Editor/EnemyAITargetMemoryDynamic.cs.meta` — identidad Unity del validador correspondiente.
- `AUDITORIA_ENEMY_AI.md` — actualización de riesgos y vigencia.
- `ENEMY_AI_F4_ARCHITECTURE.md` — referencia al estado posterior.
- `ENEMY_AI_F4_CHARACTERIZATION.md` — contratos, resultados y límites.
- `ENEMY_AI_F4_COMMIT_MANIFEST.md` — referencia al manifiesto vigente.
- `ENEMY_AI_F4_MIGRATION_PLAN.md` — puertas y vigencia del plan.
- `ENEMY_AI_F4_READINESS_REPORT.md` — auditoría y manifiesto de este punto.
- `Evidencias/EnemyAI/F4EnemyLocalClockFirst.evidence.txt` — ejecución anterior preservada con sus límites.
- `Evidencias/EnemyAI/F4EnemyLocalClockPending.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4EnemyLocalClockProjectile.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4Perception.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4PerceptionClosure.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4PerceptionClosureFirst.evidence.txt` — ejecución anterior preservada con sus límites.
- `Evidencias/EnemyAI/F4PerceptionFirst.evidence.txt` — ejecución anterior preservada con sus límites.
- `Evidencias/EnemyAI/F4SpatialClosure.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4SpatialClosureFirst.evidence.txt` — ejecución anterior preservada con sus límites.
- `Evidencias/EnemyAI/F4SpatialRepresentative.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4SpatialRepresentativeFirst.evidence.txt` — ejecución anterior preservada con sus límites.
- `Evidencias/EnemyAI/F4SpatialSceneInventory.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4SpatialStaticInventory.evidence.md` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4TargetMemory.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4TargetMemoryClosure.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4TargetMemoryDynamic.evidence.txt` — resultado o inventario persistente de F4.
- `Evidencias/EnemyAI/F4TargetMemoryDynamicFirst.evidence.txt` — ejecución anterior preservada con sus límites.

**EXCLUDE** — originales ignorados ya representados por evidencias versionables y salidas temporales regenerables:

- `Evidencias/EnemyAI/EnemyAICloseout.log` — original ignorado; copia versionada verificada.
- `Evidencias/EnemyAI/EnemyAIPhase3Coverage.log` — original ignorado; copia versionada verificada.
- `Evidencias/EnemyAI/EnemyAIValidationCoordinator.log` — original ignorado; copia versionada verificada.
- `Logs/EnemyAICloseout.analysis.md` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAICloseout.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAICloseout.log.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIInfrastructureCoordinator.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIInfrastructureCoordinator.partial.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIInfrastructureSelfTest.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAILocalClock.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAILocalClock.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAILocalClockPending.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAILocalClockPending.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIPerception.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIPerception.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIPhase3Coverage.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIPhase3Coverage.log.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAISpatialClosure.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAISpatialClosure.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAISpatialRepresentative.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAISpatialRepresentative.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAISpatialScenes.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAITargetMemory.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAITargetMemoryDynamic.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAITargetMemoryDynamic.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIValidationCoordinator.analysis.md` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIValidationCoordinator.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/EnemyAIValidationCoordinator.partial.log` — registro temporal o copia de trabajo; no se versiona.
- `Logs/F4AnimatorCompare.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/MemoryClosure.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/MemoryClosure.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Logs/PerceptionClosure.txt` — registro temporal o copia de trabajo; no se versiona.
- `Logs/PerceptionClosure.txt.partial` — registro temporal o copia de trabajo; no se versiona.
- `Library/`, `Temp/`, `UserSettings/`, `RecoveryBackups/`, `.codex-forest-archer-verify/` y proyectos IDE generados — caché, estado local o artefactos generados; no incluir recursivamente.

**REVIEW:** ninguno identificado entre los candidatos revisados; cualquier nuevo cambio, coincidencia sensible, falta de `.meta` o evidencia alterada requiere revisión antes del commit. Las rutas ignoradas no relevantes no se han inspeccionado exhaustivamente.

Mensaje propuesto: `test: consolidate Enemy AI F4 characterization baseline`. Preparar rutas explícitas solo tras autorización y revisar contenido e índice; no se ha preparado el índice ni creado commit.

## Condiciones para autorizar F4.1

1. Autorizar y crear el segundo punto de recuperación con el manifiesto revisado; verificar hash, índice y árbol.
2. Inventariar campos serializados, referencias y overrides del controlador piloto; fijar pruebas diferenciales y criterios de aceptación aplicables del plan y cada frontera caracterizada.
3. Mantener políticas existentes, capacidad y orden de buffers, fuentes temporales y límites de cobertura; tramitar EA-01 y eventuales correcciones EA-09/EA-13 por separado.
4. Obtener autorización específica para iniciar F4.1; este GO solo cubre la preparación documental del commit.
