#!/usr/bin/env python3
"""
Modelo da economia do Project Vanguard (Issue #59, Economia v2).

Lê os ASSETS REAIS do jogo (fases, inimigos, boss) e calcula quanto ouro cada fase rende e o que esse ouro compra sob
diferentes regras de preço. Reproduzível: `python Docs/economia_modelo.py` (rode na raiz do projeto).

Premissas (todas explícitas, ajuste aqui):
- O ouro vem SÓ dos inimigos e do boss derrotados por tiro (decisão do jogador: sem bônus de vitória, sem "Ganhos de Ouro").
- Ouro por abate = arredondar(ouroBase × multiplicadorDaFase)   (GoldManager usa Mathf.RoundToInt: arredonda 0,5 para par).
- O jogador derruba uma FRAÇÃO dos inimigos de cada fase (KILL_FRACTIONS); o boss sempre é derrotado ao vencer a fase.
- "Partida completa" = jogar as 30 fases em sequência, uma vez.
"""
import glob
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
STAGES = os.path.join(ROOT, "Assets", "_Project", "ScriptableObjects", "Stages")
ENEMIES = os.path.join(ROOT, "Assets", "_Project", "ScriptableObjects", "Enemies")

KILL_FRACTIONS = (1.0, 0.7, 0.5)      # 100% (teto), 70% (jogador ativo), 50% (conservador)
MILESTONES = (1, 3, 5, 10, 15, 20, 25, 30)


def field(text, name, default=None):
    m = re.search(r"^\s*%s:\s*([-\d.]+)\s*$" % re.escape(name), text, re.M)
    return float(m.group(1)) if m else default


def round_half_even(x):
    return int(round(x))  # Python também arredonda 0,5 para o par, como Mathf.RoundToInt


def load():
    common = field(open(os.path.join(ENEMIES, "Enemy_Common.asset"), encoding="utf-8").read(), "goldDrop", 1)
    armored = field(open(os.path.join(ENEMIES, "Enemy_Armored.asset"), encoding="utf-8").read(), "goldDrop", 5)
    boss = field(open(os.path.join(ENEMIES, "Boss_Default.asset"), encoding="utf-8").read(), "goldReward", 50)
    stages = []
    for path in sorted(glob.glob(os.path.join(STAGES, "Stage_*.asset"))):
        text = open(path, encoding="utf-8").read()
        mult = field(text, "goldMultiplier", 1.0)
        n_common = n_armored = 0
        for block in re.split(r"\n  - time:", text)[1:]:
            t = re.search(r"^\s*type:\s*(\d+)", block, re.M)
            c = re.search(r"^\s*count:\s*(\d+)", block, re.M)
            if not t or not c:
                continue
            if int(t.group(1)) == 1:
                n_common += int(c.group(1))
            elif int(t.group(1)) == 2:
                n_armored += int(c.group(1))
        stages.append({"n": int(field(text, "stageNumber")), "mult": mult, "common": n_common, "armored": n_armored})
    return common, armored, boss, stages


def stage_gold(stage, common, armored, boss, kill_fraction):
    per_common = round_half_even(common * stage["mult"])
    per_armored = round_half_even(armored * stage["mult"])
    per_boss = round_half_even(boss * stage["mult"])
    return kill_fraction * (stage["common"] * per_common + stage["armored"] * per_armored) + per_boss


# ---------------------------------------------------------------- preços
def exp_cost(base, growth, level):
    return round(base * growth ** level)


def levels_exponential(budget, base, growth, cap):
    """Quantos níveis o orçamento compra pelo preço exponencial atual (compra em sequência)."""
    level, spent = 0, 0
    while level < cap:
        c = exp_cost(base, growth, level)
        if spent + c > budget:
            break
        spent += c
        level += 1
    return level


def levels_tiered(budget, tiers, cap):
    """Níveis comprados com preço fixo por faixa. tiers = [(até_o_nível, preço), ...]; a última faixa vale até o teto."""
    level, spent = 0, 0
    while level < cap:
        price = next((pr for upto, pr in tiers if level < upto), tiers[-1][1])
        if spent + price > budget:
            break
        spent += price
        level += 1
    return level


NICE = (10, 15, 20, 25, 30, 40, 50, 60, 75, 80, 100, 120, 150, 200, 250, 300, 400, 500, 600, 750, 800, 1000, 1200,
        1500, 2000, 2500, 3000, 4000, 5000, 6000, 8000, 10000, 15000, 20000)


def fit_tiers(targets, budgets, cap, b2_min):
    """
    Procura 3 faixas de preço fixo (limites b1 < b2 e preços p1 < p2, em números redondos; a 3ª faixa custa 3x a 2ª) que
    reproduzam, fase a fase, os níveis que o preço exponencial de hoje entrega. A 3ª faixa (do nível b2 em diante) fica
    fora do alcance de hoje: é a "parede" de preço.
    """
    best = None
    for b1 in range(3, 9):
        for b2 in range(max(b1 + 3, b2_min), 23):
            for i1, p1 in enumerate(NICE):
                for i2 in range(i1 + 1, len(NICE)):
                    p2 = NICE[i2]
                    tiers = [(b1, p1), (b2, p2), (cap, p2 * 3)]
                    err = 0
                    for bud, tgt in zip(budgets, targets):
                        err += (levels_tiered(bud, tiers, cap) - tgt) ** 2
                    if best is None or err < best[0]:
                        best = (err, b1, b2, p1, p2)
    return best


