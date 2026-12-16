# Modelo do Poder de Fogo (Issue #63)

Gerado por `Docs/poder_de_fogo_modelo.py` a partir dos assets reais. Veja o cabeçalho do script para os limites do modelo.

- Rifle: dano 1 por soldado, cadência 4/s, velocidade 32, alcance 25; projéteis por volley ≤ 56.
- Inimigo comum 10 de vida, blindado 100; vida da fase = vida base × multiplicador (1,00 na fase 1 a 6,00 na 30).
- Poder de Fogo atual: +5% por nível (linear, nível máx. 30). Tropa Inicial: +1 soldado por nível (base 10).
- Preços Poder de Fogo: [(8, 150), (15, 1500), (30, 9000)]; Tropa Inicial: [(8, 75), (18, 1000), (30, 6000)] (faixa = (até o nível, custo)).

## 1. Níveis de Poder de Fogo que NÃO mudam o abate (acertos inteiros)

Para cada tamanho de tropa e cada fase: de 30 níveis, em quantos o número de acertos para matar o inimigo comum **não diminui** em relação ao nível anterior (compra sem efeito no abate) e quanto o abate melhora de verdade (nível 0 -> 30) contra o prometido (+150% de dano = abate 2,5x mais rápido).

| Tropa | Fase | Vida do comum | Acertos nível 0 | nível 8 | nível 15 | nível 30 | Níveis sem efeito (de 30) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 10 | 1 | 10.0 | 10 | 8 | 6 | 4 | **24** |
| 10 | 5 | 16.9 | 17 | 13 | 10 | 7 | **20** |
| 10 | 10 | 25.5 | 26 | 19 | 15 | 11 | **15** |
| 10 | 15 | 34.1 | 35 | 25 | 20 | 14 | **11** |
| 10 | 20 | 42.8 | 43 | 31 | 25 | 18 | **9** |
| 10 | 30 | 60.0 | 60 | 43 | 35 | 24 | **4** |
| 23 | 1 | 10.0 | 10 | 8 | 6 | 4 | **24** |
| 23 | 5 | 16.9 | 17 | 13 | 10 | 7 | **20** |
| 23 | 10 | 25.5 | 26 | 19 | 15 | 11 | **15** |
| 23 | 15 | 34.1 | 35 | 25 | 20 | 14 | **11** |
| 23 | 20 | 42.8 | 43 | 31 | 25 | 18 | **9** |
| 23 | 30 | 60.0 | 60 | 43 | 35 | 24 | **4** |
| 40 | 1 | 10.0 | 10 | 8 | 6 | 4 | **24** |
| 40 | 5 | 16.9 | 17 | 13 | 10 | 7 | **20** |
| 40 | 10 | 25.5 | 26 | 19 | 15 | 11 | **15** |
| 40 | 15 | 34.1 | 35 | 25 | 20 | 14 | **11** |
| 40 | 20 | 42.8 | 43 | 31 | 25 | 18 | **9** |
| 40 | 30 | 60.0 | 60 | 43 | 35 | 24 | **4** |
| 100 | 1 | 10.0 | 6 | 4 | 4 | 3 | **27** |
| 100 | 5 | 16.9 | 10 | 7 | 6 | 4 | **24** |
| 100 | 10 | 25.5 | 15 | 11 | 9 | 6 | **21** |
| 100 | 15 | 34.1 | 20 | 14 | 11 | 8 | **18** |
| 100 | 20 | 42.8 | 24 | 18 | 14 | 10 | **16** |
| 100 | 30 | 60.0 | 34 | 24 | 20 | 14 | **12** |

Média: **15.3 de 30 níveis** não mudam o abate do inimigo comum nestes cenários.

## 2. Retorno por 1000 de ouro: Poder de Fogo x Tropa Inicial

Ganho relativo no **dano total** (tropa × multiplicador) da PRÓXIMA compra, dividido pelo preço, em %/1000 de ouro. O dano total é linear no tamanho da tropa (também acima de 100, pelo multiplicador de visualCap) e no bônus.

| Tropa Inicial (nível) | Poder de Fogo (nível) | Próx. Tropa: ganho % | custo | **%/1000 ouro** | Próx. Fogo: ganho % | custo | **%/1000 ouro** | Vence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 0 (10 soldados) | 0 (x1.00) | 10.0 | 75 | **133.33** | 5.0 | 150 | **33.33** | Tropa (4.0x) |
| 5 (15 soldados) | 3 (x1.15) | 6.7 | 75 | **88.89** | 4.3 | 150 | **28.99** | Tropa (3.1x) |
| 8 (18 soldados) | 8 (x1.40) | 5.6 | 1000 | **5.56** | 3.6 | 1500 | **2.38** | Tropa (2.3x) |
| 13 (23 soldados) | 7 (x1.35) | 4.3 | 1000 | **4.35** | 3.7 | 150 | **24.69** | Fogo (5.7x) |
| 13 (23 soldados) | 15 (x1.75) | 4.3 | 1000 | **4.35** | 2.9 | 9000 | **0.32** | Tropa (13.7x) |
| 18 (28 soldados) | 15 (x1.75) | 3.6 | 6000 | **0.60** | 2.9 | 9000 | **0.32** | Tropa (1.9x) |
| 22 (32 soldados) | 20 (x2.00) | 3.1 | 6000 | **0.52** | 2.5 | 9000 | **0.28** | Tropa (1.9x) |
| 29 (39 soldados) | 29 (x2.45) | 2.6 | 6000 | **0.43** | 2.0 | 9000 | **0.23** | Tropa (1.9x) |

