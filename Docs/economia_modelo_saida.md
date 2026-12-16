# Modelo de economia (Issue #59)

Ouro base: inimigo comum 1, blindado 5, boss 50. Multiplicador por fase de 1,0 a 3,0.

## 1. Ouro por fase (só abates + boss)

| Fase | Inimigos comuns | Blindados | Ouro/abate | Ouro (100%) | Ouro (70%) | Ouro (50%) |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 141 | 0 | 1 | 191 | 149 | 120 |
| 3 | 173 | 2 | 1 | 242 | 186 | 150 |
| 5 | 217 | 1 | 1 | 287 | 220 | 176 |
| 10 | 365 | 2 | 2 | 827 | 603 | 454 |
| 15 | 494 | 2 | 2 | 1.106 | 804 | 602 |
| 20 | 567 | 6 | 2 | 1.322 | 960 | 719 |
| 25 | 635 | 7 | 3 | 2.129 | 1.530 | 1.131 |
| 30 | 643 | 4 | 3 | 2.139 | 1.542 | 1.144 |

## 2. Ouro ACUMULADO ao concluir a fase (uma passada)

| Concluída a fase | 100% | 70% | 50% |
| --- | --- | --- | --- |
| 1 | 191 | 149 | 120 |
| 3 | 639 | 496 | 400 |
| 5 | 1.188 | 917 | 736 |
| 10 | 3.795 | 2.853 | 2.225 |
| 15 | 8.739 | 6.451 | 4.926 |
| 20 | 15.027 | 11.015 | 8.340 |
| 25 | 24.096 | 17.553 | 13.190 |
| 30 | 34.763 | 25.234 | 18.882 |

**Uma partida completa (30 fases) a 70% de abates rende ~25.234 de ouro.**

## 3. HOJE (preço exponencial): o que o ouro de uma passada compra

Gasto dividido igualmente entre Tropa Inicial (40 × 1,30ⁿ) e Poder de Fogo (60 × 1,35ⁿ), tetos de 30 níveis.

| Concluída a fase | Soldados extras | Poder de fogo |
| --- | --- | --- |
| 1 | +1 | +5% |
| 3 | +3 | +10% |
| 5 | +5 | +20% |
| 10 | +9 | +35% |
| 15 | +12 | +45% |
| 20 | +14 | +55% |
| 25 | +16 | +65% |
| 30 | +17 | +70% |

## 4. Cenários de PREÇO FIXO (tetos de 30 níveis em cada melhoria; fogo custa 1,5× o soldado)

O preço define em quantas partidas completas (70% de abates) o jogador maximiza tudo sem comprar.

| Cenário | Soldado | Nível de fogo (+5%) | Custo para maximizar tudo | Pacote de 1000 ouro compra |
| --- | --- | --- | --- | --- |
| A: ~3 partidas | 1000 | 1500 | 75.000 | 1.0 soldados |
| B: ~6 partidas | 2000 | 3000 | 150.000 | 0.5 soldados |
| C: ~10 partidas | 3350 | 5000 | 250.500 | 0.3 soldados |

### O que cada cenário dá ao concluir cada fase (70% de abates, 50/50 entre soldado e fogo)

| Concluída a fase | HOJE (exponencial) | A: ~3 partidas | B: ~6 partidas | C: ~10 partidas |
| --- | --- | --- | --- | --- |
| 1 | +1 sold. / +5% | +0 sold. / +0% | +0 sold. / +0% | +0 sold. / +0% |
| 3 | +3 sold. / +10% | +0 sold. / +0% | +0 sold. / +0% | +0 sold. / +0% |
| 5 | +5 sold. / +20% | +0 sold. / +0% | +0 sold. / +0% | +0 sold. / +0% |
| 10 | +9 sold. / +35% | +1 sold. / +0% | +0 sold. / +0% | +0 sold. / +0% |
| 15 | +12 sold. / +45% | +3 sold. / +10% | +1 sold. / +5% | +0 sold. / +0% |
| 20 | +14 sold. / +55% | +5 sold. / +15% | +2 sold. / +5% | +1 sold. / +5% |
| 25 | +16 sold. / +65% | +8 sold. / +25% | +4 sold. / +10% | +2 sold. / +5% |
| 30 | +17 sold. / +70% | +12 sold. / +40% | +6 sold. / +20% | +3 sold. / +10% |

## 5. Preço fixo POR FAIXAS ajustado ao ritmo de hoje

O script procura 3 faixas (limites e preços redondos) que reproduzam, em cada fase, o poder que a curva exponencial atual dá (mesmo ouro: 70% de abates, 50/50). A 3ª faixa é a 'parede' (fora do alcance de hoje).

- **Soldado**: níveis 1-8 a **75** cada; níveis 9-18 a **1000** cada; níveis 19-30 a **3000** cada (parede). Erro quadrático vs hoje: 41.
- **Poder de fogo (+5%/nível)**: níveis 1-8 a **150** cada; níveis 9-15 a **1500** cada; níveis 16-30 a **4500** cada (parede). Erro quadrático vs hoje: 20.

| Concluída a fase | HOJE (exponencial) | POR FAIXAS (ajustado) |
| --- | --- | --- |
| 1 | +1 sold. / +5% | +0 sold. / +0% |
| 3 | +3 sold. / +10% | +3 sold. / +5% |
| 5 | +5 sold. / +20% | +6 sold. / +15% |
| 10 | +9 sold. / +35% | +8 sold. / +40% |
| 15 | +12 sold. / +45% | +10 sold. / +45% |
| 20 | +14 sold. / +55% | +12 sold. / +50% |
| 25 | +16 sold. / +65% | +16 sold. / +65% |
| 30 | +17 sold. / +70% | +18 sold. / +75% |

Primeiro soldado: hoje ao concluir a fase 1; por faixas (75 de ouro), ao concluir a fase **1**.
Custo para maximizar: soldados 46.600 + fogo 79.200 = 125.800 de ouro (hoje: 349.200 + 1.393.295).

### A altura da 'parede' (3ª faixa = N vezes a 2ª) decide quantas partidas leva para maximizar tudo sem comprar

| Parede | Soldado nív. 19-30 | Fogo nív. 16-30 | Custo para maximizar tudo | Partidas completas (70%) |
| --- | --- | --- | --- | --- |
| 3x | 3000 | 4500 | 125.800 | 5.0 |
| 6x | 6000 | 9000 | 229.300 | 9.1 |
| 10x | 10000 | 15000 | 367.300 | 14.6 |

Hoje o custo para maximizar é 1.742.495 (69 partidas): na prática, inalcançável jogando.

Um pacote de **1000 ouro** compra: 13 soldados na faixa 1, 1 na faixa 2.

### Primeira compra: em que fase o jogador consegue comprar o PRIMEIRO soldado (70% de abates)?

- Hoje (40 de ouro): ao concluir a fase **1**.
- A: ~3 partidas (1000 de ouro): ao concluir a fase **6**.
- B: ~6 partidas (2000 de ouro): ao concluir a fase **9**.
- C: ~10 partidas (3350 de ouro): ao concluir a fase **11**.
