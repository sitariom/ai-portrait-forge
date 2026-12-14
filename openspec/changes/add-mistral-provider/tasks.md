# Tasks

## 1. Settings e enum (Source/AvatarMod.cs)

- [x] 1.1 Adicionar `Mistral` no FIM do enum `ApiProvider` (após `OneMinAI`, índice 8) e confirmar com grep que o dispatch do ApiClient trata o novo case ANTES do fallback Generic
- [x] 1.2 Adicionar campos `mistralApiKey` (default "") e `mistralModel` (default "ministral-3b-latest") em `AvatarSettings` + `Scribe_Values.Look` correspondentes em `ExposeData`; verificar: build 0 erros/0 avisos e defaults seguros para usuário existente

## 2. UI do provedor (Source/AvatarMod.cs)

- [x] 2.1 Adicionar botão de seleção "Mistral AI (La Plateforme, image tool, Flux backend)" na lista de providers (após 1min.ai, antes de Generic) e caso `ApiProvider.Mistral` no switch de campos: TextEntry da chave, 5 botões de modelo curado (ministral-3b-latest [cheapest, default], ministral-8b-latest, mistral-small-latest, mistral-medium-latest, mistral-large-latest), TextEntry livre do ID e botão Test Connection; verificar: build 0/0 e seleção marcada com "> " reflete `settings.mistralModel`
- [x] 2.2 Adicionar `case ApiProvider.Mistral: return "Mistral AI";` em `GetProviderLabel`; verificar: header do settings mostra "API Provider: Mistral AI"

## 3. Adapter (Source/ApiClient.cs)

- [x] 3.1 Snapshot switch: `case ApiProvider.Mistral` lendo `mistralApiKey`/`mistralModel`; providerName switch com "Mistral AI" na mensagem de chave ausente; skip de leitura da imagem de entrada (text-only, como OneMinAI); verificar: build 0/0
- [x] 3.2 Implementar `CallMistral` (POST /v1/chat/completions, Bearer, system message forçando a tool, negativo embutido 1× via ".\n\nAVOID: ", percurso de `choices.0.messages.<i>` atrás da mensagem `role:"tool"`, unescape de aspas do `content`, extração de `url` + unescape `\/`, download da URL pré-assinada, guarda de magic bytes PNG/JPEG, erros do corpo com `message` extraída e truncamento 500 chars, Log.Warning) + dispatch `else if` antes do fallback Generic; verificar: build 0/0
- [x] 3.3 Implementar `TestMistralConnection` (GET /v1/models com Bearer, 401/403 ⇒ chave inválida, timeout ⇒ inalcançável) + case no `TestConnection`; verificar: build 0/0

## 4. Xenótipos (Source/XenotypeDescriptionGenerator.cs)

- [x] 4.1 Estender o check de `pollinationsPrompt` para `provider == Pollinations || provider == OneMinAI || provider == Mistral`; verificar: build 0/0 e fallbacks inalterados (curated.prompt → descriptionShort → genes)

## 5. Verificação ao vivo (script, sem jogo)

- [x] 5.1 Replicar o request exato que o adapter monta (mesma URL, headers, JSON, system message, AVOID embutido) com a chave de teste no modelo default e validar: HTTP 200, tool chamada, URL extraída pelo mesmo algoritmo de parsing do adapter (porta fiel em script), download com magic bytes JPEG, AVOID embutido exatamente 1×
- [x] 5.2 Verificar comportamento de erro: chave inválida (401 com `message` do servidor exibida), modelo inexistente (mensagem do servidor), resposta sem tool (modelo responde texto puro — erro acionável do adapter)

## 6. Documentação e integração final

- [x] 6.1 Atualizar README.md (tabela de provedores com Mistral AI: La Plateforme, Flux via image tool, model picker; setup com link console.mistral.ai), About.xml (9 provedores no description) e CHANGELOG.md (entrada sob [Unreleased]); verificar: contagem de provedores no texto == contagem de membros do enum (9)
- [x] 6.2 Build final completo `dotnet build Source/Avatar.csproj -v:q -clp:summary` → 0 erros/0 avisos, Avatar.dll regerado; diff final contém apenas os arquivos listados no Impact do proposal

## Workflow follow-up

- Regressão in-game (autor): selecionar Mistral AI, colar chave, Test Connection (OK sem custo), gerar retrato de colono humano (ministral-3b default), trocar para mistral-small-latest e gerar, auto-gen com Mistral ativo.
- Após aprovação: `/opsx-archive` para fundir `ai-providers` em `openspec/specs/`.
