# AGENTS.md — Miku Desktop Assistant

## Objetivo e contexto

Projeto `ai waifu`: assistente virtual de desktop Windows em Unity 6.4 (6000.4.11f1, conforme histórico), com avatar Hatsune Miku VRM, janela transparente, interações físicas, personalidade simulada, memória local e futura integração com IA e voz. O desenvolvimento e as explicações ao usuário devem ser em português brasileiro. Preserve os identificadores C# existentes e a organização modular.

Este documento é uma transferência de contexto da conversa de desenvolvimento, não uma auditoria do repositório. Antes de editar, confira os arquivos, a cena, os componentes, os namespaces e as versões efetivamente instaladas. O código local é a fonte de verdade quando divergir deste documento.

## Regras de trabalho

- Inspecione `git status`, a estrutura de `Assets`, `Packages/manifest.json`, `ProjectSettings` e os scripts envolvidos antes de modificar qualquer coisa.
- Preserve alterações do usuário; não faça reset, checkout destrutivo, clean, force push ou commit sem autorização. Recomende um checkpoint Git antes de alterações extensas.
- Faça mudanças pequenas, verificáveis e compatíveis com os sistemas já testados. Evite reescrever controladores funcionais sem necessidade.
- Use o MCP da Unity, quando disponível e autorizado, para inspecionar a cena, Animator, Inspector e Console, configurar referências e testar. Não presuma que o MCP está conectado; verifique suas ferramentas. Se indisponível, trabalhe nos arquivos acessíveis e informe as etapas manuais restantes.
- Preserve arquivos `.meta`, GUIDs, referências serializadas, prefabs, assets e configurações de importação. Não edite arquivos gerados em `Library`, `Temp`, `Logs` ou `obj`.
- Prefira APIs do Editor para mudanças em cenas e Animator. Não invente nomes de clips, parâmetros, ossos ou componentes; inspecione-os primeiro. Não altere a cena em Play Mode esperando persistência.
- Não instale dependências, baixe assets, envie dados externos ou altere configurações globais sem autorização. Não exponha chaves de API nem grave segredos no Git.
- Ao concluir uma etapa, informe arquivos alterados, referências configuradas, testes realizados, erros restantes e decisões assumidas. Não declare compilação, build ou teste bem-sucedido sem evidência.

## Ambiente e particularidades críticas

- Windows; Unity 6.4; avatar atual `Miku4`, VRM 0.x exportado com UniVRM-0.53.0. Verifique a versão do pacote instalada, que pode diferir da versão de exportação.
- BlendShapes japonesas foram mapeadas manualmente para presets VRM; piscadas e reações faciais funcionam. Preserve os mapeamentos de `Joy`, `Angry`, `Sorrow`, `Fun` e `Blink`.
- Ossos japoneses incluem `頭` (cabeça), `左目` (olho esquerdo), `右目` (olho direito). Existem componentes VRM Look At Head e VRM Look At Bone Applier. Não substitua o rig ou converta o VRM sem necessidade.
- A transparência Windows foi resolvida executando o player com `-force-d3d11 -force-d3d11-bitblt-model`. Não remova esses argumentos nem altere DWM, API gráfica ou click-through sem testar regressões.
- Configuração histórica: D3D11, Linear, Mono, .NET Standard 2.1, Input Manager antigo; câmera Solid Color RGBA zero, HDR/MSAA desativados. Confira o estado atual antes de mudar.
- Launcher histórico `IniciarMiku.bat` na pasta da build:

```bat
@echo off
cd /d "%~dp0"
start "" "ai waifu.exe" -force-d3d11 -force-d3d11-bitblt-model
exit
```

## Hierarquia esperada

```text
SampleScene (confirmar nome)
├── Main Camera
├── Directional Light
└── assistent
    ├── System
    │   ├── animSystem
    │   ├── faceSystem
    │   │   └── lookSystem/LookTarget
    │   ├── interactionSystem
    │   ├── desktopSystem
    │   ├── uiSystem (planejado; confirmar existência)
    │   ├── settingsSystem
    │   ├── behaviourSystem
    │   ├── personalitySystem
    │   └── memorySystem
    └── Miku4
```

