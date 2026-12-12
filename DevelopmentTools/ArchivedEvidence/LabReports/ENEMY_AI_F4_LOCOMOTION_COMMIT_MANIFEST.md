# F4.5 — manifiesto de consolidación Locomotion

Dictamen: **GO_F4_5_LOCOMOTION_READY_TO_COMMIT_WITH_ACCEPTED_LIMITATIONS**. Decisión arquitectónica: NO_EXTRACTION_RECOMMENDED. HEAD `c3d68b793f6966d2c40797d976f1f6eaaa619f92`, rama `main`, índice vacío. Este manifiesto no autoriza preparar el índice ni hacer commit.

Recuento de archivos explícitos: **INCLUDE 88; EXCLUDE 16; REVIEW 0**. Los patrones excluidos de cachés y temporales no cuentan como archivos individuales. El propio manifiesto forma parte de INCLUDE sin hash autorreferencial.

Mensaje propuesto: `test: characterize enemy locomotion and document no-extraction decision`. Describe caracterización, pruebas de validadores y documentación; no describe una refactorización de producción.

## Archivos clasificados

| Clase | Ruta relativa | Tipo | Git | SHA256 | Relación y justificación |
|---|---|---|---|---|---|
| INCLUDE | `AUDITORIA_ENEMY_AI.md` | Documentación | M | `90E0FE32765D0DCCB12A2ACF2122F175C4EBB45CA7185FC26DCFEEAAC9A38A77` | Decisiones, historial e integridad F4.5 |
| INCLUDE | `ENEMY_AI_F4_ARCHITECTURE.md` | Documentación | M | `40D809CE6EA84620391AD315B4976051278616DA1C5335D01635305CF6893489` | Decisiones, historial e integridad F4.5 |
| INCLUDE | `ENEMY_AI_F4_MIGRATION_PLAN.md` | Documentación | M | `676DDB2A329936DF09412A743217494EB15308A6EC0971CFC202A23463BAA006` | Decisiones, historial e integridad F4.5 |
| INCLUDE | `ENEMY_AI_F4_LOCOMOTION_REPORT.md` | Documentación | ?? | `1657E5586736F31DFCB2611A8CF9576B414DCFC703307A409E9BCDFAE25FD94A` | Decisiones, historial e integridad F4.5 |
| INCLUDE | `ENEMY_AI_F4_PROLOGUE_INTEGRITY_REPORT.md` | Documentación | ?? | `0C46F5DE8FEC29C2D241901EC1908A14BB34C2CD09A1E79CC942E5DA1FD8A21D` | Decisiones, historial e integridad F4.5 |
| INCLUDE | `Assets/Editor/F45B1.cs` | Validador Editor | ?? | `CF315033EC2292A5439D517B8914D92AB671311A906F597752E3AD4861687416` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45B1.cs.meta` | Unity meta | ?? | `A6072084D2C18F5D208BC908607D2C9D2EE1547745C40B11795CDE0F4EE5D71C` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45B11.cs` | Validador Editor | ?? | `9EBBD453EDF54A67D7825FA7E75A38B71696553C59F226962A07115634F62C40` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45B11.cs.meta` | Unity meta | ?? | `AC7625DF5CC81DACD51E119BA0149D978C184D4A42E0DD7A06E2030E5612AF13` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45B11Audit.cs` | Validador Editor | ?? | `C38AA75F19E9C06581F3973FAD3ED8FBE28746CF31B82AF2230FB06C84365628` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45B11Audit.cs.meta` | Unity meta | ?? | `66A5C0456AB45C1D16328DB406C8B5267AB916B9363C57BD1561902B89CB13E0` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45B11Slope.cs` | Validador Editor | ?? | `C1F4033D01CDA55D927F556D53AD353BD9D527BC09DD29F789038C393786BB99` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45B11Slope.cs.meta` | Unity meta | ?? | `B6D821BE1C9D9448F19824835B49B9496F4EFBE8F7A37E71AC4FCA2356059FED` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Block.cs` | Validador Editor | ?? | `9AA0CB1CC610B1819149454351054B9DDBCE813BADFC3303A434D53D7D6443A6` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Block.cs.meta` | Unity meta | ?? | `D6A4DAE5750E3C9255CD46984A8E9DC91FE5134C9EF4401D2268655750796E8D` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45BlockAudit.cs` | Validador Editor | ?? | `1A11C9252AD25C1EEE370BBC20A2EA2FE33E01C46F826FC826AF36DACC1C09EA` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45BlockAudit.cs.meta` | Unity meta | ?? | `15729999C24B42BCD5299F47519BD05548938C7574A8A08632F842150E8F45C3` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Combat.cs` | Validador Editor | ?? | `07874BD1B072E4D0F150414D31C7BC3A629D3903C08F4D107E2226DCDA3D4FD9` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Combat.cs.meta` | Unity meta | ?? | `1EFA4378694D9D345498044AC5872D6C0AAE75243609E6BDF6B15B6622FB1455` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45CombatAudit.cs` | Validador Editor | ?? | `DAF78A3CB1C607C49ADB03C164C8B114567A8ADDC96EC669443FD8ED1D47B7F5` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45CombatAudit.cs.meta` | Unity meta | ?? | `CD612469B409E9C713769552B39275F50DDCCE3F2006020E7F6909D30E553992` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45CombatBasic.cs` | Validador Editor | ?? | `13B93F00F0EB26A85832169582E390B21366139F505DB5E0A7C0DCF0105472D8` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45CombatBasic.cs.meta` | Unity meta | ?? | `43CC2EFF3FCC78560F4D224995ECE2E0C0BD2628F92B118A2DC17BCB85C0ECD9` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Contact.cs` | Validador Editor | ?? | `6E9FD8CF09B9A852B2D07557C2D539A0DEAAD61F519F1DE132BDB28FD6FAEF50` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Contact.cs.meta` | Unity meta | ?? | `CCD09234618395F395497CA2D5445328F37BF8827190C6991A3DED791CB9ECB7` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45ContactAudit.cs` | Validador Editor | ?? | `77F72A9BFDFA6F7B99F13663CACD46C643A52E8E9A66D33D2F5948CB2AFE974F` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45ContactAudit.cs.meta` | Unity meta | ?? | `DA774863C87045210E7EE2CB9E9A4D668C6B92C6B3643155E3A67BF45451D6F4` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Final.cs` | Validador Editor | ?? | `6E127C7C844021F67F069B5B2D4A56CC85B4891DF10FFB6D7BC91B2E93E86C95` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Final.cs.meta` | Unity meta | ?? | `28A35860E348225FCE4B1362DABAF1216C2A3D754D858B70C0348EC8A2F32EC9` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45FinalAudit.cs` | Validador Editor | ?? | `1730740992D802690926836157BD3D55BF48F6729663DE784CF24491D4CB3A96` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45FinalAudit.cs.meta` | Unity meta | ?? | `D0A99C4FF6E23E2A127470A423A10E3304D23D2FABC7CDBCB39A3E955E6B9C9A` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Force.cs` | Validador Editor | ?? | `8B3A2D4A2B68A6BD0DFEAFC021776F18E2B7DD988F1A3C847EB41A84DD1B9870` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Force.cs.meta` | Unity meta | ?? | `95FDF01234244345F8C6971842C804FF8DBDC479B6AD762B574D2C4E9A9ACFC2` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45ForceAudit.cs` | Validador Editor | ?? | `FFA6FCEE7F3EE47800E2C21DFA674BBF0DD3BB087D0437209D6C01F845F74413` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45ForceAudit.cs.meta` | Unity meta | ?? | `5C8A2F2DF37C34482704EBE3A4F437B51D35D7F41B0FA832BC14DFA7491A7817` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45ForceFinish.cs` | Validador Editor | ?? | `DA875489F1181E7F1C7E0B465C79FBB11F8CE0DA169C00CD52C0F9EB8E152B82` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45ForceFinish.cs.meta` | Unity meta | ?? | `A539B08847157A9F0EE0442F9EE860896D9C8C8BE2DA98CBAA4356DB756972A1` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45ForceZero.cs` | Validador Editor | ?? | `0AE80966CA20F9236D0551B4F2132C085312E74B53CB9E7AE72010671040774C` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45ForceZero.cs.meta` | Unity meta | ?? | `7C0AE3CF8AB48E389B3B7595985C05A7F3136DE73285BAE1A3073C9850E05014` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Slope.cs` | Validador Editor | ?? | `E3FC2AAF9D462F9394C3037505CDD86E6EB20497D1FABF28DCDB67292CE00342` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Slope.cs.meta` | Unity meta | ?? | `7F92C8377006455FA24D48DFC6E05BBF96DB709AD806C0869FAA35118D1BB34F` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45SlopeAudit.cs` | Validador Editor | ?? | `981C4045A33AAD18258D628075AAB406653847D9B6BDD4E8D521E0441C725953` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45SlopeAudit.cs.meta` | Unity meta | ?? | `4D3A782521CDF7F5813F00FA156191ED7BE451136EA7048D8861C7941958E6F3` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45Turn.cs` | Validador Editor | ?? | `225B8422AD44F70A9A8C4E46818AA997583D73772212F50A6592F03AD6EF3D9E` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45Turn.cs.meta` | Unity meta | ?? | `4CDA4BF6AB50602550D7D7C1764B1F6553D442FDCA163852CD7D88EE80ED35AD` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45TurnAudit.cs` | Validador Editor | ?? | `FAAEBCDDF10D00E93310A189681FA8F49CA63613BA7A9EF96CAF7689826C6A7A` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45TurnAudit.cs.meta` | Unity meta | ?? | `589C9C34F4725650A7B7A00598D54539B7CC0DB8EE78D41AB0DC3EDB235CD18D` | GUID del validador Editor F4.5 |
| INCLUDE | `Assets/Editor/F45TurnClose.cs` | Validador Editor | ?? | `37120EFBA93F0B44878EB38F55BFF60E8A77D5977FF864649A0C8F0B87A51043` | Escenarios o auditoría de F4.5; dependencias y límites en informe |
| INCLUDE | `Assets/Editor/F45TurnClose.cs.meta` | Unity meta | ?? | `345B13DB110C7133644519F60E110958A7134F7C1A5EDE58F538D59E9346BF68` | GUID del validador Editor F4.5 |
| INCLUDE | `Evidencias/EnemyAI/F45B11FiltersInitial.evidence.txt` | Evidencia original | ?? | `D263CB12CC827741621889D868F56656406EA895C057B1AFA263787A69557016` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45B11FiltersInitial.validator.cs.txt` | Evidencia fuente | ?? | `BCEEB538A5FB168FF3AF790C94C668E05E2F01FE9C8083F2AC4CB328799EA375` | Instantánea de versión ejecutada; preservar resultado inicial |
| INCLUDE | `Evidencias/EnemyAI/F45B11Independent.evidence.txt` | Evidencia original | ?? | `0B4F24C62D0389CDA1953EFA089844208797732C178D97B0399C192375FEF6C1` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45B11Slope.normalized.evidence.txt` | Evidencia derivada | ?? | `DC5DA87F3B327C154DCA86B0030396939193DE20310004F716A52AD4E1053122` | Derivada portable; prefijo normalizado, comparación verificada |
| INCLUDE | `Evidencias/EnemyAI/F45B11Targets.evidence.txt` | Evidencia original | ?? | `A8A7A4EB2797AEF0D1BA4568B6BF31DC230903EA42A2BE9DC824746D679CE520` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45Block.evidence.txt` | Evidencia original | ?? | `6D5826ADE005B17ADD0FC9D1AC7753B3FF79D13227F10ECA90773E38531FD083` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45BlockIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45CombatBasic.evidence.txt` | Evidencia original | ?? | `40467419020A96C3167FBFFE599354C05CED40BF3DB42A9F4E2EAA76996C0684` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45CombatIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45CombatInitial.evidence.txt` | Evidencia original | ?? | `BDC746C22F551ED7F94F6A83BD1E1F35B4136893563463509568BE61F35F80BB` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45CombatInitial.validator.cs.txt` | Evidencia fuente | ?? | `B963FD3F5B6CF7D348A9FD3305FE3C55449324E3C7E87DF3BEE88E8A9BB29D0E` | Instantánea de versión ejecutada; preservar resultado inicial |
| INCLUDE | `Evidencias/EnemyAI/F45CombatTripleRetest.evidence.txt` | Evidencia original | ?? | `5450D0D6C40BB57495480B75D267B27C4423C06199273879F7A4CB166B263B0C` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ContactCalibration2.evidence.txt` | Evidencia original | ?? | `871AAE638A86827BFFDD7C60A692D4A34F97B8FD8BF167A2EFDD9A70D9C1BFEF` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| EXCLUDE | `Evidencias/EnemyAI/F45ContactCalibration2.validator.cs.txt` | Evidencia fuente original | ?? | `DD6EAB1081811A72BC44694036C951C61E71805C56E60DE8A2E711ACEA1A847C` | Instantánea original preservada; derivada whitespace incluida |
| INCLUDE | `Evidencias/EnemyAI/F45ContactCalibration2.normalized.validator.cs.txt` | Evidencia fuente derivada | ?? | `EB6E0DBA8C5BC0CA2D9DCA85F90B364164993B457EBEDE49D828C3D4C4321982` | Derivada reversible: eliminados solo CRLF finales sobrantes |
| INCLUDE | `Evidencias/EnemyAI/F45ContactIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ContactInitial.evidence.txt` | Evidencia original | ?? | `4961813E972A6E3BDE92085A5085001AF993A05C145E9910BA2CD814CCF8BF0A` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| EXCLUDE | `Evidencias/EnemyAI/F45ContactInitial.validator.cs.txt` | Evidencia fuente original | ?? | `C70B2774EF7A2FBA71BE01C8A3CC75BA51D3EF03D2132BE8C8B7DA31DD56E8D4` | Instantánea original preservada; derivada whitespace incluida |
| INCLUDE | `Evidencias/EnemyAI/F45ContactInitial.normalized.validator.cs.txt` | Evidencia fuente derivada | ?? | `65C12AB0B683EDC7D87690A91923201C0D06885306F2DD857470C18A07262836` | Derivada reversible: eliminados solo CRLF finales sobrantes |
| INCLUDE | `Evidencias/EnemyAI/F45ContactRetest.evidence.txt` | Evidencia original | ?? | `EE5B6965C29DA3A4C301CCBF9EA86C4A67BD51B61BE8D415151CAF084F28EDF5` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45FinalIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45FinalInitial.evidence.txt` | Evidencia original | ?? | `59DC87D10188043C8C1CEDF78267846CC06387ADADFF029B79D9674A7CF6325A` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45FinalInitial.validator.cs.txt` | Evidencia fuente | ?? | `BD6F99027D49CCE865C079EEE47206C960FF48FAB18084C0060C5692E54637D3` | Instantánea de versión ejecutada; preservar resultado inicial |
| INCLUDE | `Evidencias/EnemyAI/F45FinalRetest.evidence.txt` | Evidencia original | ?? | `7EA706FCE54BDED18B07F5FD5506D183104E496F497AF02000E0EC02EED5D210` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ForceFinish.evidence.txt` | Evidencia original | ?? | `73AB503454B325E87D7F9EB9D09647C1B844674105C0FA4584A7275181700FAF` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ForceFinishIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ForceIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ForceInitial.evidence.txt` | Evidencia original | ?? | `DF6755DD3E12F5FF97AB13607AFBFCE6DE6957A2A313C80F2446234B7F9BA2EE` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45ForceZero.evidence.txt` | Evidencia original | ?? | `02A0A308A878B65A2E175D4629605DB0702BEC89FCA7691BB689D86B2B3A6C54` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45SlopeIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45SlopeInitial.evidence.txt` | Evidencia original | ?? | `ADEA2E66580BD5477E397966CABAC49F2EF215C21A5F6447B9C802950D262BA5` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45SlopeInitial.validator.cs.txt` | Evidencia fuente | ?? | `284AF821C9E8E174F9E684E903D196EACCB21A77119C682D620AF9D77BEC91BE` | Instantánea de versión ejecutada; preservar resultado inicial |
| INCLUDE | `Evidencias/EnemyAI/F45SlopeRetest.evidence.txt` | Evidencia original | ?? | `8EF5588C9FDB8DD1B9944A3F0BD53392B9DCC4D29396C1B86924884097188D09` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45TurnClose.evidence.txt` | Evidencia original | ?? | `282B583E713DEC70874E4B6C84A40AA39FFC8C3C6BC97B78649424C08FB76A56` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45TurnCloseIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45TurnIndependent.evidence.txt` | Evidencia original | ?? | `65DAF6CB014D2B9A32E69916AC2EF1A84D638F1725CD4DA13CDBD74768C06928` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45TurnInitial.evidence.txt` | Evidencia original | ?? | `EC0FE24A4C5E2A94FE77438EA5ECDE3DB03367FA900EEF46B278E88F977C13E9` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `Evidencias/EnemyAI/F45TurnInitial.validator.cs.txt` | Evidencia fuente | ?? | `784F5C69168ACD1E5FCBD9D9AE948E4D8F702D3E0DC3DC38A270BB5CE0EAA374` | Instantánea de versión ejecutada; preservar resultado inicial |
| INCLUDE | `Evidencias/EnemyAI/F45TurnRetest.evidence.txt` | Evidencia original | ?? | `0FD2FAADFACEC11A9C3C4E63F21C1B6461278B7D65106252563C256312AA67FA` | Ejecución, repetición o auditoría F4.5; hash histórico verificado |
| INCLUDE | `ENEMY_AI_F4_LOCOMOTION_COMMIT_MANIFEST.md` | Manifiesto | ?? | — | Clasificación F4.5; sin hash autorreferencial |
| EXCLUDE | `Assets/Scenes/Prologue.unity` | Escena | M | `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA` | EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED; referencia protegida |
| EXCLUDE | `Evidencias/EnemyAI/F45B11Slope.evidence.txt` | Evidencia original | ?? | `A4764EF78E9533CBD6E0284D205541F2894B5B5BEBC2C4EC0A7895936FF068B1` | Original con ruta personal; derivada portable incluida |
| EXCLUDE | `Evidencias/EnemyAI/F44B21Initial.evidence.txt` | Evidencia original | ?? | `FAA9D70C24179FB8242D4132C9F821CE73F74D998938C6D946108B9BE49EBA20` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B21Retest.evidence.txt` | Evidencia original | ?? | `55AB5117DA6B82ED5BCD3DEBD8A52539CBCEA863157C8A2ECF94CA089EE04BEC` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B3Initial.evidence.txt` | Evidencia original | ?? | `F752501798EF86F79ABA49B1BBB703CC779E656E60D5372C71BFF98B11EE1ED8` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B3Retest.evidence.txt` | Evidencia original | ?? | `22677C942DFEF570595F64F473A170E6C937A4501DCC31574B96DA25005CCA28` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B3ZeroClock.evidence.txt` | Evidencia original | ?? | `566D08B15A146EF72981FC1BAEFDBBCA53888232B3A9CAC4EC4AA55D8D872AF5` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B41Events.evidence.txt` | Evidencia original | ?? | `6649C0812BF687972C60D20A8DFCD5C3CDCAC67578F7C7C418C43A1318D69DD8` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B41Fallback.evidence.txt` | Evidencia original | ?? | `1033CBA115B9447F6269B4AE7F749F399FC6CCFB3F2AA15ACA9414F217ABE209` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B41Initial.evidence.txt` | Evidencia original | ?? | `723EF6A892EB1FA1CE0CDD84444760D117C8B6DC145839294EB948CBC728583C` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B42Causal.evidence.txt` | Evidencia original | ?? | `DB82F9A760E657836173303B55F7DDFCCFC22529091FE7684B5D68E76557F01D` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B4Initial.evidence.txt` | Evidencia original | ?? | `DF9C2F9D4AE8A66E59E99BE23EAB9572F4FD786514F534F3496F465DAB76075D` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F44B4Retest.evidence.txt` | Evidencia original | ?? | `FC77DE53057964A41FED99C557FA97ADB702AFDA22010B34E3EF735A829D6ED4` | Original F4.4 protegido; hash cotejado con manifiesto anterior |
| EXCLUDE | `Evidencias/EnemyAI/F45B1Initial.evidence.txt` | Evidencia original | ?? | `AA8472D53490EBD51686418D18249927AA3B6AAAFF331CB575D0E1B0835FEFF8` | Original protegido con ruta personal; derivada portable incluida |
| INCLUDE | `Evidencias/EnemyAI/F45B1Initial.normalized.evidence.txt` | Evidencia derivada | ?? | `47B67444DBD2AF1A1F79CE1610B8611B4AEDCB8CD7F2C15A7992FC17B9037A3E` | Derivada portable de F45B1Initial; una sustitución y reconstrucción exacta verificada |

