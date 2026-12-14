# Design

## Context

API Mistral **validada ao vivo** em 2026-12-14 (chave real fornecida pelo usuário; todos os fatos abaixo são medições contra `https://api.mistral.ai`, complementadas pelas docs oficiais `docs.mistral.ai/vibe/work/web/image-generation` e `docs.mistral.ai/studio/agents/agent-tools/image-generation`):

| Fato verificado | Valor |
|---|---|
| Endpoint de geração | `POST https://api.mistral.ai/v1/chat/completions` com `tools:[{"type":"image_generation"}]` (docs: built-in tools também são suportados na Chat Completions API) |
| Endpoint clássico de agentes | `POST /v1/agents` → **403 code 3000** "Creating agents is not available for this organization. Use Managed Agents instead." — fluxo de agente persistido NÃO disponível para esta org/chave |
| Endpoint direto de imagens | `POST /v1/images/generations` → **404** "no Route matched with those values" (não existe mais) |
| Auth | `Authorization: Bearer <key>` (chave `mstrl_…` da La Plateforme) |
| Body que funciona | `{"model":<llm>,"messages":[{role, content}…],"tools":[{"type":"image_generation"}]}` |
| Sucesso | HTTP 200, `object:"chat.multi_completion"`, `choices[0].messages` = array: assistant com `tool_calls` (`generate_image`), **tool com `content` = string JSON `{"url":"<presigned Azure Blob .jpg>"}`**, assistant final com markdown |
| Backend de imagem | Black Forest Labs Flux — URL `mistralaiblackforestprod.blob.core.windows.net/images/blackforest/…/image.jpg` (presigned, download sem auth) |
| Formato / tamanho | **JPEG** (`FF D8 FF`), 233–424 KB nas medições; Unity carrega JPEG (mesma guarda do adapter 1min.ai) |
| Latência | ~6 s (ministral-3b) a ~9 s (mistral-small) por retrato |
| Uso por retrato | ~800 prompt + ~400 completion tokens do LLM + 1 imagem da tool (`request_count: 2`) — custo de imagem fixo, tokens marginais |
| Modelos orquestradores verificados | `ministral-3b-latest` ✓ (5,9 s, JPEG 424 KB), `mistral-small-latest` ✓ (8,2 s, JPEG 299 KB) — ambos chamaram a tool, geraram e baixaram |
| Fidelidade de prompt | O LLM reescreve/parafraseia o prompt para a tool (comportamento de "diretor de arte"); os negativos embutidos foram preservados **semanticamente** ("no text, watermarks…") mesmo no 3B |
| Parâmetro de modelo de imagem | **Não existe** — a tool aceita apenas `{"type":"image_generation"}`; o modelo selecionável é o LLM orquestrador |
| Catálogo (`GET /v1/models`) | 63 modelos; `ministral-3b-latest` é o chat model mais barato do catálogo |
| Key check grátis | `GET /v1/models` (Bearer) → 200 com chave válida |

## Goals / Non-Goals

**Goals:** adapter text-only no padrão dos existentes; seleção de modelo orquestrador (curada + custom); default = menor custo possível (`ministral-3b-latest`); system message que força a chamada da tool; guarda de formato (PNG/JPEG); test connection sem custo; docs do mod refletindo 9 provedores.

**Non-Goals:** sem refactor do sistema de providers (futuro `IPortraitProvider`); sem seletor de modelo de imagem (a tool não expõe); sem img2img via mensagem de visão (o fluxo text-only é o padrão estabelecido); sem streaming; sem endpoint de agentes persistido (403 nesta org).

## Decisions

**D1 — Enum no fim + adapter isolado.** `ApiProvider.Mistral` entra DEPOIS de `OneMinAI` (índice 8): Scribe persiste enums como int; inserir antes quebraria o settings salvo de quem usa os 8 existentes. `CallMistral` segue o padrão `CallOneMinAI`/`CallNagaAc` (text-only, HttpWebRequest, JSON manual, ExtractJsonField) — consistência local > abstração prematura.

