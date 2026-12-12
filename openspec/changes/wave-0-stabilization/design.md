# Design

## Context

v1.0.3, RimWorld 1.6, C# net472, build verde (0 erros/0 avisos). Quatro defeitos endereçados (ver proposal.md — Why):

1. `AvatarManager.cs:1116-1215` — `GetStableWorldId()` grava sidecar `<pawnId>.worldid` num diretório user-wide e mantém `worldIdCache` (ConcurrentDictionary) que nunca é limpo. `thingIDNumber` recicla entre mundos → pawn do mundo B herda sidecar do mundo A e resolve `A_500.png`.
2. `LoadFolders.xml` — 45 entradas condicionais vs 46 pastas em `Mods/`; `Mods/VanillaExpanded/VFE_Medieval` (11 defs + 13 PNGs) sem entrada.
3. `AvatarManager.cs:2274` (`Prompts_Window.DoGenerate`) embute `"\n\nAVOID: " + curNegative` no positivo e repassa `negativePrompt: curNegative`; `ApiClient.cs:604/744` (Gemini/OpenRouter) anexam reforço ao negativo.
4. `Mods/OuterRim/Diversity/Defs/OuterRim_Diversity.xml` referencia 19 PNGs inexistentes (Dathomirian/Mirialan/Pantoran child/newborn); padrão existente: Togruta tem variantes child/newborn em `Assets/OuterRim/Diversity/FacePaint/`.

Constraint estrutural: a resolução de path roda na main thread **e** na background thread de I/O (`worldIdCache` é concorrente por isso — comentários em `AvatarManager.cs:1103-1113`). Qualquer fix precisa ser thread-safe ou restringir a invalidação à main thread.

## Goals / Non-Goals

**Goals:**
- Isolar retratos por mundo vivo com o mínimo de mudança no esquema de arquivos (sem renomear PNGs existentes).
- Fazer a integração VFE Medieval carregar com 1 linha.
- Eliminar a duplicação de negativo no fluxo manual sem tocar os outros 6 fluxos.
- Tornar determinístico o estado "def referencia textura que existe".
- Docs espelhando os números reais.

**Non-Goals:**
- Sem refactor arquitetural (interface de provider, estilos declarativos — Onda 2).
- Sem mudanças em threads/assincronia (RemoveBackground, backoff — Onda 1).
- Sem gerar as 19 texturas como novas arte — corrigimos as referências, não criamos arte.
- Sem tocar no packageId ou no esquema de migração de nomenclatura existente.

## Decisions

**D1 — Validar sidecar contra o mundo vivo em vez de removê-lo.** Ao ler o sidecar, comparar seu conteúdo com o `worldId` do mundo atualmente carregado; divergência = tratar como ausente (regravar/revalidar). Alternativa considerada: extinguir o sidecar e derivar tudo do cache em memória — rejeitada porque a background thread de I/O resolve paths sem acesso barato ao estado do jogo em alguns caminhos, e o sidecar é o mecanismo existente de persistência entre sessões. Custo: uma comparação de string por resolução.

**D2 — Invalidar o cache por mundo, na main thread.** No gancho de load de jogo (já coberto por `AvatarGameComponent`/`LoadedGame`), limpar as entradas de `worldIdCache` do mundo anterior. Não introduzir lock novo: manter o `ConcurrentDictionary` e limpar via `TryRemove`/reconstrução por chave, de forma que a background thread só observe estados válidos (ou vazio → revalida via sidecar, que D1 protege). Alternativa: chavear o cache por `worldId` (dicionário aninhado) — rejeitada por adicionar complexidade a código legado que a Onda 2 pode reescrever de verdade.

**D3 — VFE Medieval: 1 linha no LoadFolders.** `<li IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule">Mods/VanillaExpanded/VFE_Medieval</li>`, no bloco `<v1.6>`, junto às demais VanillaExpanded. Sem validador de consistência pasta↔LoadFolders nesta onda (vira tarefa de verificação manual/audit no tasks.md; generalizar é Onda 2+).

**D4 — Negativo duplicado: remover o embutido, preservar o campo.** Em `Prompts_Window.DoGenerate`, apagar o `"\n\nAVOID: "` concatenado ao positivo e continuar repassando `curNegative` como `negativePrompt`. Os provedores já recebem o negativo dedicado (Gemini/OpenRouter/Pixazo/NagaAc/Stability) — o embutido era redundância do fluxo manual, não um recurso para provedores sem campo negativo (Pollinations/Generic usam só o positivo com prefixo próprio em `ApiClient`). Verificação por leitura dos 7 `Call*`: se algum provedor do fluxo manual não tem campo negativo e dependia do embutido, mover o `AVOID:` para dentro daquele adapter apenas.

**D5 — 19 texturas: corrigir referências, não criar arte.** Preferência: apontar child/newborn para as variantes adultas existentes (comportamento visual consistente com o fallback de layer pulada, mas sem busca a arquivo inexistente); se o def permitir, omitir a variante child/herdar do parent. Alternativa (gerar as 19 arte) — rejeitada nesta onda: arte nova exige revisão estética fora do escopo de estabilização.

**D6 — Docs com números medidos.** README/About: 7 provedores (tabela inclui Pollinations), 18 categorias, 9 templates editáveis (9 pos + 9 neg), remover o claim de `packageId: meathax.avatarPersonas` (o packageId real é `sitariom.aiPortraitForge`; manter os créditos de fork no bloco Credits). CHANGELOG: entrada `[1.1.0]` consolidando a onda.

## Risks / Trade-offs

- [Fix do sidecar introduz regressão em worlds legados] → Cenário "Retratos legados continuam utilizáveis" é o gate: migrar só o necessário, sem renomear PNGs; teste de regressão manual no tasks.md.
- [Background thread lê cache no meio da limpeza (race)] → D2 limpa apenas na main thread em gancho de load, quando não há geração em voo (o auto-gerador faz safety-scan de 20s e a fila zera no load); ConcurrentDictionary garante atomicidade por operação.
- [D4 quebra provedor sem campo negativo] → tarefa exige varredura dos 7 `Call*` antes de remover o embutido; adapter sem campo negativo recebe o `AVOID:` internamente (D4 fallback).
- [D5 muda face paint de crianças de 3 raças] → trade-off explícito: hoje a layer falha silenciosamente procurando arquivo ausente; depois, resolve para variante adulta (melhor que vazio).

## Migration Plan

1. Implementar em ordem: D3 (1 linha, isolado) → D4 (fluxo único) → D1+D2 (juntos, mesma invariante) → D5 → D6.
2. `dotnet build Source/Avatar.csproj` após cada mudança em Source/ (gate: 0 erros/0 avisos).
3. Verificação de conteúdo: script de auditoria ad-hoc (grep paths de defs × `find Assets`) listando referências sem arquivo — deve sair vazio para os defs carregáveis.
4. Rollback: cada item é um commit cirúrgico; reverter individualmente não afeta os demais.

## Open Questions

- D5: herdar variantes child do parent vs. apontar para a variante adulta — decidir por def durante a implementação, conforme a estrutura do def (ambas satisfazem a spec; registro no PR).
