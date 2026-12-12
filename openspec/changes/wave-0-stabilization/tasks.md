# Tasks

## 1. Integração VFE Medieval (D3)

- [ ] 1.1 Adicionar `<li IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule">Mods/VanillaExpanded/VFE_Medieval</li>` ao bloco `<v1.6>` do `LoadFolders.xml` e verificar: `grep -c IfModActive LoadFolders.xml` passa a contar 46 entradas condicionais e o XML continua bem-formado (`python -c "import xml.dom.minidom; xml.dom.minidom.parse('LoadFolders.xml')"` ou equivalente)
- [ ] 1.2 Rodar auditoria pasta↔LoadFolders: listar pastas de `Mods/` sem entrada correspondente (grep inverso) e confirmar que o resultado fica vazio — nenhum outro órfão além do corrigido

## 2. Prompt negativo único no fluxo manual (D4)

- [ ] 2.1 Varredura dos 7 métodos `Call*` em `Source/ApiClient.cs` mapeando quais provedores suportam campo negativo dedicado no payload; registrar o mapa em comentário no `Prompts_Window.DoGenerate` e confirmar que nenhum provedor do fluxo manual depende do embutido `AVOID:` (se depender, mover o concat para dentro daquele adapter apenas)
- [ ] 2.2 Remover o `"\n\nAVOID: " + curNegative` do prompt positivo em `Prompts_Window.DoGenerate` (`Source/AvatarManager.cs` ~2274), mantendo o repasse de `negativePrompt`, e verificar: `dotnet build Source/Avatar.csproj` com 0 erros/0 avisos + `grep -n "AVOID:" Source/` mostra o concat apenas onde o design decidiu mantê-lo
- [ ] 2.3 Confirmar que os outros fluxos (auto-gerador, regeneração manual do float menu) não embutem negativo duplicado: grep das chamadas a `GeneratePortraitAsync`/`GeneratePortraitImmediate` com `negativePrompt` — payload do fluxo automático inalterado

## 3. Isolamento de retratos por mundo (D1+D2)

- [ ] 3.1 Implementar validação do sidecar `.worldid` contra o mundo vivo em `GetStableWorldId`/`TryGetWorldId` (`Source/AvatarManager.cs` ~1116-1215): sidecar divergente = tratar como ausente e regravar; verificar com build 0 erros/0 avisos e leitura do código confirmando nenhuma escrita em path de outro mundo no cenário pawn-id reciclado
- [ ] 3.2 Implementar invalidação do `worldIdCache` no load de jogo (main thread; limpeza via ConcurrentDictionary sem novo lock), e verificar: build 0 erros/0 avisos + código mostra que a background thread só observa cache vazio→revalida ou valor válido
- [ ] 3.3 Verificação de compatibilidade legada: revisar que o caminho de leitura de `<worldId>_<thingID>.png` existentes não foi renomeado nem apagado — grep do esquema de nomenclatura e do bloco de migração legada (`AvatarManager.cs` naming/migration ~1170-1330) inalterado em comportamento; documentar o raciocínio em comentário de código onde a validação ocorre

## 4. Texturas referenciadas existem (D5)

- [ ] 4.1 Criar auditoria ad-hoc de referências: extrair todos os `texPath` dos defs carregáveis (raiz + Mods ativos) e cruzar com arquivos em `Assets/` (incl. sufixos `m`, variantes A–F, índices, gênero/lifestage compostos); salvar a lista de refs sem arquivo — as 19 de Outer Rim/Diversity devem aparecer
- [ ] 4.2 Corrigir as 19 referências de face paint child/newborn em `Mods/OuterRim/Diversity/Defs/OuterRim_Diversity.xml` (herdar do parent ou apontar para variante adulta existente, por def, registro no comentário do commit) e verificar: re-rodar a auditoria de 4.1 → resultado vazio para os defs carregáveis
- [ ] 4.3 Re-verificar XML bem-formado dos defs alterados e que nenhum outro def passou a referenciar path inexistente (diff do grep de texPath antes/depois)

## 5. Documentação com números reais (D6)

- [ ] 5.1 Atualizar `README.md`: tabela de provedores com os 7 (incl. Pollinations.ai com tier/nicho), corrigir "22 creature categories" → 18 categorias, "9 prompt templates" → 9 templates editáveis (positivo e negativo), remover o claim de `packageId: meathax.avatarPersonas` mantendo os créditos do fork; verificar contando os membros do enum `ApiProvider`/`PawnPortraitCategory` (`grep -c` no Source) e conferindo com o texto novo
- [ ] 5.2 Atualizar `About/About.xml`: descrição com 7 provedores e 18 categorias (mesma contagem-gate do 5.1), XML válido
- [ ] 5.3 Adicionar entrada `[1.1.0]` ao `CHANGELOG.md` (Keep a Changelog) consolidando: VFE Medieval carregado, fix worldid, negativo único, refs de textura, docs — verificar: changelog cobre todos os itens das tasks 1–4

## 6. Verificação de integração final

- [ ] 6.1 Build completo `dotnet build Source/Avatar.csproj -v:q -clp:summary` → 0 erros/0 avisos; `1.6/Assemblies/Avatar.dll` regerado
- [ ] 6.2 Re-rodar as auditorias de 1.2 e 4.1 de ponta a ponta no estado final → ambas vazias; dif final revisado (nenhum arquivo fora do escopo tocado)

## Workflow follow-up

- Regressão in-game (executada pelo autor): carregar save antigo com retratos legados (visíveis sem regeneração), gerar retrato em dois mundos com pawns de mesmo thingIDNumber (sem vazamento), gerar retrato manual com negativo custom (payload com negativo único — inspetor de rede ou log), ativar VFE Medieval (gear renderiza).
- Após aprovação da regressão: `/opsx-archive` para fundir as delta specs em `openspec/specs/` e re-indexar.
