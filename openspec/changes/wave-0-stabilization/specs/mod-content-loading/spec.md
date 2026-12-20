# Spec Delta

## Purpose

Garante que o conteúdo de integração entregue no repo seja realmente carregado pelo jogo quando o mod alvo está ativo, e que toda referência de textura de um def carregável resolva segundo o runtime ou seja explicitamente classificada como fallback externo intencional.

## ADDED Requirements

### Requirement: Integração entregue é declarada no carregamento
Toda pasta de integração de mod entregue no repo SHALL ter uma entrada condicional correspondente no `LoadFolders.xml`, de modo que seu conteúdo (Defs, texturas) carregue quando o mod alvo estiver ativo.

#### Scenario: VFE Medieval ativo
- **WHEN** o jogo inicia com o mod OskarPotocki.VanillaFactionsExpanded.MedievalModule ativo
- **THEN** os 11 defs e 13 texturas da integração VFE Medieval são carregados e os pawns com o equipamento dela recebem as camadas de avatar correspondentes

#### Scenario: VFE Medieval inativo
- **WHEN** o jogo inicia sem o mod alvo ativo
- **THEN** o conteúdo da integração não é carregado e nenhum erro de def ausente é emitido

### Requirement: Toda referência de textura é resolvida ou classificada
Cada referência declarada nos 9 campos customizados de `AvatarDef` por um def que pode ser carregado SHALL resolver segundo o runtime — incluindo fallback de lifestage por campo nulo, variantes A–F quando aplicadas pelo contexto de consumo, máscara `m` e `ContentFinder` — ou ser explicitamente classificada como fallback externo intencional. Uma ausência em `Assets/` isoladamente SHALL NOT ser tratada como prova de defeito.

#### Scenario: Face paint de criança de raça do Outer Rim
- **GIVEN** um def carregável de Dathomirian, Mirialan ou Pantoran do Outer Rim Galactic Diversity
- **WHEN** um pawn child/newborn usa face paint
- **THEN** o def referencia apenas variantes que resolvem segundo o runtime, e a camada é renderizada ou omitida de forma limpa — sem busca por arquivo inexistente não classificada

#### Scenario: Path malformado ou com typo
- **GIVEN** a auditoria de conteúdo runtime-aware
- **WHEN** ela encontra um path malformado, como o diretório `OuterRim/DiversityFacePaintHead/`
- **THEN** a auditoria falha identificando o def, o campo e o path exatos, e indica a variante existente que deve ser usada na correção

#### Scenario: Fallback externo via ContentFinder
- **GIVEN** um path ausente no `Assets/` do próprio mod
- **WHEN** o `ContentFinder` resolve a textura de outro mod ativo e o contexto de consumo confirma que esse fallback é intencional
- **THEN** a auditoria registra o fallback externo e não exige arquivo no `Assets/` próprio nem reescrita

#### Scenario: Variante A–F dependente do contexto de consumo
- **GIVEN** referências consumidas por layers planas e por `HandleRenderNode`/gene com `texPaths`
- **WHEN** a auditoria avalia a necessidade do sufixo A–F
- **THEN** o sufixo é exigido somente onde o runtime o aplica, sem marcar layers planas como defeito por ausência de sufixo nem usar o sufixo para mascarar um path plano inválido

### Requirement: Variação de lifestage declarada ou herdada
Um def que declare variantes por gênero e lifestage (ex.: `_FemaleChild`, `_Newborn`) SHALL declarar todas as combinações que referencia, ou herdar de um parent que as declare. A herança por lifestage SHALL ocorrer somente quando o campo correspondente for nulo; um campo preenchido com path inválido SHALL ser tratado como possível defeito, não como herança automática.

#### Scenario: Campo child preenchido sem textura resolvível
- **GIVEN** um def com campo `Child` preenchido
- **WHEN** o path não resolve segundo o runtime nem possui fallback externo intencional classificado
- **THEN** a auditoria falha, sinalizando o def, o campo e a variante exatos para correção

#### Scenario: Campo newborn nulo com parent válido
- **GIVEN** um def com campo `Newborn` nulo e fallback child/adult válido
- **WHEN** o runtime resolve a variante por herança de campo nulo
- **THEN** a auditoria aceita a herança e não a classifica como textura ausente
