# Spec Delta

## Purpose

Define como o mod expõe provedores de geração de retrato por IA: seleção nas configurações, chave de API por provedor, teste de conexão sem consumo, e — para o 1min.ai — seleção de modelo com padrão de menor custo verificado e imagem devolvida em formato carregável.

## ADDED Requirements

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
