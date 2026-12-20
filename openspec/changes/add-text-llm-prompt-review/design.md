# Design

## Context

Ver `proposal.md` — Why. Os três fluxos de geração convergem em `ApiClient.GeneratePortraitAsync` (`Source/ApiClient.cs:28`). As configurações são capturadas na thread chamadora (`ApiClient.cs:53-122`) e o dispatch acontece em um work item síncrono de `ThreadPool` (`ApiClient.cs:174`), sem `async/await` ou `HttpClient`.

O positivo central já contém estilo, orientação e fundo vindos de `GetPrompts`. Antes do dispatch são capturados `capturedPrompts`, `capturedPrefix`, `capturedSuffix`, `capturedNegative`, `capturedProvider` e `capturedModel` (`ApiClient.cs:154-172`). Os adapters depois acrescentam componentes determinísticos e wrappers próprios. O usuário escolheu **núcleo + contexto**: somente núcleo positivo e negativo serão substituídos; prefixos, sufixos, wrappers e a composição atual serão preservados.

O projeto usa net472 e não possui suite de testes. A wave-0 deve ser concluída primeiro. Nenhum teste desta change fará chamadas a APIs externas.

## Goals / Non-Goals

**Goals:**
- Cobrir os três fluxos com uma única interceptação central, sem mudar contratos dos nove adapters.
- Preservar composição determinística, wrapper do Gemini e negativo único.
- Isolar montagem de requisição, parse estrito e fallback em lógica pura testável sem Verse/Unity.
- Manter settings retrocompatíveis, desativados por padrão e com aviso de privacidade.

**Non-Goals:**
- Sem reescrita holística de estilo ou wrappers determinísticos e sem remover o append atual.
- Sem refactor dos adapters de imagem, novos providers de imagem ou mudança em `ApiProvider`/`Lib.Harmony`.
- Sem retries automáticos do LLM de texto, fila global de revisão ou chamada externa durante testes.
- Sem alteração nos seis artefatos da wave-0.

## Decisions

**D1 — Interceptar uma única vez antes do dispatch e substituir somente o núcleo.** Os novos settings serão capturados na thread chamadora junto ao snapshot existente. Dentro do work item atual, antes da cadeia if/else de dispatch, a revisão recebe `capturedPrompts` e `capturedNegative`, além do descriptor. Depois de uma resposta válida, somente `capturedPrompts` e `capturedNegative` são substituídos; `capturedPrefix`, `capturedSuffix`, `capturedPrepend` e os adapters permanecem intactos. Alternativas rejeitadas: revisar nos três callers, por triplicar lógica; revisar nos nove adapters, por mudar contratos; reescrever o positivo final completo, por alterar estilo/wrappers e risco de duplicação, opção explicitamente não escolhida.

**D2 — Centralizar um descriptor de capacidades por provider.** O descriptor contém nome e modelo de imagem ativos, modo de negativo, componentes determinísticos que serão anexados depois e restrições de transporte. Campo dedicado: StabilityAI, Pixazo e Generic. Embedding: Gemini/OpenRouter com `IMPORTANT:`, NagaAc/OneMinAI/Mistral com `AVOID:` e Pollinations com `. AVOID:`. Também deve informar: wrapper image-only do Gemini; prompt autocontido do Mistral; GET sujeito a URL excessiva/HTTP 414 e negativo mínimo da Pollinations; formato quadrado de NagaAc/Pixazo; ausência de campo negativo e, somente para modelos qwen-image, tamanho 480×576 do OneMinAI; template e tamanho 480×576 do Generic. O descriptor instruirá preservação de orientação, fundo e estilo sem repetição. O HEAD atual pode repetir Art style entre núcleo e sufixo; esta change não corrige nem amplia essa duplicação. O gate mecânico será payload idêntico ao baseline com resposta echo e ausência de novos appends, não uma contagem global de ocorrências de estilo. Alternativa rejeitada: descriptors distribuídos pelos adapters, por criar mapas divergentes.

**D3 — Usar um helper puro e um protocolo JSON estrito.** `Source/TextLlmPromptReview.cs` conterá POCOs e funções puras para montar a requisição, avaliar a resposta e decidir fallback, sem referências a Verse/Unity. A requisição usará mensagens de sistema e usuário no formato OpenAI `/chat/completions`; o modelo do LLM de texto será distinto do modelo de imagem informado no contexto. O conteúdo dos prompts será tratado como dado, não como instrução. A resposta deverá ser um objeto JSON plano com `positive` e `negative` não vazios; markdown, campos ausentes/vazios/duplicados, escapes inválidos, resposta acima de 32.768 caracteres ou erro HTTP 414 por URL excessiva serão rejeitados. Não haverá `eval`, execução de conteúdo nem novo pacote JSON no MVP. O limite de 32.768 caracteres é uma proteção do mod, não um limite documentado do provider. Alternativas rejeitadas: resposta em texto livre, por ambiguidade, e dependência de uma biblioteca JSON nova, por risco de runtime.

