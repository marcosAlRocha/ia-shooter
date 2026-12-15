# Backlog do Projeto: Project Vanguard (Unity 6 URP)

## Entregável (Definição de Pronto)
**APK Android assinado** com:
- **30 fases** jogáveis (3 atos + boss cada), geradas de forma data-driven (ver Issue 3.4), fácil de acrescentar novas.
- 4 armas (Rifle, Shotgun, Minigun, RocketLauncher), portões matemáticos e evolutivos, barris, blindados, obstáculos e boss.
- Meta-progressão com 3 upgrades permanentes + save em JSON.
- **60 FPS estáveis** no aparelho de referência (definir na Issue 6.2) com 100 soldados visíveis, ~300 projéteis e ~50 inimigos.
- Zero alocação de GC no loop de combate.

## Decisões Tomadas
| Tema | Decisão |
|---|---|
| Engine | Unity 6 + URP + Input System + TextMeshPro |
| Plataforma | Android (iOS fora do escopo desta entrega) |
| Fases | 30 fases, configuradas por `StageConfigSO` gerados por ferramenta de Editor |
| Trabalho no Editor Unity | Claude gera **scripts de Editor** (`Assets/_Project/Scripts/Editor/`) que montam prefabs, SOs, layers e cena. O usuário apenas executa os menus `Vanguard/...` |
| Arte | Modelos low-poly gerados via **Blender (scripts Python `bpy`, headless)** com Vertex Colors, exportados em FBX. Kenney apenas como complemento. Ver Issue 4.1 |
| Animação em massa | **Sem `Animator`/`SkinnedMeshRenderer` nos soldados** (não suportam GPU Instancing e custam caro em mobile). Animação procedural por código (bobbing, recuo ao atirar) e queda/morte por scale/tween |
| Material | Material único com Vertex Colors (SRP Batcher + `enableInstancing = true`), em vez de atlas 256x256 obrigatório |

## Pendências de Definição (responder antes do M2)
- Modelo/faixa do aparelho Android de referência para os 60 FPS.
- Regras de jogo ainda sem número: ver "Regras de Balanceamento" na Issue 2.3.

---

## Epic 1: Fundação e Tooling
**Milestone:** M1 - Foundation & Tooling

### Issue 1.1: Repositório, Projeto Unity 6 e Contexto Claude Code
- **Labels:** `setup`, `documentation`, `priority:high`
- **Descrição:** Git, `.gitignore` Unity, Git LFS, projeto Unity 6 URP em retrato e pastas `Assets/_Project/...`.
- **Subtasks:**
  - [ ] `git init`, remote `marcosAlRocha/ia-shooter`, `.gitignore` Unity, `.gitattributes` com LFS (`*.fbx`, `*.wav`, `*.mp3`, `*.png`, `*.psd`).
  - [ ] Criar projeto Unity 6 (template URP) na raiz do repo.
  - [ ] Game View 1080x1920; Player Settings: orientação retrato fixa, Android, IL2CPP, ARM64.
  - [ ] Criar hierarquia de pastas (incluir `Scripts/Editor`, `Tests/EditMode`, `Tests/PlayMode`, `Art/Blender` com scripts `.py` fora de `Assets` ou em `Art/`).
  - [ ] Atualizar `CLAUDE.md` com as pastas novas e as decisões da tabela acima.
- **Critério de aceite:** projeto abre sem erros; push inicial feito; `CLAUDE.md` na raiz.

### Issue 1.2: Script de Editor: Layers, Collision Matrix e Cena Base
- **Labels:** `setup`, `editor-tooling`, `priority:high`
- **Descrição:** Menu `Vanguard/Setup/Project` que cria layers (`Squad`, `Gates`, `Enemies`, `Obstacles`, `Pickups`, `Projectiles`), configura a matriz de colisão e cria `MainScene` com câmera, luz e managers.
- **Subtasks:**
  - [ ] Criar layers e matriz conforme `CLAUDE.md` §4.C (definir se barril/caixote usam layer própria ou `Obstacles` + tag).
  - [ ] Câmera top-down angled (X=50°, FOV 45) como prefab em `Prefabs/Core`.
  - [ ] Script idempotente (pode rodar várias vezes sem duplicar).
- **Critério de aceite:** rodar o menu num projeto limpo deixa a cena pronta; matriz conferida em `Project Settings`.

