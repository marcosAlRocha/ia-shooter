# Checklist de Profiler e Cena de Stress (Issue 6.1)

Meta do projeto: **60 FPS estáveis** no aparelho de referência (Redmi Note Pro 5G) e **GC Alloc = 0 B por frame** no combate
(`CLAUDE.md` §3). Este documento diz como conferir isso, o que já é verificado automaticamente e o que ainda precisa de um aparelho.

## 1. A cena de stress

`Assets/_Project/Scenes/StressScene.unity`, gerada por **`Vanguard/Setup/Stress`** (cópia da `MainScene` mais o `StressTestRunner`).
Rode o menu de novo sempre que a `MainScene` mudar: a cena é recriada a cada execução e não tem estado próprio.

| Item do backlog | Como o cenário garante |
| --- | --- |
| 100 soldados | `StressTestRunner.soldiers = 100` (teto visual). Há uma segunda rodada com 250 para provar que só 100 modelos aparecem e o dano é multiplicado por 2,5. |
| 300 projéteis | Minigun (12 tiros/s por soldado). O ar enche até o teto de projéteis do jogo, `VolleyMath.MAX_ACTIVE = 280` (pool de 300): o teste exige pelo menos 200 projéteis simultâneos e no máximo 300 (o pool). |
| 50 inimigos | 5 grupos de 10, vida enorme (não morrem) e parados em relação ao mundo. Entram no alcance da arma (25 m) por volta de 12 s e só alcançariam a tropa depois de ~32 s. |

A cena inicia sozinha (aquecimento de 14 s, medição de 10 s) e mostra no canto da tela `FPS`, `GC` (bytes por 0,5 s) e `Ativos` (objetos de pool).
No fim imprime no Console uma linha `[Stress] ...` com média e pior frame, bytes de GC, pico de objetos ativos e instâncias de pool no início e no fim.

> A `StressScene` **não** está no Build Settings (para não entrar no APK). Para testar em aparelho, adicione-a ao build de desenvolvimento (Issue 6.2).

## 2. O que é verificado automaticamente