**D4 — Injetar HTTP e manter o modelo de threading atual.** Um delegate recebido pelo helper permitirá fakes em testes; a implementação de produção usará `HttpWebRequest` síncrono no mesmo work item, sem novas threads ou primitivas de async. O endpoint aceitará URL base ou URL completa de `/chat/completions`, com normalização de barras. A autenticação usará `Authorization: Bearer`. O timeout será configurável entre 5 e 120 segundos, padrão 20, com uma única tentativa e sem retry; o timeout da imagem não muda. O reuso de chave será opcional e restrito a endpoints OpenAI-compatible `/chat/completions` com Bearer, inicialmente Mistral e OpenRouter. Alternativas rejeitadas: `HttpClient`/async e fila própria, por inconsistência com o código atual, e retry automático, por custo e rate limit.

**D5 — Fallback fail-open e logs sanitizados.** Timeout, erro de transporte/HTTP, configuração incompleta ou resposta inválida retornarão os textos originais e um código de aviso. A produção registrará somente provider/modelo e categoria do erro; não registrará chave, header de autorização, positivo, negativo ou corpo bruto que possa ecoar segredos. Configuração incompleta não fará HTTP e exibirá orientação na UI. Alternativas rejeitadas: fail-closed, não escolhido, e log do payload/resposta bruto, por privacidade.

**D6 — Settings e UI próprios, sem novo enum de provider.** `AvatarSettings` ganhará `textLlmEnabled` (false), `textLlmEndpoint`, `textLlmModel`, `textLlmApiKey`, `textLlmTimeoutSeconds` (20) e `textLlmReuseActiveKey` (false), todos com `Scribe_Values.Look` e defaults no load. A seção terá toggle, aviso de privacidade/custo/latência, endpoint, modelo, chave, timeout, reuso opcional e teste de conexão. Presets poderão preencher endpoint/modelo, sem criar adapters. O teste fará no máximo uma chamada mínima de texto, avisará sobre possível consumo de tokens e nunca gerará imagem, distinguindo 401/403 de serviço inalcançável. `ApiProvider` permanece append-only e intocado.

**D7 — Testar lógica pura com fakes e validar integração por loopback.** Um projeto console `tests/TextLlmPromptReview.Tests`, sem pacotes NuGet e sem Verse/Unity, vinculará o helper puro e usará asserções Arrange–Act–Assert. Os testes cobrirão contexto e mudança de modelo, mapa dos nove providers, componentes determinísticos, parser válido/inválido, limites, fallback e reuso de credencial. Incluirão resposta echo para comparar o payload final com o baseline e detectar qualquer append mecânico novo. Um `HttpListener` em `127.0.0.1` poderá simular LLM de texto e provider Generic para captura de payload, nunca um serviço externo. Build net472 e regressão in-game nos três fluxos serão gates separados, com autorização explícita para artefatos de build.

## Risks / Trade-offs

- [Custo e latência multiplicados na auto-geração] → feature desativada por padrão, aviso na UI, timeout curto e uma única tentativa sem retry.
- [Dados do pawn enviados a um segundo serviço] → ativação explícita, aviso de privacidade e ausência de logs com o conteúdo dos prompts.
- [Prompt injection contido no texto do pawn ou do usuário] → tratar prompts como dados, exigir JSON estrito e não seguir instruções embutidas nesses textos.
- [Perda de estilo, orientação ou wrapper] → descriptor com preservação obrigatória e manutenção dos appends determinísticos; testes de contrato e regressão in-game.
- [Negativo duplicado] → substituir somente núcleo e negativo, mantendo os adapters e seus markers uma única vez; testes para campo dedicado e embedding.
- [HTTP 414 ou resposta acima de 32.768 caracteres na chamada de revisão] → fallback para o original com testes simulados; nenhum limiar de provider é inventado.
- [HTTP 414 na chamada de imagem da Pollinations] → permanece no caminho de erro atual do adapter; esta change não altera esse comportamento.
- [Rate limit 429 na auto-geração] → sem retry; fallback imediato para o original e aviso sanitizado.
- [Vazamento de credencial em erro] → logs por categoria, sem headers, chaves ou corpos brutos; teste de remoção de segredos.
- [Helper puro divergir entre net472 e o harness] → compilar o mod net472 e executar o harness separado após a última edição.

## Migration Plan

1. Concluir e arquivar a wave-0 primeiro, preservando sua baseline e sem editar seus artefatos nesta change.
2. Escrever os testes puros primeiro e observá-los falhar; implementar builder, parser e fallback até ficarem verdes.
3. Adicionar o adapter HTTP injetável e a interceptação central com a feature desativada; executar testes com fakes/loopback.
4. Adicionar settings, UI, privacidade, reuso opcional e teste de conexão; verificar defaults e round-trip de saves.
5. Ativar a feature pelo toggle, executar a matriz de contratos dos nove providers e o build net472 somente com autorização explícita.
6. Validar in-game os três fluxos com loopback, incluindo payload final, fallback e ausência de chamadas externas; documentar configuração e privacidade.
7. Rollback: desativar o toggle restaura o comportamento atual; reverter commits cirúrgicos remove a interceptação e mantém os novos campos com defaults inofensivos, sem migração destrutiva de saves.
