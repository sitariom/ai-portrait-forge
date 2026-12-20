# Design

## Context

Estado reconciliado em 2026-12-19 sobre v1.2.0; a motivação e o escopo estão em `proposal.md` — Why. A resolução de path roda na main thread e na background thread de I/O, por isso `worldIdCache` é um `ConcurrentDictionary`. A migração legada executa no load e compartilha essa resolução, podendo também gravar arquivos com a identidade errada se sidecar/cache estiver obsoleto.

Constraints estruturais: qualquer fix de cache deve ser thread-safe e restringir a invalidação à main thread; paths legados devem continuar legíveis; `ApiProvider` é append-only e seus membros não podem ser renomeados; `Lib.Harmony` permanece pinned em 2.4.1. Não existe suite automatizada no repo — os gates são build, auditorias reprodutíveis e regressão in-game. Nenhum build ou teste foi executado nesta reconciliação de artefatos.

## Goals / Non-Goals

**Goals:**
- Aplicar uma única invariante de identidade de mundo a leitura, escrita e migração, com mínima mudança no esquema de arquivos.
- Fazer a auditoria de conteúdo reproduzir a resolução real do runtime e classificar fallbacks antes de propor correções.
- Corrigir o mapa técnico de negativo sem alterar o comportamento já entregue.
- Manter verificação reprodutível e rollback cirúrgico por slice.

**Non-Goals:**
- Sem refactor de interface de providers, estilos declarativos ou arquitetura de threads/assincronia.
- Sem arte nova, renomeação destrutiva de PNGs ou mudança no packageId.
- Sem alterar `ApiProvider`, `Lib.Harmony` ou dependências.
- Sem estender a spec `ai-providers` aos 9 providers — isso é uma change futura.

## Decisions

**D1 — Validar sidecar contra o mundo vivo antes de qualquer I/O, incluindo migração.** `GetStableWorldId`/`TryGetWorldId` comparam o sidecar com o `worldId` atual; divergência é tratada como ausente e revalidada. `BulkMigrateLegacyPortraits`/`MigrateLegacyPortraitForPawn` usam a mesma identidade validada antes de COPY/MOVE; se origem ou destino ainda estiver ambíguo, a migração é adiada sem alterar o PNG de origem. Alternativa considerada: extinguir o sidecar e derivar tudo do cache — rejeitada porque a background thread nem sempre tem acesso barato ao estado do jogo e o sidecar já é o mecanismo de persistência entre sessões.

**D2 — Invalidar o cache na main thread somente depois de D1.** No gancho de load de `AvatarGameComponent`, invalidar `worldIdCache` sem introduzir lock novo. A background thread pode observar cache vazio, mas só repopula com identidade validada para o mundo atual; limpar o cache isoladamente é insuficiente porque uma entrada obsoleta poderia ser recriada. Alternativas consideradas: apenas `Clear` no load — rejeitada pela race de repopulação; chavear o cache por `worldId` — rejeitada pela complexidade adicional em código legado.

**D3 — VFE Medieval: uma entrada no LoadFolders.** Adicionar `<li IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule">Mods/VanillaExpanded/VFE_Medieval</li>` no bloco `<v1.6>`. A auditoria confirmou 45 entradas atuais, uma pasta órfã e 11 defs + 13 PNGs já presentes. Alternativa considerada: criar um validador geral pasta↔LoadFolders agora — adiada para outra onda; a auditoria pontual fica nas tasks 1.1–1.2.

**D4 — Preservar a correção de negativo já entregue e corrigir somente seu mapa.** A remoção da duplicação foi implementada na v1.1.0 (`6933f44`). O mapa verificado dos 9 adapters é: campo dedicado em StabilityAI (`text_prompts[1]`), Pixazo (`negativePrompt`/`negative_prompt`) e Generic (`{negative_prompt}`); embedding pelo adapter em Gemini, OpenRouter, NagaAc, Pollinations, OneMinAI e Mistral. O trabalho restante é corrigir o comentário de `Prompts_Window.DoGenerate` e os artefatos, sem mudar payload. Alternativa considerada: reimplementar D4 ou remover o embedding dos adapters — rejeitada por duplicar trabalho e alterar contratos de providers sem necessidade.