`assistent` é a grafia histórica do objeto. O arraste movimenta a raiz `assistent`; o redimensionamento modifica `Miku4.localScale`. HeadHitbox é filho do osso da cabeça, com Sphere Collider trigger e AvatarHitbox; a camada física AvatarInteraction é usada no raycast. Confirme hitboxes adicionais existentes.

## Arquitetura e contratos conhecidos

Scripts em `Assets/scripts/`. Preserve capitalização e nomes reais das pastas; namespaces abaixo são históricos.

| Pasta | Scripts e responsabilidades |
|---|---|
| nucleo | `AssistantController`, `AssistantState`, painel Assistant Debug; estado central |
| anim | `AvatarAnimationController`: responde às mudanças de estado e controla Animator |
| avatar | `AvatarBlinkController`, `AvatarFaceController`, `AvatarExpressionController`, `AvatarLookController`: piscadas, VRMBlendShapeProxy, expressões temporárias e rastreamento |
| interacao | `AvatarHitbox`, `AvatarDragController`, `AvatarInteractionController`, `AvatarInteractionHistory`, `AvatarReactionController`, `AvatarContextMenu` |
| desktop | `WindowsNative`, `DesktopWindowController`, `DesktopTransparencyController`, `DesktopClickThroughController`, `DesktopMouseController`, `DesktopMonitorController` |
| settings | `AssistantSettings`, `SettingsManager`, `AvatarSettingsController` |
| behaviour | `AvatarNeedsController`, `AvatarMoodController`, `AvatarBehaviourController`, `AvatarBehaviourDebug` |
| personality | `AvatarPersonality`, `AvatarPersonalityController`, `AvatarAffinityController`, `AvatarPersonalityDebug` |
| memoria | `AvatarMemoryData`, `AvatarMemoryManager`, `AvatarEmotionalMemory` |

### Estados, expressões e interação

- Estados conhecidos: Idle, Listening, Thinking, Speaking, Dragging, Sleeping, Dancing. `AssistantController.CurrentState`, `SetState`, `ReturnToIdle`, `OnStateChanged` são contratos históricos; confirme assinaturas.
- `AvatarInteractionController`: eventos `OnAvatarClicked(AvatarBodyPart)`, `OnDragStarted`, `OnDragEnded`, `OnContextMenuRequested`. Partes conhecidas: Head, Body, Legs.
- `AvatarExpressionController.PlayExpression(BlendShapePreset, intensity, duration)`, `StopExpression`, `CurrentExpression`; transições suaves e independentes das piscadas. A classe foi originalmente criada sem namespace; confirme antes de importar.
- `AvatarFaceController.SetExpression` controla o proxy VRM. Evite que animações corporais sobrescrevam blendshapes, olhos ou cabeça indevidamente.
- Histórico recente de 5 s; cabeça: Joy leve, Joy intensa após 3 cliques, Angry após 8 cliques totais; corpo Fun, pernas Sorrow, arraste Sorrow e soltura Joy. Os valores são defaults históricos, não exigências imutáveis.
- `AvatarLookController.FollowCursorEnabled`, `SetFollowCursor`, `ToggleFollowCursor`; `DesktopWindowController.AlwaysOnTopEnabled`, `SetAlwaysOnTop`, `ToggleAlwaysOnTop`.
- Menu de contexto gerado por código uGUI: botão direito, fechar fora/Esc, dança, sono, tamanho, seguir cursor, always on top, restauração, sair; conversa e voz reservadas. Cliques na UI não devem disparar reações ou arraste. Não assuma que o click-through está implementado em um arquivo específico: inspecione o caminho efetivo.

### Configurações e persistência

