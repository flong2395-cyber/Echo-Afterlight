# F4.2-D — Manifiesto de consolidación

Dictamen `GO_F4_2_PERCEPTION_READY_TO_COMMIT` limitado a las pruebas registradas. Base `4f8531d44dacbbd39ccfdfd305f742d9f8f4d133`; mensaje propuesto: `refactor: extract shared enemy perception primitives`. Índice no preparado.

## INCLUDE

Rutas individuales y SHA-256 del contenido actual; el manifiesto se excluye de su propio hash:

- `Assets/Editor/EnemyAIPerceptionCharacterization.cs` — validador o ampliación para las variantes; SHA-256 `71A85A89C1B8C6FDCFA196740E92B647C544D9860C51C0A72A68523A464145F2`.
- `Assets/Editor/EnemyAIPerceptionClosure.cs` — validador o ampliación para las variantes; SHA-256 `302160D4595DF1509AAA236B5E9ECA362A6BF5062B4218D399A18A8DF0FEC3DE`.
- `Assets/Editor/EnemyAITargetMemoryDynamic.cs` — validador o ampliación para las variantes; SHA-256 `DDFDAABE037A6E861DF289731F20B3961F9EC99E888218A80CEB2C6286CFD71D`.
- `Assets/Editor/PerceptionModuleValidation.cs` — validador o ampliación para las variantes; SHA-256 `851CB3B0B8DFF66E353D3DDE38B4C82B9B02F1AA9853663BD21CD9945EA73EF0`.
- `Assets/Editor/PerceptionModuleValidation.cs.meta` — identidad Unity del script correspondiente; SHA-256 `790C4F49B4EA6C6649CFDD029E0DE115A40F1792F35C650DBDAB8830BBC42456`.
- `Assets/Editor/TripleRespawnValidation.cs` — validador o ampliación para las variantes; SHA-256 `D6C8CB2626603160C6E8DF58196CA9B47C38A1D18720566F6E3A023A233F6197`.
- `Assets/Scripts/Gameplay/BasicEnemyAI.cs` — integración autorizada en controlador; SHA-256 `32A7D5BE5EF3C701FB17C64C4647C51FE6E7C0043BEF659D3DD0A6A72FA5A299`.
- `Assets/Scripts/Gameplay/Perception.cs` — primitivas comunes de percepción; SHA-256 `3AA8FD53447717842DF3F2DECAD35A59DA5FD157DAD8279261E2233E6DB27F73`.
- `Assets/Scripts/Gameplay/Perception.cs.meta` — identidad Unity del script correspondiente; SHA-256 `C27E62FD731322FB35C38DA36D279B7D3058478F1A9D4EE791973A2B9C8133D4`.
- `Assets/Scripts/Gameplay/RangedEnemyAI.cs` — integración autorizada en controlador; SHA-256 `613BCB2BFB340E0246FDD558E071371CC12C5554C25D273DCD6A6EF3D0CC55BF`.
- `ENEMY_AI_F4_2_COMMIT_MANIFEST.md` — manifiesto individual; no aplicable: autorreferencia.
- `ENEMY_AI_F4_MIGRATION_PLAN.md` — actualización de puertas y límites; SHA-256 `29C57E8763B93ECFE706765581E621B7972B05601D26D27CA6BBC0CB14DD2102`.
- `ENEMY_AI_F4_PERCEPTION_REPORT.md` — arquitectura, resultados y límites; SHA-256 `37A84F8659E2309FCFA10AAF1FFE0BF6BBCD7F384BB98E27BBA76CC49C8A65A3`.
- `Evidencias/EnemyAI/F42BasicPerceptionClosure.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `D5CA622E0FE7299C0FD2D89EC0A9875588D52C410C27AD7DC9BF2C6ADC3A295D`.
- `Evidencias/EnemyAI/F42BasicPerceptionCombat.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `D6EA272BF4C1C63386FD5AC99823D78A18E518690257F44F1F761ECA898D747B`.
- `Evidencias/EnemyAI/F42BasicPerceptionCompilation.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `61D52EFA1863DDF2C4876C891F1A5A131FEBEE9006DF0E4E00124BF6053C9DCD`.
- `Evidencias/EnemyAI/F42BasicPerceptionIntegration.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `B15A22D2C92660219273912110664B43E864037A5A52391CF32F4A5E0755F444`.
- `Evidencias/EnemyAI/F42BasicPerceptionLifecycle.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `EED620AA85AA29B25F450835D478248E252C713F1783D9A9A002DB5B2E2C4FC7`.
- `Evidencias/EnemyAI/F42BasicTargetMemoryDynamic.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `98A71E421D2C0DDD65B85F4F811551BDB7952BFF441B7479D9595C564BE9B156`.
- `Evidencias/EnemyAI/F42JointPerception.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `6CC8FA78F087A87E3DA26E717EEEBF02FE016445D18265A31EB2F8007D773663`.
- `Evidencias/EnemyAI/F42JointPerceptionClosure.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `BA92D9ABF5D564D773A2E8EB58D33B3745A199C648A752E7B62EB20D9A9FA0A4`.
- `Evidencias/EnemyAI/F42JointRegression.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `4D8779A3AE5DC960003CE91F75B34BA68211084B9656941975B1A4963BA653F0`.
- `Evidencias/EnemyAI/F42JointTargetMemory.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `9CBE203A15CB2F8C832AC64069E4F164C5AEA5D6B6598A69F10EF598930FB6F2`.
- `Evidencias/EnemyAI/F42PerceptionModule.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `1B6C8916AEBF8B4CEC2B217A2975DD82C7FAC0BEF03E695FEF81ADC0B0BA12D6`.
- `Evidencias/EnemyAI/F42PerceptionModuleFirst.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `8A075C5954E2D8897FDF5F1EBF17C1A93897F6E8772A3C8EB7D68BB23415652B`.
- `Evidencias/EnemyAI/F42RangedPerceptionAllVariants.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `6CC8FA78F087A87E3DA26E717EEEBF02FE016445D18265A31EB2F8007D773663`.
- `Evidencias/EnemyAI/F42RangedPerceptionAllVariantsClosure.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `5AAA9C15F5767DDC330D5C22B67A9D17048861569969D128B67785D7539D3B67`.
- `Evidencias/EnemyAI/F42RangedPerceptionClosure.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `F2F8CD5340FB2D4A1B67CEBA042063BAFF35232B87A8E1A4FEF0D8434F852F7D`.
- `Evidencias/EnemyAI/F42RangedPerceptionCombat.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `32805DA7328AB9335DF1363BD819260F5625147313CD005AFD28833BA3DAE7B4`.
- `Evidencias/EnemyAI/F42RangedPerceptionCompilation.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `ACCF33FF903A33D59958187A0B98BAAB13B94C4A98B0C5B16470FCD815DE5C73`.
- `Evidencias/EnemyAI/F42RangedPerceptionIntegration.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `B15A22D2C92660219273912110664B43E864037A5A52391CF32F4A5E0755F444`.
- `Evidencias/EnemyAI/F42RangedPerceptionIsolation.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `53A8F92ABEC43830914C07B5A434E73C48E78DEEE8B443A6D728F8237CA02704`.
- `Evidencias/EnemyAI/F42RangedPerceptionTripleRespawn.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `EB803A4E0E5C50F9DD4F5DBA6BD4BD14260F4F49FE4C7118573A3E042DB02C7E`.
- `Evidencias/EnemyAI/F42RangedTargetMemoryAllVariants.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `16B28F128ECFCABBF943AD1770A86DB5FE117756EE211F1ABB3B51AA8255C280`.
- `Evidencias/EnemyAI/F42RangedTargetMemoryDynamic.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `BFC67ACEF45A4D5FDE0C3FFE7E41D5EC52D9892F3692997C2FD7B5DD04E8E32A`.
- `Evidencias/EnemyAI/F42TripleBurstAfterRespawn.evidence.txt` — evidencia persistente con su clasificación original; SHA-256 `36739B62FA4C4131AC39B690509A8301B4C5C5F9236DA1FAC981996310DFBE37`.

