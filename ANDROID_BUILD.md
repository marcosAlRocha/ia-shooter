# Build Android e teste em aparelho (Issue 6.2)

Aparelho de referência: **Redmi Note Pro 5G** (anote no registro de medições o modelo exato, o SoC, a RAM e a versão do Android do aparelho usado).
Alvo: **60 FPS estáveis** em retrato, `1080x1920`, IL2CPP, ARM64, Android 8.0+ (API 26).

## 1. Gerar o APK

Tudo por menu (ou por linha de comando). O APK vai para `Builds/Android/` (fora do git).

| Menu | Para quê | Cenas |
| --- | --- | --- |
| `Vanguard/Build/Android` | APK de produção | só a `MainScene` |
| `Vanguard/Build/Android (Dev + Stress)` | **Development Build para medir 60 FPS e GC no aparelho**, com o Profiler conectado | só a `StressScene` (abre direto nela) |

Os dois menus antes aplicam `Vanguard/Setup/Player Settings` (retrato, IL2CPP, ARM64, frame pacing otimizado). A `StressScene` nunca entra no APK de produção
(há teste para isso). Gere a cena de stress antes, se ainda não existir: `Vanguard/Setup/Stress`.

Em batchmode (sem abrir o Editor), com o Unity 6000.7.0f1 e o módulo Android:

```text
Unity.exe -batchmode -nographics -projectPath . -buildTarget Android ^
  -executeMethod Vanguard.EditorTools.AndroidBuild.BuildReleaseBatch -logFile build.log
```

Troque por `BuildDevStressBatch` para o build de stress. O processo sai com código diferente de zero se o build falhar; a linha `[Vanguard] APK gerado: ...` no log traz o tamanho e o tempo.
O primeiro build (IL2CPP) é lento; os seguintes reaproveitam o cache.

## 2. Keystore (assinatura de release)

**O keystore nunca vai para o git** (`*.keystore` e `keystore.properties` estão no `.gitignore`) e **não pode ser perdido**: sem ele não dá para publicar atualizações do app.
Guarde uma cópia fora do computador (gerenciador de senhas ou cofre) junto com as senhas.

Crie o keystore uma vez (o JDK do Unity já tem o `keytool`):

```text
"C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" ^
  -genkeypair -v -keystore C:\caminho\seguro\vanguard-release.keystore -alias vanguard ^
  -keyalg RSA -keysize 2048 -validity 10000
```

Depois informe ao build **por um dos dois meios** (variável de ambiente vence o arquivo):

1. Arquivo `keystore.properties` na raiz do projeto (ignorado pelo git):

   ```properties
   path=C:/caminho/seguro/vanguard-release.keystore
   storePass=sua-senha-do-keystore
   alias=vanguard
   keyPass=sua-senha-da-chave
   ```

2. Variáveis de ambiente: `VANGUARD_KEYSTORE_PATH`, `VANGUARD_KEYSTORE_PASS`, `VANGUARD_KEY_ALIAS`, `VANGUARD_KEY_PASS`.

Sem `keyPass`, vale a senha do keystore. As credenciais são aplicadas **só durante o build** e removidas em seguida: nenhuma senha nem caminho é gravado nos Project Settings.
Sem keystore configurado, o build de produção sai assinado com a **chave de debug** (instala e roda no aparelho, mas não serve para a loja) e avisa no Console.
O build de stress é sempre assinado com a chave de debug.

## 3. Instalar e testar no aparelho

1. No celular: ative **Opções do desenvolvedor** e a **Depuração USB**; conecte o cabo e aceite a chave RSA.
2. Confira que o `adb` enxerga o aparelho (o Unity traz um em `...\AndroidPlayer\SDK\platform-tools\adb.exe`):

   ```text
   adb devices
   adb install -r Builds\Android\ProjectVanguard-0.1.0-stress-dev.apk
   ```

3. Abra o app. A `StressScene` inicia sozinha: depois de 14 s de aquecimento mede 10 s. O texto verde no canto mostra `FPS`, `GC` (bytes por 0,5 s) e `Ativos`.
4. O resumo `[Stress] ...` (média e pior frame, bytes de GC, instâncias de pool e, pelo `FrameTimingManager`, **CPU da thread principal e GPU por frame**, que dizem qual dos dois é o gargalo) sai no log do aparelho:

   ```text
   adb logcat -s Unity
   ```

5. Para o Profiler, deixe o aparelho na mesma rede (ou por USB) e use *Window > Analysis > Profiler* com o alvo do aparelho (o Development Build conecta sozinho).
6. Siga o checklist da seção 3 de `PROFILER_CHECKLIST.md` e **preencha a tabela de medições** com o aparelho de referência.

Repita com o build de produção (`Vanguard/Build/Android`) para conferir fluxo completo: menu, jogar, vitória, melhorias e opções, e a dica de arraste na fase 1.

## 4. Qualidade (ponto de partida)

`Vanguard/Setup/Quality` ajusta o URP Mobile (o nível que o Android usa), de forma idempotente:

| Item | Valor | Motivo |
| --- | --- | --- |
| HDR | desligado | o buffer de cor de 16 bits custa banda de memória; o jogo é de cores chapadas |
| MSAA | desligado | custo alto em GPU móvel; as arestas ficam limpas pela resolução e pelo tema chapado |
| Escala de render | 0,8 | cena a ~864x1536; a interface continua nítida |
| Sombras | 35 m, 1024, 1 cascata, sem sombra suave | a ação fica perto da tropa |
| VSync | desligado; `Application.targetFrameRate = 60` | ritmo vem do frame pacing do Android |

**São valores conservadores, escolhidos antes de medir em aparelho.** Depois da medição no Redmi, ajuste conforme o resultado: se faltar FPS, baixe a escala de render
(0,7) ou desligue as sombras; se sobrar, suba a escala (0,9 a 1,0). Registre o que mudou e por quê na tabela de `PROFILER_CHECKLIST.md`.

## 5. Ícone e splash

`Vanguard/Setup/Branding` gera por código (sem arte de terceiros) o ícone e a logo do splash em `Assets/_Project/Art/Branding/`
(`AppIcon.png`, `SplashLogo.png`) e aplica ao Player Settings: duas divisas (azul e laranja) sobre azul-marinho, splash com a logo do jogo.
Se a licença do Unity não permitir remover o logo da Unity, ele aparece antes da logo do jogo.
Para trocar por arte própria, substitua os PNGs mantendo os nomes (e registre a origem em `CREDITS.md`).
