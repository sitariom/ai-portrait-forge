# Proposal

## Why

O mod hoje depende de 7 provedores de IA com tier gratuito instável (Gemini, Naga.ac, Pixazo, Pollinations) ou caros (StabilityAI, OpenRouter). A 1min.ai oferece um catálogo de modelos de texto-para-imagem com billing por crédito (≈US$ 0,67/milhão de créditos extras) e um endpoint unificado — adicioná-la dá aos usuários um 8º provedor com custo baixo e mensurável por imagem (~30.000 créditos ≈ US$ 0,02 no modelo mais barato verificado). A API foi validada ao vivo com chave real: endpoint, autenticação, modelos suportados, formatos de resposta e custos medidos empiricamente.

## What Changes

- **Novo provedor `OneMinAI`** (8º): adapter `CallOneMinAI` no `ApiClient` seguindo o padrão dos adapters text-only existentes (Naga.ac/Pollinations) — `POST https://api.1min.ai/api/features` com `{type:"IMAGE_GENERATOR", model, promptObject}`, header `API-KEY`, resposta com `aiRecord.temporaryUrl` (URL S3 pré-assinada) cujos bytes são salvos como PNG.
- **Seleção de modelo do 1min.ai**: campo de settings persistido + UI no Mod Options com seleção rápida entre os modelos **verificados ao vivo** — `qwen-image-2.1-turbo` (padrão), `black-forest-labs/flux-2-klein-4b`, `meta/muse-image` — mais entrada livre de ID custom.
- **Padrão = menor custo verificado**: `qwen-image-2.1-turbo` a 480×576 (tamanho nativo do retrato do mod) — 30.000 créditos/imagem, o mais barato medido; os outros dois mediram 30k (webp) e 48k.
- **Guarda de formato**: o adapter valida o magic-byte do download (PNG/JPG) e recusa com erro claro se o modelo devolver WEBP (Unity não carrega) — o caso do `meta/muse-image`.
- **Guarda de User-Agent**: requisições setam UA de navegador — o Cloudflare da 1min.ai bloqueia UA vazio/assinaturas não-navegador (verificado: erro 1010).
- **Test Connection**: valida chave via `GET /openai/v1/models` (Bearer) — verificado ao vivo, sem consumir créditos.
- **Prompts**: negativo embutido no positivo (única ocorrência, padrão do fluxo manual pós-Onda 0) pois a API rejeita `negative_prompt`; xenotipos usam as frases naturais (`pollinationsPrompt`) para o novo provider.

## Capabilities

### New Capabilities
- `ai-providers`: Catálogo de provedores de geração de retrato selecionáveis nas configurações do mod; cada provedor suporta chave de API própria, teste de conexão sem custo, e o 1min.ai adiciona seleção de modelo com default de menor custo verificado.

### Modified Capabilities

(nenhuma — `openspec/specs/` ainda vazio; `wave-0-stabilization` não arquivado)

## Impact

- **Arquivos**: `Source/AvatarMod.cs` (enum `ApiProvider` +1 membro no fim, `AvatarSettings` +2 campos, UI provider/model, `GetProviderLabel`), `Source/ApiClient.cs` (snapshot switch, skip de leitura de imagem, dispatch, `CallOneMinAI`, `TestOneMinAiConnection`, `TestConnection` switch, providerName switch), `Source/XenotypeDescriptionGenerator.cs` (+1 provider no check de prompt natural), `README.md`, `About/About.xml`, `CHANGELOG.md` (entrada 1.1.0).
- **Compatibilidade**: `OneMinAI` entra NO FIM do enum (índice 7) para preservar os valores persistidos dos 7 existentes; settings novos têm default seguro (usuário existente não muda de provedor).
- **Custo/segurança**: chave de API persiste no settings do RimWorld como os demais provedores (não commitada no repo); teste de conexão não gasta créditos; geração real custa ~30k créditos.
- **Riscos**: docs oficiais da 1min.ai estão desatualizadas (modelos como flux-schnell aparecem na doc mas retornam UNSUPPORTED_MODEL) — o adapter reporta o erro do servidor textualmente; a lista curada contém apenas modelos verificados em 2026-12-12.