Arquivos locais em `Application.persistentDataPath` (historicamente `%USERPROFILE%/AppData/LocalLow/DefaultCompany/ai waifu/`, confirmar Company/Product Name).

- `settings.json`: posição da raiz, escala/rotação do modelo, seguir cursor, always on top. Campos de áudio, intensidade de reação e personalidade também existem como reservas, não necessariamente aplicados. `SettingsManager.Instance`, `CurrentSettings`, `SaveSettings`; `AvatarSettingsController` captura/aplica e salva mudanças a cada 3 s e ao sair. Método `ResetSettings` existe; confirme se o menu usa esse método ou restauração própria.
- `personality.json`: perfil estável, nome Miku, idioma pt-BR, carisma 90, carinho 85, curiosidade 80, brincadeira 85, sociabilidade 75, paciência 65, sensibilidade 70, independência 40. `AvatarPersonalityController.CurrentPersonality` e multiplicadores de carinho, paciência e brincadeira.
- `memory.json`: primeira sessão, última interação, sessões, cliques por parte, arrastes, sono, dança, tempo de uso, afinidade e até 100 memórias recentes. `AvatarMemoryManager.Data`, `AddMemory`, `MarkDirty`, `SaveMemory`. Salvamento a cada 30 s e ao sair. Datas UTC ISO 8601.
- Afinidade 0–100, ganho padrão 0.15 por interação positiva multiplicado por carinho, cooldown 3 s. Níveis Stranger/Acquaintance/Friendly/Close/Companion nos limites 20/40/60/80. Não penalizar ausência ou encerramento do aplicativo.
- Preservar dados existentes e compatibilidade JSON. Usar migração explícita se mudar schema; não apagar memórias para testar. Não incluir dados pessoais, capturas de tela ou conversas em commits. Personalidade e memória são simulações, não sentimentos reais.

### Necessidades e autonomia

Atributos 0–100: Happiness 80, Energy 100, Boredom 0, Curiosity 70, Irritation 0, Sleepiness = 100 - Energy. `AvatarNeedsController` atualiza por tempo e eventos; `AvatarMoodController.CurrentMood` e `OnMoodChanged` classificam Neutral, Happy, Excited, Bored, Annoyed, Sleepy, Curious.

Defaults normais históricos: Energy Decay 2/min, Recovery 20/min, Boredom Growth 8/min, Happiness Decay 1/min, Irritation Decay 10/min, Inactivity Delay 30 s; decisões a cada 15–35 s, mínimo ocioso 10 s. Valores acelerados foram usados nos testes; confira se foram restaurados.

**Regressão importante:** Sleepy é humor, Sleeping é estado real. Energia só recupera em Sleeping. A correção validada permite dormir automaticamente em Idle se energia <= 5%, ou se energia <= 20% e inatividade >= 300 s. Sono automático acorda em 95% de energia; clique acorda; sono manual não deve acordar apenas por energia cheia. Verifique a interação entre despertar e arraste, e evite transições repetidas.

Autonomia atual: expressões espontâneas quando Idle, sem interromper dança, fala, arraste ou outras atividades; painel Behaviour Debug mostra humor e estado. Personality Debug mostra memória/afinidade. Ambos são destinados ao Editor. A ordem de assinantes dos eventos de clique pode afetar a contagem de irritação e afinidade; tratar de forma determinística quando necessário.

## Progresso confirmado pelo usuário

- Modelo, animações básicas, piscadas, rastreamento de olhos/cabeça, interação física, arraste, transparência, always on top e menu funcionando.
- Três reações da cabeça validadas; configurações carregadas entre execuções.
- Necessidades, emoções, sono e recuperação de energia validados após correção.
- Personalidade, afinidade e memória persistente concluídas; usuário marcou todos os testes da etapa.
- Não há evidência de integração LLM, STT, TTS, lip sync ou percepção de tela já implementada. Não confundir campos reservados com funcionalidade pronta.

## Etapa implementada — ações, personalidade e horário (21/12/2026)

