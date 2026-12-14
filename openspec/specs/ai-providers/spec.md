# ai-providers Specification

## Purpose

Define como o mod expõe provedores de geração de retrato por IA: seleção nas configurações, chave de API por provedor, teste de conexão sem consumo, e — para o 1min.ai — seleção de modelo com padrão de menor custo verificado e imagem devolvida em formato carregável.

## Requirements

### Requirement: Provedor 1min.ai selecionável
O usuário SHALL poder selecionar "1min.ai" como provedor de geração de retratos nas configurações do mod, com chave de API própria persistida nos settings, seguindo o mesmo fluxo de geração sob demanda dos demais provedores.

#### Scenario: Geração com o provedor selecionado
- **GIVEN** o usuário configurou 1min.ai com chave de API válida e modelo selecionado
- **WHEN** um retrato é gerado (via clique direito ou auto-geração)
- **THEN** a requisição é enviada a `https://api.1min.ai/api/features` com a chave no header `API-KEY` e o retrato resultante é salvo no caminho do pawn, exibido como nos outros provedores

#### Scenario: Chave ausente
- **WHEN** o provedor 1min.ai está selecionado sem chave de API configurada
- **THEN** a geração falha com mensagem nomeando o provedor e orientando configurar a chave, sem requisição à API

### Requirement: Seleção de modelo do 1min.ai
O usuário SHALL poder escolher com qual modelo de imagem do 1min.ai gerar, via seleção rápida dos modelos verificados e/ou entrada livre de identificador; a escolha persiste nos settings.

#### Scenario: Modelos curados disponíveis
- **WHEN** a UI de settings mostra o provedor 1min.ai
- **THEN** oferece seleção rápida para pelo menos `qwen-image-2.1-turbo`, `black-forest-labs/flux-2-klein-4b` e `meta/muse-image`, mais um campo livre para ID de modelo custom

#### Scenario: Modelo custom inexistente
- **WHEN** o usuário insere um identificador de modelo que a API não suporta
- **THEN** a geração falha com a mensagem de erro retornada pelo servidor (ex.: UNSUPPORTED_MODEL), exibida de forma legível

### Requirement: Padrão de menor custo verificado
Com o provedor 1min.ai recém-selecionado e sem escolha prévia de modelo, o mod SHALL usar `qwen-image-2.1-turbo` a 480×576 — o modelo/tamanho mais barato verificado por medição ao vivo (~30.000 créditos por imagem).

#### Scenario: Primeiro uso sem configuração
- **WHEN** o usuário seleciona 1min.ai e gera sem tocar na seleção de modelo
- **THEN** a requisição usa `qwen-image-2.1-turbo` com `width=480`, `height=576`, e a imagem gerada tem proporção de retrato

### Requirement: Formato de imagem carregável
O adapter do 1min.ai SHALL aceitar apenas bytes de imagem que o jogo carrega (PNG ou JPEG) e SHALL rejeitar formatas não suportados (ex.: WEBP) com mensagem que nomeia o modelo problemático, sem corromper o retrato pixel-art existente.

#### Scenario: Modelo devolve WEBP
- **GIVEN** o modelo selecionado devolve WEBP (caso do `meta/muse-image`)
- **WHEN** a geração conclui o download
- **THEN** o mod falha com mensagem clara indicando que o modelo devolve um formato não suportado e sugere trocar de modelo, preservando o PNG pixel-art anterior no disco

### Requirement: Teste de conexão sem consumo de créditos
O botão Test Connection do provedor 1min.ai SHALL validar chave e conectividade sem disparar geração de imagem.

#### Scenario: Chave válida
- **WHEN** o usuário clica Test Connection com chave válida
- **THEN** o mod reporta sucesso após validar a chave contra um endpoint que não gera imagem (models list), sem débito de créditos

#### Scenario: Chave inválida
- **WHEN** a chave é inválida ou o serviço está inalcançável
- **THEN** o teste falha com mensagem distinguindo chave inválida de serviço inalcançável