**D5 — Auditar texturas com um modelo do runtime, não apenas existência em `Assets/`.** Na implementação, `scripts/audit_texture_refs.py` extrairá os 9 campos customizados de `AvatarDef` e classificará cada referência como defeito confirmado, fallback externo intencional ou pendente de validação in-game. O modelo inclui: fallback newborn→child→adult somente por campo nulo; variantes A–F somente em `HandleRenderNode`/gene com `texPaths`; máscara `m`; e `ContentFinder` para texturas fornecidas por outro mod ativo. A baseline ingênua (59 candidatos, 7 falsos positivos condicionais, 41 OuterRim/OutlandGenetics e 11 AlphaGenes) serve apenas para reconcilear o escopo, não como lista cega de edição. Somente defeitos confirmados serão corrigidos, sem arte nova; a escolha entre herdar do parent ou apontar para variante existente será registrada por def na task 4.2. Alternativa considerada: grep de paths × `find Assets` — rejeitada por falsos positivos de ContentFinder/variantes e falsos negativos de fallback por campo nulo.

**D6 — Documentar somente números medidos e com significado explícito.** README/About usarão 9 providers (8 nomeados + Generic), 18 membros de `PawnPortraitCategory` e 45 `CreaturePromptDef`, removendo o packageId falso e “6 cloud API providers”. O packageId real permanece `sitariom.aiPortraitForge`. O CHANGELOG usará `[Unreleased]`; uma futura release definirá versão e data. Alternativa considerada: manter “22 categorias/templates” ou publicar uma contagem ambígua de templates — rejeitada por não corresponder a uma unidade medida.

## Risks / Trade-offs

- [Regressão em saves e retratos legados] → preservar leitura e nomenclatura existente; regressão manual com save antigo sem regeneração.
- [Migração grava destino com prefixo de mundo errado] → D1 antes de COPY/MOVE; na dúvida, adiar sem alterar a origem; teste com dois mundos e inspeção do disco.
- [Background thread repopula cache obsoleto após limpeza] → D1 é pré-requisito de D2; toda repopulação valida a identidade do mundo atual.
- [Auditoria marca fallback válido como defeito ou aceita path inválido] → classificar contexto de consumo, variantes, campo nulo e ContentFinder; casos AlphaGenes indefinidos vão para validação in-game antes de edição.
- [Mapa de negativo volta a divergir dos adapters] → task 2.1 corrige o comentário com o mapa de 9 adapters; regressão manual verifica payload dedicado e embutido.
- [Build gera artefatos não autorizados] → `dotnet build` somente após autorização explícita para escrita em `Source/obj` e `1.6/Assemblies`; nenhum resultado de build é alegado nesta reconciliação.

## Migration Plan

1. **Slice 0 — reconciliação artifact-only**: aprovar e aplicar proposal, delta specs, design e tasks; nenhum código, build ou archive.
2. **Slices isolados de baixo risco**: D3 no `LoadFolders.xml` e correção do comentário D4; gates de XML/contagem e build após mudança em `Source/`, mediante autorização explícita.
3. **D1+D2 juntos**: implementação de worldid, cache e migração legada; build 0 erros/0 avisos e regressão in-game de dois mundos + save legado com inspeção dos arquivos.
4. **D5**: criar `scripts/audit_texture_refs.py`, executar e classificar a baseline, corrigir somente defeitos confirmados e re-rodar a auditoria; parse XML e diff dos defs alterados.
5. **D6**: atualizar README/About/CHANGELOG com contagens medidas e `[Unreleased]`.
6. **Gates finais**: build completo, auditorias de ponta a ponta, diff revisado e regressão in-game aprovada pelo autor. Rollback por commits cirúrgicos por slice; `/opsx-archive` somente após aprovação explícita.
