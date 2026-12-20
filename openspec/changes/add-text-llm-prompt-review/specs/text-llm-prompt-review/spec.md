# Spec Delta

## Purpose

Permite que um LLM de texto configurável revise e reescreva o núcleo do positivo e o negativo para o provider e o modelo de imagem ativos, considerando componentes determinísticos sem alterar sua composição, negativo único ou disponibilidade.

## ADDED Requirements

### Requirement: Revisão opcional em todos os fluxos
Com a revisão ativada, toda geração nos fluxos manual, float menu e auto-geração SHALL passar pelo LLM de texto antes do provider de imagem. Com a revisão desativada, nenhuma chamada ao LLM de texto SHALL ocorrer e os prompts atuais SHALL ser preservados.

#### Scenario: Revisão desativada
- **GIVEN** a revisão está desativada
- **WHEN** o usuário ou a auto-geração solicita um retrato por qualquer fluxo
- **THEN** nenhuma requisição é enviada ao LLM de texto e o provider de imagem recebe os prompts atuais, sem alteração de comportamento

#### Scenario: Fluxos manuais com revisão ativada
- **GIVEN** a revisão está ativada e o LLM de texto está configurado
- **WHEN** o usuário gera um retrato pela janela de prompts ou pelo float menu
- **THEN** o LLM de texto revisa positivo e negativo antes de qualquer requisição ao provider de imagem

#### Scenario: Auto-geração com revisão ativada
- **GIVEN** a revisão está ativada e o LLM de texto está configurado
- **WHEN** a auto-geração processa um pawn
- **THEN** a revisão acontece para esse pawn antes da requisição de imagem, sujeito ao aviso de custo e latência exibido nas configurações

### Requirement: Contexto do provider e modelo ativos
A revisão SHALL usar o provider e o modelo de imagem selecionados na geração corrente, incluindo modo de negativo, restrições conhecidas e componentes determinísticos que serão anexados depois, e instrui o LLM de texto a preservar a intenção desses componentes sem repeti-los, sem reutilizar contexto de outra geração.

#### Scenario: Modelo alterado entre gerações
- **GIVEN** uma geração anterior usou o modelo A e o usuário selecionou o modelo B
- **WHEN** a próxima geração é revisada
- **THEN** o LLM de texto recebe o provider, o modelo B e as restrições negativas vigentes, não o contexto do modelo A

#### Scenario: Provider com campo negativo dedicado
- **GIVEN** o provider de imagem ativo possui campo negativo dedicado
- **WHEN** o contexto da revisão é montado
- **THEN** ele instrui o LLM de texto a manter positivo e negativo separados e a não fundir o negativo no positivo

#### Scenario: Provider com embedding de negativo
- **GIVEN** o provider de imagem ativo aplica embedding próprio ao negativo
- **WHEN** o contexto da revisão é montado
- **THEN** ele informa esse comportamento e solicita o negativo separado para que o adapter possa aplicá-lo uma única vez

#### Scenario: Componentes determinísticos pós-revisão
- **GIVEN** o adapter anexará estilo, sufixo ou wrapper após a revisão
- **WHEN** o contexto é montado e uma resposta válida retorna
- **THEN** o LLM é instruído a não repetir esses componentes, somente o núcleo positivo e o negativo são substituídos e cada componente é anexado uma única vez pelo adapter, sem nova duplicação mecânica; duplicações de estilo preexistentes não são alteradas pela revisão

### Requirement: Resposta estruturada e negativo único
O LLM de texto SHALL retornar JSON com os campos `positive` e `negative` não vazios. Somente respostas válidas SHALL substituir o núcleo do positivo e o negativo originais, e o payload final SHALL conter o negativo exatamente uma vez segundo o contrato do provider.

#### Scenario: Resposta válida com campo dedicado
- **GIVEN** uma resposta JSON válida com positivo e negativo e um provider com campo negativo dedicado
- **WHEN** o payload final é montado
- **THEN** os textos reescritos são usados e o negativo aparece somente no campo dedicado, sem cópia no positivo

#### Scenario: Resposta válida com embedding pelo provider
- **GIVEN** uma resposta JSON válida com positivo e negativo e um provider que aplica embedding próprio
- **WHEN** o payload final é montado
- **THEN** o adapter aplica o negativo reescrito uma única vez e nenhuma cópia do negativo original permanece no payload

### Requirement: Fallback sem bloqueio
Timeout, erro de transporte, resposta HTTP de erro, JSON inválido ou campos vazios SHALL resultar em aviso sem segredos e uso dos prompts originais, sem cancelar a geração de imagem.

#### Scenario: Timeout do LLM de texto
- **GIVEN** o LLM de texto excede o timeout configurado
- **WHEN** a revisão termina
- **THEN** um aviso sem credenciais é registrado e a geração continua com os prompts originais

#### Scenario: Resposta inválida ou vazia
- **GIVEN** o LLM de texto devolve JSON malformado, markdown em vez de JSON ou um dos campos vazios
- **WHEN** a resposta é avaliada
- **THEN** ela é rejeitada, um aviso sem segredos é registrado e os prompts originais seguem para o provider de imagem

#### Scenario: Erro HTTP do LLM de texto
- **GIVEN** o endpoint retorna HTTP 414 por URL excessiva ou outro erro HTTP
- **WHEN** a revisão termina
- **THEN** um aviso sem segredos é registrado e a geração continua com os prompts originais, sem retry

#### Scenario: Configuração incompleta com revisão ativada
- **GIVEN** a revisão está ativada, mas endpoint, modelo ou chave obrigatória está ausente
- **WHEN** uma geração é solicitada
- **THEN** nenhuma chamada inválida é feita ao LLM de texto, a UI orienta a configuração e a geração segue com os prompts originais
