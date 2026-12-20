# Spec Delta

## Purpose

Garante que retratos estáticos sejam chaveados por mundo+pawn de forma isolada entre saves: cada mundo resolve seus próprios PNGs em leitura, escrita e migração, sem vazar retratos entre mundos diferentes e sem quebrar retratos legados existentes.

## ADDED Requirements

### Requirement: Resolução de path escopada pelo mundo vivo
A resolução do caminho de retrato de um pawn e os fluxos `BulkMigrateLegacyPortraits`/`MigrateLegacyPortraitForPawn` SHALL usar a identidade do mundo atualmente carregado, validando-a contra qualquer sidecar ou cache antes de reusar um PNG existente ou determinar um destino. Se a identidade em cache/sidecar divergir do mundo vivo, o sistema SHALL tratar a entrada como ausente e revalidar antes de qualquer leitura, escrita, cópia ou movimentação.

#### Scenario: Pawn com ID reciclado em outro mundo
- **WHEN** o jogador carrega o mundo B e um pawn cujo `thingIDNumber` coincide com um pawn do mundo A (ex.: 500 nos dois)
- **THEN** o sistema resolve o retrato sob a identidade do mundo B, sem exibir nem sobrescrever o `A_500.png` do mundo A

#### Scenario: Sidecar legado de mundo anterior
- **WHEN** um sidecar `<pawnId>.worldid` gravado por uma sessão do mundo A é encontrado durante uma sessão do mundo B
- **THEN** o sidecar é revalidado contra o mundo vivo e o path do retrato é recalculado, sem reuso do valor obsoleto

#### Scenario: Migração legada com identidade obsoleta
- **GIVEN** o mundo B carregado com sidecar ou cache do mundo A e um PNG legado `<thingID>.png` para um ID reciclado
- **WHEN** `BulkMigrateLegacyPortraits` ou `MigrateLegacyPortraitForPawn` é executado
- **THEN** nenhum COPY/MOVE usa a identidade obsoleta ou ainda não validada; a entrada é tratada como ausente, a identidade é revalidada contra o mundo B antes de qualquer destino e, na dúvida, a migração é adiada sem alterar o PNG de origem

### Requirement: Cache de identidade de mundo invalidado entre sessões
O cache em memória da identidade de mundo SHALL ser invalidado quando um jogo é carregado na main thread, e toda repopulação posterior SHALL validar a identidade contra o mundo vivo. A validação do sidecar (D1) é pré-requisito da invalidação (D2); limpar o cache isoladamente SHALL NOT ser considerado suficiente.

#### Scenario: Retorno a um mundo após jogar outro
- **GIVEN** o jogador jogou o mundo A e depois carregou o mundo B
- **WHEN** qualquer retrato é resolvido na sessão do mundo B
- **THEN** nenhuma entrada de cache criada na sessão do mundo A participa da resolução

#### Scenario: Repopulação pela background thread após o load
- **GIVEN** o cache invalidado no carregamento do mundo B
- **WHEN** a background thread resolve um retrato e repopula o cache
- **THEN** a nova entrada somente é aceita com identidade validada para o mundo B, nunca com o valor obsoleto do mundo A

### Requirement: Retratos legados continuam utilizáveis
A correção de escopo SHALL preservar a leitura de retratos gravados pelo esquema de nomenclatura anterior (`<worldId>_<thingID>.png`), de modo que saves e retratos existentes não se perdem na atualização.

#### Scenario: Save existente com retratos nomeados no esquema antigo
- **WHEN** um mundo salvo contém retratos estáticos nomeados no esquema legado e o mod atualizado é carregado
- **THEN** os retratos existentes continuam sendo exibidos sem regeneração ou renomeação destrutiva