- Unity 6000.4.11f1, UniVRM 0.131.5 e Pipeline 1.2.0. Pastas reais de personalidade e configurações em `personalidade/` e `config/`. A cena contém uiSystem e hitboxes da cabeça, corpo e duas pernas.
- `animSystem` recebeu AvatarActionController. AvatarActionLibrary é estática. Layer Actions com peso inicial zero, sem máscara, usa Reflect (Thinking), MusicIdle (Listening To Music) e ShortDance (Dancing). Durações de 4,23/4,47/8 s e cooldowns de 60/90/180 s. A camada base e o enum permanecem intactos.
- AvatarBehaviourController é o único agendador. Usa personalidade, afinidade e AvatarTimeController em behaviourSystem. MenuOpen e HoldingAvatar bloqueiam decisões. BeforeAvatarClicked atualiza necessidades antes do registro da reação, com paciência modulando irritação. Cena salva com energyDecay 2 e sleepIdleTime 300.
- Play Mode confirmou os três estados da camada, retorno de Reflect e MusicIdle, interrupção de ShortDance por Speaking, cooldown, bloqueio por MenuOpen, rejeição de ID ausente, agendamento de MusicIdle e regras de sono sob condições simuladas. Classificação temporal conferida nas 24 horas.
- Build Windows separada compilada com 0 erros e 192 avisos. Inicialização D3D11 e carregamento dos três JSON observados. Ainda verificar visualmente rosto, olhar, movimentos, arraste, menu, transparência, click-through e always on top. Falta validar a distribuição dos comportamentos em uso prolongado. Nenhum clip novo importado.

### Validação visual complementar de 21/12/2026

- Editor em Play Mode, dois quadros por ação com peso 1. Reflect com Fun, MusicIdle e ShortDance com Joy. Ambos os olhos mudaram de orientação com duas direções de olhar simuladas. Eventos simulados de arraste interromperam ShortDance com Sorrow e soltura com Joy. Abertura do menu interrompeu MusicIdle.
- Build Windows temporária com os argumentos D3D11 documentados. Transparência visual e janela no topo confirmadas. Botão direito abriu o menu, Esc e clique fora fecharam sem reação indevida. Clique direto na cabeça gerou carinho. Log registrou dois ciclos de arraste, sem confirmação visual de arraste longo durante ação espontânea na build.
- Falha observada com menu fechado. WindowFromPoint identificou a janela do player em três pontos transparentes e um clique não acionou o aplicativo subjacente. Verificar click-through separadamente. Não há evidência de quando a falha surgiu. Não houve alteração no código nesta validação.

### Correção do click-through em 21/12/2026

- DesktopClickThroughController em desktopSystem usa DesktopWindowController.TryGetCursorPosition e AvatarInteractionController.IsOverAvatar para alternar apenas WS_EX_TRANSPARENT na janela layered do player Windows. A decisão usa hitboxes, não a opacidade de cada pixel. HoldingAvatar, MenuOpen e BlockThroughFrame mantêm a janela interativa. AvatarLookController usa o cursor nativo na build com fallback para a entrada existente.
- Build Windows x64 em Builds/ClickThrough, iniciar por IniciarMiku.bat. Compilação com 0 erros e 187 avisos. WindowFromPoint confirmou passagem para outro aplicativo em áreas vazias e retorno ao player na cabeça e no corpo. Transparência e topmost permaneceram ativos. Menu por botão direito, fechamento com Esc e clique fora, reação da cabeça e quatro ciclos de arraste e soltura registrados. Usuário confirmou o arraste. Instância temporária encerrada normalmente.

### Interface de chat em 21/12/2026