### Requirement: Provedor Mistral selecionável
O usuário SHALL poder selecionar "Mistral AI" como provedor de geração de retratos nas configurações do mod, com chave de API própria persistida nos settings, seguindo o mesmo fluxo de geração sob demanda dos demais provedores.

#### Scenario: Geração com o provedor selecionado
- **GIVEN** o usuário configurou Mistral AI com chave de API válida e modelo selecionado
- **WHEN** um retrato é gerado (via clique direito ou auto-geração)
- **THEN** a requisição é enviada a `https://api.mistral.ai/v1/chat/completions` com `Authorization: Bearer`, a tool `image_generation` é acionada, e o retrato resultante (baixado da URL pré-assinada da resposta) é salvo no caminho do pawn, exibido como nos outros provedores

#### Scenario: Chave ausente
- **WHEN** o provedor Mistral AI está selecionado sem chave de API configurada
- **THEN** a geração falha com mensagem nomeando o provedor e orientando configurar a chave, sem requisição à API

### Requirement: Seleção de modelo do Mistral
O usuário SHALL poder escolher com qual modelo (LLM orquestrador da tool de imagem) gerar, via seleção rápida dos modelos verificados e/ou entrada livre de identificador; a escolha persiste nos settings.

#### Scenario: Modelos curados disponíveis
- **WHEN** a UI de settings mostra o provedor Mistral AI
- **THEN** oferece seleção rápida para pelo menos `ministral-3b-latest`, `ministral-8b-latest`, `mistral-small-latest`, `mistral-medium-latest` e `mistral-large-latest`, mais um campo livre para ID de modelo custom

#### Scenario: Modelo custom inexistente
- **WHEN** o usuário insere um identificador de modelo que a API não suporta
- **THEN** a geração falha com a mensagem de erro retornada pelo servidor, exibida de forma legível

#### Scenario: Modelo não chama a tool de imagem
- **GIVEN** o modelo selecionado responde em texto puro sem acionar a tool `image_generation`
- **WHEN** a resposta não contém mensagem `tool` com URL de imagem
- **THEN** a geração falha com mensagem nomeando o modelo e sugerindo trocar para um modelo verificado (ex.: `mistral-small-latest`), preservando o retrato pixel-art existente

### Requirement: Padrão de menor custo possível
Com o provedor Mistral AI recém-selecionado e sem escolha prévia de modelo, o mod SHALL usar `ministral-3b-latest` — o modelo de chat mais barato do catálogo verificado funcionando com a tool `image_generation`; o custo da imagem em si é fixo por geração (backend da tool), de modo que o orquestrador mais barato minimiza o custo total.

#### Scenario: Primeiro uso sem configuração
- **WHEN** o usuário seleciona Mistral AI e gera sem tocar na seleção de modelo
- **THEN** a requisição usa `ministral-3b-latest` como modelo da chamada, e a imagem gerada é devolvida pela tool com proporção de retrato

### Requirement: Formato de imagem carregável do Mistral
O adapter do Mistral SHALL aceitar apenas bytes de imagem que o jogo carrega (PNG ou JPEG) e SHALL rejeitar formatos não suportados com mensagem clara, sem corromper o retrato pixel-art existente.

#### Scenario: Download devolve JPEG
- **WHEN** a geração conclui o download da URL pré-assinada
- **THEN** os bytes JPEG são salvos no caminho do retrato do pawn e carregados como nos outros provedores

### Requirement: Teste de conexão sem consumo de créditos do Mistral
O botão Test Connection do provedor Mistral AI SHALL validar chave e conectividade sem disparar geração de imagem.

#### Scenario: Chave válida
- **WHEN** o usuário clica Test Connection com chave válida
- **THEN** o mod reporta sucesso após validar a chave contra `GET /v1/models` (endpoint gratuito), sem gerar imagem

#### Scenario: Chave inválida
- **WHEN** a chave é inválida ou o serviço está inalcançável
- **THEN** o teste falha com mensagem distinguindo chave inválida (401/403) de serviço inalcançável
