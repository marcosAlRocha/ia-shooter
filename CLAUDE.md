\# CLAUDE.md — Contexto de Desenvolvimento \& Regras de Arquitetura



\## 1. Visão Geral do Projeto

\- \*\*Título Provisório:\*\* Project Vanguard

\- \*\*Gênero:\*\* Vertical Crowd Shooter / Arcade Lane Defense (estilo fases de corredor do \*Last War: Survival\*, \*\*sem\*\* construção de base).

\- \*\*Engine \& Stack:\*\* Unity 6 (editor `6000.7.0f1`, instalado via Unity Hub com módulo Android; URP 17.7.0), Universal Render Pipeline (URP), C# 9+, TextMeshPro, Input System.

\- \*\*Plataforma Alvo:\*\* Mobile (Android/iOS), orientação Retrato (`9:16` / `1080x1920`), alvo de \*\*60 FPS\*\* estáveis.



\---



\## 2. Estrutura Obrigatória de Pastas

Todo arquivo gerado ou movido pelo agente deve respeitar estritamente esta hierarquia sob `Assets/\_Project/`:



```text

Assets/\_Project/

├── Art/                # Fontes e saídas de arte
│   ├── Blender/        # Scripts Python (bpy) que geram os modelos low-poly
│   └── Models/         # FBX exportados (Vertex Colors)
├── Audio/              # SFX (tiros, explosões, portões) e BGM

├── Materials/          # Materiais URP (Atlas compartilhado + Shader de portões)

├── Prefabs/

│   ├── Core/           # Managers, Câmera, Luzes

│   ├── Enemies/        # Inimigos comuns, Blindados, Bosses, Barris

│   ├── Environment/    # Segmentos modulares de pista (Treadmill)

│   ├── Gates/          # Portões matemáticos e caixotes de armas

│   └── Squad/          # Soldado base e Projéteis

├── Scenes/             # MainScene.unity (cena única com estados)

├── ScriptableObjects/

│   ├── Events/         # Instâncias de GameEventSO

│   ├── Stages/         # Configurações de ondas (StageConfigSO)

│   ├── Economy/        # GoldConfigSO (bônus por nível de ouro e bônus de vitória)
│   ├── Enemies/        # EnemyDataSO e ObstacleDataSO (dano de contato, fração de esmagamento, vida, velocidade)
│   └── Weapons/        # Presets de armas (Rifle, Shotgun, Minigun, Rocket)

├── Tests/
│   ├── EditMode/       # Testes de lógica pura (portões, Fermat, visualCap, save, fases)
│   └── PlayMode/       # Testes de integração e cena de stress
└── Scripts/

&#x20;   ├── Audio/          # AudioManager com pitch dinâmico
&#x20;   ├── Editor/         # Scripts de Editor (menu Vanguard/...) que montam prefabs, SOs, layers, cena, fases e build

&#x20;   ├── Core/           # GameManager, PoolManager, EventChannels, SaveSystem

&#x20;   ├── Enemies/        # EnemyBase, BossController, ExplosiveBarrel, StageDirector

&#x20;   ├── Gates/          # MathGate, WeaponCrate

&#x20;   ├── Squad/          # SquadManager, SquadShooter, Projectile

&#x20;   └── UI/             # HUDController, MainMenuUpgrades

```



\---



\## 3. Regras Invioláveis de Performance (Mobile 60 FPS)

O jogo renderiza dezenas de soldados, centenas de projéteis e hordas simultâneas. \*\*Nunca viole estas diretrizes:\*\*



1\. \*\*Zero Alocação em Runtime (`Instantiate` / `Destroy` proibidos em combate):\*\*

&#x20;  - Utilize exclusivamente `UnityEngine.Pool.ObjectPool<T>` através do `PoolManager` para soldados, inimigos, projéteis, textos de dano e partículas.

2\. \*\*Proibido Física Individual na Multidão:\*\*

&#x20;  - Soldados individuais \*\*não\*\* possuem `Rigidbody` nem `Collider`.

&#x20;  - Apenas o objeto pai `SquadManager` possui um `BoxCollider` (`Is Trigger = true`) e `Rigidbody` (`Is Kinematic = true`) para detectar portões, caixotes e colisões fatais.

&#x20;  - O posicionamento dos soldados é puramente matemático (Espiral de Fermat + `Vector3.Lerp`).

3\. \*\*Colisão de Projéteis Otimizada:\*\*

&#x20;  - Projéteis \*\*não\*\* devem usar `Rigidbody` contínuo pesado. Movimente-os via `transform.Translate` no `Update` e detecte impactos usando `Physics.RaycastNonAlloc` (entre a posição anterior e a atual do frame) ou comparação matemática de distância ao quadrado (`sqrMagnitude`).

&#x20;  - Explosões (Barris e Lança-Foguetes) devem usar exclusivamente `Physics.OverlapSphereNonAlloc` com buffers pré-alocados.

4\. \*\*Teto Visual da Tropa (`visualCap = 100`):\*\*

&#x20;  - Se o contador matemático de soldados (`activeCount`) ultrapassar `100`, mantenha no máximo `100` modelos ativos na cena e multiplique o dano base dos disparos por `(float)activeCount / visualCap`.

5\. \*\*Limpeza no `Update()`:\*\*

&#x20;  - Nunca chame `GetComponent`, `FindObjectOfType`, `Camera.main` ou crie novos objetos/arrays (`new`) dentro de `Update()` ou `FixedUpdate()`. Cache todas as referências no `Awake()` ou `Start()`.

