#!/usr/bin/env bash
# Cria labels, milestones e issues do Project Vanguard a partir do BACKLOG.md
# e adiciona cada issue ao Project "ia-shooter" (Project 10).
#
# Uso:
#   DRY_RUN=1 ./issues.sh   # apenas mostra o que seria criado
#   ./issues.sh             # cria de verdade (idempotente: pula issues/labels/milestones existentes)
#
# Requisitos: gh autenticado com escopos repo + project.

set -euo pipefail

REPO="marcosAlRocha/ia-shooter"
OWNER="marcosAlRocha"
PROJECT_TITLE="ia-shooter"
DRY_RUN="${DRY_RUN:-0}"

run() {
  if [ "$DRY_RUN" = "1" ]; then echo "[dry-run] $*"; else "$@"; fi
}

# ---------------------------------------------------------------- Labels
echo "==> Labels"
make_label() { run gh label create "$1" --color "$2" --description "$3" -R "$REPO" --force >/dev/null; }

make_label "epic"           "5319E7" "Épico principal"
make_label "setup"          "0E8A16" "Configuração inicial"
make_label "documentation"  "0075CA" "Documentação"
make_label "core"           "1D76DB" "Arquitetura base"
make_label "gameplay"       "D93F0B" "Mecânicas de jogo"
make_label "squad"          "F9A03F" "Esquadrão e formação"
make_label "gates"          "FF7B72" "Portões matemáticos"
make_label "combat"         "B60205" "Tiros e armas"
make_label "enemies"        "8B0000" "Inimigos, barris e boss"
make_label "performance"    "FBCA04" "Otimização"
make_label "editor-tooling" "006B75" "Scripts de Editor Unity (menu Vanguard/...)"
make_label "art"            "C2E0C6" "Modelos, shaders e VFX"
make_label "optimization"   "E4E669" "Otimização de assets"
make_label "audio"          "BFD4F2" "Efeitos sonoros e música"
make_label "ui"             "FEF2C0" "Interface do usuário"
make_label "progression"    "C5DEF5" "Meta-progressão, ouro e save"
make_label "polish"         "D4C5F9" "Acabamento"
make_label "quality"        "0052CC" "Testes e balanceamento"
make_label "release"        "000000" "Build e publicação"
make_label "priority:high"   "B60205" "Prioridade alta"
make_label "priority:medium" "FBCA04" "Prioridade média"
make_label "priority:low"    "0E8A16" "Prioridade baixa"

# ------------------------------------------------------------ Milestones
echo "==> Milestones"
make_milestone() {
  local title="$1" desc="$2"
  if gh api "repos/$REPO/milestones?state=all&per_page=100" --jq '.[].title' | grep -Fxq "$title"; then
    echo "  (existe) $title"
  else
    run gh api "repos/$REPO/milestones" -f title="$title" -f description="$desc" >/dev/null
    echo "  criado: $title"
  fi
}

M1="M1 - Foundation & Tooling"
M2="M2 - Core Gameplay Loop"
M3="M3 - Combat & Enemies"
M4="M4 - Art & Audio"
M5="M5 - UI & Persistence"
M6="M6 - Release"

make_milestone "$M1" "Repositório, projeto Unity 6, tooling de Editor, pooling, eventos, input"
make_milestone "$M2" "Esquadrão, formação, portões e regras de jogo"
make_milestone "$M3" "Armas, inimigos, boss, sistema de 30 fases, ouro e fluxo de fim de fase"
make_milestone "$M4" "Modelos via Blender, VFX e áudio"
make_milestone "$M5" "HUD, tela inicial, upgrades permanentes, save, tutorial"
make_milestone "$M6" "Testes, build Android, balanceamento e créditos"

# ---------------------------------------------------------------- Issues
EXISTING_TITLES="$(gh issue list -R "$REPO" --state all --limit 500 --json title --jq '.[].title' 2>/dev/null || true)"

# make_issue "<título>" "<milestone>" "<labels,csv>" "<corpo>"
make_issue() {
  local title="$1" milestone="$2" labels="$3" body="$4"
  if printf '%s\n' "$EXISTING_TITLES" | grep -Fxq "$title"; then
    echo "  (existe) $title"
    return
  fi
  run gh issue create -R "$REPO" \
    --title "$title" \
    --milestone "$milestone" \
    --label "$labels" \
    --project "$PROJECT_TITLE" \
    --body "$body"
  echo "  criada: $title"
}

