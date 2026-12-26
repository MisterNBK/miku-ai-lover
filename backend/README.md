# Chat local da Miku

Na raiz do projeto, execute `Builds\Conversa65R3\IniciarMiku.bat`. Abra Conversar no menu da Miku. O launcher inicia Ollama e FastAPI antes do player. Ao sair do player, encerra os processos que iniciou. Use apenas uma instância.

Para o Play Mode, abra o PowerShell na raiz e execute `Builds\LocalAI\venv\Scripts\python.exe -B backend\launcher.py --editor`. Aguarde a mensagem de prontidão. Pressione Enter nesse terminal ao terminar.

O chat inicia em Só texto. Clique nesse botão para ouvir as próximas respostas. A voz usa o Windows PowerShell e System.Speech com uma voz pt-BR instalada. Silenciar interrompe a fala e desativa a leitura. O texto permanece disponível se a síntese falhar.

## Compilação e encerramento no Windows

Use PowerShell na raiz do projeto com o Editor 6000.5.11f1 instalado em paralelo. A [correção UUM-146676 da Unity](https://unity.com/releases/editor/whats-new/6000.5.5f1) trata a falha ao sair após interação com UI Automation. Cada compilação cria uma pasta Projeto65 com identificador único em Builds. Reserve espaço para o cache de importação. O projeto original continua em 6.4.

```powershell
.\backend\CompilarWindows65.ps1
.\backend\TestarEncerramento.ps1
```

O teste abre três sessões do player, solicita o fechamento de cada janela e falha se o processo retornar código diferente de zero. Teste também Alt+F4 e Sair com o launcher. A linha Shutdown no log não garante saída normal.

## Conversa contínua opcional

O ditado e a conversa usam primeiro o Vosk. Se a transcrição vier vazia e houver um modelo local em `Builds/LocalAI/whisper-small`, o faster-whisper tenta reconhecer a mesma fala em português na CPU. O áudio fica em memória. A primeira tentativa com Whisper pode levar alguns segundos para carregar o modelo. O reconhecimento não baixa arquivos em tempo de execução.

Para instalar o modelo opcional após instalar as dependências, execute na raiz do projeto com acesso à internet

```powershell
Builds\LocalAI\venv\Scripts\python.exe -c "from faster_whisper.utils import download_model; download_model('small', output_dir='Builds/LocalAI/whisper-small')"
```

Com o campo vazio, selecione Modo contínuo e confirme em Ativar e enviar. Cada fala reconhecida após cerca de 1,1 s de pausa vai para o chat local sem revisão. Sons de fundo também podem ser interpretados como fala. Use Falar para revisar antes de enviar. O modo Só texto controla a saída de voz.

A escuta é suspensa durante a transcrição e a resposta, inclusive sua reprodução. Encerrar ou Parar desliga a sessão. Minimizar, fechar, mudar de janela, abrir o menu, arrastar, dormir ou receber uma sugestão de memória também encerra a sessão. Concluir antecipa a transcrição. Ao atingir 20 s, a Miku também tenta transcrever o trecho. Apenas o texto reconhecido é enviado. Encerrar durante a gravação descarta o trecho. Não há palavra de ativação.

## Ditado local

Em Conversar, clique em Falar. O indicador Escutando mostra o tempo. Concluir ou 20 segundos encerram a gravação. Revise o rascunho e clique em Enviar. Descartar cancela a captura. Fechar, minimizar ou perder foco também cancelam. O áudio é processado em memória no serviço local. O modo Só texto controla apenas a leitura das respostas.

O ditado usa o microfone padrão do Windows e Vosk. Para recriar o ambiente, extraia o [modelo pequeno de português](https://alphacephei.com/vosk/models/vosk-model-small-pt-0.3.zip) em `Builds\LocalAI` de modo que exista `Builds\LocalAI\vosk-model-small-pt-0.3\final.mdl`. Instale os requisitos abaixo.

## Ambiente local

O launcher depende da estrutura do projeto. A pasta Builds é ignorada pelo Git. Ao recriar o ambiente, use Python 3.12 para Windows e a distribuição portátil oficial do Ollama (testada com 0.40.25), extraída em `Builds\LocalAI\ollama`. Gere o player Windows em `Builds\Conversa65R3\ai waifu.exe` e copie `backend\IniciarMiku.bat` para essa pasta.

```powershell
py -3.12 -m venv Builds\LocalAI\venv
Builds\LocalAI\venv\Scripts\python.exe -m pip install -r backend\requirements.txt
$env:OLLAMA_HOST = '127.0.0.1:11439'
$env:OLLAMA_MODELS = Join-Path $PWD 'Builds\LocalAI\models'
$env:OLLAMA_NO_CLOUD = '1'
Builds\LocalAI\ollama\ollama.exe serve
```

Em outro terminal na raiz, defina o mesmo OLLAMA_HOST e execute `Builds\LocalAI\ollama\ollama.exe pull qwen3:4b`. Termine o servidor manual com Ctrl+C antes de usar o launcher.

## Limites

O cliente envia até seis pares de mensagens concluídas, limitados a 4500 caracteres, além da mensagem nova. O histórico visual é independente. As mensagens não são gravadas pelo backend. Os serviços usam apenas loopback, sem autenticação entre processos locais. Use em computador de confiança. Não há fallback de nuvem. A primeira resposta pode exigir o carregamento do modelo.

Para verificar o backend sem carregar o modelo, execute `Builds\LocalAI\venv\Scripts\python.exe -B -m unittest discover -s backend`.