Rodam em batchmode: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode` (e `EditMode`).
**PlayMode roda em batch com `-nographics`**; só a renderização com GPU trava.

| Verificação | Teste |
| --- | --- |
| 100 soldados visíveis, 50 inimigos vivos, projéteis perto do teto | `StressTests.Stress_100Soldiers_MinigunAndFiftyEnemies_StaysWithinLimits` |
| Acima de 100 soldados: 100 modelos e dano × `activeCount/100` | `StressTests.Stress_AboveVisualCap_KeepsOnly100ModelsAndScalesDamage` |
| **Nenhum `Instantiate` em combate**: o total de instâncias dos pools não cresce desde o início do combate | os dois testes acima (`poolInstancesStart == poolInstancesEnd`) |
| **GC Alloc = 0 B dos scripts do jogo**: todo `Update`/`LateUpdate`/`FixedUpdate` de cada componente ativo é chamado e medido com `GC.GetAllocatedBytesForCurrentThread` | `StressTests.Stress_100Soldiers_...` (`FindScriptAllocations`) |
| GC por frame do Profiler abaixo de 3 KB (guarda contra regressões grandes) | idem |
| A cena entregue roda sozinha até o relatório | `StressSceneRunTests.StressScene_RunsByItself_WithTheBacklogScenario` |
| A cena de stress está montada (Minigun, texto, 100 soldados, 50 inimigos) | `StressSceneTests` (EditMode) |
| Regras de portões, Fermat, visualCap, save e as 30 fases | `GateMathTests`, `FermatSpiralTests`, `SquadRulesTests`, `SaveSystemTests`, `StageAssetTests` (`AllShippedStages_AreValid`) |

### Por que dois níveis de GC

O contador "GC Allocated In Frame" do Profiler, dentro do Editor, **nunca é 0**: com o jogo parado no menu ele já marca ~350 B por frame
(Editor e Test Runner). Com o cenário completo ficou em ~1,0 a 1,7 KB por frame, e isolando:

- cada categoria de feedback (números de dano, partículas, tremor, som, vibração) custa no máximo ~100 B/frame;
- os rótulos de vida e o `HitFlash`, ~100 B/frame;
- **os scripts do jogo medem 0 B por frame**, cada um (inclusive `Projectile` ×180, `EnemyBase` ×50, `FloatingText` ×24) e as chamadas do caminho de acerto (`ApplyProjectileDamage`, `Feedback.Damage`, `Feedback.Impact`, `Sfx.Play`, `SetText`).

O resto vem da engine e do Editor, não do nosso código, e não é representativo de um build. Por isso a verificação de "0 B" usa a medição exata
por script, e o número do Profiler fica só como guarda. **O valor real de GC em build só se confirma no aparelho** (seção 3).

## 3. Checklist manual no aparelho (Issue 6.2)

Faça num **Development Build** com **Autoconnect Profiler**, sobre a `StressScene`, depois de 14 s (a medição já está no regime de acertos).
Como gerar e instalar o APK (`Vanguard/Build/Android (Dev + Stress)`) e usar o `adb`: ver `ANDROID_BUILD.md`.

- [ ] **FPS:** o texto na tela mostra 60 estáveis; no Profiler, CPU ≤ 16,6 ms por frame, sem picos recorrentes.
- [ ] **GC Alloc:** na janela *CPU Usage*, coluna *GC Alloc* do `PlayerLoop` em **0 B** por frame no combate (ignore o primeiro segundo da cena).
- [ ] **Sem coleta de lixo:** *Memory* → o contador de `GC.Collect` não sobe durante a medição.
- [ ] **Hierarquia (Deep Profile só se o item acima falhar):** ordene por *GC Alloc* e confirme que nenhum `Update` de `Vanguard.*` aparece.
- [ ] **Pools:** no `Hierarchy`, nenhum `Pool_*` ganha filhos durante o combate (o teste automático já cobre; aqui é conferência visual).
- [ ] **Render:** *Rendering* → `SetPass calls` e `Batches` baixos (GPU Instancing ativo, material único `VertexColor`); confirme também a configuração de sombras e de resolução (ajuste de qualidade da 6.2).
- [ ] **Memória:** *Memory Profiler* sem crescimento contínuo em 5 minutos de cena.
- [ ] **Térmica:** 5 minutos seguidos sem queda de FPS por aquecimento.
- [ ] **Resultado:** registre aparelho, build, médias e piores frames abaixo.

### Registro de medições

| Data | Onde | Soldados | Inimigos | FPS médio | Pior frame | GC por frame | Notas |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 2026-12-15 | Editor, batch `-nographics` (frame travado em ~16,7 ms) | 100 | 50 | n/a | 17 ms | scripts do jogo 0 B; Profiler ~1,0 a 1,7 KB (inclui ~350 B de piso do Editor) | pools estáveis, ~410 objetos de pool ativos |
| 2026-12-15 | **Redmi Note 13 Pro 5G** (2312DRA50G, SM7435, Android 16, 1220x2712), Development Build, `StressScene`, execução 1 (primeira logo após instalar) | 100 | 50 | **30** (33,41 ms) | 33,49 ms | 77 KB em 10 s | travada em 30 FPS: a compilação do app em segundo plano logo após a instalação e o aparelho vindo de uma sessão longa de jogo são os suspeitos; não se repetiu |
| 2026-12-15 | idem, execuções 2 a 5 (reabrindo o app) | 100 | 50 | **60** (16,71 a 16,72 ms) | 16,8 a 25,1 ms | 76 a 90 KB em 10 s (~0,15 KB por frame) | CPU da thread principal **9,6 a 11,2 ms**, GPU **~8,1 ms**: ambos cabem em 16,6 ms, com ~35% de folga de CPU; ~419 objetos de pool ativos, pools estáveis (1200 -> 1200); bateria a ~40 °C |
| 2026-12-16 | **Redmi Note 13 Pro 5G**, **build de produção** (`main` após #61 e #65), **fase 30 real** com Tropa Inicial e Poder de Fogo nível 30 (40 soldados, +150%), 3 rodadas de 18 s de combate | 34 a 40 | horda x3 + boss na barra | **59,8 a 59,9** (16,71 a 16,73 ms) | 17,07 a 17,10 ms nas rodadas 2 e 3; 33,4 ms em 2 frames na rodada 1 (provável início da fase) | não medido (produção, sem Profiler) | tempos de frame lidos do `dumpsys SurfaceFlinger --latency` (carimbos de apresentação): em 60 Hz com vsync o frame é sempre múltiplo de 16,7 ms, então prova que **não houve frame perdido**, mas não mostra a folga de CPU. Bateria 35,5 a 36,6 °C |
| 2026-12-16 | idem, fase 12 (save do jogador, 23 soldados, +35%) e fase 30 em partida mais longa | 23 a 40 | | 59,8 a 59,9 | 33,4 ms (1 frame) | | **Cuidado:** nestas duas capturas a tropa perdeu (arrastos simulados por `adb input swipe` não sobrevivem à horda) e a maior parte dos 70 a 80 s foi a tela de derrota. Só valem as 3 rodadas curtas acima. O boss não foi alcançado |

**Medido em 2026-12-16 (Issue 6.17):** no jogo real da fase 30, com a horda e o máximo de melhorias, o build de produção fecha **60 FPS sem frames perdidos** em 3 rodadas de 18 s. **Ainda não medido:** luta contra o boss (a tropa simulada morre antes), 5 minutos seguidos para a térmica e crescimento de memória. Método reproduzível: `dumpsys SurfaceFlinger --latency "<hash> SurfaceView[com.vanguard.projectvanguard/...](BLAST)#<id>"` (o nome sai de `dumpsys SurfaceFlinger --list`), juntando amostras de ~1 s, e capturas de tela no meio da partida para confirmar o combate.

## 4. Se o GC Alloc deixar de ser 0 B

1. Rode `StressTests` e leia a mensagem: ela lista os scripts que alocam (`Tipo.Update xN: B/frame`).
2. Suspeitos clássicos: `string`/`$"..."`/`ToString()` por frame, `new` em `Update`, `foreach` sobre interface ou `IEnumerable`, lambda que captura variável, `GetComponent`/`FindObject*`, `Debug.Log` por frame.
3. Para texto, use `TMP_Text.SetText(formato, número)` (sem string).
4. Se for `Instantiate` em combate (o teste de pools acusa), aumente o pré-aquecimento do pool em `StageDirector.RegisterPools` (inimigos: 64 para cobrir os 50 do stress).