## Exclusiones por categoría

`Library/**`, `Temp/**`, `Logs/**`, cachés, archivos de solicitud/salida temporales, binarios generados y recursos ajenos a F4.5: EXCLUDE por categoría, no inventariados individualmente ni incluidos en el recuento. Ningún archivo de esas categorías pertenece al conjunto INCLUDE. La revisión de estado Git no equivale a enumerar cada archivo ignorado.

## Verificaciones y bloqueos

- Producción rastreada respecto a HEAD: sin diferencias salvo Prologue, exclusión autorizada. Módulos, controladores, Gameplay, prefabs, Animator, clips, configuración y demás escenas sin diff rastreado; no se inspeccionó contenido de cachés ignoradas como si fuera producción.
- 39 evidencias F4.5 cotejadas por nombre y SHA256 con el informe; 11 originales F4.4 cotejados con su manifiesto. F45B11Slope derivada cotejada con sustitución exclusiva del prefijo de repositorio; no se modificaron originales. Resultados y repeticiones históricas preservados.
- 22 fuentes Editor y 22 meta, todos presentes; GUID internos distintos entre los 22 meta. Cada hash de fuente aparece en el informe. El assembly Editor disponible tiene fecha posterior a todas las fuentes; evidencias históricas registran compilación/ejecución y limpieza. La fecha no prueba criptográficamente el contenido del assembly ni se realizó compilación nueva. Los validadores se activan mediante solicitudes locales y crean escenas temporales; dos generan rutas absolutas en logs si se vuelven a ejecutar. No se hallaron llamadas de guardado de prefabs/escenas en la búsqueda dirigida; la restauración documentada tiene los límites de cada ensayo.
- Escaneo textual heurístico de candidatos: patrones de rutas personales y credenciales habituales; las dos rutas personales están clasificadas arriba. No se hallaron credenciales coincidentes, pero no se afirma ausencia absoluta de secretos. No se incluyeron los archivos con ruta personal. No se autoriza modificar ni normalizar originales.
- La revisión anterior no detectó líneas vacías finales adicionales: `git diff --cached --check` identificó 12 archivos. Se corrigieron exclusivamente finales de validadores y se preservaron las dos instantáneas originales con derivadas reversibles; `git diff --cached --check` devolvió 0 tras preparar las correcciones; debe repetirse después de cualquier cambio adicional del índice o manifiesto.
- REVIEW resuelto: F45B1Initial original EXCLUDE; derivada portable INCLUDE. Una sustitución del prefijo, comparación reversible byte a byte y SHA256 reconstruido igual al original. No quedan bloqueos de revisión identificados.
- Prologue permanece EXCLUDE / UNKNOWN_ORIGIN / USER_RETENTION_APPROVED, SHA256 `E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA`. Las incidencias y cierres condicionados permanecen abiertos; C/D son N/A, no PASS.
- No se ejecutó Unity, no se preparó el índice y no se hizo commit ni push.
- Ocho auditores independientes registran su hash en el informe, pero no lo incrustan en la salida: F45B11Audit, F45BlockAudit, F45CombatAudit, F45ContactAudit, F45FinalAudit, F45ForceAudit, F45SlopeAudit y F45TurnAudit. La asociación con ejecución es documental y temporal; no es prueba criptográfica directa del assembly. Esta limitación histórica se acepta arquitectónicamente; no es PASS criptográfico ni atribución de hashes actuales a ejecuciones anteriores.
- F45B1Initial: SHA256 original y reconstruido `AA8472D53490EBD51686418D18249927AA3B6AAAFF331CB575D0E1B0835FEFF8`; derivada `47B67444DBD2AF1A1F79CE1610B8611B4AEDCB8CD7F2C15A7992FC17B9037A3E`; una sustitución del prefijo, equivalencia reversible byte a byte; BOM, codificación y finales de línea conservados.

