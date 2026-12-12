# Proposal

## Why

A análise profunda de v1.0.3 (7.260 LOC lidos + 1.149 defs + 1.436 texturas auditadas, build verificado) revelou que o mod é funcional e sólido, mas carrega cinco defeitos de baixo esforço e alto valor: uma integração inteira que nunca carrega, um bug que contamina retratos entre mundos salvos, documentação que omite um provedor gratuito (Pollinations) e promete compatibilidade inexistente, 19 texturas referenciadas que não existem, e um prompt negativo duplicado que degrada a qualidade de todas as gerações manuais. Esta onda estabiliza a base antes das ondas arquiteturais — sem ela, toda evolução futura herda esses defeitos.

## What Changes

- **Carregar a integração órfã VFE Medieval**: adicionar `<li IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule">Mods/VanillaExpanded/VFE_Medieval</li>` ao `LoadFolders.xml`. Hoje 11 defs + 13 texturas já entregues no repo nunca são lidas pelo jogo.
- **Corrigir a contaminação de retratos entre mundos**: o sidecar `<pawnId>.worldid` é gravado num diretório user-wide e o cache `worldIdCache` nunca é invalidado entre sessões/mundos; `thingIDNumber` reciclado entre saves faz um pawn do mundo B resolver o retrato `A_<id>.png` do mundo A. A resolução de mundo passa a validar o sidecar contra o mundo vivo e a invalidar o cache no carregamento de jogo.
- **Remover a duplicação do prompt negativo no fluxo manual**: `Prompts_Window.DoGenerate` embute `"\n\nAVOID: " + curNegative` no prompt positivo **e** repassa `curNegative` como negativo separado; provedores como Gemini/OpenRouter re-anexam `IMPORTANT: …` ao negativo, duplicando a instrução no payload enviado.
- **Garantir que texturas referenciadas existam**: 19 paths de face paint child/newborn em `Mods/OuterRim/Diversity` (Dathomirian/Mirialan/Pantoran) apontam para PNGs inexistentes — as referências serão corrigidas para paths existentes (seguindo o padrão Togruta) ou removidas dos defs.
- **Corrigir a documentação para os números reais** (docs apenas, sem spec): README e About.xml passam a declarar 7 provedores (incl. Pollinations), 18 categorias de criatura, 9 templates editáveis; o claim falso de descendência `packageId: meathax.avatarPersonas` (que implicaria compatibilidade de mod-list) é removido — o packageId real é `sitariom.aiPortraitForge`.

## Capabilities

### New Capabilities
- `portrait-storage`: Retratos estáticos são chaveados por mundo+pawn sem contaminação entre saves; a resolução de path valida a identidade do mundo vivo antes de reusar PNGs ou sidecars.
- `mod-content-loading`: Conteúdo de integração declarado no repo carrega quando o mod alvo está ativo; toda `texPath` referenciada por um def carregável resolve para um arquivo existente.
- `prompt-building`: Prompts enviados aos provedores são bem-formados — instrução negativa nunca é embutida no positivo quando também é enviada como campo negativo separado.

### Modified Capabilities

(nenhuma — inventário de specs vazio nesta onda inicial)

## Impact

- **Arquivos afetados**: `LoadFolders.xml` (+1 linha), `Source/AvatarManager.cs` (resolução de worldId/cache ~1110-1215), `Source/AvatarManager.cs` `Prompts_Window.DoGenerate` (~2274), `Mods/OuterRim/Diversity/Defs/OuterRim_Diversity.xml` (19 refs), `README.md`, `About/About.xml`, `CHANGELOG.md` (entrada 1.1.0).
- **Compatibilidade**: sem breaking changes — correção do worldid é transparente para saves existentes (paths legados continuam legíveis); VFE Medieval passa a carregar onde antes era feature morta.
- **Riscos**: o fix do sidecar toca o caminho de I/O mais sensível do mod; será coberto por verificação de migração (paths `<worldId>_<thingID>.png` legados não podem quebrar).
- **Build**: sem mudanças de dependências; `dotnet build Source/Avatar.csproj` deve permanecer 0 erros/0 avisos.