- Escolhas aprovadas: arquitetura híbrida iniciando por Ollama, personalidade carinhosa, brincalhona e musical adaptada a humor e afinidade, sugestões de memória permanente somente após confirmação. Ainda não há provedor conectado, instalação de modelo, backend ativo ou gravação de conversas.
- `uiSystem` tem AvatarChatUI. A opção Conversar em AvatarContextMenu abre um painel uGUI em tempo de execução com EventSystem, InputField especializado (ChatInputField) e ScrollRect. Enter envia, Shift + Enter insere linha, Esc fecha. Parar cancela a resposta simulada. Minimizar preserva o rascunho. Limites iniciais de 1000 caracteres e 60 mensagens apenas na sessão.
- AvatarInteractionController.IsOverChat e DesktopClickThroughController usam os retângulos do painel e do botão minimizado. O restante da janela mantém o click-through fora das hitboxes. Não interromper o processamento de um arraste já iniciado ao cruzar a UI.
- Build Windows x64 em Builds/Chat/IniciarMiku.bat, zero erros e dois avisos CS0414 em painéis de debug. Testes no Editor cobriram cancelamento, histórico, limites e campos vazios. Na build foram verificados menu, acentos, Shift + Enter, Enter, botão Enviar, resposta simulada, rolagem, minimizar, restaurar e retorno do click-through na área liberada.

### Chat local com IA em 23/12/2026

- AvatarChatUI usa MikuAssistant.AI.AIClient assíncrono. Backend FastAPI em 127.0.0.1:17861 com Ollama portátil 0.40.25 em 127.0.0.1:11439 e qwen3:4b. Iniciar por Builds/ChatLocal/IniciarMiku.bat. Ambiente em Builds/LocalAI, instruções em backend/README.md. Não mover apenas o executável.
- A IA recebe até seis pares concluídos na sessão, limitados a 4500 caracteres, e a nova mensagem. Personalidade base em português no backend. Sem histórico de chat em disco, sem nuvem, sem comandos. Próxima etapa é integrar perfil, humor, horário e afinidade. Memórias duráveis de conversa exigem confirmação.
- Editor confirmou resposta contextual, cancelamento e rascunho em falha. Build Windows com zero erros e 187 avisos. Testados launcher, conversa real, click-through, transparência, topmost e encerramento dos serviços. Sem alterações na cena ou no Animator nesta etapa.

### Personalidade conversacional dinâmica

- AvatarChatUI em uiSystem usa AIContextBuilder para enviar ao backend local o perfil carregado de personality.json, humor, seis necessidades, nível de afinidade, período e hora local a cada mensagem. Referências salvas em SampleScene. O perfil é carregado na inicialização.
- backend/personality.py valida o contexto opcional e orienta o tom do Qwen3 4B. Clientes anteriores continuam aceitos. Sem persistência de conversas ou escrita de atributos pelo modelo.
- Dez testes automatizados passaram. No Editor, perfil, energia e afinidade conferidos e resposta real com horário. Cenários simulados de manhã e madrugada produziram tons diferentes e horários corretos após ajuste.
- Builds/Personalidade/IniciarMiku.bat usa --personality. Windows x64 compilou com 0 erros e 187 avisos. Confirmados chat real, transparência, janela no topo, passagem do mouse fora do painel e interação no campo de texto. Arraste, sono e animações não foram revalidados nesta etapa.

### Memória conversacional persistente

- Builds/Memoria/IniciarMiku.bat usa --memory. ChatMemories.cs estende AvatarChatUI. Sugestões por prefixos de preferências ou /lembrar texto exigem clique em Salvar. Memórias lista os fatos e /esquecer número pede confirmação. Fechar ou enviar outra mensagem descarta a sugestão.
- chatMemories.txt em Application.persistentDataPath guarda até 10 fatos de uma linha com 120 caracteres cada, em texto simples. AIClient fornece os fatos ao backend local por mensagem. A exclusão não limpa o histórico temporário da sessão. MIKU_TEST_MEMORY=1 isola o arquivo de teste.
- 13 testes Python passaram. Play Mode confirmou recusa, gravação, duplicata e exclusão. Windows x64 com zero erros e dois avisos. Testada sugestão automática com preferência fictícia, ausência de arquivo antes da confirmação, recuperação pelo modelo após reiniciar, listagem, exclusão, menu, transparência, click-through e janela no topo.