### Issue 1.3: Object Pooling, Event Channels e GameManager
- **Labels:** `core`, `performance`, `priority:high`
- **Subtasks:**
  - [ ] `GameEventSO`, `IntEventSO`, `FloatEventSO` com `Raise()`/`RegisterListener()`/`UnregisterListener()`.
  - [ ] `PoolManager` (wrapper de `ObjectPool<T>`) para projéteis, inimigos, soldados, textos de dano, partículas.
  - [ ] `GameManager` com estados `Menu`, `Playing`, `BossFight`, `Victory`, `GameOver`.
  - [ ] Editor script que cria as instâncias de eventos em `ScriptableObjects/Events/`.
- **Critério de aceite:** testes EditMode do pool (get/release/limite); nenhum `Instantiate`/`Destroy` fora de prewarm.

### Issue 1.4: Input System e Câmera
- **Labels:** `core`, `gameplay`, `priority:high`
- **Subtasks:**
  - [ ] Input Actions para drag horizontal (touch e mouse).
  - [ ] Câmera acompanhando só Z (ou fixa com treadmill).
- **Critério de aceite:** drag responde sem inércia; funciona com mouse no Editor e touch no aparelho.

---

## Epic 2: Squad, Portões e Regras de Jogo
**Milestone:** M2 - Core Gameplay Loop

### Issue 2.1: Controle Lateral e Formação da Multidão
- **Labels:** `gameplay`, `squad`, `priority:high`
- **Subtasks:**
  - [ ] Movimento com `Mathf.Clamp` em `-4.5..+4.5`.
  - [ ] Espiral de Fermat + `Vector3.Lerp` no `SquadManager` (sem Rigidbody/Collider individual).
  - [ ] `visualCap = 100` com multiplicador de dano `(float)activeCount / visualCap`.
  - [ ] Contador TMP flutuante com o total real.
  - [ ] Animação procedural dos soldados (bobbing/recuo), sem `Animator`.
- **Critério de aceite:** 100 soldados visíveis sem GC alloc; teste EditMode da Espiral de Fermat e do `visualCap`.

### Issue 2.2: Portões Matemáticos e Evolutivos
- **Labels:** `gameplay`, `gates`, `priority:high`
- **Subtasks:**
  - [ ] `MathGate` com `+`, `-`, `x`, `÷` e `pairedGate` (ambos desativam colisores no mesmo frame).
  - [ ] Modo evolutivo: `value += stepPerHit` por impacto; troca Vermelho `#FF3B30` → Azul `#00A8FF` ao cruzar 0.
  - [ ] Material URP/Unlit transparente com `enableInstancing = true`.
  - [ ] Texto do valor no portão (TMP).
- **Critério de aceite:** testes EditMode de todas as operações e do cruzamento de zero.

### Issue 2.3: Dano ao Esquadrão, Derrota e Regras de Balanceamento *(nova)*
- **Labels:** `gameplay`, `squad`, `priority:high`
- **Descrição:** O GDD não define o que acontece no contato. Esta issue fecha as regras.
- **Subtasks:**
  - [ ] Contato com inimigo comum: perde N soldados (parâmetro do `EnemyDataSO`).
  - [ ] Obstáculo de concreto: esmaga fração da tropa se não desviado.
  - [ ] Subtração com piso em 0; divisão com arredondamento definido (proposta: `Mathf.FloorToInt`, mínimo 1 se `activeCount > 0`).
  - [ ] Teto de multiplicação (proposta: `activeCount` máximo 9999).
  - [ ] `activeCount == 0` → `GameOver`.
  - [ ] Eventos `OnSquadCountChanged` e `OnSquadDamaged`.
- **Critério de aceite:** testes EditMode das regras; valores configuráveis em SO (não hardcoded).

---

## Epic 3: Combate, Inimigos e Fases
**Milestone:** M3 - Combat & Enemies

### Issue 3.1: Tiros, Projéteis e Armas
- **Labels:** `gameplay`, `combat`, `priority:high`
- **Subtasks:**
  - [ ] `WeaponDataSO` (cadência, dano, velocidade, projéteis, espalhamento, raio de área).
  - [ ] Presets: Rifle, Shotgun (5 em cone ±15°), Minigun (3x cadência, ±3°), RocketLauncher (splash).
  - [ ] `Projectile` via `transform.Translate` + `Physics.RaycastNonAlloc`; explosão via `OverlapSphereNonAlloc` com buffers pré-alocados.
  - [ ] `WeaponCrate` destrutível que aplica a arma à tropa durante a fase.
  - [ ] Disparo automático com Range 25m.
- **Critério de aceite:** 300 projéteis ativos sem GC alloc no Profiler; cada arma com teste de comportamento.

