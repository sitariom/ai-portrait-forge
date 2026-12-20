# Spec Delta

## Purpose

Garante que os prompts enviados aos provedores de IA sejam bem-formados: a instrução negativa aparece exatamente uma vez no payload, seja como campo negativo dedicado, seja embutida pelo adapter no positivo — nunca nos dois.

## ADDED Requirements

### Requirement: Instrução negativa única no payload
Quando um fluxo de geração envia prompt positivo e prompt negativo a um provedor, o texto negativo SHALL aparecer exatamente uma vez no payload da requisição. Um fluxo que já repassa o negativo como campo dedicado SHALL NOT embutir adicionalmente o mesmo texto no positivo; um adapter que embute o negativo SHALL NOT receber outra cópia duplicada do fluxo chamador.

#### Scenario: Geração manual pela janela de prompts
- **WHEN** o usuário edita positivo e negativo na janela de prompts e clica em gerar
- **THEN** o payload enviado ao provedor contém o texto negativo uma única vez — como campo negativo dedicado ou embutido pelo adapter, sem sobreposição das duas formas

#### Scenario: Provedor com campo negativo dedicado
- **GIVEN** o fluxo manual usando StabilityAI, Pixazo ou Generic
- **WHEN** o payload é montado
- **THEN** o negativo aparece uma única vez no campo dedicado do provedor (`text_prompts[1]`, `negativePrompt`/`negative_prompt` ou `{negative_prompt}`, conforme o adapter), sem cópia adicional embutida por `Prompts_Window.DoGenerate`

#### Scenario: Provedor com negativo embutido pelo adapter
- **GIVEN** o fluxo manual usando Gemini, OpenRouter, NagaAc, Pollinations, OneMinAI ou Mistral
- **WHEN** o adapter monta o payload segundo seu próprio contrato
- **THEN** o negativo aparece uma única vez na forma embutida definida pelo adapter, sem uma segunda cópia adicionada pelo fluxo chamador

#### Scenario: Geração automática permanece inalterada
- **WHEN** o auto-gerador dispara uma geração fora da janela de prompts
- **THEN** o payload é construído como antes desta correção, com `negativePrompt` repassado separado e sem nova duplicação

#### Scenario: Regeneração manual pelo float menu
- **WHEN** o usuário regenera um retrato pelo float menu
- **THEN** o fluxo repassa `negativePrompt` separado e o payload contém o negativo uma única vez, segundo o contrato do adapter, sem embedding adicional do chamador