### Reações do chat

- Builds/Reacoes/IniciarMiku.bat usa --reactions. AIClient solicita tone estruturado ao backend. AvatarChatUI.chatActions aponta para animSystem na SampleScene. AvatarActionController.ReactToReply aceita happy, playful, empathetic, thoughtful, musical e celebrate. Neutral e valores desconhecidos não disparam reação.
- Usa Joy, Fun e Sorrow já configurados. Reflect, MusicIdle e ShortDance respeitam cooldown e exigem energia acima de 25. Apenas respostas aceitas com painel aberto podem reagir. Não há comandos arbitrários.
- 16 testes Python passaram. Play Mode confirmou mapeamentos, retorno ao neutro, prioridade da expressão existente, sono e cooldown. Windows x64 com 0 erros e 187 avisos. Chat real acionou Joy com ShortDance e Sorrow sem movimento. Menu, transparência, click-through fora do painel e janela no topo confirmados. Arraste e rastreamento ocular durante respostas não foram revalidados.

### Voz opcional e sincronização labial

- Builds/Voz/IniciarMiku.bat usa --voice. Cada execução começa em Só texto. AvatarChatUI alterna a leitura das próximas respostas no cabeçalho. Silenciar, fechar, dormir ou enviar outra mensagem interrompe a fala. Minimizar mantém uma fala em andamento.
- ChatVoice e AudioSource em uiSystem referenciam AvatarFaceController e AssistantController. O endpoint local /speech usa Windows PowerShell e System.Speech com voz pt-BR, preferindo Microsoft Maria. Texto via entrada padrão, áudio em memória, PCM16 mono a 22050 Hz e marcas de visemas em amostras. Sincronização aproximada com A/I/U/E/O conforme AudioSource.timeSamples. Sem microfone.
- 19 testes Python passaram. Play Mode confirmou cinco vogais com Joy, retorno ao neutro da boca e cancelamento. Windows x64 com zero erros e 187 avisos. Testados texto, ativação, duas reproduções, silenciamento, menu, transparência, janela no topo e passagem do mouse. Qualidade auditiva e arraste durante fala ainda não avaliados.

### Ditado local em português

- Builds/Ditado/IniciarMiku.bat usa --dictation. ChatDictation.cs estende AvatarChatUI em uiSystem, sem novas referências de cena. Conversar > Falar ativa o microfone padrão com indicador e contador. Concluir ou 20 s encerram a captura e iniciam a transcrição. Descartar, minimizar, fechar, perder foco ou abrir o menu cancelam o ditado. A entrada permanece editável antes de enviar. TTS independente.
- /transcribe recebe PCM16 mono 16 kHz em memória. Vosk 0.3.45 e modelo vosk-model-small-pt-0.3 em Builds/LocalAI. Ver backend/README.md. Sem persistência de áudio e sem envio automático ao chat.
- 22 testes Python passaram. Play Mode com áudio sintético confirmou reconhecimento, preservação do rascunho e cancelamento ao minimizar. Na build Windows, teste breve autorizado com microfone chegou à revisão. Confirmados menu, transparência, janela no topo e click-through. Após ajuste de texto do menu e liberação do clipe, recompilação com zero erros e dois avisos. Microfone não retestado nessa revisão.

### Conversa contínua opcional

