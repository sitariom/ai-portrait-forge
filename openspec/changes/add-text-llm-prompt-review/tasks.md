# Tasks

## 1. Helper puro e protocolo — TDD

- [x] 1.1 Criar `tests/TextLlmPromptReview.Tests` como projeto console sem NuGet e sem Verse/Unity, com os primeiros testes do builder e do descriptor; verificar que a execução inicial falha pela ausência do helper, registrando o red esperado antes da implementação.
- [x] 1.2 Implementar os POCOs, o builder OpenAI `/chat/completions` e o descriptor dos nove providers; verificar verdes os testes de provider/modelo corrente, mudança de modelo, campo dedicado versus embedding, componentes determinísticos sem repetição e restrições de transporte.
- [x] 1.3 Escrever primeiro os testes do parser e depois implementar o parse estrito; verificar verdes os casos de JSON válido com escapes, markdown, campos ausentes/vazios/duplicados, escape inválido e resposta acima de 32.768 caracteres.
- [x] 1.4 Escrever primeiro os testes de fallback e depois implementar a decisão fail-open; verificar verdes timeout, erro HTTP/transporte, JSON inválido, configuração incompleta, 429 sem retry e códigos de aviso sem credenciais ou conteúdo dos prompts.

## 2. HTTP e interceptação central

- [x] 2.1 Implementar o sender `HttpWebRequest` com normalização de endpoint, `Authorization: Bearer`, timeout de 5–120 segundos e uma única tentativa; verificar com `HttpListener` em `127.0.0.1` o path, header, limites de timeout 5/120 e clamp fora da faixa, ausência de chamadas externas e distinção entre 401/403, 414 e serviço inalcançável.
- [x] 2.2 Inserir a revisão em `GeneratePortraitAsync` depois do snapshot e antes do dispatch, com a feature desativada por padrão; verificar por diff que nenhum adapter ou assinatura mudou e por teste com sender fake que a versão desativada faz zero chamadas ao LLM e preserva o payload atual.
- [x] 2.3 Na resposta válida, substituir somente `capturedPrompts` e `capturedNegative`, preservando prefixo, sufixo, `capturedPrepend` e wrappers; verificar nos testes de contrato que campo dedicado e embedding mantêm negativo único, que cada componente determinístico é anexado uma única vez e que, com resposta echo idêntica à entrada, o payload final é idêntico ao baseline; duplicações de estilo preexistentes não são corrigidas nem ampliadas pela revisão.
- [x] 2.4 Integrar o fallback sem cancelar a imagem; verificar com fakes que timeout, HTTP error (incluindo 414), JSON inválido, configuração incompleta e 429 enviam os originais, não repetem a chamada de revisão e nunca logam chave, header, prompts ou resposta bruta.

## 3. Settings, privacidade e teste de conexão

- [x] 3.1 Adicionar os seis campos Scribe e seus defaults, sem tocar em `ApiProvider`; verificar por diff os valores `false`/vazio/20 e, na aceitação 6.1, o round-trip de um save novo e de um save existente sem perda da seleção de provider/modelo de imagem.
- [x] 3.2 Criar a seção de UI com toggle global, aviso de privacidade/custo/latência, endpoint, modelo, chave, timeout e reuso opcional; verificar na aceitação 6.1 que a feature inicia desativada, o aviso está visível e a ativação abre os três fluxos.
- [x] 3.3 Implementar chave própria e reuso opcional somente para Mistral/OpenRouter; verificar com fakes que a credencial errada nunca é usada, que desativar o reuso restaura a chave própria e que logs e erros não contêm segredos.
- [x] 3.4 Implementar o teste de conexão com no máximo uma chamada mínima de texto e nenhum pedido de imagem; verificar com loopback o sucesso, 401/403 versus endpoint inalcançável, a contagem máxima de chamadas e o aviso de possível consumo de tokens.
- [x] 3.5 Validar endpoint, modelo e chave obrigatória antes de qualquer HTTP; verificar na aceitação 6.3 que campos ausentes são destacados, nenhuma chamada inválida ocorre e a geração segue com os prompts originais.

