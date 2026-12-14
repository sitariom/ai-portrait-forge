# Design

## Context

API 1min.ai **validada ao vivo** em 2026-12-12 (chave real fornecida pelo usuário; todos os fatos abaixo são medições, não leituras de doc — a doc oficial está desatualizada):

| Fato verificado | Valor |
|---|---|
| Endpoint | `POST https://api.1min.ai/api/features` |
| Auth | header `API-KEY: <key>` (OpenAI-compat usa `Authorization: Bearer` em `/openai/v1/*`) |
| Body | `{"type":"IMAGE_GENERATOR","model":<id>,"promptObject":{...}}` |
| Sucesso | HTTP 200, `aiRecord.status=="SUCCESS"`, imagem em `aiRecord.temporaryUrl` (S3 pré-assinado) e `aiRecordDetail.resultObject[]` (paths) |
| Erro | HTTP 400/401/429 com `{"errorCode","message","details"}` |
| Modelos suportados AGORA (verificados) | `qwen-image-2.1-turbo` (width/height inteiros exigidos, 262144–4194304 px totais; rejeita `negative_prompt`), `black-forest-labs/flux-2-klein-4b` (só prompt), `meta/muse-image` (só prompt; **devolve WEBP**) |
| Modelos da doc JÁ mortos | `black-forest-labs/flux-schnell`, `qwen-image-3(-pro)`, `grok-2-image`, `meta/muse-spark*`, gpt-image-* (flaky/unsupported) |
| Custos medidos (usedCredit delta) | qwen-2.1-turbo 480×576: **30.000**; qwen 512×768: 30.000; muse-image: 30.000; flux-2-klein-4b: 48.000 — a ~US$ 0,67/M créditos ⇒ US$ 0,02–0,032/imagem |
| Cloudflare | UA vazio/assinatura não-navegador → **403 erro 1010**; UA Mozilla/curl passa |
| Cooldown | falhas rápidas em sequência → 429 `FEATURE_RUN_COOLDOWN` (~15 min) |
| Key check grátis | `GET /openai/v1/models` (Bearer) → 200 com chave válida |

## Goals / Non-Goals

**Goals:** adapter text-only no padrão dos existentes; seleção de modelo (curada + custom); default = menor custo verificado; guarda de formato (WEBP); test connection sem custo; docs do mod refletindo 8 provedores.

**Non-Goals:** sem refactor do sistema de providers (Onda 2); sem seletor de resolução (480×576 fixo p/ qwen, native do retrato); sem converter WEBP→PNG (System.Drawing/GDI+ não decodifica webp); sem suportar o endpoint streaming.

## Decisions

**D1 — Enum no fim + adapter isolado.** `ApiProvider.OneMinAI` entra DEPOIS de `Generic` (índice 7): Scribe persiste enums como int; inserir antes quebraria o settings salvo de quem usa Generic. `CallOneMinAI` segue o padrão `CallNagaAc` (text-only, HttpWebRequest, JSON manual, ExtractJsonField) — consistência local > abstração prematura (Onda 2 fará `IPortraitProvider`).

**D2 — promptObject por família de modelo.** `qwen-image-2.1-turbo` exige `width`/`height` inteiros; os outros dois verificados funcionam só com `prompt`. Regra: IDs iniciados em `qwen-image` recebem `width:480,height:576` (tamanho nativo do retrato do mod, mais barato medido); demais recebem só `prompt`. A UI deixa o ID livre — um modelo custom com campos exigidos devolve `MISSING_REQUIRED_FIELDS` do servidor, que o adapter exibe textualmente (erro acionável sem adivinhação).

**D3 — Negativo embutido uma única vez.** A API rejeita `negative_prompt` (verificado). O adapter concatena `".\n\nAVOID: " + negative` ao positivo — uma única ocorrência no payload, alinhado ao requisito prompt-building da Onda 0. Não há campo negativo para duplicar.

