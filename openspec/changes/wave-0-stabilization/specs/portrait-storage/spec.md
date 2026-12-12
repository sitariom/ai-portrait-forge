# Spec Delta

## Purpose

Garante que retratos estáticos sejam chaveados por mundo+pawn de forma isolada entre saves: cada mundo resolve seus próprios PNGs, sem vazar retratos entre mundos diferentes, e sem quebrar retratos legados existentes.

## ADDED Requirements

### Requirement: Resolução de path escopada pelo mundo vivo
A resolução do caminho de retrato de um pawn SHALL usar a identidade do mundo atualmente carregado, validando-a contra qualquer sidecar ou cache antes de reusar um PNG existente. Se a identidade em cache/sidecar divergir do mundo vivo, o sistema SHALL tratar a entrada como ausente e revalidar antes de qualquer leitura ou escrita.

#### Scenario: Pawn com ID reciclado em outro mundo
- **WHEN** o jogador carrega o mundo B e um pawn cujo `thingIDNumber` coincide com um pawn do mundo A (ex.: 500 nos dois)
- **THEN** o sistema resolve o retrato sob a identidade do mundo B, sem exibir nem sobrescrever o `A_500.png` do mundo A

#### Scenario: Sidecar legado de mundo anterior
- **WHEN** um sidecar `<pawnId>.worldid` gravado por uma sessão do mundo A é encontrado durante uma sessão do mundo B
- **THEN** o sidecar é revalidado contra o mundo vivo e o path do retrato é recalculado, sem reuso do valor obsoleto

### Requirement: Cache de identidade de mundo invalidado entre sessões
O cache em memória da identidade de mundo SHALL ser invalidado quando um jogo é carregado, de modo que entradas da sessão anterior não influenciem a resolução de paths da nova sessão.

#### Scenario: Retorno a um mundo após jogar outro
- **GIVEN** o jogador jogou o mundo A e depois carregou o mundo B
- **WHEN** qualquer retrato é resolvido na sessão do mundo B
- **THEN** nenhuma entrada de cache criada na sessão do mundo A participa da resolução

### Requirement: Retratos legados continuam utilizáveis
A correção de escopo SHALL preservar a leitura de retratos gravados pelo esquema de nomenclatura anterior (`<worldId>_<thingID>.png`), de modo que saves e retratos existentes não se perdem na atualização.

#### Scenario: Save existente com retratos nomeados no esquema antigo
- **WHEN** um mundo salvo contém retratos estáticos nomeados no esquema legado e o mod atualizado é carregado
- **THEN** os retratos existentes continuam sendo exibidos sem regeneração ou renomeação destrutiva