def levels_fixed(budget, price, cap):
    return min(cap, int(budget // price))


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")  # o console do Windows usa cp1252 e não imprime "ⁿ" nem acentos
    common, armored, boss, stages = load()
    if len(stages) != 30:
        sys.exit(f"esperava 30 fases, achei {len(stages)}")

    print("# Modelo de economia (Issue #59)\n")
    print(f"Ouro base: inimigo comum {common:.0f}, blindado {armored:.0f}, boss {boss:.0f}. Multiplicador por fase de 1,0 a 3,0.\n")

    print("## 1. Ouro por fase (só abates + boss)\n")
    print("| Fase | Inimigos comuns | Blindados | Ouro/abate | Ouro (100%) | Ouro (70%) | Ouro (50%) |")
    print("| --- | --- | --- | --- | --- | --- | --- |")
    for s in stages:
        if s["n"] in MILESTONES:
            per = round_half_even(common * s["mult"])
            print(f"| {s['n']} | {s['common']} | {s['armored']} | {per} | "
                  + " | ".join(f"{stage_gold(s, common, armored, boss, f):,.0f}".replace(",", ".") for f in KILL_FRACTIONS) + " |")

    cumulative = {f: [] for f in KILL_FRACTIONS}
    for f in KILL_FRACTIONS:
        total = 0.0
        for s in stages:
            total += stage_gold(s, common, armored, boss, f)
            cumulative[f].append(total)

    print("\n## 2. Ouro ACUMULADO ao concluir a fase (uma passada)\n")
    print("| Concluída a fase | 100% | 70% | 50% |")
    print("| --- | --- | --- | --- |")
    for n in MILESTONES:
        print(f"| {n} | " + " | ".join(f"{cumulative[f][n - 1]:,.0f}".replace(",", ".") for f in KILL_FRACTIONS) + " |")
    run70 = cumulative[0.7][-1]
    print(f"\n**Uma partida completa (30 fases) a 70% de abates rende ~{run70:,.0f} de ouro.**".replace(",", "."))

    # ---------------------------------------------------------------- hoje
    print("\n## 3. HOJE (preço exponencial): o que o ouro de uma passada compra\n")
    print("Gasto dividido igualmente entre Tropa Inicial (40 × 1,30ⁿ) e Poder de Fogo (60 × 1,35ⁿ), tetos de 30 níveis.\n")
    print("| Concluída a fase | Soldados extras | Poder de fogo |")
    print("| --- | --- | --- |")
    for n in MILESTONES:
        half = cumulative[0.7][n - 1] / 2
        sq = levels_exponential(half, 40, 1.30, 30)
        fp = levels_exponential(half, 60, 1.35, 30)
        print(f"| {n} | +{sq} | +{fp * 5}% |")

    # ---------------------------------------------------------------- cenários fixos
    print("\n## 4. Cenários de PREÇO FIXO (tetos de 30 níveis em cada melhoria; fogo custa 1,5× o soldado)\n")
    print("O preço define em quantas partidas completas (70% de abates) o jogador maximiza tudo sem comprar.\n")
    cap_s, cap_f, ratio = 30, 30, 1.5
    units = cap_s + cap_f * ratio
    scenarios = [("A: ~3 partidas", 3), ("B: ~6 partidas", 6), ("C: ~10 partidas", 10)]
    prices = {}
    for name, runs in scenarios:
        p_s = run70 * runs / units
        # arredonda para múltiplos de 50 (fácil de explicar ao jogador)
        p_s = max(50, round(p_s / 50) * 50)
        prices[name] = (p_s, round(p_s * ratio / 50) * 50)

    print("| Cenário | Soldado | Nível de fogo (+5%) | Custo para maximizar tudo | Pacote de 1000 ouro compra |")
    print("| --- | --- | --- | --- | --- |")
    for name, _ in scenarios:
        p_s, p_f = prices[name]
        total = cap_s * p_s + cap_f * p_f
        print(f"| {name} | {p_s} | {p_f} | {total:,.0f} | {1000 / p_s:.1f} soldados |".replace(",", "."))

    print("\n### O que cada cenário dá ao concluir cada fase (70% de abates, 50/50 entre soldado e fogo)\n")
    header = "| Concluída a fase | HOJE (exponencial) | " + " | ".join(n for n, _ in scenarios) + " |"
    print(header)
    print("| --- | --- | " + " | ".join("---" for _ in scenarios) + " |")
    for n in MILESTONES:
        half = cumulative[0.7][n - 1] / 2
        today = f"+{levels_exponential(half, 40, 1.30, 30)} sold. / +{levels_exponential(half, 60, 1.35, 30) * 5}%"
        cells = []
        for name, _ in scenarios:
            p_s, p_f = prices[name]
            cells.append(f"+{levels_fixed(half, p_s, cap_s)} sold. / +{levels_fixed(half, p_f, cap_f) * 5}%")
        print(f"| {n} | {today} | " + " | ".join(cells) + " |")

    # ---------------------------------------------------------------- faixas ajustadas ao ritmo de hoje
    print("\n## 5. Preço fixo POR FAIXAS ajustado ao ritmo de hoje\n")
    print("O script procura 3 faixas (limites e preços redondos) que reproduzam, em cada fase, o poder que a curva "
          "exponencial atual dá (mesmo ouro: 70% de abates, 50/50). A 3ª faixa é a 'parede' (fora do alcance de hoje).\n")
    half = [cumulative[0.7][n - 1] / 2 for n in range(1, 31)]
    tgt_s = [levels_exponential(b, 40, 1.30, 30) for b in half]
    tgt_f = [levels_exponential(b, 60, 1.35, 30) for b in half]
    fit_s = fit_tiers(tgt_s, half, 30, max(tgt_s) + 1)
    fit_f = fit_tiers(tgt_f, half, 30, max(tgt_f) + 1)
    for label, fit in (("Soldado", fit_s), ("Poder de fogo (+5%/nível)", fit_f)):
        err, b1, b2, p1, p2 = fit
        print(f"- **{label}**: níveis 1-{b1} a **{p1}** cada; níveis {b1 + 1}-{b2} a **{p2}** cada; "
              f"níveis {b2 + 1}-30 a **{p2 * 3}** cada (parede). Erro quadrático vs hoje: {err}.")
    err_s, s1, s2, sp1, sp2 = fit_s
    err_f, f1, f2, fp1, fp2 = fit_f
    ts = [(s1, sp1), (s2, sp2), (30, sp2 * 3)]
    tf = [(f1, fp1), (f2, fp2), (30, fp2 * 3)]
    print("\n| Concluída a fase | HOJE (exponencial) | POR FAIXAS (ajustado) |")
    print("| --- | --- | --- |")
    for n in MILESTONES:
        b = cumulative[0.7][n - 1] / 2
        today = f"+{levels_exponential(b, 40, 1.30, 30)} sold. / +{levels_exponential(b, 60, 1.35, 30) * 5}%"
        mine = f"+{levels_tiered(b, ts, 30)} sold. / +{levels_tiered(b, tf, 30) * 5}%"
        print(f"| {n} | {today} | {mine} |")
    first_s = next((st['n'] for st in stages if cumulative[0.7][st['n'] - 1] >= sp1), None)
    print(f"\nPrimeiro soldado: hoje ao concluir a fase 1; por faixas ({sp1} de ouro), ao concluir a fase **{first_s}**.")
    cost_to_max = lambda tiers: sum(next((pr for upto, pr in tiers if lv < upto), tiers[-1][1]) for lv in range(30))
    print(f"Custo para maximizar: soldados {cost_to_max(ts):,} + fogo {cost_to_max(tf):,} = {cost_to_max(ts) + cost_to_max(tf):,} de ouro "
          f"(hoje: 349.200 + 1.393.295).".replace(",", "."))
    print("\n### A altura da 'parede' (3ª faixa = N vezes a 2ª) decide quantas partidas leva para maximizar tudo sem comprar\n")
    print("| Parede | Soldado nív. %d-30 | Fogo nív. %d-30 | Custo para maximizar tudo | Partidas completas (70%%) |" % (s2 + 1, f2 + 1))
    print("| --- | --- | --- | --- | --- |")
    for mult in (3, 6, 10):
        tsw = [(s1, sp1), (s2, sp2), (30, sp2 * mult)]
        tfw = [(f1, fp1), (f2, fp2), (30, fp2 * mult)]
        total = cost_to_max(tsw) + cost_to_max(tfw)
        print(f"| {mult}x | {sp2 * mult} | {fp2 * mult} | {total:,} | {total / run70:.1f} |".replace(",", "."))
    print("\nHoje o custo para maximizar é 1.742.495 (69 partidas): na prática, inalcançável jogando.")
    print(f"\nUm pacote de **1000 ouro** compra: {1000 // sp1} soldados na faixa 1, "
          f"{(1000 // sp2) if sp2 <= 1000 else 0} na faixa 2" + ("" if sp2 <= 1000 else " (a faixa 2 custa mais de 1000)") + ".")

    print("\n### Primeira compra: em que fase o jogador consegue comprar o PRIMEIRO soldado (70% de abates)?\n")
    first = lambda price: next((s['n'] for s in stages if cumulative[0.7][s['n'] - 1] >= price), None)
    print(f"- Hoje (40 de ouro): ao concluir a fase **{first(40)}**.")
    for name, _ in scenarios:
        p_s, _ = prices[name]
        print(f"- {name} ({p_s} de ouro): ao concluir a fase **{first(p_s)}**.")


if __name__ == "__main__":
    main()