## 3. Fórmulas alternativas do bônus

Multiplicador de dano por nível de Poder de Fogo e ganho da PRÓXIMA compra (%). Preços iguais aos atuais. 'Max' = multiplicador no nível 30 (custo de maximizar não muda: só o poder).

| Fórmula | x nível 8 | x nível 15 | x Max (30) | Ganho próx. no nível 0 | 8 | 15 | 29 | Tropa 10 + Fogo 7: %/1000 ouro (Fogo) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Atual: linear +5%/nível | x1.40 | x1.75 | x2.50 | 5.0% | 3.6% | 2.9% | 2.0% | 24.69 |
| Linear +8%/nível | x1.64 | x2.20 | x3.40 | 8.0% | 4.9% | 3.6% | 2.4% | 34.19 |
| Linear +10%/nível | x1.80 | x2.50 | x4.00 | 10.0% | 5.6% | 4.0% | 2.6% | 39.22 |
| Composto x1,05/nível | x1.48 | x2.08 | x4.32 | 5.0% | 5.0% | 5.0% | 5.0% | 33.33 |
| Composto x1,07/nível | x1.72 | x2.76 | x7.61 | 7.0% | 7.0% | 7.0% | 7.0% | 46.67 |
| Composto x1,10/nível | x2.14 | x4.18 | x17.45 | 10.0% | 10.0% | 10.0% | 10.0% | 66.67 |

## 4. O cenário relatado: tropa de 23 soldados, fase 12

Vida do comum na fase 12: 29.00. Dano por projétil de 23 soldados: 1.00 (nível 0).

| Nível de Poder de Fogo | Multiplicador | Dano por projétil | Acertos para matar o comum | Acertos para matar o blindado |
| --- | --- | --- | --- | --- |
| 0 | x1.00 | 1.00 | 29 | 290 |
| 1 | x1.05 | 1.05 | 28 | 277 |
| 2 | x1.10 | 1.10 | 27 | 264 |
| 3 | x1.15 | 1.15 | 26 | 253 |
| 5 | x1.25 | 1.25 | 24 | 232 |
| 7 | x1.35 | 1.35 | 22 | 215 |
| 8 | x1.40 | 1.40 | 21 | 208 |
| 10 | x1.50 | 1.50 | 20 | 194 |
| 12 | x1.60 | 1.60 | 19 | 182 |
| 15 | x1.75 | 1.75 | 17 | 166 |
| 20 | x2.00 | 2.00 | 15 | 145 |
| 30 | x2.50 | 2.50 | 12 | 116 |

## 5. Proposta: bônus composto menor (x1,04 por nível)

Ideia: manter o poder do começo e do meio (onde o jogador já testou e a economia foi calibrada) e reforçar só os níveis caros, onde o bônus linear cai para +2% por nível. O composto x1,04 quase iguala o linear até o nível 15 e passa a render +4% por nível depois.

| Nível | Linear +5% (atual) | Composto x1,04 | Diferença |
| --- | --- | --- | --- |
| 1 | x1.05 | x1.04 | -1.0% |
| 4 | x1.20 | x1.17 | -2.5% |
| 8 | x1.40 | x1.37 | -2.2% |
| 12 | x1.60 | x1.60 | +0.1% |
| 15 | x1.75 | x1.80 | +2.9% |
| 20 | x2.00 | x2.19 | +9.6% |
| 25 | x2.25 | x2.67 | +18.5% |
| 30 | x2.50 | x3.24 | +29.7% |

Retorno por 1000 de ouro, Fogo (composto x1,04) x Tropa Inicial, nos mesmos estados da seção 2:

| Tropa Inicial (nível) | Poder de Fogo (nível) | Tropa %/1000 ouro | Fogo atual %/1000 | **Fogo x1,04 %/1000** |
| --- | --- | --- | --- | --- |
| 0 (10) | 0 | 133.33 | 33.33 | **26.67** |
| 8 (18) | 8 | 5.56 | 2.38 | **2.67** |
| 13 (23) | 7 | 4.35 | 24.69 | **26.67** |
| 13 (23) | 15 | 4.35 | 0.32 | **0.44** |
| 18 (28) | 15 | 0.60 | 0.32 | **0.44** |
| 22 (32) | 20 | 0.52 | 0.28 | **0.44** |
| 29 (39) | 29 | 0.43 | 0.23 | **0.44** |

Níveis sem efeito no abate (média dos 24 cenários da seção 1): atual **15.3**, composto x1,04 **13.1** de 30. Os degraus de acertos inteiros são inerentes (vida fixa e dano por acerto): a proposta não os elimina, só aumenta o ganho por compra nos níveis caros.