echo "==> Issues"

# ============================ EPIC 1 ============================
make_issue "[1.1] Repositório, projeto Unity 6 e contexto Claude Code" "$M1" "epic,setup,documentation,priority:high" \
'Git, Unity 6 URP em retrato e estrutura `Assets/_Project/...`.

- [ ] Primeiro push (`.gitignore` Unity e `.gitattributes` com LFS já criados)
- [ ] Criar projeto Unity 6 (template URP) na raiz do repo
- [ ] Game View 1080x1920; Player Settings: retrato fixo, Android, IL2CPP, ARM64
- [ ] Criar hierarquia de pastas (incl. `Scripts/Editor`, `Tests/EditMode`, `Tests/PlayMode`, `Art/Blender`)
- [ ] `CLAUDE.md` atualizado com as pastas e decisões

**Critério de aceite:** projeto abre sem erros; push inicial feito; `CLAUDE.md` na raiz.'

make_issue "[1.2] Script de Editor: layers, collision matrix e cena base" "$M1" "setup,editor-tooling,priority:high" \
'Menu `Vanguard/Setup/Project`, idempotente.

- [ ] Criar layers `Squad`, `Gates`, `Enemies`, `Obstacles`, `Pickups`, `Projectiles`
- [ ] Configurar matriz de colisão conforme `CLAUDE.md` §4.C (decidir layer de barril/caixote)
- [ ] Câmera top-down (X=50°, FOV 45) como prefab em `Prefabs/Core`
- [ ] Criar `MainScene` com câmera, luz e managers

**Critério de aceite:** rodar o menu num projeto limpo deixa a cena pronta; rodar duas vezes não duplica nada.'

make_issue "[1.3] Object Pooling, Event Channels e GameManager" "$M1" "core,performance,priority:high" \
'- [ ] `GameEventSO`, `IntEventSO`, `FloatEventSO` com `Raise()`/`RegisterListener()`/`UnregisterListener()`
- [ ] `PoolManager` (wrapper de `ObjectPool<T>`) para projéteis, inimigos, soldados, textos de dano, partículas
- [ ] `GameManager` com estados `Menu`, `Playing`, `BossFight`, `Victory`, `GameOver`
- [ ] Editor script que cria as instâncias de eventos em `ScriptableObjects/Events/`

**Critério de aceite:** testes EditMode do pool (get/release/limite); nenhum `Instantiate`/`Destroy` fora de prewarm.'

make_issue "[1.4] Input System e câmera" "$M1" "core,gameplay,priority:high" \
'- [ ] Input Actions para drag horizontal (touch e mouse)
- [ ] Câmera acompanhando só o eixo Z (ou fixa com treadmill)

**Critério de aceite:** drag responde sem inércia; funciona com mouse no Editor e touch no aparelho.'

# ============================ EPIC 2 ============================
make_issue "[2.1] Controle lateral e formação da multidão" "$M2" "epic,gameplay,squad,performance,priority:high" \
'- [ ] Movimento com `Mathf.Clamp` em `-4.5..+4.5`
- [ ] Espiral de Fermat + `Vector3.Lerp` no `SquadManager` (sem Rigidbody/Collider individual)
- [ ] `visualCap = 100` com multiplicador de dano `(float)activeCount / visualCap`
- [ ] Contador TMP flutuante com o total real
- [ ] Animação procedural dos soldados (bobbing/recuo), sem `Animator`

**Critério de aceite:** 100 soldados visíveis sem GC alloc; testes EditMode da Espiral de Fermat e do `visualCap`.'

make_issue "[2.2] Portões matemáticos e evolutivos" "$M2" "gameplay,gates,priority:high" \
'- [ ] `MathGate` com `+`, `-`, `x`, `÷` e `pairedGate` (ambos desativam colisores no mesmo frame)
- [ ] Modo evolutivo: `value += stepPerHit` por impacto; Vermelho `#FF3B30` → Azul `#00A8FF` ao cruzar 0
- [ ] Material URP/Unlit transparente com `enableInstancing = true`
- [ ] Texto do valor no portão (TMP)

**Critério de aceite:** testes EditMode de todas as operações e do cruzamento de zero.'