### Issue 3.2: Inimigos: Comum, Blindado e Obstáculos
- **Labels:** `gameplay`, `enemies`, `priority:high`
- **Subtasks:**
  - [ ] `EnemyBase` com vida, movimento linear em Z e retorno ao Pool.
  - [ ] `EnemyDataSO` (vida, velocidade, dano de contato, ouro dropado).
  - [ ] Variante **Blindado** (alta vida, exige foco de fogo).
  - [ ] Obstáculos de concreto estáticos.
  - [ ] Barril explosivo (`OverlapSphereNonAlloc`).
- **Critério de aceite:** inimigos nascem e morrem só via pool.

### Issue 3.3: Boss
- **Labels:** `gameplay`, `enemies`, `priority:medium`
- **Subtasks:**
  - [ ] `BossController` ocupando `X=-4.5..+4.5` com barra de vida numérica.
  - [ ] Derrota ao encostar na linha frontal do esquadrão; vitória ao zerar a vida.
  - [ ] Transição `Playing` → `BossFight`.
- **Critério de aceite:** vida do boss escalada pelo `StageConfigSO`.

### Issue 3.4: Sistema de Fases Data-Driven e Gerador das 30 Fases *(nova)*
- **Labels:** `gameplay`, `core`, `editor-tooling`, `priority:high`
- **Descrição:** Adicionar uma fase nova deve ser só criar/gerar um `StageConfigSO`, sem alterar código.
- **Subtasks:**
  - [ ] `StageConfigSO`: duração, lista de eventos com tempo/Z (tipo, lane X, parâmetros), vida do boss, multiplicadores de velocidade/vida/ouro.
  - [ ] `StageDirector` que apenas **interpreta** o `StageConfigSO` (Ato 1: 0–25s, Ato 2: 25–65s com +20% de velocidade, Ato 3: 65–90s).
  - [ ] `DifficultyCurveSO` (curvas de vida, velocidade, densidade e vida do boss por número da fase).
  - [ ] Editor script `Vanguard/Stages/Generate` que gera as fases 1–30 a partir da curva + seed determinística; re-executável sem sobrescrever ajustes manuais marcados.
  - [ ] Fases-marco (ex.: 10, 20, 30) com boss variante/ainda maior.
  - [ ] `StageCatalogSO` com a lista ordenada de fases; `currentStage` do save indexa nele.
  - [ ] Teste EditMode: todas as 30 fases válidas (sem portão impossível, duração 60–90s, boss presente).
- **Critério de aceite:** gerar fase 31 exige só mudar o número de fases no gerador.

### Issue 3.5: Ouro e Drops *(nova)*
- **Labels:** `gameplay`, `progression`, `priority:medium`
- **Subtasks:** drop por kill, coleta automática, bônus de vitória, aplicação de `goldBonusLevel`, evento `OnGoldChanged`.

### Issue 3.6: Fluxo de Fim de Fase *(nova)*
- **Labels:** `gameplay`, `ui`, `priority:high`
- **Subtasks:** telas Vitória/Derrota, Reiniciar, Próxima fase, volta ao menu, atualização de `currentStage` e do save.

---

## Epic 4: Arte e Cenário
**Milestone:** M4 - Art & Audio

### Issue 4.1: Modelos Low-Poly via Blender (scripts `bpy`) *(reescrita)*
- **Labels:** `art`, `optimization`, `priority:medium`
- **Descrição:** Gerar modelos por script Python no Blender headless (`blender -b -P script.py`), com Vertex Colors e baixo polycount, evitando retrabalho de UV/atlas e rig.
- **Subtasks:**
  - [ ] Scripts em `Art/Blender/`: soldado, zumbi comum, blindado, boss (2–3 variações), barril, caixote de arma, bloco de concreto, segmento de pista, cones/barreiras.
  - [ ] Exportar FBX (escala e eixos corretos para Unity) para `Assets/_Project/Art/Models` (ou pasta equivalente aprovada).
  - [ ] Material único com Vertex Colors, `enableInstancing = true`.
  - [ ] Editor script que importa os FBX e monta os prefabs com pool-ready components.
  - [ ] Esteira infinita (*Treadmill*) reciclando segmentos de pista.
- **Critério de aceite:** polycount por soldado ≤ 300 triângulos; prefabs gerados por menu.

### Issue 4.2: VFX e Feedback *(nova)*
- **Labels:** `art`, `polish`, `priority:low`
- **Subtasks:** partículas pooladas (tiro, explosão, morte), hit flash, screen shake leve, texto de dano flutuante pooled, haptics em eventos-chave.

### Issue 4.3: Áudio com Pitch Dinâmico
- **Labels:** `audio`, `polish`, `priority:low`
- **Subtasks:**
  - [ ] SFX (tiro, portão +/-, explosão, vitória/derrota) e loop 130–140 BPM (Kenney Audio / Freesound / Pixabay, licenças registradas em `CREDITS.md`).
  - [ ] `AudioManager` com pool de `AudioSource`, pitch 0.95–1.05 e limite de vozes simultâneas para disparos.