**D4 — Download + guarda de magic bytes.** Sucesso = `aiRecord.status=="SUCCESS"`; baixar `aiRecord.temporaryUrl` via `HttpWebRequest` GET (UA navegador, header nenhum — URL pré-assinada) e validar: PNG (`89 50 4E 47`) ou JPEG (`FF D8`) → `File.WriteAllBytes`; WEBP (`52 49 46 46`…/`57 45 42 50`) → falha com mensagem nomeando o modelo e sugerindo troca (não sobrescreve o retrato pixel-art). Sem `temporaryUrl` mas com `resultObject` vazio → erro "no image in response".

**D5 — UA e cooldown.** Todas as requisições ao domínio 1min.ai setam `User-Agent: Mozilla/5.0 (Windows NT 10.0; Win64; x64)` (Cloudflare 403/1010 com UA vazio — verificado). Erros HTTP com corpo JSON têm `errorCode`/`message` extraídos e exibidos; `FEATURE_RUN_COOLDOWN` vira mensagem legível ("too many failed requests, retry in ~15 minutes"). O retry budget existente (3 tentativas, `AvatarMod.MaxRetryAttempts`) permanece.

**D6 — Test Connection via models list.** `GET https://api.1min.ai/openai/v1/models` com `Authorization: Bearer <key>` (verificado: 200 com chave válida, sem consumir créditos). 401/403 ⇒ chave inválida; timeout/WebException sem resposta ⇒ serviço inalcançável. Não usa o endpoint features para teste (geração real custaria 30k créditos; sondar modelo inexistente conta como falha para o cooldown).

**D7 — Xenotipos com frases naturais.** `XenotypeDescriptionGenerator.GetRaceDescription` passa a usar `pollinationsPrompt` (frase natural curada) quando provider é Pollinations **ou OneMinAI** — Qwen-2.1 é text-to-image moderno que prefere linguagem natural a tokens SD. Fallbacks (curated.prompt → descriptionShort → genes) inalterados.

**D8 — UI no padrão existente.** Botão de provider "1min.ai (credit-based, Qwen/Flux/…)"; caso no switch de campos: TextEntry da chave, 3 botões de seleção rápida de modelo (marcados `>` quando ativos, com custo aproximado no label), TextEntry livre do ID, Test Connection. Nenhum novo widget (Listing_Standard puro), scroll existente comporta.

## Risks / Trade-offs

- [Catálogo da 1min.ai muda (docs já desatualizadas)] → lista curada é pequena e datada; entrada livre + erro textual do servidor mantêm o adapter funcional quando modelos morrem/nascem. Atualizar a lista curada é edição de 1 array.
- [qwen muda exigência de campos] → `MISSING_REQUIRED_FIELDS` do servidor é exibido com os campos que faltam — usuário consegue agir.
- [Cloudflare muda política de UA] → se 403/1010 ocorrer, o adapter reporta o corpo; UA é um header, correção trivial.
- [Créditos consumidos por cooldown/falhas] → test connection não gasta; geração falha não debita (validações 400 não mudaram usedCredit nas medições); cooldown documenta-se na mensagem.
- [WEBP de muse-image] → excluído do fluxo de sucesso pela guarda D4; permanece selecionável (usuário avisa­do ao tentar) porque o custo/qualidade pode valer quando a 1min.ai passar a servir PNG.

## Migration Plan

1. Implementar: enum/settings/ExposeData → UI → ApiClient (snapshot, skip-list, dispatch, adapter, test) → XenotypeDescriptionGenerator → docs.
2. Gate por task: `dotnet build Source/Avatar.csproj` 0 erros/0 avisos.
3. Verificação ao vivo por script (sem jogo): replicar exatamente o JSON que o adapter monta para o modelo default e validar 200+PNG (já validado; revalidar após qualquer mudança no adapter).
4. Commit único da feature; rollback = revert do commit (nenhum dado persistido migra — settings novos têm default).

## Open Questions

(nenhuma — todos os parâmetros foram decididos por medição ao vivo)