## 4. Documentação da feature

- [x] 4.1 Documentar em `README.md` a configuração OpenAI-compatible, presets, privacidade, custo/latência, timeout, reuso de chave, fallback e teste de conexão; verificar que o texto corresponde à UI e aos comandos realmente executáveis, sem incluir credenciais ou prometer chamada gratuita.

## 5. Verificação automatizada e build

- [x] 5.1 Executar `dotnet run --project tests/TextLlmPromptReview.Tests` após a última edição do helper e dos testes; verificar exit 0, contagem exata de testes e cobertura de todos os scenarios das duas specs, sem asserts pulados ou enfraquecidos.
- [x] 5.2 Somente após autorização explícita para escrita em `Source/obj` e `1.6/Assemblies`, executar `dotnet build Source/Avatar.csproj -v:q -clp:summary`; verificar 0 erros/0 avisos e a DLL gerada, registrando o comando e o resultado reais.
- [x] 5.3 Revisar blast radius e diff final; verificar que nenhum adapter de imagem ou artefato da wave-0 foi alterado, que testes não contém endpoints externos e que `scripts`/`tests` não incluem segredos.

## 6. Aceitação in-game com loopback

> **Evidência automatizada (2026-12-20)**: o harness `tests/TextLlmPromptReview.Tests`
> executa 78 testes verdes (59 unit com fakes + 19 loopback HTTP real com
> `HttpListener` em `127.0.0.1`), cobrindo o nível de protocolo das tasks
> 6.1–6.4: normalização de endpoint e path `/v1/chat/completions`, header
> `Bearer`, 401/403 distintos de serviço inalcançável, fallback em 414/429/500/
> timeout/JSON inválido/markdown, zero chamadas com feature desativada ou
> config incompleta, no-retry, echo com payload idêntico ao baseline, mudança
> de modelo entre gerações com contexto novo, reuso de chave ligando/desligando,
> e teste de conexão com chamada mínima única sem pedido de imagem.
> Build net472 final: 0 erros/0 avisos. A validação dos fluxos DENTRO do jogo
> (janela manual, float menu, auto-geração com o mod carregado) permanece com
> o autor nas tasks abaixo.

- [ ] 6.1 O autor valida defaults, aviso de privacidade, persistência de settings e teste de conexão com loopback; verificar com evidências que saves novo/existente preservam providers de imagem, o toggle inicia off e 401/403 é distinto de serviço inalcançável sem exposição de chave.
- [ ] 6.2 O autor executa janela manual, float menu e auto-geração com LLM de texto e provider Generic em `127.0.0.1`; verificar nos payloads capturados que a revisão ocorre antes da imagem, somente núcleo/negativo mudam, cada wrapper/componente determinístico é anexado uma única vez, o negativo permanece único em campo dedicado e embedding e, com resposta echo, o payload é idêntico ao baseline; duplicações de estilo preexistentes não são corrigidas nem ampliadas.
- [ ] 6.3 O autor provoca timeout, HTTP 414, JSON inválido, configuração incompleta e 429 no loopback; verificar que os originais são enviados, não há retry, a imagem não é cancelada, o timeout da requisição de imagem permanece o configurado e os avisos não contêm credenciais nem prompts.
- [ ] 6.4 O autor alterna o modelo de imagem entre duas gerações e alterna o reuso de chave; verificar que o contexto usa o modelo ativo novo, que Mistral/OpenRouter reutilizam somente quando escolhido e que a chave própria volta a valer ao desativar o reuso.

## Workflow follow-up

- Somente após 5.1–5.3 e 6.1–6.4 concluídas, revisão independente aprovada e autorização explícita: executar `/opsx-archive add-text-llm-prompt-review`, fundir as duas novas specs e reindexar o QMD.
- Qualquer validação com API real exigirá autorização e credencial próprias, fora dos testes automatizados e sem ser alegada como executada neste planejamento.
