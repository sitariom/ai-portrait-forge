# Proposal

## Why

A reconciliação de 2026-12-19 sobre v1.2.0 confirmou que esta onda continua necessária, mas que seus artefatos estavam dessincronizados com o código: a duplicação do prompt negativo já foi corrigida na v1.1.0, enquanto permanecem a integração VFE Medieval órfã, a contaminação de retratos entre mundos — inclusive na migração legada —, referências de textura que exigem auditoria runtime-aware e documentação com números incorretos. Esta onda estabiliza a base antes das ondas arquiteturais — sem ela, toda evolução futura herda esses defeitos.

## What Changes

- **Carregar a integração órfã VFE Medieval**: adicionar `<li IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule">Mods/VanillaExpanded/VFE_Medieval</li>` ao `LoadFolders.xml`. A auditoria confirmou 11 defs + 13 texturas já entregues no repo e atualmente não lidos pelo jogo.
- **Corrigir a contaminação de retratos entre mundos**: o sidecar `<pawnId>.worldid` é gravado num diretório user-wide e o cache `worldIdCache` nunca é invalidado entre sessões/mundos; `thingIDNumber` reciclado entre saves faz um pawn do mundo B resolver o retrato `A_<id>.png` do mundo A. `GetStableWorldId`/`TryGetWorldId`, o cache e também `BulkMigrateLegacyPortraits`/`MigrateLegacyPortraitForPawn` passam a validar a identidade do mundo vivo antes de qualquer leitura ou escrita; sidecar divergente é tratado como ausente e revalidado, o cache é invalidado no load da main thread e paths legados continuam legíveis.
- **Reconciliar a correção do prompt negativo já entregue**: D4 foi implementada na v1.1.0 (`6933f44`); o trabalho restante é corrigir o mapa e o comentário de `Prompts_Window.DoGenerate`, sem reimplementar a correção. O mapa verificado dos 9 adapters é: campo negativo dedicado em StabilityAI/Pixazo/Generic; negativo embutido pelo adapter em Gemini/OpenRouter/NagaAc/Pollinations/OneMinAI/Mistral.
- **Auditar e corrigir referências de textura segundo o runtime**: a auditoria abrange os 9 campos customizados de `AvatarDef`, fallback de lifestage por campo nulo, variantes A–F apenas no contexto que as aplica, máscara `m` e fallback `ContentFinder`. A baseline ingênua encontrou 59 candidatos — 7 falsos positivos condicionais, 41 em OuterRim/OutlandGenetics e 11 AlphaGenes pendentes de classificação — substituindo a estimativa anterior de 19. Somente defeitos confirmados serão corrigidos, sem arte nova e sem reescrever fallback externo intencional.
- **Corrigir a documentação para os números reais** (docs apenas, sem spec): README e About.xml passam a refletir 9 providers (8 nomeados + Generic), 18 membros de `PawnPortraitCategory` e 45 `CreaturePromptDef`; são removidos o claim falso `packageId: meathax.avatarPersonas` e o texto obsoleto de “6 cloud API providers” — o packageId real é `sitariom.aiPortraitForge`. O CHANGELOG consolida a onda em `[Unreleased]`, não em `[1.1.0]`.

## Capabilities

### New Capabilities
- `portrait-storage`: Retratos estáticos são chaveados por mundo+pawn sem contaminação entre saves; a resolução e a migração validam a identidade do mundo vivo antes de qualquer leitura ou escrita.
- `mod-content-loading`: Conteúdo de integração declarado no repo carrega quando o mod alvo está ativo; toda referência de textura de um def carregável resolve segundo o runtime ou é classificada como fallback externo intencional.
- `prompt-building`: Prompts enviados aos provedores são bem-formados — instrução negativa nunca é embutida no positivo quando também é enviada como campo negativo separado.

### Modified Capabilities

(Nenhuma nesta onda — `ai-providers` já existe, mas sua extensão aos 9 providers é intenção nova, fora desta change.)

## Impact

- **Arquivos afetados**: `LoadFolders.xml` (+1 linha), `Source/AvatarManager.cs` (worldId/cache, migração e comentário de negativo), `Source/AvatarGameComponent.cs` (invalidação no load), `Mods/OuterRim/Diversity/Defs/OuterRim_Diversity.xml`, `Mods/OutlandGenetics/Defs/OutlandGenetics.xml`, potencialmente `Mods/AlphaGenes/Defs/AlphaGenes.xml` após classificação, `README.md`, `About/About.xml` e `CHANGELOG.md` (`[Unreleased]`). A auditoria será implementada em `scripts/audit_texture_refs.py` na task 4.1, conforme decisão de 2026-12-19; o script não foi criado nesta reconciliação de artefatos.
- **Compatibilidade**: sem breaking changes intencionais — paths legados continuam legíveis e a migração não pode gravar destino com identidade obsoleta; VFE Medieval passa a carregar onde antes era feature morta.
- **Riscos**: o fix toca o caminho de I/O mais sensível do mod; limpar o cache isoladamente não impede repopulação obsoleta pela background thread, portanto D1 é pré-requisito de D2. Texturas ausentes em `Assets/` podem ser fornecidas por outro mod via `ContentFinder` e só serão alteradas após classificação no contexto de consumo/modlist.
- **Build**: sem mudanças de dependências; `dotnet build Source/Avatar.csproj` é gate futuro de implementação e deverá terminar com 0 erros/0 avisos. Nenhum build foi executado nesta reconciliação de artefatos.
