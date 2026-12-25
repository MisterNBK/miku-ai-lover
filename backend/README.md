# Chat local da Miku

Na raiz do projeto, execute `Builds\Voz\IniciarMiku.bat`. Abra Conversar no menu da Miku. O launcher inicia Ollama e FastAPI antes do player. Ao sair do player, encerra os processos que iniciou. Use apenas uma instância.

Para o Play Mode, abra o PowerShell na raiz e execute `Builds\LocalAI\venv\Scripts\python.exe -B backend\launcher.py --editor`. Aguarde a mensagem de prontidão. Pressione Enter nesse terminal ao terminar.

O chat inicia em Só texto. Clique nesse botão para ouvir as próximas respostas. A voz usa o Windows PowerShell e System.Speech com uma voz pt-BR instalada. Silenciar interrompe a fala e desativa a leitura. O texto permanece disponível se a síntese falhar.

## Ambiente local

O launcher depende da estrutura do projeto. A pasta Builds é ignorada pelo Git. Ao recriar o ambiente, use Python 3.12 para Windows e a distribuição portátil oficial do Ollama (testada com 0.40.25), extraída em `Builds\LocalAI\ollama`. Gere o player Windows em `Builds\Voz\ai waifu.exe` e copie `backend\IniciarMiku.bat` para essa pasta.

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