- Builds/Conversa/IniciarMiku.bat usa --continuous. ConversationLoop.cs estende AvatarChatUI sem alterações de cena. Campo vazio, Modo contínuo e confirmação Ativar e enviar. O modo começa desligado e não persiste. Falar mantém o ditado manual. ChatVoice.Sleeping bloqueia a escuta durante o sono.
- SpeechBoundary usa energia do sinal em blocos de 20 ms, cerca de 180 ms de atividade e 1,1 s de pausa. Limite de 20 s por turno com descarte. Reconhecimento e resposta suspendem a escuta. Encerrar, Parar, perda de foco, menu, arraste, minimizar, fechar ou sugestão de memória interrompem o modo. Ruídos podem causar falsos positivos.
- 22 testes Python passaram. Em Play Mode e na build isolada TesteConversa, ConversationFixture substituiu o microfone por áudio sintético. Confirmação, envio, resposta, TTS e retomada observados. Encerramento manual no Editor e por silêncio no Windows. Na build final sem fixture, zero erros e sete avisos, microfone real testado apenas em Falar com descarte. Menu, transparência, janela no topo e passagem do mouse conferidos.
- Falha nativa ao sair com Alt+F4. Windows registrou 0xC0000005 em UnityPlayer.dll no deslocamento 0x107b81 no player final e em builds anteriores desde 21/12. O log do player chega a Shutdown. Verificar o código de saída além do log. Causa ainda não determinada.

### Correção do encerramento no Windows

- Usar Builds/Conversa65/IniciarMiku.bat com --continuous65. O projeto original continua em 6000.4.11f1. backend/CompilarWindows65.ps1 compila uma cópia isolada usando o Unity 6000.5.11f1 instalado em paralelo. Builds/Conversa continua sujeito à falha.
- Símbolos do UnityPlayer indicaram RuntimeStatic<PlatformAccessibilityManager,0>::StaticDestroy na limpeza nativa. Queda compatível com UUM-146676. A tentativa de chamar UiaDisconnectAllProviders ao sair não resolveu e foi revertida. Sem alterações de DWM, acessibilidade, scripts de desktop ou argumentos D3D11.
- backend/TestarEncerramento.ps1 reproduziu 0xC0000005 na versão antiga. A nova passou em três rodadas WM_CLOSE, Alt+F4 com chat aberto e Sair pelo menu, com código zero e sem evento 1000 para Conversa65. Testados Qwen, encerramento dos serviços, transparência, janela no topo, click-through dentro e fora do painel, sono manual e despertar. 22 testes Python passaram. Microfone, TTS, arraste e sono automático não foram revalidados nesta versão.

### Conversa65 R2 e regressões

- Usar Builds/Conversa65R2/IniciarMiku.bat (--continuous65r2). A versão anterior permanece disponível. ConversationLoop e ChatDictation ajustam a detecção de pausa e o ganho. Pausa, Concluir ou limite de 20 s iniciam a transcrição. Encerrar cancela a captura. O modo exige ativação a cada sessão.
- Conversa65 original registrou arraste, soltura e reprodução TTS. Em cópia Windows 6.5 isolada com áudio sintético, pausa, limite simulado e Concluir geraram uma resposta cada. Silêncio e cancelamento não enviaram mensagens. Cinco vogais, repouso da boca e retorno da escuta após a reprodução foram medidos. A R2 de uso normal foi compilada sem a simulação.
- Outra cópia Windows com energia e inatividade simuladas confirmou Idle aos 296 s, Sleeping aos 302 s, recuperação, despertar ao cruzar 95%, sono com energia crítica e sono manual mantido a 100%. Não foi medido um ciclo integral em tempo real.

### Conversa65 R3

- Iniciar por Builds/Conversa65R3/IniciarMiku.bat (--continuous65r3). Mantidos os launchers anteriores. A R2 detectou atividade com o microfone real, mas o Vosk retornou texto vazio. O backend agora tenta o faster-whisper 1.2.1 local em CPU int8 com filtro de voz se o Vosk não retornar texto e Builds/LocalAI/whisper-small estiver instalado. Sem download em execução. A R2 com esse backend registrou transcrição ao atingir o limite e o usuário confirmou resposta no histórico.
- R3 compilada no Unity 6000.5.11f1. A detecção considera também a queda sustentada em relação ao volume médio da fala. Teste isolado do detector com ruído constante e fala três vezes mais alta reconheceu a pausa em cerca de 1,25 s e ignorou uma pausa de 700 ms. Os 25 testes do backend passaram. No endpoint local, frase sintética a 1% do volume, vazia no Vosk, foi reconhecida pelo Whisper. Silêncio e ruído sintético retornaram texto vazio no teste dos reconhecedores.

