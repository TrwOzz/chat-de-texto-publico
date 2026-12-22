# Chat de texto para Content Warning

O mod usa o carregador de plugins do Content Warning para Windows. Cada jogador precisa do mod para ler mensagens e ouvir a voz sintetizada. Quem joga sem o mod pode continuar na sala.

## Instalar

1. Na biblioteca da Steam, clique com o botão direito em **Content Warning**.
2. Escolha **Gerenciar** e **Explorar arquivos locais**.
3. Em **Releases**, baixe o ZIP do mod em **Assets**. Para a versão 1.0.3, escolha `ChatDeTexto-1.0.3-com-pasta-Vozes.zip`.
4. Extraia a pasta `Plugins` do ZIP ao lado de `Content Warning.exe`. Confira se `Plugins\ChatDeTexto` contém `ChatDeTexto.dll`, `ChatDeTexto.Voz.exe` e a pasta `Vozes`.
5. Abra o jogo. Se ele já estiver aberto, reinicie depois da partida.

O mod dispensa BepInEx. A síntese de voz do Windows usa o .NET Framework 4.8.

## Conversar

Entre em uma partida. Pressione **T** para abrir o chat sem pular, **Enter** para enviar e **Esc** para cancelar. Com o chat aberto, você pode digitar a letra T normalmente. O chat aceita até 180 caracteres e guarda as oito mensagens mais recentes até você sair da sala.

O texto chega à sala toda. **F7** liga ou desliga a leitura das suas mensagens em voz alta. **F8** liga ou desliga a voz sintetizada dos outros jogadores. Os dois atalhos funcionam com o chat aberto ou fechado. Um aviso na tela confirma a mudança quando o chat está fechado.

Você continua lendo as mensagens quando desliga o áudio pelo F8. Silenciar ou bloquear um jogador pelo jogo também oculta as novas mensagens dele.

O envio com voz começa desligado. O seu PC gera a fala e envia o áudio comprimido aos outros jogadores. Só quem envia precisa ter a voz escolhida instalada. A duração máxima de cada fala é de 30 segundos.

A voz acompanha o personagem e usa a distância, o volume e a obstrução do áudio do jogo. Jogadores vivos não ouvem os mortos. A câmera pode gravar o que o jogador que filma escuta. Desativar o TTS não altera vídeos já gravados.

## Escolher uma voz

1. Pressione **F9** durante a partida ou abra o chat com **T** e pressione **Tab**.
2. Use as setas para cima e para baixo para escolher uma opção. Use as setas para os lados para alterá-la.
3. Pressione **Enter** para ouvir uma prévia local. Ajuste o tom, a velocidade e o volume. **Ouvir minha voz** controla se você ouve suas próprias mensagens.
4. Pressione **Esc** ou **F9** para voltar. O mod salva os ajustes e mantém o texto que você estava escrevendo.

Se o teclado usar as teclas F para controlar o volume ou o brilho, você pode fazer os mesmos ajustes pelo menu. Abra o chat, pressione **Tab** e use as setas para mudar **Enviar com voz** ou **Ouvir os outros**.

## Adicionar vozes do Piper

O ZIP inclui a pasta `Vozes` com instruções. Baixe os modelos separadamente. Se você já usa o ZIP anterior, crie a pasta `Vozes` dentro de `Plugins\ChatDeTexto`. Você pode manter a instalação atual.

Se as vozes do Piper já aparecem no F9, pule a instalação do sintetizador.

No Windows com Python 3.12 de 64 bits, abra o PowerShell e execute os comandos abaixo. Eles instalam o [Piper](https://github.com/OHF-Voice/piper1-gpl) em uma pasta separada do jogo.

```powershell
py -3.12 -m venv "$env:LOCALAPPDATA\ChatDeTexto\Piper"
& "$env:LOCALAPPDATA\ChatDeTexto\Piper\Scripts\python.exe" -m pip install --only-binary=:all: piper-tts==1.9.2
```

1. Escolha uma [voz brasileira do catálogo do Piper](https://huggingface.co/rhasspy/piper-voices/tree/main/pt/pt_BR) ou um modelo compatível de uma fonte confiável.
2. Baixe os dois arquivos da voz. Por exemplo, use `pt_BR-faber-medium.onnx` e `pt_BR-faber-medium.onnx.json`.
3. Coloque os arquivos juntos em `Plugins\ChatDeTexto\Vozes`, sem renomeá-los. Se o modelo incluir um arquivo `.onnx.data`, copie-o também.
4. Feche e reabra o menu **F9**. Selecione o nome que começa com **Piper**.

O Piper funciona offline após a instalação. A voz Edresson pode perder a nasalização de palavras como "não".

## Remover

Com o jogo fechado, remova a pasta `Plugins\ChatDeTexto`. Se instalou o Piper só para este mod, remova também `%LOCALAPPDATA%\ChatDeTexto\Piper`.

## Compilar e testar

Use o SDK do .NET 8, o pacote de desenvolvimento do .NET Framework 4.8 e o jogo instalado. Execute na raiz do projeto.

```powershell
dotnet run --project tests -c Release
dotnet build -c Release -t:Package
dotnet run --project tests -c Release -- --package dist\ChatDeTexto.zip
```

Se a biblioteca Steam estiver em outro disco, acrescente `-p:GameDir="D:\SteamLibrary\steamapps\common\Content Warning"` a cada comando. Para testar os modelos do Piper, passe a pasta deles após `--` no comando de testes. O pacote sai em `dist\ChatDeTexto.zip`.