**D2 — Chat Completions, não Agents.** O fluxo documentado de agente persistido (`POST /v1/agents` → `/v1/conversations` → `/v1/files/<id>/content`) retorna 403 para esta organização. As próprias docs do Studio afirmam que built-in tools como `image_generation` também são suportadas na Chat Completions API — verificado ao vivo: um único POST gera e devolve a URL da imagem. Um request a menos, sem estado no servidor, sem gestão de agente.

**D3 — Modelo selecionável = LLM orquestrador; default = menor custo.** A tool não aceita modelo de imagem (backend Flux fixo). O custo dominante é o fixo por imagem da tool; o LLM só adiciona tokens marginais (~US$ 0,0001/retrato no 3B vs ~US$ 0,0002 no small). Default `ministral-3b-latest` = menor custo possível verificado funcionando; lista curada expõe 8b/small/medium/large para quem prefere um orquestrador mais capaz, e entrada livre aceita qualquer ID do catálogo (ex.: `magistral-*`, `mistral-vibe-cli-*`).

**D4 — System message força a tool; negativo embutido 1×.** Mensagem `system` fixa: o modelo é um endpoint de geração de imagem — SEMPRE chamar `generate_image` com o texto do usuário, sem resposta em texto puro. O negativo viaja embutido no positivo via `".\n\nAVOID: "` (uma única ocorrência, padrão dos adapters text-only) porque a tool só recebe um prompt.

**D5 — Extração da URL pela mensagem `tool`.** A resposta é `chat.multi_completion`: o adapter percorre `choices.0.messages.<i>` (i até 8) com `ExtractJsonField`; na mensagem cujo fragmento contém `"role":"tool"`, extrai `content` (string JSON escapada), desfaz o escape de aspas, extrai `url` e desfaz `\/` (precedente 1min.ai). Se nenhuma mensagem `tool` com URL existir → erro acionável ("model X did not call the image generation tool — try mistral-small-latest"), sem sobrescrever o retrato pixel-art. Guarda de magic bytes PNG/JPEG no download (JPEG verificado; WEBP recusado como no 1min.ai).

**D6 — Test Connection via models list.** `GET https://api.mistral.ai/v1/models` com `Authorization: Bearer` (verificado: 200 com chave válida, sem consumir créditos). 401/403 ⇒ chave inválida; timeout ⇒ serviço inalcançável. Não gera imagem para testar (custo real por teste).

**D7 — Xenótipos com frases naturais.** `XenotypeDescriptionGenerator.GetRaceDescription` passa a usar `pollinationsPrompt` quando provider é Pollinations, OneMinAI **ou Mistral** — o orquestrador LLM reescreve o prompt de qualquer forma; frases naturais curtadas alimentam melhor essa reescrita que tokens SD. Fallbacks (curated.prompt → descriptionShort → genes) inalterados.

**D8 — UI no padrão existente.** Botão de provider "Mistral AI (La Plateforme, image tool)" após o 1min.ai; caso no switch de campos: TextEntry da chave, 5 botões de seleção rápida de modelo (marcados `>` quando ativos, com nota de custo), TextEntry livre do ID, Test Connection. Nenhum novo widget (Listing_Standard puro).

## Risks / Trade-offs

- [Tool muda de nome/contrato] → extração é por fragmento de mensagem `tool` + campo `url`; se sumir, o adapter loga os primeiros 400 chars da resposta e falha com erro claro (retrato pixel-art preservado).
- [LLM não chama a tool] → system message explícita; se mesmo assim falhar (modelo custom fraco), erro nomeia o modelo e sugere troca; o retry budget existente (3 tentativas) reaproveita.
- [Prompt parafraseado pelo LLM] → comportamento verificado e aceitável (negativos preservados semanticamente); system message pede fidelidade, mas é natureza do fluxo tool-calling.
- [Catálogo muda (modelos morrem/nascem)] → lista curada pequena e datada; entrada livre + erro textual do servidor (422 model_not_found) mantêm o adapter funcional.
- [URL pré-assinada expira] → download imediato após a resposta (verificado ~1 h de validade); sem persistência de URL.
