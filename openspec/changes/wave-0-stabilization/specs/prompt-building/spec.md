# Spec Delta

## Purpose

Garante que os prompts enviados aos provedores de IA sejam bem-formados: a instrução negativa aparece exatamente uma vez no payload, seja como campo negativo dedicado, seja embutida no positivo — nunca nos dois.

## ADDED Requirements

### Requirement: Instrução negativa única no payload
Quando um fluxo de geração envia prompt positivo e prompt negativo a um provedor, o texto negativo SHALL aparecer exatamente uma vez no payload da requisição. Um fluxo que já repassa o negativo como campo dedicado SHALL NOT embutir adicionalmente o mesmo texto no positivo.

#### Scenario: Geração manual pela janela de prompts
- **WHEN** o usuário edita positivo e negativo na janela de prompts e clica em gerar
- **THEN** o payload enviado ao provedor contém o texto negativo uma única vez — como campo negativo dedicado (quando o provedor o suporta) ou embutido no positivo, sem sobreposição das duas formas

#### Scenario: Provedor com regra de reforço no negativo
- **WHEN** o fluxo manual usa um provedor que acrescenta reforço próprio ao campo negativo (ex.: prefixo "IMPORTANT:" antes do texto recebido)
- **THEN** o texto final do negativo não contém a instrução duplicada que hoje resulta do embutido `AVOID:` no positivo somado ao campo negativo repassado

#### Scenario: Geração automática permanece inalterada
- **WHEN** o auto-gerador dispara uma geração fora da janela de prompts
- **THEN** o payload é construído como antes desta correção — o comportamento do fluxo automático não muda