- Na R3 com microfone real, o Player.log registrou dois turnos consecutivos com fim por pausa, transcrição e retomada da escuta, seguidos de encerramento pelo botão. A precisão das frases depende do ambiente e do modelo.

## Plano original de animações espontâneas e personalidade dinâmica (referência)

Não reinicie o projeto. Continue a partir da base acima.

1. Inspecione o Animator Controller, layers, parâmetros, estados, transições, clips disponíveis, rig humanoide e componentes atuais. Leia os scripts `AvatarAnimationController`, `AssistantController`, `AvatarBehaviourController`, `AvatarNeedsController`, `AvatarReactionController`, `AvatarPersonalityController` e `AvatarAffinityController`.
2. Proponha um mapa dos clips reais para ações como Wave, Yawn, Stretch, Celebrate, Curious, LookAround, variantes Idle e dança. Não invente clips ausentes; implemente apenas ações suportadas e indique assets faltantes.
3. Planeje `AvatarActionLibrary.cs` e `AvatarActionController.cs` em `anim/`, com IDs estáveis e uma interface semelhante a `PlayAction("Wave")`. Valide disponibilidade, estado permitido, prioridade, duração, cancelamento e retorno ao Idle. Prefira preservar o Animator base; avalie layers/masks apenas se necessários. Ações não devem bloquear arraste, sono, fala ou comandos explícitos.
4. Integre o agendamento ao `AvatarBehaviourController` existente, evitando dois schedulers concorrentes. Ações espontâneas somente em estados seguros, com cooldown e sem interromper reações. Use personalidade/afinidade para modular probabilidades e intensidade com limites; paciência pode influenciar irritação, sem criar regras inconsistentes entre reação e necessidades.
5. Adicione `AvatarTimeController.cs` em `behaviour/` se adequado: horário local via DateTime.Now, manhã 06–11:59, tarde 12–17:59, noite 18–23:59, madrugada 00–05:59. Influência moderada, sem forçar sono ou ações pelo relógio.
6. Configure referências na cena, compile, examine Console e teste as ações disponíveis. Mantenha um fallback funcional se um clip não existir. Atualize este documento apenas com resultados confirmados e novas decisões.

## Roadmap posterior

Após validar ações espontâneas, personalidade dinâmica e percepção temporal, iniciar integração com IA: interface de chat, provedor LLM configurável, contexto de personalidade/humor/estado/memória, ações estruturadas e validadas por allowlist; depois STT, TTS, sincronização labial, memória de conversas e comandos/percepção do desktop. A escolha de provedor/modelo ainda não foi feita. Separar lógica de IA do Unity e das APIs nativas; evitar bloquear a main thread. Não permitir execução arbitrária de comandos vindos do modelo; ações sensíveis exigem autorização explícita. Captura de tela/microfone deve ser opt-in, visível e controlável.

## Checklist de regressão para cada etapa

- Compilação sem novos erros; Console revisado.
- Idle, dança, sono manual/automático, despertar e arraste continuam funcionando.
- Cabeça/olhos, piscadas e expressões não entram em conflito com animações.
- Clique direito, menu, fechar fora/Esc e cliques em UI funcionam sem reações indevidas.
- Transparência, always on top, interação com outros aplicativos e mouse fora da janela continuam funcionando na build Windows com launcher.
- Posição, escala, preferências, personalidade, afinidade e memória permanecem após reinício.
- Ações espontâneas respeitam prioridades e retornam ao estado correto; não há loops de transição ou exceções por clips ausentes.
- Informar separadamente testes no Editor, testes em build e itens ainda não verificados.
