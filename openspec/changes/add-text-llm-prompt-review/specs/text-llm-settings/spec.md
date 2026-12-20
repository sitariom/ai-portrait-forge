# Spec Delta

## Purpose

Permite configurar a revisão por LLM de texto com ativação explícita, endpoint, modelo, credencial, timeout, aviso de privacidade e teste de conexão sem geração de imagem.

## ADDED Requirements

### Requirement: Configuração e persistência
As configurações do LLM de texto SHALL incluir ativação global, endpoint OpenAI-compatible, modelo, chave, timeout e reuso opcional de credencial, persistidos com padrão desativado e sem alterar a seleção do provider de imagem.

#### Scenario: Primeira carga sem configuração prévia
- **GIVEN** não existem configurações prévias da revisão
- **WHEN** os settings são carregados
- **THEN** a revisão fica desativada, o timeout usa 20 segundos, endpoint/modelo/chave ficam vazios e o provider de imagem selecionado permanece inalterado

#### Scenario: Salvar e recarregar configurações
- **GIVEN** o usuário configurou endpoint, modelo, chave, timeout e reuso de credencial
- **WHEN** os settings são salvos e recarregados
- **THEN** todos esses valores são restaurados e a seleção e os modelos dos providers de imagem permanecem inalterados

### Requirement: Privacidade e ativação explícita
A UI SHALL exibir, antes da ativação, um aviso de que positivo, negativo e dados do pawn serão enviados ao endpoint configurado, além do provider de imagem.

#### Scenario: Primeira abertura da seção
- **GIVEN** a revisão nunca foi ativada
- **WHEN** o usuário abre a seção do LLM de texto
- **THEN** o toggle aparece desativado e o aviso de privacidade e de possível custo e latência está visível

#### Scenario: Ativação pelo usuário
- **GIVEN** o aviso de privacidade está visível
- **WHEN** o usuário ativa o toggle global
- **THEN** a revisão passa a abranger os três fluxos e o aviso permanece visível para consulta

### Requirement: Credencial própria e reuso opcional
A chave SHALL ter campo próprio e nunca SHALL aparecer em logs ou mensagens de erro. O usuário SHALL poder reutilizar opcionalmente a chave do provider de imagem ativo quando compatível.

#### Scenario: Credencial separada
- **GIVEN** o endpoint de texto é diferente do provider de imagem
- **WHEN** o usuário salva uma chave própria
- **THEN** somente as requisições ao LLM de texto usam essa chave e a credencial do provider de imagem permanece inalterada

#### Scenario: Reuso opcional compatível
- **GIVEN** o provider de imagem ativo é compatível e o usuário escolhe reutilizar sua chave
- **WHEN** uma requisição ao LLM de texto é feita
- **THEN** a chave do provider ativo é usada sem ser copiada para logs e, ao desativar o reuso, a chave própria volta a ser usada

#### Scenario: Erro sem exposição de segredos
- **GIVEN** uma requisição falha com erro HTTP ou de transporte
- **WHEN** o erro é exibido ou registrado
- **THEN** nenhum header de autorização, chave de API ou valor de credencial aparece na mensagem

### Requirement: Timeout configurável e independente
O timeout da revisão SHALL ser configurável entre 5 e 120 segundos, com padrão de 20 segundos, e independente do timeout da geração de imagem.

#### Scenario: Timeout personalizado
- **GIVEN** o usuário configurou um timeout de 5 segundos para a revisão
- **WHEN** o LLM de texto excede esse prazo
- **THEN** a revisão usa o fallback para os prompts originais e o timeout da requisição de imagem permanece o configurado anteriormente

### Requirement: Validação de configuração incompleta
A ativação SHALL exigir endpoint, modelo e chave obrigatória. Campos ausentes SHALL ser destacados na UI, sem chamada ao LLM de texto e sem bloquear a geração com os prompts originais.

#### Scenario: Chave ausente
- **GIVEN** endpoint e modelo estão preenchidos, mas a chave obrigatória está vazia e não há reuso disponível
- **WHEN** o usuário tenta gerar com a revisão ativada
- **THEN** a UI indica o campo pendente, nenhuma requisição inválida é enviada ao LLM de texto e a imagem segue com os prompts originais

### Requirement: Teste de conexão sem geração de imagem
O teste de conexão SHALL validar endpoint, modelo e chave sem gerar imagem, usando no máximo uma chamada mínima de texto e informando o possível consumo de tokens.

#### Scenario: Configuração válida
- **GIVEN** endpoint, modelo e chave válidos
- **WHEN** o usuário aciona o teste de conexão
- **THEN** o mod informa sucesso após no máximo uma resposta mínima de texto e nenhuma requisição de geração de imagem é enviada

#### Scenario: Credencial inválida ou serviço inalcançável
- **GIVEN** uma credencial recusada ou um endpoint inalcançável
- **WHEN** o usuário aciona o teste de conexão
- **THEN** o resultado distingue credencial inválida de serviço inalcançável, sem expor a chave e sem gerar imagem