## F4.5-F.1 — correcciones autorizadas de whitespace

Cada cambio elimina exclusivamente los CRLF finales indicados, conservando un CRLF final; agregar esos bytes al resultado reconstruye el original exactamente. Las dos instantáneas originales quedan EXCLUDE y sus derivadas INCLUDE. Los hashes anteriores de validadores identifican las fuentes compiladas históricamente; los nuevos hashes identifican la versión sin líneas vacías, sin cambio semántico. No se recompiló.

| Ruta original | Ruta final | SHA256 anterior | SHA256 final | Bytes retirados en hexadecimal |
|---|---|---|---|---|
| `Assets/Editor/F45BlockAudit.cs` | `Assets/Editor/F45BlockAudit.cs` | `D87FA8AB9914B62B8B1E2D7241BC654A8734377F206AE207CC80F7C44F9CF98F` | `1A11C9252AD25C1EEE370BBC20A2EA2FE33E01C46F826FC826AF36DACC1C09EA` | `0D-0A` |
| `Assets/Editor/F45Combat.cs` | `Assets/Editor/F45Combat.cs` | `C09FBF590A7CC2F610494F2D0BAD51ED547D2415EC2B3ABA8695F46A0BFA17C7` | `07874BD1B072E4D0F150414D31C7BC3A629D3903C08F4D107E2226DCDA3D4FD9` | `0D-0A` |
| `Assets/Editor/F45CombatAudit.cs` | `Assets/Editor/F45CombatAudit.cs` | `AF297C07E47C5DA67D8D46F02F09552226EA278040393BE503B62996CF667FAA` | `DAF78A3CB1C607C49ADB03C164C8B114567A8ADDC96EC669443FD8ED1D47B7F5` | `0D-0A-0D-0A-0D-0A-0D-0A` |
| `Assets/Editor/F45CombatBasic.cs` | `Assets/Editor/F45CombatBasic.cs` | `B821E981AE1288BF5924B6675FCF215765D1AD17818B44A5E6EC8E11FC532F53` | `13B93F00F0EB26A85832169582E390B21366139F505DB5E0A7C0DCF0105472D8` | `0D-0A-0D-0A` |
| `Assets/Editor/F45Contact.cs` | `Assets/Editor/F45Contact.cs` | `3A18F818E0EAA3DD5B5A8ED8D441DD708F1377BCC9831F288898B96E4FF3DE2C` | `6E9FD8CF09B9A852B2D07557C2D539A0DEAAD61F519F1DE132BDB28FD6FAEF50` | `0D-0A-0D-0A-0D-0A-0D-0A` |
| `Assets/Editor/F45ContactAudit.cs` | `Assets/Editor/F45ContactAudit.cs` | `4762E3251EF00D73741C337FE3DE37B9D752801AA3D09E81914F77B247CC44DA` | `77F72A9BFDFA6F7B99F13663CACD46C643A52E8E9A66D33D2F5948CB2AFE974F` | `0D-0A-0D-0A-0D-0A` |
| `Assets/Editor/F45Final.cs` | `Assets/Editor/F45Final.cs` | `09303DE34CA17C996B1F78DCBBEB403A682DCB019AE19A7B0C67A52F1EB8FDEE` | `6E127C7C844021F67F069B5B2D4A56CC85B4891DF10FFB6D7BC91B2E93E86C95` | `0D-0A` |
| `Assets/Editor/F45FinalAudit.cs` | `Assets/Editor/F45FinalAudit.cs` | `23B5BD48217F507ED9F00D4E7427A36F09CCBBB17D280B1B88FD7B98CAAA51BC` | `1730740992D802690926836157BD3D55BF48F6729663DE784CF24491D4CB3A96` | `0D-0A-0D-0A-0D-0A-0D-0A-0D-0A` |
| `Assets/Editor/F45Slope.cs` | `Assets/Editor/F45Slope.cs` | `D1F3A0747DDD8DB7CE637FA719A13BF66030DB358FCD68FDB22C12B1D913B6CF` | `E3FC2AAF9D462F9394C3037505CDD86E6EB20497D1FABF28DCDB67292CE00342` | `0D-0A` |
| `Assets/Editor/F45SlopeAudit.cs` | `Assets/Editor/F45SlopeAudit.cs` | `19DF4A1E87A7AA10254DD9E6D75D450E8798E2C12636F07757ABD02C19D8D4FA` | `981C4045A33AAD18258D628075AAB406653847D9B6BDD4E8D521E0441C725953` | `0D-0A-0D-0A` |
| `Evidencias/EnemyAI/F45ContactCalibration2.validator.cs.txt` | `Evidencias/EnemyAI/F45ContactCalibration2.normalized.validator.cs.txt` | `DD6EAB1081811A72BC44694036C951C61E71805C56E60DE8A2E711ACEA1A847C` | `EB6E0DBA8C5BC0CA2D9DCA85F90B364164993B457EBEDE49D828C3D4C4321982` | `0D-0A-0D-0A-0D-0A` |
| `Evidencias/EnemyAI/F45ContactInitial.validator.cs.txt` | `Evidencias/EnemyAI/F45ContactInitial.normalized.validator.cs.txt` | `C70B2774EF7A2FBA71BE01C8A3CC75BA51D3EF03D2132BE8C8B7DA31DD56E8D4` | `65C12AB0B683EDC7D87690A91923201C0D06885306F2DD857470C18A07262836` | `0D-0A-0D-0A` |

Las comparaciones reversibles se realizaron en memoria y coincidieron byte por byte antes de escribir; no se modificaron las instantáneas originales. Recuentos: 88 INCLUDE, 16 EXCLUDE, 0 REVIEW.