make_issue "[2.3] Dano ao esquadrão, derrota e regras de balanceamento" "$M2" "gameplay,squad,priority:high" \
'Regras fechadas: divisão arredonda para baixo com mínimo 1 (se `activeCount > 0`); teto 9999 soldados; `activeCount == 0` → GameOver.

- [ ] Contato com inimigo comum: perde N soldados (parâmetro do `EnemyDataSO`)
- [ ] Obstáculo de concreto esmaga fração da tropa se não desviado
- [ ] Subtração com piso em 0
- [ ] Eventos `OnSquadCountChanged` e `OnSquadDamaged`

**Critério de aceite:** testes EditMode das regras; valores configuráveis em SO.'

# ============================ EPIC 3 ============================
make_issue "[3.1] Tiros, projéteis e armas" "$M3" "epic,gameplay,combat,priority:high" \
'- [ ] `WeaponDataSO` (cadência, dano, velocidade, projéteis, espalhamento, raio de área)
- [ ] Presets: Rifle, Shotgun (5 em cone ±15°), Minigun (3x cadência, ±3°), RocketLauncher (splash)
- [ ] `Projectile` via `transform.Translate` + `Physics.RaycastNonAlloc`; explosão via `OverlapSphereNonAlloc` com buffers pré-alocados
- [ ] `WeaponCrate` destrutível que aplica a arma à tropa durante a fase
- [ ] Disparo automático com Range 25m

**Critério de aceite:** 300 projéteis ativos sem GC alloc no Profiler.'

make_issue "[3.2] Inimigos: comum, blindado, obstáculos e barris" "$M3" "gameplay,enemies,priority:high" \
'- [ ] `EnemyBase` com vida, movimento linear em Z e retorno ao Pool
- [ ] `EnemyDataSO` (vida, velocidade, dano de contato, ouro dropado)
- [ ] Variante Blindado (alta vida, exige foco de fogo)
- [ ] Obstáculos de concreto estáticos
- [ ] Barril explosivo (`OverlapSphereNonAlloc`)

**Critério de aceite:** inimigos nascem e morrem só via pool.'

make_issue "[3.3] Boss" "$M3" "gameplay,enemies,priority:medium" \
'- [ ] `BossController` ocupando `X=-4.5..+4.5` com barra de vida numérica
- [ ] Derrota ao encostar na linha frontal do esquadrão; vitória ao zerar a vida
- [ ] Transição `Playing` → `BossFight`

**Critério de aceite:** vida do boss escalada pelo `StageConfigSO`.'

make_issue "[3.4] Sistema de fases data-driven e gerador das 30 fases" "$M3" "epic,gameplay,core,editor-tooling,priority:high" \
'Adicionar uma fase nova deve ser só gerar um `StageConfigSO`, sem alterar código.

- [ ] `StageConfigSO`: duração, eventos com tempo/Z (tipo, lane X, parâmetros), vida do boss, multiplicadores
- [ ] `StageDirector` que apenas interpreta o `StageConfigSO` (Ato 1: 0–25s, Ato 2: 25–65s com +20% velocidade, Ato 3: 65–90s)
- [ ] `DifficultyCurveSO` (vida, velocidade, densidade, vida do boss por número da fase)
- [ ] Editor script `Vanguard/Stages/Generate` gerando fases 1–30 com seed determinística, sem sobrescrever ajustes manuais marcados
- [ ] Fases-marco (10, 20, 30) com boss maior/variante
- [ ] `StageCatalogSO` com a lista ordenada; `currentStage` do save indexa nele
- [ ] Teste EditMode: as 30 fases são válidas (sem portão impossível, duração 60–90s, boss presente)

**Critério de aceite:** gerar a fase 31 exige só mudar o número de fases no gerador.'

make_issue "[3.5] Ouro e drops" "$M3" "gameplay,progression,priority:medium" \
'- [ ] Drop por kill e coleta automática
- [ ] Bônus de vitória
- [ ] Aplicação de `goldBonusLevel`
- [ ] Evento `OnGoldChanged`'

make_issue "[3.6] Fluxo de fim de fase" "$M3" "gameplay,ui,priority:high" \
'- [ ] Telas de Vitória e Derrota
- [ ] Reiniciar, Próxima fase e voltar ao menu
- [ ] Atualização de `currentStage` e do save'

