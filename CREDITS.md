# Créditos e Licenças

## Áudio

Todos os efeitos sonoros e a trilha de **Project Vanguard** são **sintetizados por código** (osciladores, ruído e filtros
simples em C#, em `Assets/_Project/Scripts/Audio/SoundSynth.cs`) e gravados em WAV pelo menu
`Vanguard/Audio/Generate Sounds`. Não há amostras, bibliotecas ou músicas de terceiros, então **nenhuma licença externa
se aplica** e nenhuma atribuição é exigida.

| Arquivo | Origem | Licença |
| --- | --- | --- |
| `Assets/_Project/Audio/Sfx/*.wav` (16 sons, 28 arquivos) | Síntese própria (`SoundSynth`) | Do projeto |
| `Assets/_Project/Audio/Music/Bgm.wav` (loop de 136 BPM, 16 tempos) | Síntese própria (`SoundSynth.GenerateMusic`) | Do projeto |

Se algum som for trocado por um arquivo de terceiros (Kenney Audio, Freesound, Pixabay), registre aqui o arquivo, o autor,
a URL de origem e a licença (CC0, CC-BY etc.) antes de commitar.

## Modelos e texturas

Os modelos low-poly são gerados por script (`Assets/_Project/Art/Blender`) com Vertex Colors, sem texturas ou modelos de
terceiros.

## Software

- Unity 6 e pacotes oficiais (URP, Input System, TextMesh Pro, Test Framework), sob os termos da Unity.
- Blender (geração de modelos em lote), sob GPL; os FBX gerados pertencem ao projeto.
- Fonte padrão do TextMesh Pro: Liberation Sans (SIL Open Font License 1.1).
