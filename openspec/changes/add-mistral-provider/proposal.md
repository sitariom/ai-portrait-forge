# Proposal

## Why

O mod hoje depende de 8 provedores de IA. A Mistral (La Plateforme) expõe geração de imagem pela própria API da plataforma que já alimenta o Vibe (`docs.mistral.ai/vibe/work/web/image-generation`): a tool built-in `image_generation` disponível na Chat Completions API. Adicioná-la dá ao usuário um 9º provedor oficial, com autenticação `Bearer` simples, backend Flux (Black Forest Labs) e sem intermediários de crédito. A API foi validada ao vivo em 2026-12-14 com chave real fornecida pelo usuário: endpoint, estrutura da resposta (multi-completion com mensagem `tool` contendo URL pré-assinada), formato JPEG, latência (~6–9 s) e modelos orquestradores verificados.

## What Changes

- **Novo provedor `Mistral`** (9º): adapter `CallMistral` no `ApiClient` seguindo o padrão dos adapters text-only existentes (Naga.ac/Pollinations/1min.ai) — `POST https://api.mistral.ai/v1/chat/completions` com `Authorization: Bearer`, `tools:[{"type":"image_generation"}]`; a resposta traz `choices[0].messages` com a mensagem `role:"tool"` cujo `content` é JSON `{"url": "<presigned Azure Blob .jpg>"}`; o adapter baixa a URL e salva os bytes.
- **Seleção de modelo**: campo de settings persistido + UI no Mod Options com seleção rápida entre modelos **verificados ao vivo** — `ministral-3b-latest` (padrão), `ministral-8b-latest`, `mistral-small-latest`, `mistral-medium-latest`, `mistral-large-latest` — mais entrada livre de ID custom.
- **Padrão = menor custo possível**: `ministral-3b-latest`, o modelo de chat mais barato do catálogo; o custo de imagem é fixo por imagem (tool `image_generation`), então o LLM orquestrador mais barato minimiza o custo total.
- **Guarda de formato**: o adapter valida o magic-byte do download (PNG/JPEG) como nos demais adapters — a URL pré-assinada verificada devolve JPEG.
- **Test Connection**: valida chave via `GET /v1/models` (Bearer) — verificado ao vivo, sem consumir créditos.
- **Prompts**: negativo embutido no positivo (única ocorrência, padrão dos adapters text-only) pois a tool só recebe um prompt; system message instrui o modelo a sempre chamar a tool com o prompt do usuário; xenotipos usam as frases naturais (`pollinationsPrompt`) para o novo provider.

## Capabilities

### New Capabilities

(nenhuma nova capability de spec — `ai-providers` ainda não está em `openspec/specs/`; o delta abaixo estende a mesma capability definida em `add-1min-ai-provider`)

- `ai-providers`: o catálogo passa a incluir o 9º provedor `Mistral` (La Plateforme) com chave própria, seleção de modelo orquestrador (default de menor custo) e teste de conexão sem custo.

### Modified Capabilities

(nenhuma — `openspec/specs/` ainda vazio; `wave-0-stabilization` e `add-1min-ai-provider` não arquivados)

## Impact

- **Arquivos**: `Source/AvatarMod.cs` (enum `ApiProvider` +1 membro no fim, `AvatarSettings` +2 campos, UI provider/model, `GetProviderLabel`), `Source/ApiClient.cs` (snapshot switch, skip de leitura de imagem, dispatch, `CallMistral`, `TestMistralConnection`, `TestConnection` switch, providerName switch), `Source/XenotypeDescriptionGenerator.cs` (+1 provider no check de prompt natural), `README.md`, `About/About.xml`, `CHANGELOG.md`.
- **Compatibilidade**: `Mistral` entra NO FIM do enum (índice 8) para preservar os valores persistidos dos 8 existentes; settings novos têm default seguro (usuário existente não muda de provedor).
- **Custo/segurança**: chave de API persiste no settings do RimWorld como os demais provedores (não commitada no repo); teste de conexão não gasta créditos; geração real custa ~1 imagem por retrato (custo fixo da tool) + tokens marginais do LLM (fração de centavo no 3B).
- **Riscos**: a tool `image_generation` não expõe escolha de modelo de imagem (backend fixo Flux — verificado); o LLM orquestrador pode recusar/não chamar a tool (mitigado por system message + mensagem de erro acionável sugerindo troca de modelo); o endpoint clássico `/v1/agents` retorna 403 para chaves de org sem Agents API ("Use Managed Agents instead" — verificado), por isso o adapter usa `/v1/chat/completions`.