---

## Epic 5: UI e Meta-Progressão
**Milestone:** M5 - UI & Persistence

### Issue 5.1: HUD de Partida
- **Labels:** `ui`, `priority:medium`
- **Subtasks:** barra de progresso até o Boss, ouro da partida, número da fase; comunicação só via Event Channels (sem referência direta a gameplay).

### Issue 5.2: Tela Inicial e Upgrades Permanentes
- **Labels:** `ui`, `progression`, `priority:medium`
- **Subtasks:**
  - [ ] Esquadrão parado, botão `JOGAR`, seleção/indicação da fase atual (1–30).
  - [ ] 3 upgrades: Tropa Inicial (+1/nível), Poder de Fogo (+5%/nível), Ganhos de Ouro; custo crescente configurável em SO.

### Issue 5.3: Save System
- **Labels:** `core`, `progression`, `priority:medium`
- **Subtasks:** `save.json` em `Application.persistentDataPath` via `JsonUtility` (`currentStage`, `gold`, `startSquadLevel`, `firePowerLevel`, `goldBonusLevel`); versionamento do arquivo; tolerância a arquivo corrompido; testes EditMode.

### Issue 5.4: Tutorial e Configurações *(nova)*
- **Labels:** `ui`, `polish`, `priority:low`
- **Subtasks:** dica de "arraste" na fase 1; opções de som, música e vibração.

---

## Epic 6: Qualidade e Release
**Milestone:** M6 - Release

### Issue 6.1: Testes e Cena de Stress *(nova)*
- **Labels:** `quality`, `performance`, `priority:high`
- **Subtasks:** testes EditMode (gates, Fermat, visualCap, save, validação das 30 fases); cena de stress (100 soldados, 300 projéteis, 50 inimigos); checklist de Profiler com GC Alloc = 0 B.

### Issue 6.2: Build Android e Teste em Aparelho *(nova)*
- **Labels:** `release`, `priority:high`
- **Subtasks:** definir aparelho de referência; keystore, ícone, splash; Build Settings via script (`Vanguard/Build/Android`); teste de 60 FPS em dispositivo real; ajuste de qualidade (resolução, sombras).

### Issue 6.3: Balanceamento das 30 Fases *(nova)*
- **Labels:** `gameplay`, `quality`, `priority:medium`
- **Subtasks:** playtest de fases-chave (1, 5, 10, 20, 30), ajuste da `DifficultyCurveSO`, verificação de que upgrades permanentes mantêm a progressão viável sem grind excessivo.

### Issue 6.4: Créditos e Licenças *(nova)*
- **Labels:** `documentation`, `priority:low`
- **Subtasks:** `CREDITS.md` com origem e licença de cada asset de áudio/arte externo.

### Issue 6.5: Enquadramento da Câmera e da Interface em Telas Altas *(nova, do teste em aparelho)*
- **Labels:** `bug`, `ui`, `priority:high`
- **Subtasks:** câmera que mantém a pista inteira visível e o alcance das armas dentro da tela em qualquer proporção (recuo ao longo do eixo de visão); `CanvasScaler` em Expand; teste em aparelho.

### Issue 6.6: Som do Rifle *(nova, do teste em aparelho)*
- **Labels:** `audio`, `polish`, `priority:medium`
- **Subtasks:** novo som do rifle derivado do estouro do barril (sintetizado por código); manter limites do `AudioManager`; teste em aparelho.

### Issue 6.7: Boss Visível e Horda Maior *(nova, do teste em aparelho)*
- **Labels:** `gameplay`, `quality`, `priority:high`
- **Subtasks:** boss nasce e desce de modo a aparecer logo e não ser atingido antes; revisar vida e velocidade do boss; mais inimigos por fase sem quebrar o teto de projéteis e os pools; teste em aparelho.

### Issue 6.8: Menus e Telas de Fim de Fase Cortados em Telas Altas *(nova, do teste em aparelho)*
- **Labels:** `bug`, `ui`, `priority:high`
- **Subtasks:** textos de menu, vitória e derrota com ajuste automático de tamanho (o título do menu passava da largura); teste que mede o texto renderizado; conferir no aparelho com captura de tela.
### Issue 6.9: Arraste Parou de Responder no Meio da Partida *(nova, do teste em aparelho)*
- **Labels:** `bug`, `core`, `priority:high`
- **Subtasks:** arraste dirigido pelo estado atual dos toques a cada frame (auto-recuperável), o toque mais recente vence um toque preso, testes de toque que reproduzem o problema, conferir no aparelho.
