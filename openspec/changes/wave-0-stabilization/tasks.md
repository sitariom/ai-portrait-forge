# Tasks

## 1. Integração VFE Medieval (D3)

- [x] 1.1 Adicionar `<li IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule">Mods/VanillaExpanded/VFE_Medieval</li>` ao bloco `<v1.6>` do `LoadFolders.xml`; verificar que `grep -c IfModActive LoadFolders.xml` passa de 45 para 46 e que o XML continua bem-formado com `python -c "import xml.dom.minidom; xml.dom.minidom.parse('LoadFolders.xml')"` ou equivalente. Evidência atual: 11 defs em `Mods/VanillaExpanded/VFE_Medieval/` + 13 PNGs em `Assets/VanillaExpanded/VFE_Medieval/`.
- [x] 1.2 Rodar a auditoria pasta↔LoadFolders e verificar que nenhuma pasta de conteúdo de `Mods/` permanece sem entrada correspondente e que nenhuma entrada aponta para pasta inexistente.

## 2. Prompt negativo único no fluxo manual (D4; implementação presente, verificação pendente)

- [x] 2.1 Corrigir somente o comentário de `Prompts_Window.DoGenerate` com o mapa verificado dos 9 adapters: campo dedicado em StabilityAI/Pixazo/Generic; embedding pelo adapter em Gemini/OpenRouter/NagaAc/Pollinations/OneMinAI/Mistral; verificar por diff que não houve mudança comportamental e por leitura cruzada com `Source/ApiClient.cs` que o comentário corresponde a cada `Call*`.
- [x] 2.2 Implementação da remoção da duplicação já presente em `6933f44`; verificação pendente. Após autorização para executar build, confirmar que `Prompts_Window.DoGenerate` mantém `negativePrompt` separado sem embute adicional, que `dotnet build Source/Avatar.csproj` termina com 0 erros/0 avisos e que a combinação de `grep -RInE "AVOID:|IMPORTANT:" Source/` com revisão do diff confirma embeddings somente nos adapters previstos no design; somente então marcar como concluída.
- [x] 2.3 Implementação nos call sites do auto-gerador e do float menu já presente; verificação pendente. Confirmar por grep que `GeneratePortraitAsync`/`GeneratePortraitImmediate` repassam `negativePrompt` separado e validar por log ou inspetor de rede que os dois fluxos enviam o negativo uma única vez, sem embedding adicional do chamador; somente então marcar como concluída.

## 3. Isolamento de retratos por mundo (D1+D2)

- [x] 3.1 Implementar em `GetStableWorldId`/`TryGetWorldId` a validação do sidecar `.worldid` contra o mundo vivo antes de qualquer leitura ou escrita; sidecar divergente deve ser tratado como ausente e revalidado; verificar com build 0 erros/0 avisos e com o cenário de ID reciclado, sem leitura ou escrita no path do outro mundo.
- [x] 3.2 Depois de 3.1, implementar a invalidação de `worldIdCache` no load da main thread, sem novo lock; verificar com build e inspeção de código que a background thread apenas observa cache vazio ou repopula com identidade validada para o mundo atual — limpeza isolada não aceita como verificação suficiente.
- [x] 3.3 Preservar a leitura de `<worldId>_<thingID>.png` e dos paths legados, sem rename ou exclusão destrutiva; verificar por diff do esquema de nomenclatura e carregando um save antigo cujos retratos continuam visíveis sem regeneração.
- [x] 3.4 Auditar e corrigir `BulkMigrateLegacyPortraits`/`MigrateLegacyPortraitForPawn` para usar somente identidade validada antes de COPY/MOVE, adiando a migração quando origem ou destino estiver ambíguo; verificar em dois mundos com o mesmo `thingIDNumber`, por inspeção do disco, que nenhum destino recebe prefixo obsoleto e por hash antes/depois que o PNG de origem permanece inalterado.

## 4. Texturas resolvidas ou classificadas segundo o runtime (D5)

- [x] 4.1 Criar e executar `scripts/audit_texture_refs.py`, versionado no repo, extraindo os 9 campos customizados de `AvatarDef` e classificando cada referência como defeito confirmado, fallback externo intencional ou pendente de validação in-game; o script deve modelar fallback por campo nulo, variantes A–F somente no contexto que as aplica, máscara `m` e `ContentFinder`; verificar que toda referência recebe uma classificação, que a baseline de 59 candidatos é reconciliada e que nenhuma etapa depende de arquivos em `/tmp`.
- [x] 4.2 Corrigir somente os defeitos confirmados por 4.1, sem arte nova, incluindo os paths de `Mods/OuterRim/Diversity/Defs/OuterRim_Diversity.xml`, `Mods/OutlandGenetics/Defs/OutlandGenetics.xml` e o diretório com typo `DiversityFacePaintHead`; `Mods/AlphaGenes/Defs/AlphaGenes.xml` só será alterado após classificação in-game; verificar re-executando 4.1 até não restarem defeitos confirmados não resolvidos e registrando todo fallback externo intencional no commit/PR.
- [x] 4.3 Validar o XML de todos os defs alterados e revisar o diff dos 9 campos customizados antes/depois; verificar que nenhuma referência foi alterada fora dos defeitos confirmados e documentados em 4.2.

## 5. Documentação com números reais (D6)

- [x] 5.1 Atualizar `README.md` para 9 providers (8 nomeados + Generic), 18 membros de `PawnPortraitCategory` e 45 `CreaturePromptDef`, removendo `packageId: meathax.avatarPersonas`, “6 cloud API providers” e contagens ambíguas de templates; verificar por contagem no código/XML que os números publicados correspondem a 9/18/45 e manter os créditos de fork.
- [x] 5.2 Atualizar `About/About.xml` com as mesmas contagens de 5.1, preservando o packageId real `sitariom.aiPortraitForge`; verificar com parse XML e com a mesma contagem-gate de 5.1.
- [x] 5.3 Consolidar somente os itens efetivamente entregues das tasks 1–4 em `[Unreleased]` no `CHANGELOG.md`, sem criar outra entrada `[1.1.0]`; verificar por diff que o changelog não alega build ou regressão ainda não executados.

## 6. Verificação de integração final

- [x] 6.1 Após autorização explícita para escrita em `Source/obj` e `1.6/Assemblies`, executar `dotnet build Source/Avatar.csproj -v:q -clp:summary`; verificar 0 erros/0 avisos e que `1.6/Assemblies/Avatar.dll` foi gerado novamente.
- [x] 6.2 Re-executar as auditorias de 1.2 e 4.1 no estado final, incluindo `scripts/audit_texture_refs.py` a partir do repo sem dependência de `/tmp`; verificar zero órfãos, zero referências sem classificação, zero defeitos confirmados pendentes e diff final sem arquivos fora do escopo.
- [ ] 6.3 O autor executa e registra evidências da regressão in-game: save legado sem regeneração; dois mundos com mesmo `thingIDNumber` sem vazamento de exibição/escrita e com origem preservada; negativo único em payload dedicado e embutido; VFE Medieval renderizando; face paint child/newborn; e classificação das antenas AlphaGenes; somente marcar como concluída com as evidências anexadas ao registro da change/PR.

## Workflow follow-up

- Somente depois de 6.1–6.3 concluídas e com aprovação explícita: executar `/opsx-archive` para fundir as delta specs em `openspec/specs/` e re-indexar o QMD.