6\. \*\*Batching e Materiais:\*\*

&#x20;  - Todo material criado ou configurado deve ter `enableInstancing = true` (GPU Instancing).



\---



\## 4. Padrões de Arquitetura \& Código



\### A. Comunicação Desacoplada (Event Channels)

\- Não crie referências diretas entre scripts de Gameplay (`SquadManager`, `StageDirector`) e scripts de Interface (`HUDController`).

\- Utilize `ScriptableObjects` para eventos (`GameEventSO`, `IntEventSO`, `FloatEventSO`) com métodos `Raise()` e `RegisterListener()` / `UnregisterListener()`.



\### B. Convenções de Nomenclatura C#

\- \*\*Classes e Métodos Públicos:\*\* `PascalCase` (`SquadManager`, `ApplyGateOperation`).

\- \*\*Variáveis Privadas / Campos:\*\* `camelCase` (`activeCount`, `lastTouchX`).

\- \*\*Constantes:\*\* `UPPER\_SNAKE\_CASE` (`MAX\_VISUAL\_SOLDIERS`).

\- \*\*Campos Serializados:\*\* Prefira `\[SerializeField] private` em vez de `public` para encapsulamento, exceto em DTOs e `ScriptableObjects` de dados.



\### C. Camadas de Física (Physics Layers)

Respeite a matriz de colisão configurada no projeto:

\- `Squad` colide apenas com: `Gates`, `Enemies`, `Obstacles`, `Pickups`.

\- `Projectiles` colide apenas com: `Enemies`, `Gates` (evolutivos), `Obstacles` (barris/caixotes).

