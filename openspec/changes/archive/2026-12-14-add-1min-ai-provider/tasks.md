# Tasks

## 1. Settings e enum (Source/AvatarMod.cs)

- [x] 1.1 Adicionar `OneMinAI` no FIM do enum `ApiProvider` (após `Generic`) e verificar com grep que nenhum switch existente tem `default` que engoliria o novo membro incorretamente (dispatch do ApiClient trata o else como Generic — confirmar que o novo case entra ANTES do fallback)
- [x] 1.2 Adicionar campos `oneMinAiApiKey` (default "") e `oneMinAiModel` (default "qwen-image-2.1-turbo") em `AvatarSettings` + `Scribe_Values.Look` correspondentes em `ExposeData`; verificar: build 0 erros/0 avisos e defaults seguros para usuário existente

## 2. UI do provedor (Source/AvatarMod.cs)

- [x] 2.1 Adicionar botão de seleção "1min.ai (credit-based, ~$0.02/image)" na lista de providers e caso `ApiProvider.OneMinAI` no switch de campos: TextEntry da chave, 3 botões de modelo curado (qwen-image-2.1-turbo ~30k credits [default], black-forest-labs/flux-2-klein-4b ~48k, meta/muse-image [WEBP experimental]), TextEntry livre do ID e botão Test Connection; verificar: build 0/0 e seleção marcada com "> " reflete `settings.oneMinAiModel`
- [x] 2.2 Adicionar `case ApiProvider.OneMinAI: return "1min.ai";` em `GetProviderLabel`; verificar: header do settings mostra "API Provider: 1min.ai"

## 3. Adapter (Source/ApiClient.cs)

- [x] 3.1 Snapshot switch: `case ApiProvider.OneMinAI` lendo `oneMinAiApiKey`/`oneMinAiModel`; providerName switch com "1min.ai" na mensagem de chave ausente; skip de leitura da imagem de entrada (text-only, como Pixazo/Pollinations); verificar: build 0/0
- [x] 3.2 Implementar `CallOneMinAI` (POST api/features, header API-KEY + UA Mozilla, promptObject com width/height 480×576 para modelos `qwen-image*`, negativo embutido 1× via ".\n\nAVOID: ", temporaryUrl como sinal de sucesso [status check removido: extração "aiRecord.status" colidia com teamUser.status aninhado — verificado rodando o parser do mod contra resposta real], download, guarda de magic bytes PNG/JPEG com erro legível para WEBP, erros do corpo exibidos com errorCode/message incl. FEATURE_RUN_COOLDOWN, unescape `\/` da URL) + dispatch `else if` antes do fallback Generic; verificar: build 0/0 + revisão de código contra os padrões de CallNagaAc (try/catch WebException, truncamento de erro em 500 chars, Log.Warning)
- [x] 3.3 Implementar `TestOneMinAiConnection` (GET /openai/v1/models com Bearer, 401/403 ⇒ chave inválida, timeout ⇒ inalcançável) + case no `TestConnection`; verificar: build 0/0

## 4. Xenótipos (Source/XenotypeDescriptionGenerator.cs)

- [x] 4.1 Estender o check de `pollinationsPrompt` para `provider == Pollinations || provider == OneMinAI`; verificar: build 0/0 e fallbacks inalterados (curated.prompt → descriptionShort → genes)

## 5. Verificação ao vivo (script, sem jogo)

- [x] 5.1 Replicar o request exato que o adapter monta para o modelo default (mesma URL, headers, JSON) com a chave de teste e validar: HTTP 200, status SUCCESS, download do temporaryUrl com magic bytes PNG (440KB); parser do mod (porta fiel em script) validado contra resposta real — pegou e corrigiu a colisão aiRecord.status/teamUser.status; AVOID embutido exatamente 1×
- [x] 5.2 Verificar comportamento de erro: request com modelo inválido retorna UNSUPPORTED_MODEL textual (adapter exibe `message` do servidor); FEATURE_RUN_COOLDOWN (429) observado ao vivo e tratado no adapter com retryAfter legível

## 6. Documentação e integração final

- [x] 6.1 Atualizar README.md (tabela de provedores com 1min.ai: tier credit-based, ~$0.02/image, modelos Qwen/Flux/Muse; setup com link 1min.ai), About.xml (8 provedores no description) e CHANGELOG.md (entrada sob [Unreleased] com o provider); verificar: contagem de provedores no texto == contagem de membros do enum (8)
- [x] 6.2 Build final completo `dotnet build Source/Avatar.csproj -v:q -clp:summary` → 0 erros/0 avisos, Avatar.dll regerado; `openspec validate add-1min-ai-provider --type change` passa; diff final contém apenas os arquivos listados no Impact do proposal

## Workflow follow-up

- Regressão in-game (autor): selecionar 1min.ai, colar chave, Test Connection (OK sem custo), gerar retrato de colono humano e de animal (qwen default), trocar para flux-2-klein-4b e gerar, tentar muse-image (erro WEBP legível), auto-gen com 1min.ai ativo.
- Após aprovação: `/opsx-archive` para fundir `ai-providers` em `openspec/specs/`.
