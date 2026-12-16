#!/usr/bin/env python3
"""
Modelo do Poder de Fogo (Issue #63): o bônus de dano por nível parece fraco no aparelho. Este script mede por quê e compara alternativas.

Lê os ASSETS REAIS (arma Rifle, inimigos, 30 fases, UpgradeConfig) e responde:
1. Quantos ACERTOS INTEIROS cada inimigo leva para morrer em cada nível de Poder de Fogo (o dano é decimal, mas a vida cai por
   acerto): quantos níveis comprados NÃO mudam nada no abate.
2. Quanto de dano total cada compra rende por 1000 de ouro: Poder de Fogo x Tropa Inicial.
3. Fórmulas alternativas do bônus (linear 0,05 atual, linear maior, composto).

Reproduzível: `python Docs/poder_de_fogo_modelo.py` na raiz do projeto (só biblioteca padrão). Saída em Docs/poder_de_fogo_modelo_saida.md.

Limites do modelo (honestidade): trata um alvo isolado atingido por projéteis de dano igual. No jogo, vários projéteis de soldados
diferentes caem no mesmo inimigo e o excesso de dano de um acerto não passa para o próximo (overkill), então os degraus reais
ficam um pouco suavizados; a conclusão qualitativa (ganho pequeno e em degraus) vale. Não mede o aparelho.
"""
import glob
import math
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SO = os.path.join(ROOT, "Assets", "_Project", "ScriptableObjects")

MAX_PER_VOLLEY = 60
MAX_ACTIVE = 280
VISUAL_CAP = 100
SQUAD_BASE = 10  # Squad.prefab: startCount


def num(text, name, default=None):
    m = re.search(r"^\s*%s:\s*([-\d.]+)\s*$" % re.escape(name), text, re.M)
    return float(m.group(1)) if m else default


def read(path):
    return open(path, encoding="utf-8").read()


def load():
    rifle = read(os.path.join(SO, "Weapons", "Rifle.asset"))
    weapon = {k: num(rifle, k) for k in ("fireRate", "damage", "projectileCount", "projectileSpeed", "range")}
    hp_common = num(read(os.path.join(SO, "Enemies", "Enemy_Common.asset")), "maxHealth")
    hp_armored = num(read(os.path.join(SO, "Enemies", "Enemy_Armored.asset")), "maxHealth")
    stages = []
    for path in sorted(glob.glob(os.path.join(SO, "Stages", "Stage_*.asset"))):
        t = read(path)
        stages.append((int(num(t, "stageNumber")), num(t, "enemyHealthMultiplier", 1.0)))
    cfg = read(os.path.join(SO, "Economy", "UpgradeConfig.asset"))
    per_squad = int(num(cfg, "squadPerLevel", 1))
    per_fire = num(cfg, "firePowerPerLevel", 0.05)

    def tiers(block_name):
        block = re.search(r"^  %s:\n(.*?)(?=^  \w|\Z)" % block_name, cfg, re.M | re.S).group(1)
        return [(int(a), int(b)) for a, b in re.findall(r"untilLevel:\s*(\d+)\s*\n\s*cost:\s*(\d+)", block)]

    return weapon, hp_common, hp_armored, stages, per_squad, per_fire, tiers("startSquad"), tiers("firePower")


def cost_of(tiers, level):
    """Preço de comprar o nível (level+1) a partir de `level` já comprados (faixa pelo 'até o nível')."""
    for until, cost in tiers:
        if level < until:
            return cost
    return tiers[-1][1]