\- `Enemies` colide apenas com: `Squad`, `Projectiles`.
\- Barris e caixotes usam a layer `Obstacles` e se diferenciam pelas tags `Barrel` e `Crate`.
\- Menus de setup (todos idempotentes): `Vanguard/Setup/Project` (layers, matriz, câmera, cena), `Vanguard/Setup/Core` (eventos, managers, `DragInput`), `Vanguard/Setup/Squad` (material, prefabs `Soldier` e `Squad`, instância na cena), `Vanguard/Setup/Gates` (materiais azul/vermelho, prefab `MathGate`, par de demonstração sob a raiz `--- Demo ---`, a remover quando o `StageDirector` assumir), `Vanguard/Setup/Damage` (SOs de inimigo/obstáculo e hazards de demonstração na mesma raiz `--- Demo ---`). `Vanguard/Setup/Weapons` (4 presets de `WeaponDataSO`, prefabs `Projectile`, `Rocket` e `WeaponCrate`, `SquadShooter` ligado ao prefab `Squad`; reexecuta o Squad). `Vanguard/Setup/Enemies` (dados e prefabs de inimigo comum/blindado, concreto e barril em `Prefabs/Enemies`, demonstração). `Vanguard/Setup/Boss` (`BossDataSO`, material e prefab do boss que cobre X = -4,5..+4,5; não vai para a cena). Teste manual: `Vanguard/Debug/Spawn Boss` em Play Mode. `Vanguard/Setup/Stages` (gera as 30 fases, o catálogo e instala o `StageDirector` na cena, removendo a raiz `--- Demo ---`) e `Vanguard/Stages/Generate` (só regenera as fases). `Vanguard/Setup/UI` (Canvas 1080x1920 com menu provisório, vitória e derrota; reconstrói a raiz `--- UI ---`). `Vanguard/Art/Generate Models (Blender)` (roda `Art/Blender/generate_models.py` em headless e gera os FBX), `Vanguard/Setup/Models` (material único de Vertex Colors e importação) e `Vanguard/Setup/Environment` (segmento de pista, cones, barreiras e esteira). Ordem recomendada em projeto limpo: Project → Models → Core → Squad → Gates → Damage → Weapons → Enemies → Boss → Stages → Environment → Feedback → Audio → UI. `Vanguard/Setup/Feedback` cria os 7 efeitos de partículas, o número flutuante e instala `VfxManager` e `FeedbackManager`.
\- Mundo em treadmill: `WorldScroll.Speed` (m/s, controlado pelo `StageDirector`) traz tudo em direção à tropa ao longo de -Z; `LaneMover` move itens estáticos (concreto, barris, caixotes, portões) e os devolve ao pool em `WorldScroll.DESPAWN_Z`; `EnemyBase` soma a velocidade própria à rolagem. Componentes de pool se localizam por `PooledLookup<T>` (sem `GetComponent`).
\- Fases (data-driven, eventos por tempo): `DifficultyCurveSO` (curvas por número da fase, `stageCount`, semente) → `StageGenerator` (puro, determinístico) → `StageConfigSO` (eventos `StageEvent` com `time` em segundos na linha `SPAWN_Z = 40`) → `StageCatalogSO` (`currentStage` do save indexa aqui). `StageDirector` só interpreta o asset: relógio, atos (+20% de rolagem no Ato 2), spawn pelo pool e boss. `StageValidator` define o que é fase válida (60–90 s, 1 boss por último, portão multiplicador final, sem portão impossível). Marque `manualOverride` numa fase para o gerador não sobrescrevê-la. Gerar a fase 31 = mudar `stageCount` e rodar `Vanguard/Stages/Generate`.
\- Fluxo entre fases: a cena começa em `Menu`; No menu, `RECOMEÇAR DA FASE 1` (com confirmação em dois toques, só aparece depois da fase 1) dispara `RequestRestartFromStart`: `currentStage` volta a 0 e ouro e melhorias ficam. O botão JOGAR dispara `RequestPlay` e o `StageFlowController` inicia a fase do save (`PlayerProgress`). Ao fim (`Victory`/`GameOver`) ele paga o bônus de vitória, grava o ouro e, só na vitória, libera a fase seguinte (`StageResultRules`: rejogar não regride nem avança de novo; derrota guarda o ouro coletado, sem bônus), e publica um `StageResult` para a tela. Os botões (`EventButton`) só disparam `RequestNextStage`/`RequestRetry`/`RequestMenu`. Reiniciar não recarrega a cena: `SquadManager.ResetSquad` + `PoolManager.ReleaseAllActive` + tropa de volta ao tamanho inicial, arma inicial e `DragInput.ResetPosition`. No menu a tropa **não aparece** (`SquadManager.SetPresentationVisible(false)` esconde soldados, contador e nome da arma; os números ficam) e o arrasto é ignorado: `DragInput.ControlEnabled` só vale em `Playing` e `BossFight` (nas telas de vitória e derrota a tropa aparece atrás do painel, sem controle). Os scripts de `UI/` nunca referenciam tipos de gameplay (há teste que varre o código).
\- Save: `SaveSystem` (puro, caminho injetável; `CreateDefault()` usa `persistentDataPath/save.json`) lê/grava `SaveData` (`version`, `currentStage` = índice no `StageCatalogSO`, `gold`, `startSquadLevel`, `firePowerLevel`, `goldBonusLevel`). `Load()` nunca lança: arquivo ausente = jogo novo, versão antiga = migrada (`SaveMigration`), mais nova = campos conhecidos, corrompido = preservado como `save.json.corrupt` e substituído por jogo novo. `Save()` é atômico (`.tmp` + `File.Replace`) e sempre grava a versão atual.
\- Ouro: inimigos e boss mortos por tiro disparam `GoldDropped` (valor base × multiplicador da fase); o `GoldManager` coleta automaticamente, sem multiplicador de melhoria, e publica `GoldChanged` com o total da partida. **Economia v2 (Issue 6.12):** o ouro vem SÓ dos inimigos e do boss derrotados; o bônus de vitória continua no código mas `GoldConfig` o deixa em 0 (a tela de vitória esconde a linha quando é 0) e a melhoria "Ganhos de Ouro" foi removida (enum, UI, `GoldManager.GoldBonusLevel`, `GoldRules.ApplyBonus`); o campo `goldBonusLevel` do `SaveData` continua só por compatibilidade e é ignorado. O commit do ouro da partida no save é do fluxo de fim de fase (3.6).
\- Fluxo do boss: `BossController.Spawn` dispara `BossSpawned` (GameManager: Playing → BossFight); vida zerada dispara `BossDefeated` (→ Victory); encostar na tropa zera os soldados (`SquadEliminated` → GameOver). A vida vem de `BossDataSO.baseHealth × multiplicador` passado em `Spawn` (StageConfigSO, Issue 3.4).
\- Os scripts de `Enemies/`, `Gates/` e `Squad/` nunca chamam `Instantiate`/`Destroy` (há teste EditMode que varre o código).
\- Alvos de projétil/explosão implementam `IProjectileTarget` e se registram em `ProjectileTargets` (Collider → alvo) no `OnEnable`: o combate nunca usa `GetComponent`. Explosões usam `ExplosionUtility.Detonate` (buffers pré-alocados por nível de recursão).
\- Arte (Issue 4.1): os modelos são gerados por script (`Art/Blender/vanguard_lib.py` + `generate_models.py`, `blender -b --factory-startup -P generate_models.py`) como mesh único com **Vertex Colors por face**, sem UV nem textura, sombreamento chapado e orçamento de triângulos verificado no script (soldado 180, limite 300). Convenções: metros, origem no chão, o modelo olha para +Y no Blender (= +Z no Unity). Inimigos, bosses e objetos com detalhes na frente entram nos prefabs girados em 180° (`ModelSkins.Apply(root, modelo, 180)`) para encarar a tropa/câmera; o soldado não gira. Material único `VertexColor.mat` (shader `Vanguard/VertexColorLit`, converte sRGB para linear, GPU Instancing). `ModelPostprocessor` configura a importação dos FBX sozinho. `preview_scene.py` renderiza no Blender a pista com a câmera do jogo (50°, FOV 45, retrato) para revisão visual sem abrir o Unity. Não é possível renderizar o Unity em batch com GPU neste ambiente (trava): usar o Blender para revisão visual. **PlayMode roda em batch com `-nographics`** (`Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode`), só sem imagem.
\- Bosses: 3 modelos (Brute, Tank, Colossus) e `StageConfigSO.bossVariant` (0 a 2; o gerador usa Brute nas primeiras fases, Tank no meio e Colossus nas fases-marco); o `StageDirector` escolhe o prefab por `bossVariantPrefabs`.
\- Pista: `TrackTreadmill` (esteira infinita) move 6 segmentos de 12 m na velocidade de `WorldScroll.Speed`; a posição vem de um deslocamento que dá a volta a cada segmento (`Mathf.Repeat`), sem erro de ponto flutuante acumulado.
\- Feedback (Issue 4.2): o gameplay só chama a fachada estática `Feedback` (`Impact`, `Explosion`, `Death`, `BossDefeated`, `GateTaken`, `CrateBroken`, `Damage`, `Gold`, `SquadHurt`), segura sem gerenciadores na cena e sem alocação. Partículas: 7 prefabs em `Prefabs/Core/Vfx` (cubos low-poly, `stopAction = Callback`, `PooledEffect` volta ao pool sozinho) tocados pelo `VfxManager`, com intervalo mínimo por tipo e teto de efeitos ativos (60 projéteis no mesmo frame não viram 60 efeitos). Números flutuantes pooled (`FloatingText`, `SetText(formato, int)` sem string); o dano é agrupado por alvo (um número a cada 0,25 s). `HitFlash` troca o material do `Visual` por um claro por 0,07 s. `CameraShake` (trauma, só X/Y, volta exatamente ao repouso) e `Haptics` (no máximo 1 vibração a cada 80 ms; Android via `VibrationEffect`, Editor sem efeito) respondem a explosão, perda de soldados, portão, derrota, vitória e boss. Tudo respeita `FeedbackSettings` (Vfx, ScreenShake, Haptics, DamageNumbers), que a Issue 5.4 vai persistir. Disparo de tiro (muzzle flash) não tem partícula: são dezenas de projéteis por segundo, então a faísca é no acerto.
\- Áudio (Issue 4.3): **todos os sons são sintetizados por código** (`SoundSynth`, determinístico, sem amostras de terceiros; `CREDITS.md` registra isso) e gravados em `Audio/Sfx` e `Audio/Music` por `Vanguard/Audio/Generate Sounds`; `Vanguard/Setup/Audio` gera, configura a importação (mono, ADPCM, DecompressOnLoad) e instala o `AudioManager` na cena. O gameplay só chama a fachada estática `Sfx.Play(SoundId)` (segura sem gerenciador, sem alocação); a fachada `Feedback` já toca o som de acerto, explosão, morte, boss, portão, caixote, ouro e perda de soldados, o `SquadShooter` toca um som por volley (`SoundRules.ShotFor` deduz o som pela arma) e o `EventButton` toca o clique. O `AudioManager` tem pool fixo de `AudioSource` criado no `Awake` (nunca em combate), pitch aleatório 0,95–1,05 (`SoundRules`), intervalo mínimo e limite de vozes por som; sons `priority` (vitória, derrota, boss, portão, clique) tomam a voz mais antiga se o pool encher. Vitória e derrota chegam por Event Channels. Trilha de 136 BPM, 16 tempos, em loop sem emenda. O rifle (`ShotRifle`) é uma variação em escala pequena do estouro do barril (retumbar curto + corpo grave que cai + estalo seco; ~40% da energia abaixo de 200 Hz, 0,24 s, volume 0,42), porque a versão anterior (um "pew" agudo com 5% de graves) soou fraca no aparelho; `RifleSoundTests` seguram o corpo grave e a distinção do shotgun e do minigun. Como não dá para ouvir em batch, compare sons por números (duração, pico, RMS, fração de energia por faixa), por exemplo com `wave` do Python sobre os WAV de `Audio/Sfx`. `SoundSettings` (Sfx, Music) é persistido pela Issue 5.4, que chama `AudioManager.RefreshSettings()`. Para trocar por arquivos de terceiros, registre a licença em `CREDITS.md`.
\- HUD de partida (Issue 5.1): `HUDController` (em `HudSafeArea`, sempre ativo, que liga e desliga o filho `Hud`) mostra número da fase, ouro da partida (com pulso ao ganhar) e a barra de progresso até o boss, que na luta vira a barra de vida do boss. Só escuta Event Channels (`GameStateChanged`, `StageNumberChanged`, `GoldChanged`, `StageProgress`, `BossHealthChanged`); as barras são `RectTransform`s cuja âncora direita é o valor (sem sprite) e o texto usa `SetText` com formato. Visível só em `Playing`/`BossFight` (`HudRules`); `SafeAreaFitter` respeita o notch. É criado por `Vanguard/Setup/UI` atrás dos painéis de menu, vitória e derrota.
\- Tela inicial e melhorias (Issue 5.2): `MenuFlowController` (Core) recebe da interface `RequestStageStep` (-1/+1) e `RequestBuyUpgrade` (índice de `UpgradeType`) e publica um `MenuState` (`MenuStateEventSO`: fase selecionada, fase liberada, total de fases, ouro e `UpgradeInfo` das 2 melhorias). `MainMenuUpgrades` e `EndOfStageUI` só escutam esse estado; os botões usam `IntEventButton`. A fase a jogar é `PlayerProgress.SelectedStageIndex` (só em memória, sempre entre a fase 1 e a liberada: `StageSelectionRules`); `JOGAR` inicia a selecionada e, ao voltar ao menu depois de uma vitória, a seleção sugere a fase seguinte. Melhorias (`UpgradeRules`, puras): custo por curva em `UpgradeConfigSO` (`Economy/UpgradeConfig.asset`, criado só se não existir): **Economia v2 (Issue 6.12): preço FIXO por faixas** (`CostTier`: `untilLevel` + `cost`; sem faixas, vale o antigo `baseCost × costGrowth^nível`). Tropa Inicial: níveis 1-8 a 75, 9-18 a 1000, 19-30 a 6000; Poder de Fogo: 1-8 a 150, 9-15 a 1500, 16-30 a 9000. As duas primeiras faixas reproduzem o poder que o jogador tinha em cada fase com o preço exponencial antigo; a última é a "parede" (maximizar tudo custa 229.300 de ouro, ~9 partidas completas a 70% de abates; antes 1,74 milhão). O modelo está em `Docs/economia_modelo.py` (lê as 30 fases reais; saída em `Docs/economia_modelo_saida.md`): mexa nos preços por ele, não no chute. Tropa Inicial +1 soldado/nível (`SquadManager.StartBonus`) e Poder de Fogo com bônus COMPOSTO de x1,04 por nível (Issue 6.14; `UpgradeRules.FirePowerMultiplier` = `(1 + firePowerPerLevel)^nível` com `firePowerPerLevel` = 0,04: x1,37 no nível 8, x1,80 no 15, x3,24 no 30; antes era linear +5%, que caía a +2% por compra nos níveis caros e rendia ~1,9x menos por ouro que a Tropa Inicial; o composto é quase igual ao linear até o nível 15 e reforça só os caros; modelo em `Docs/poder_de_fogo_modelo.py`; o menu exibe `FirePowerPercent`) (`SquadShooter.FirePowerMultiplier`, aplicado sobre o dano do volley); não há mais Ganhos de Ouro. `PlayerProgress.ApplyUpgrades` aplica as duas ao carregar e a cada compra, e a compra grava o save na hora. Só compra no `Menu`. Todo `ScriptableObject` precisa estar em arquivo com o mesmo nome da classe (senão o asset nasce sem script e `LoadAssetAtPath` devolve null).
\- Tutorial e opções (Issue 5.4): o `SaveData` ganhou `sfxOff`, `musicOff`, `vibrationOff` e `tutorialDone` (guardam o "desligado" e o "feito", então saves antigos leem como tudo ligado e tutorial pendente, sem migração nem mudança de versão). `GameSettings` (puro) lê, alterna e aplica as opções em `SoundSettings` e `FeedbackSettings.Haptics`; `PlayerProgress.ApplySettings` roda ao carregar o save e a cada troca e chama `AudioManager.RefreshSettings()`. Na tela inicial, `MenuSettingsUI` mostra 3 botões (som, música, vibração) pelo `MenuState` e pede a troca por `RequestToggleSetting` (valor = `SettingType`), tratado pelo `MenuFlowController` só no `Menu`. Dica de arraste: o `DragInput` dispara `PlayerDragged` no primeiro toque da partida; o `TutorialController` publica `TutorialHint` (1/0) no início da fase 1 enquanto `tutorialDone` for falso (`TutorialRules`), esconde ao sair da partida e, no primeiro arrasto, grava `tutorialDone`; `TutorialHintUI` só escuta o canal. Os demais itens de `FeedbackSettings` (partículas, tremor, números) continuam sem tela e ligados.
\- Cena de stress e Profiler (Issue 6.1): `Vanguard/Setup/Stress` copia a `MainScene` para `Scenes/StressScene.unity` (fora do Build Settings, para não entrar no APK; recria a cada execução) e acrescenta o `StressTestRunner` (Core): fase sintética com 100 soldados, Minigun e 50 inimigos que não morrem e só andam com a rolagem lenta; aquecimento de 14 s e medição de 10 s com `ProfilerRecorder` ("GC Allocated In Frame"), tempo de frame e crescimento dos pools (`PoolManager.TotalInstances` e `TotalActive`), com texto de FPS/GC na tela. O `Start` do runner espera um frame para os demais `Start` (pools) rodarem antes. Testes PlayMode (`StressTests`, `StressSceneRunTests`) conferem os limites de soldados e projéteis, **pools sem crescer desde o início do combate** (nenhum `Instantiate` em combate) e **0 B de alocação por frame em cada `Update` dos scripts do jogo** (medido com `GC.GetAllocatedBytesForCurrentThread`, porque o contador do Profiler no Editor tem piso de ~350 B/frame e não serve para exigir 0). O `StageDirector` pré-aquece 96 inimigos (`ENEMY_POOL_PREWARM`; cobre os 50 do stress e o pico de ~76 vivos das hordas, ver `HordeTests`). Checklist de aparelho e registro de medições em `PROFILER_CHECKLIST.md`. Os testes de PlayMode são lentos (a suíte leva alguns minutos); os de stress levam ~1 min.
\- Build Android (Issue 6.2): `Vanguard/Build/Android` (produção, só a `MainScene`) e `Vanguard/Build/Android (Dev + Stress)` (Development Build com Profiler, abre na `StressScene`) geram o APK em `Builds/Android/` (no `.gitignore`); em batch, `-buildTarget Android -executeMethod Vanguard.EditorTools.AndroidBuild.BuildReleaseBatch` (ou `BuildDevStressBatch`; sem `-quit`). `AndroidBuildPlan` e `KeystoreConfig` são puros e testados. O keystore de release vem de variáveis `VANGUARD_KEYSTORE_*` ou de `keystore.properties` (ambos fora do git), é aplicado só durante o build e os Project Settings voltam ao que eram (nunca gravam caminho nem senha); sem keystore o APK sai com a chave de debug e avisa. Um build real já foi validado com `aapt2` (pacote `com.vanguard.projectvanguard`, minSdk 26, retrato, só `arm64-v8a`, IL2CPP, ~42 MB). `Vanguard/Setup/Branding` gera por código o ícone e a logo do splash em `Art/Branding/` e `Vanguard/Setup/Quality` ajusta o URP Mobile (HDR e MSAA off, escala 0,8, sombras 35 m/1024/1 cascata, sem sombra suave; valores de partida, a calibrar com o aparelho). O Unity, ao compilar para Android, reserializa `DefaultVolumeProfile`, `UniversalRenderPipelineGlobalSettings`, `MultiplayerManager`, liga analytics em `UnityConnectSettings` e cria `ProjectSettings/Packages/` e `.utmp/`: não commitar esse ruído (reverter com `git checkout`). Guia completo em `ANDROID_BUILD.md`. **Teste de 60 FPS no aparelho real (Redmi Note 13 Pro 5G):** o stress (100 soldados, 50 inimigos, Development Build) deu 60 FPS estáveis em 2026-12-15 e o build de produção na fase 30 real (horda, máximo de melhorias) deu ~60 FPS sem frames perdidos em 2026-12-16 (`PROFILER_CHECKLIST.md`). **Falta medir** a luta contra o boss, 5 minutos seguidos (térmica) e a memória (Issue 6.17).
\- Enquadramento em telas altas (Issue 6.5, achado no teste em aparelho): a câmera do desenho (pitch 50°, FOV 45°, posição `(0; 16,1; -8,5)`) só mostra ±4,15 m na linha da tropa em 9:16 e ±3,32 m em 20:9, mas a pista vai de -4,5 a +4,5, e o chão visível acaba em z = 22,4 enquanto as armas alcançam 25 m. `CameraFraming` (puro) e `CameraAspectFitter` (no prefab da câmera, `Vanguard/Setup/Camera`) recuam a câmera **ao longo do próprio eixo de visão**, sem mudar pitch nem FOV, até a pista inteira (±4,5 + 0,4 m de folga) caber na largura e o chão visível chegar a 25 m (`MIN_VISIBLE_FAR_Z`, o alcance máximo das armas: nada é atingido fora da tela). Recalcula se a proporção mudar. Em telas mais altas o jogo aparece menor (no Redmi 20:9 a câmera fica bem mais longe). A interface usa `CanvasScaler` em **Expand** (mínimo 1080x1920); com Match 0,5 a largura útil caía abaixo de 1080 em telas altas e cortava os elementos. Há teste que varre os elementos centralizados da interface contra a largura de 1080. Não alterar `CAMERA_POSITION` sem rodar `CameraFramingTests`.
\- Textos das telas fora da gameplay (Issue 6.8, achado no teste em aparelho): o título do menu ("PROJECT VANGUARD", fonte 96) renderiza com ~1116 de largura e passava da tela de 1080 (Expand), cortado nas laterais; a caixa do texto não corta (`NoWrap`), então caixa e tela não bastam: vale a largura do texto RENDERIZADO. `UiSetup.MakeTextsFit` liga o ajuste automático de tamanho (máximo = tamanho desenhado, mínimo = 45%) em todos os textos do menu, da vitória e da derrota, no FIM do `Setup/UI` (para valer também para os botões de opções e as linhas de melhoria). O HUD de gameplay NÃO usa ajuste automático (ele atualiza o texto o tempo todo). `UiTextFitTests` mede o texto renderizado com os piores valores (ouro 2147483647, "FASE 30 CONCLUÍDA!", "TOQUE DE NOVO PARA CONFIRMAR") contra a largura da tela e a da caixa. Para conferir no aparelho: `adb exec-out screencap -p > tela.png` e abrir a imagem. Também: a etiqueta BOSS do HUD ficava sobre o contador de ouro quando ele pulsa (`HUDController`: escala `1 + punch`, até 2x, a partir do canto superior direito); agora fica sob a barra (20 px abaixo). Para testar layout NÃO meça `RectTransform`s do HUD em execução em lote (a tela é paisagem e o layout muda) nem no modo de edição (o `HudSafeArea` tem 100x100 até o `SafeAreaFitter` rodar): `Hud_BossTag_...` calcula o retângulo em unidades do canvas a partir de âncoras, pivôs e tamanhos sobre 1080x1920 e confere que o próprio teste detecta a geometria antiga.
\- Boss visível e horda (Issue 6.7, achados no teste em aparelho): (1) **nada é atingido antes de aparecer.** O que decide se um alvo alto aparece é o TOPO dele cruzar a borda de cima da tela, não o chão: o collider do boss (2,5 m) só aparecia com a frente em z ≈ 15 a 20, mas os tiros alcançavam 25 m e ele nascia em z = 30 (ficava ~13 s invisível e baleável). `CameraFraming.VisibleZForHeight` calcula esse z; o `CameraAspectFitter` publica `CombatBounds.MaxHitZ` (altura-alvo 2,5 m, nunca mais que 25 m; ~20,3 m em 9:16); o `SquadShooter` limita o alcance de cada projétil por `CombatBounds.ClampRange` e o `StageDirector` faz o boss nascer em `CombatBounds.BossSpawnZ` (limite + 4 m: logo acima da tela). Sem câmera (testes isolados) o limite é infinito e o boss nasce em 30. `BossVisibilityTests` (PlayMode, câmera real, 9:16 e 20:9) prova que o primeiro dano só vem com o boss na tela. O boss avança a 1,0 m/s (`BossDataSO.DEFAULT_APPROACH_SPEED`; o `Setup/Boss` migra o asset se ainda estiver nos 0,8 antigos), e o tempo-alvo de morte caiu porque a janela de luta encurtou. (2) **Horda:** o gerador acrescenta uma corrente de ondas de inimigos à parte (`AddHordeWaves`, gerador de números próprio, então portões, obstáculos e caixotes ficam idênticos ao que eram), em 3 curvas do `DifficultyCurveSO` (`hordeInterval` 2,5 s a 1,8 s, `hordeGroupSize` 5 a 7 por fileira, máx. 7, `hordeRows` curva por trechos: 1,6 na fase 1, 3,2 por volta da 12 e 4,5 na 30, para a fase 1 não afogar uma tropa de 10 soldados), com folga de 0,8 s de portões e obstáculos. Resultado nas 30 fases: de ~29 para ~141 inimigos na fase 1 (3 por segundo) e de ~83 para ~647 na 30 (~8,5 por segundo, ~27 a 32 na tela de uma vez nas fases médias). Foram três rodadas por pedido do jogador no aparelho (44 na fase 1 foi pouco; "bem mais"; "triplicar"); o teto físico é uma fileira de 7 a cada ~0,4 s (~17/s). Pico de vivos no pior caso ≤ ~76, abaixo do pool de 96 (`HordeTests`). Fileiras sem horário livre em até 1,2 s (longe de portões, obstáculos e de outras fileiras de inimigos) são DESCARTADAS: empurrar sempre para depois jogava as fileiras para além do fim nas fases altas (onde portões e obstáculos já ocupam boa parte da linha do tempo) e a densidade CAÍA na fase 30; duas fileiras coladas apareciam como dois inimigos no mesmo lugar; mais inimigos também rendem mais ouro por fase, então os custos das melhorias precisam acompanhar (Issue 6.3). **Atenção ao balanceamento:** o tiro é sempre reto, então uma tropa PARADA não consegue se defender de uma horda (na fase 1 ela morria aos 21 a 34 s; antes sobrevivia a fase toda); `balanceVersion` 5 restaura estes padrões. A calibração fina com jogo ativo é da Issue 6.3. Um laço `while(moved)` com `|a - (a + 0,8)| < 0,8` travou o gerador por erro de ponto flutuante: ao ajustar tempos, não repita "enquanto mexer".
\- Arraste auto-recuperável (Issue 6.9, achado no teste em aparelho: a tropa parou de seguir o dedo no meio da partida, uma vez, e só voltou reiniciando o app): o `DragInput` NÃO usa mais `InputAction` com eventos de "começou" e "soltou" (a causa mais provável é um toque capturado pelo sistema, por exemplo pelo gesto de borda do Xiaomi com a tropa no canto direito, que nunca avisa que soltou e deixa o estado preso; não foi reproduzido no aparelho). Agora ele é dirigido pelo ESTADO a cada frame: vale o toque em andamento MAIS RECENTE (um toque preso perde para um dedo novo, `startTime`), a posição é lida no mesmo frame em que é usada e perder o foco solta o arrasto; sem toque, usa o mouse (Editor). O `Update` percorre os 10 toques por índice (0 B, há teste). O código antigo falhava 3 de 4 testes de toque novos (`DragInputTouchTests`): além do toque preso, um arraste simples saltava (a posição lida no evento de "começou" podia estar desatualizada, 3,66 em vez de 2,25). Os testes antigos só simulavam mouse: ao mexer em entrada, simule TOQUE (`BeginTouch`/`MoveTouch`/`EndTouch`; `EndTouch` exige a posição). Um dedo já na tela quando a partida começa passa a arrastar sem precisar levantar e tocar de novo.
\- Combate: tiro sempre para frente (+Z), sem mira; a cadência vem só da arma. **Todos os soldados atiram** e o poder de fogo cresce linearmente com o contador: `WeaponDataSO.damage` é o dano de cada projétil de UM soldado e o dano total do volley é `damage × projéteis por soldado × activeCount`, repartido entre os projéteis (`VolleyMath`). Cada volley tem no máximo 60 projéteis (menos em armas muito rápidas, para caber em `MAX_ACTIVE = 280` projéteis no ar), saindo dos soldados em rodízio; acima de 100 soldados cada projétil leva `activeCount / visualCap` a mais de dano (§3.4). O pool de projéteis é dimensionado antes do combate (`VolleyMath.PoolSize`): nunca há `Instantiate` em combate.
\- Contato da tropa (Issue 6.16, relato no aparelho de dano "sem encostar"): o trigger da tropa é uma caixa QUADRADA de meia-largura `raio da espiral + 0,35 m`, maior que a formação (redonda; com 100 soldados o canto ficava a ~4,4 m do centro contra 2,8 m do soldado mais distante). Agora ela só detecta a aproximação (e serve a portões e caixotes); o dano de inimigos, concreto, barril e boss exige `SquadManager.Touches(collider.bounds)`: `SquadContact` (puro) testa o CÍRCULO da formação (`ContactRadius` = raio da espiral dos soldados visíveis + `SOLDIER_RADIUS` 0,2 m) contra a caixa do alvo no plano XZ, ignorando a altura. Por isso esses quatro scripts usam `OnTriggerStay` (o `Enter` dispara uma vez só) e o `SquadManager` zera o `sleepThreshold` do seu `Rigidbody` kinematic (parado ele dormiria e o Stay pararia). A caixa sempre contém o círculo (`TRIGGER_MARGIN` 0,15 m, há teste). Portões e caixotes continuam pelo trigger quadrado. Efeito de balanceamento: hordas batem menos pelos cantos; a calibração (#23, #57, #63) parte deste contato.
\- Identificação das armas: cada preset tem projétil próprio (Rifle: bala amarela alongada; Shotgun: bolinha vermelha; Minigun: traçante ciano fino; Rocket: míssil laranja grande) e o nome da arma atual flutua sob o contador da tropa (`SquadShooter.weaponLabel`). Teste manual em Play Mode: `Vanguard/Debug/Arma/...` (equipa uma arma) e `Vanguard/Debug/Tropa/...` (define o tamanho da tropa), além de `Vanguard/Debug/Spawn Boss`.
\- Portão evolutivo: evolui por **dano acumulado** (`MathGate.DAMAGE_PER_STEP = 10` por passo), não por projétil, e para em `|valor inicial|` (deixa de absorver tiros), para que atirar no portão não fabrique soldados sem limite.
\- Balanceamento do boss: a vida vem da tropa que o jogador consegue ter. `StageBalance` soma o melhor portão de cada par (`OptimisticSquad`), aplica a sobrevivência esperada (`squadSurvival`) e o gerador define `bossHealthMultiplier = tropa esperada × soldierDps × bossKillSeconds / bossReferenceHealth` (fases-marco × `milestoneBossFactor`). `soldierDps` e `bossReferenceHealth` devem acompanhar o preset Rifle e o `BossDataSO` (há teste). O boss só fica ao alcance do ponto em que aparece na tela até encostar na tropa (~19 s a 1,0 m/s, ver `CombatBounds`), então o tempo-alvo de luta fica abaixo disso (v3: 8 s na fase 1 a 11,5 s na 30, ×1,3 nas fases-marco). `DifficultyCurveSO.balanceVersion` versiona os padrões de balanceamento: o `Setup/Stages` restaura os padrões novos em assets com versão antiga (v2: ~20% do melhor caso na fase 10; com o rifle ela exige ~100 soldados, com o minigun ~55). A curva de dificuldade ainda é irregular entre fases (depende dos portões sorteados): refinar na Issue 6.3.
\- Provisório: o `GameManager` da cena inicia em `Playing` (definido por `CoreSetup`) até existirem menu (Epic 5) e `StageDirector` (3.4). Em batchmode, `SquadSetup.ImportTmpEssentialsAndExit` importa o TMP (precisa rodar sem `-quit`).
\- Tudo isso é criado pelo menu `Vanguard/Setup/Project` (`ProjectSetup.cs`), que também gera `MainCamera.prefab` (pitch 50°, FOV 45) e a `MainScene`.



\---



\## 5. Especificações das Mecânicas Principais



1\. \*\*Portões Matemáticos (`MathGate`):\*\*

&#x20;  - Operações: `Add (+)`, `Subtract (-)`, `Multiply (x)`, `Divide (÷)`.

&#x20;  - Portões lado a lado referenciam um ao outro via `pairedGate`. Ao colidir com um, ambos desativam seus colisores no mesmo frame para evitar dupla ativação.

&#x20;  - \*\*Modo Evolutivo:\*\* Se `isEvolvable == true`, cada impacto de projétil incrementa `value += stepPerHit`. Ao cruzar de `< 0` para `>= 0`, troca o material de Vermelho (`#FF3B30`) para Azul (`#00A8FF`).

2\. \*\*Armas (`WeaponDataSO`):\*\*

&#x20;  - `Rifle`: tiro único, cadência média.

&#x20;  - `Shotgun`: 5 projéteis em cone (`±15°`), alcance curto.

&#x20;  - `Minigun`: tiro único, cadência 3x maior, leve dispersão (`±3°`).

&#x20;  - `RocketLauncher`: cadência lenta, projétil com dano em área (`OverlapSphereNonAlloc`).

3\. \*\*Curva de Fase (`StageDirector`):\*\*

&#x20;  - Duração alvo: `60s` a `90s`.

&#x20;  - Ato 1 (0–25s): Portões simples e inimigos lentos.

&#x20;  - Ato 2 (25–65s): Velocidade +20%, portões evolutivos, obstáculos estáticos e barris explosivos.

&#x20;  - Ato 3 (65–90s): Portão multiplicador final seguido pelo `BossController` ocupando a pista (`X = -4.5` a `+4.5`).

4\. \*\*Meta-Progressão e Persistência:\*\*

&#x20;  - Sem construção de base.

&#x20;  - Dados salvos em `Application.persistentDataPath + "/save.json"` via `JsonUtility` contendo: `currentStage`, `gold`, `startSquadLevel`, `firePowerLevel`, `goldBonusLevel`.



\---



\## 6. Fluxo de Trabalho para o Agente (Claude Code)

Ao implementar qualquer nova feature ou issue do `BACKLOG.md`:

1\. \*\*Leia os scripts existentes\*\* na pasta alvo antes de criar novos arquivos para evitar duplicação de lógica.

2\. \*\*Gere código completo e compilável\*\*, incluindo cabeçalhos `using` necessários e tooltips (`\[Tooltip("...")]`) nos campos configuráveis no Inspector.

3\. \*\*Sempre crie ou atualize os `ScriptableObjects` correspondentes\*\* quando adicionar novas armas, eventos ou configurações de fase.

4\. \*\*Valide mentalmente a alocação de memória:\*\* garanta que nenhum código executado por frame gere lixo para o Garbage Collector (GC Alloc = 0 B).

5\. \*\*Decisões de projeto (ver `BACKLOG.md`):\*\* Unity 6; entregável é APK Android com 30 fases data-driven (`StageConfigSO` + `StageCatalogSO`); o usuário não opera o Editor Unity, então tudo que seria manual (prefabs, SOs, layers, cena, build) deve ser feito por scripts em `Scripts/Editor/` expostos em menus `Vanguard/...`, idempotentes; soldados sem `Animator`/`SkinnedMeshRenderer` (animação procedural); modelos gerados via Blender (`Art/Blender`) com Vertex Colors; aparelho de referência: Redmi Note Pro 5G.

6\. \*\*Regras de jogo fechadas:\*\* divisão arredonda para baixo com mínimo 1 (se `activeCount > 0`); teto de 9999 soldados; `activeCount == 0` → GameOver.