# ============================ EPIC 4 ============================
make_issue "[4.1] Modelos low-poly via Blender (scripts bpy)" "$M4" "epic,art,optimization,priority:medium" \
'Gerar modelos por script Python no Blender headless (`blender -b -P script.py`), com Vertex Colors e baixo polycount.

- [ ] Scripts em `Art/Blender/`: soldado, zumbi comum, blindado, boss (2–3 variações), barril, caixote de arma, bloco de concreto, segmento de pista, cones/barreiras
- [ ] Exportar FBX (escala/eixos corretos para Unity)
- [ ] Material único com Vertex Colors e `enableInstancing = true`
- [ ] Editor script que importa os FBX e monta os prefabs (pool-ready)
- [ ] Esteira infinita (Treadmill) reciclando segmentos de pista

**Critério de aceite:** soldado ≤ 300 triângulos; prefabs gerados por menu.'

make_issue "[4.2] VFX e feedback" "$M4" "art,polish,priority:low" \
'- [ ] Partículas pooladas (tiro, explosão, morte)
- [ ] Hit flash e screen shake leve
- [ ] Texto de dano flutuante pooled
- [ ] Haptics em eventos-chave'

make_issue "[4.3] Áudio com pitch dinâmico" "$M4" "audio,polish,priority:low" \
'- [ ] SFX (tiro, portão +/-, explosão, vitória/derrota) e loop 130–140 BPM; licenças registradas em `CREDITS.md`
- [ ] `AudioManager` com pool de `AudioSource`, pitch 0.95–1.05 e limite de vozes simultâneas para disparos'

# ============================ EPIC 5 ============================
make_issue "[5.1] HUD de partida" "$M5" "ui,priority:medium" \
'- [ ] Barra de progresso até o Boss, ouro da partida, número da fase
- [ ] Comunicação só via Event Channels (sem referência direta a gameplay)'

make_issue "[5.2] Tela inicial e upgrades permanentes" "$M5" "ui,progression,priority:medium" \
'- [ ] Esquadrão parado, botão `JOGAR`, fase atual (1–30)
- [ ] 3 upgrades: Tropa Inicial (+1/nível), Poder de Fogo (+5%/nível), Ganhos de Ouro
- [ ] Custo crescente configurável em SO'

make_issue "[5.3] Save system" "$M5" "core,progression,priority:medium" \
'- [ ] `save.json` em `Application.persistentDataPath` via `JsonUtility` (`currentStage`, `gold`, `startSquadLevel`, `firePowerLevel`, `goldBonusLevel`)
- [ ] Versionamento do arquivo e tolerância a arquivo corrompido
- [ ] Testes EditMode'

make_issue "[5.4] Tutorial e configurações" "$M5" "ui,polish,priority:low" \
'- [ ] Dica de "arraste" na fase 1
- [ ] Opções de som, música e vibração'

# ============================ EPIC 6 ============================
make_issue "[6.1] Testes e cena de stress" "$M6" "quality,performance,priority:high" \
'- [ ] Testes EditMode (gates, Fermat, visualCap, save, validação das 30 fases)
- [ ] Cena de stress: 100 soldados, 300 projéteis, 50 inimigos
- [ ] Checklist de Profiler com GC Alloc = 0 B'

make_issue "[6.2] Build Android e teste em aparelho" "$M6" "release,priority:high" \
'Aparelho de referência: **Redmi Note Pro 5G**.

- [ ] Keystore (fora do git), ícone e splash
- [ ] Build via script (`Vanguard/Build/Android`)
- [ ] Teste de 60 FPS no aparelho real
- [ ] Ajuste de qualidade (resolução, sombras)'

make_issue "[6.3] Balanceamento das 30 fases" "$M6" "gameplay,quality,priority:medium" \
'- [ ] Playtest das fases 1, 5, 10, 20 e 30
- [ ] Ajuste da `DifficultyCurveSO`
- [ ] Verificar que os upgrades permanentes mantêm a progressão viável sem grind excessivo'

make_issue "[6.4] Créditos e licenças" "$M6" "documentation,priority:low" \
'- [ ] `CREDITS.md` com origem e licença de cada asset externo de áudio/arte'

echo "==> Concluído"