def projectiles_per_volley(w, visible):
    lifetime = w["range"] / max(0.1, w["speed"] if "speed" in w else w["projectileSpeed"])
    in_flight = max(1, math.ceil(w["fireRate"] * lifetime)) + 1
    max_per = max(1, min(MAX_PER_VOLLEY, MAX_ACTIVE // in_flight))
    return min(max(1, visible) * max(1, int(w["projectileCount"])), max_per)


def damage_per_projectile(w, soldiers):
    visible = min(soldiers, VISUAL_CAP)
    total = w["damage"] * max(1, int(w["projectileCount"])) * soldiers
    return total / projectiles_per_volley(w, visible)


def hits_to_kill(hp, dmg):
    return max(1, math.ceil(round(hp / dmg, 9)))


def mult_linear(per):
    return lambda level: 1.0 + level * per


def mult_compound(rate):
    return lambda level: rate ** level


def main():
    w, hp_c, hp_a, stages, per_squad, per_fire, squad_tiers, fire_tiers = load()
    out = []
    p = out.append

    p("# Modelo do Poder de Fogo (Issue #63)\n")
    p("Gerado por `Docs/poder_de_fogo_modelo.py` a partir dos assets reais. Veja o cabeçalho do script para os limites do modelo.\n")
    p(f"- Rifle: dano {w['damage']:g} por soldado, cadência {w['fireRate']:g}/s, velocidade {w['projectileSpeed']:g}, alcance {w['range']:g}; "
      f"projéteis por volley ≤ {projectiles_per_volley(w, 100)}.")
    p(f"- Inimigo comum {hp_c:g} de vida, blindado {hp_a:g}; vida da fase = vida base × multiplicador (1,00 na fase 1 a 6,00 na 30).")
    p(f"- Poder de Fogo atual: +{per_fire * 100:g}% por nível (linear, nível máx. 30). Tropa Inicial: +{per_squad} soldado por nível (base {SQUAD_BASE}).")
    p(f"- Preços Poder de Fogo: {fire_tiers}; Tropa Inicial: {squad_tiers} (faixa = (até o nível, custo)).\n")

    # ------------------------------------------------------------ 1. acertos inteiros
    p("## 1. Níveis de Poder de Fogo que NÃO mudam o abate (acertos inteiros)\n")
    p("Para cada tamanho de tropa e cada fase: de 30 níveis, em quantos o número de acertos para matar o inimigo comum "
      "**não diminui** em relação ao nível anterior (compra sem efeito no abate) e quanto o abate melhora de verdade "
      "(nível 0 -> 30) contra o prometido (+150% de dano = abate 2,5x mais rápido).\n")
    p("| Tropa | Fase | Vida do comum | Acertos nível 0 | nível 8 | nível 15 | nível 30 | Níveis sem efeito (de 30) |")
    p("| --- | --- | --- | --- | --- | --- | --- | --- |")
    mult = mult_linear(per_fire)
    dead_total = 0
    rows = 0
    for soldiers in (10, 23, 40, 100):
        d0 = damage_per_projectile(w, soldiers)
        for number, hmult in stages:
            if number not in (1, 5, 10, 15, 20, 30):
                continue
            hp = hp_c * hmult
            hits = [hits_to_kill(hp, d0 * mult(level)) for level in range(31)]
            dead = sum(1 for level in range(1, 31) if hits[level] >= hits[level - 1])
            dead_total += dead
            rows += 1
            p(f"| {soldiers} | {number} | {hp:.1f} | {hits[0]} | {hits[8]} | {hits[15]} | {hits[30]} | **{dead}** |")
    p(f"\nMédia: **{dead_total / rows:.1f} de 30 níveis** não mudam o abate do inimigo comum nestes cenários.\n")

    # ------------------------------------------------------------ 2. retorno por ouro
    p("## 2. Retorno por 1000 de ouro: Poder de Fogo x Tropa Inicial\n")
    p("Ganho relativo no **dano total** (tropa × multiplicador) da PRÓXIMA compra, dividido pelo preço, em %/1000 de ouro. "
      "O dano total é linear no tamanho da tropa (também acima de 100, pelo multiplicador de visualCap) e no bônus.\n")
    p("| Tropa Inicial (nível) | Poder de Fogo (nível) | Próx. Tropa: ganho % | custo | **%/1000 ouro** | Próx. Fogo: ganho % | custo | **%/1000 ouro** | Vence |")
    p("| --- | --- | --- | --- | --- | --- | --- | --- | --- |")
    for ls, lf in ((0, 0), (5, 3), (8, 8), (13, 7), (13, 15), (18, 15), (22, 20), (29, 29)):
        n = SQUAD_BASE + ls * per_squad
        gs = per_squad / n
        cs = cost_of(squad_tiers, ls)
        gf = (mult(lf + 1) - mult(lf)) / mult(lf)
        cf = cost_of(fire_tiers, lf)
        rs, rf = gs * 100 / (cs / 1000), gf * 100 / (cf / 1000)
        p(f"| {ls} ({n} soldados) | {lf} (x{mult(lf):.2f}) | {gs * 100:.1f} | {cs} | **{rs:.2f}** | {gf * 100:.1f} | {cf} | **{rf:.2f}** | "
          f"{'Tropa' if rs > rf else 'Fogo'} ({max(rs, rf) / max(min(rs, rf), 1e-9):.1f}x) |")

    # ------------------------------------------------------------ 3. alternativas
    p("\n## 3. Fórmulas alternativas do bônus\n")
    p("Multiplicador de dano por nível de Poder de Fogo e ganho da PRÓXIMA compra (%). Preços iguais aos atuais. "
      "'Max' = multiplicador no nível 30 (custo de maximizar não muda: só o poder).\n")
    alts = (
        ("Atual: linear +5%/nível", mult_linear(0.05)),
        ("Linear +8%/nível", mult_linear(0.08)),
        ("Linear +10%/nível", mult_linear(0.10)),
        ("Composto x1,05/nível", mult_compound(1.05)),
        ("Composto x1,07/nível", mult_compound(1.07)),
        ("Composto x1,10/nível", mult_compound(1.10)),
    )
    p("| Fórmula | x nível 8 | x nível 15 | x Max (30) | Ganho próx. no nível 0 | 8 | 15 | 29 | Tropa 10 + Fogo 7: %/1000 ouro (Fogo) |")
    p("| --- | --- | --- | --- | --- | --- | --- | --- | --- |")
    for name, m in alts:
        g = lambda lv: (m(lv + 1) - m(lv)) / m(lv) * 100
        r = g(7) / (cost_of(fire_tiers, 7) / 1000)
        p(f"| {name} | x{m(8):.2f} | x{m(15):.2f} | x{m(30):.2f} | {g(0):.1f}% | {g(8):.1f}% | {g(15):.1f}% | {g(29):.1f}% | {r:.2f} |")

    # ------------------------------------------------------------ 4. degraus no cenário do jogador
    p("\n## 4. O cenário relatado: tropa de 23 soldados, fase 12\n")
    hp = hp_c * dict(stages)[12]
    d0 = damage_per_projectile(w, 23)
    p(f"Vida do comum na fase 12: {hp:.2f}. Dano por projétil de 23 soldados: {d0:.2f} (nível 0).\n")
    p("| Nível de Poder de Fogo | Multiplicador | Dano por projétil | Acertos para matar o comum | Acertos para matar o blindado |")
    p("| --- | --- | --- | --- | --- |")
    for level in (0, 1, 2, 3, 5, 7, 8, 10, 12, 15, 20, 30):
        d = d0 * mult(level)
        p(f"| {level} | x{mult(level):.2f} | {d:.2f} | {hits_to_kill(hp, d)} | {hits_to_kill(dict(stages)[12] * hp_a, d)} |")

    # ------------------------------------------------------------ 5. proposta
    def avg_dead_levels(m):
        total = rows_n = 0
        for soldiers in (10, 23, 40, 100):
            d0 = damage_per_projectile(w, soldiers)
            for number, hmult in stages:
                if number not in (1, 5, 10, 15, 20, 30):
                    continue
                hits = [hits_to_kill(hp_c * hmult, d0 * m(level)) for level in range(31)]
                total += sum(1 for level in range(1, 31) if hits[level] >= hits[level - 1])
                rows_n += 1
        return total / rows_n

    p("\n## 5. Proposta: bônus composto menor (x1,04 por nível)\n")
    p("Ideia: manter o poder do começo e do meio (onde o jogador já testou e a economia foi calibrada) e reforçar só os níveis caros, "
      "onde o bônus linear cai para +2% por nível. O composto x1,04 quase iguala o linear até o nível 15 e passa a render +4% por nível depois.\n")
    p("| Nível | Linear +5% (atual) | Composto x1,04 | Diferença |")
    p("| --- | --- | --- | --- |")
    cur, prop = mult_linear(0.05), mult_compound(1.04)
    for level in (1, 4, 8, 12, 15, 20, 25, 30):
        p(f"| {level} | x{cur(level):.2f} | x{prop(level):.2f} | {(prop(level) / cur(level) - 1) * 100:+.1f}% |")
    p("\nRetorno por 1000 de ouro, Fogo (composto x1,04) x Tropa Inicial, nos mesmos estados da seção 2:\n")
    p("| Tropa Inicial (nível) | Poder de Fogo (nível) | Tropa %/1000 ouro | Fogo atual %/1000 | **Fogo x1,04 %/1000** |")
    p("| --- | --- | --- | --- | --- |")
    for ls, lf in ((0, 0), (8, 8), (13, 7), (13, 15), (18, 15), (22, 20), (29, 29)):
        n = SQUAD_BASE + ls * per_squad
        rs = per_squad / n * 100 / (cost_of(squad_tiers, ls) / 1000)
        cf = cost_of(fire_tiers, lf) / 1000
        ra = (cur(lf + 1) - cur(lf)) / cur(lf) * 100 / cf
        rp = (prop(lf + 1) - prop(lf)) / prop(lf) * 100 / cf
        p(f"| {ls} ({n}) | {lf} | {rs:.2f} | {ra:.2f} | **{rp:.2f}** |")
    p(f"\nNíveis sem efeito no abate (média dos 24 cenários da seção 1): atual **{avg_dead_levels(cur):.1f}**, "
      f"composto x1,04 **{avg_dead_levels(prop):.1f}** de 30. Os degraus de acertos inteiros são inerentes (vida fixa e dano por acerto): "
      "a proposta não os elimina, só aumenta o ganho por compra nos níveis caros.\n")

    # Saída em UTF-8 mesmo no console do Windows (cp1252).
    sys.stdout.buffer.write(("\n".join(out) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
