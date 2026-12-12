# Spec Delta

## Purpose

Garante que o conteúdo de integração entregue no repo seja realmente carregado pelo jogo quando o mod alvo está ativo, e que nenhum def carregável referencie textura inexistente.

## ADDED Requirements

### Requirement: Integração entregue é declarada no carregamento
Toda pasta de integração de mod entregue no repo SHALL ter uma entrada condicional correspondente no `LoadFolders.xml`, de modo que seu conteúdo (Defs, texturas) carregue quando o mod alvo estiver ativo.

#### Scenario: VFE Medieval ativo
- **WHEN** o jogo inicia com o mod OskarPotocki.VanillaFactionsExpanded.MedievalModule ativo
- **THEN** os 11 defs e 13 texturas da integração VFE Medieval são carregados e os pawns com o equipamento dela recebem as camadas de avatar correspondentes

#### Scenario: VFE Medieval inativo
- **WHEN** o jogo inicia sem o mod alvo ativo
- **THEN** o conteúdo da integração não é carregado e nenhum erro de def ausente é emitido

### Requirement: Toda textura referenciada por def carregável existe
Cada `texPath` referenciado por um def que pode ser carregado SHALL resolver para um arquivo existente em `Assets/` (ou intencionalmente para fallback vanilla), sem apontar para arquivos ausentes.

#### Scenario: Face paint de criança de raça do Outer Rim
- **WHEN** um pawn criança de uma raça do Outer Rim Galactic Diversity (Dathomirian, Mirialan ou Pantoran) usa face paint
- **THEN** o def referencia apenas variantes de textura que existem em disco, e a camada de face paint é renderizada ou omitida de forma limpa — sem busca por arquivo inexistente

### Requirement: Variação de lifestage declarada ou herdada
Um def que declare variantes por gênero e lifestage (ex.: `_FemaleChild`, `_Newborn`) SHALL declarar todas as combinações que referencia, ou herdar de um parent que as declare com arquivos existentes.

#### Scenario: Def declara child sem textura child
- **WHEN** um def referencia uma variante `Child` para a qual nenhum PNG existe
- **THEN** a auditoria de conteúdo (tarefa de verificação) falha, sinalizando o def e a variante exatos para correção