## EXCLUDE

- `Logs/`: registros temporales, parciales y solicitudes; las evidencias persistentes listadas son las versionables.
- `Library/`, `Temp/`, `UserSettings/`, `RecoveryBackups/`, `.codex-forest-archer-verify/`, proyectos IDE generados y demás ignorados: cachés, estado local o artefactos generados.
- `Evidencias/EnemyAI/EnemyAICloseout.log`, `Evidencias/EnemyAI/EnemyAIPhase3Coverage.log`, `Evidencias/EnemyAI/EnemyAIValidationCoordinator.log`: originales ignorados con copias históricas versionadas.

## REVIEW

Ningún candidato pendiente identificado; cualquier cambio nuevo requiere revisión. La frecuencia exacta de consultas y el impacto real de EA-13 permanecen sin determinar.

## Comprobaciones

Diff de producción revisado: módulo Perception nuevo y delegaciones en Basic/Ranged; sin otros controladores, TargetMemory, EnemyLocalClock, prefabs, Animator, escenas o configuración funcional modificados. Los scripts nuevos tienen `.meta`. El escaneo heurístico de secretos y rutas personales en candidatos no encontró coincidencias; no garantiza ausencia absoluta. `git diff --check` sin errores, con avisos de conversión de fin de línea. No se preparó el índice ni se realizó commit o push.
