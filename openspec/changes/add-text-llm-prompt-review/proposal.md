# Proposal

## Why

Os prompts atuais vêm de templates fixos ou de edição manual e não são adaptados automaticamente às particularidades de cada API e modelo de imagem, o que pode reduzir a qualidade e exigir tentativa e erro do usuário. Uma revisão opcional por LLM de texto, consciente do provider e do modelo de imagem ativos, permite otimizar positivo e negativo antes da geração sem reescrever os adapters existentes.

## What Changes

- Adicionar uma etapa opcional de revisão por LLM de texto antes de toda geração de imagem nos três fluxos atuais: janela manual de prompts, float menu e auto-geração, controlada por um único toggle global.
- Configurar o LLM de texto por um endpoint OpenAI-compatible `/chat/completions`, modelo, chave de API e timeout, com padrão de 20 segundos; a feature nasce desativada e exibirá um aviso explícito de privacidade sobre o envio dos dados do pawn a um segundo serviço.
- Enviar ao LLM de texto o núcleo do positivo — que já contém estilo, orientação e fundo —, o negativo e um descritor com provider, modelo e componentes determinísticos que serão anexados depois; exigir uma resposta JSON estrita com `positive` e `negative`.
- Substituir somente o núcleo do positivo e o negativo após resposta válida, preservando prefixos, sufixos, wrappers e a composição atual dos adapters; o descritor instrui o LLM a considerar esses componentes sem repeti-los.
- Preservar a invariante de negativo único e os contratos dos nove adapters: campo dedicado continua campo dedicado, e o embedding pelo adapter continua sendo aplicado somente uma vez.
- Em timeout, erro HTTP, JSON inválido ou resposta vazia, registrar um aviso sem segredos e seguir com os prompts originais (fail-open), sem bloquear a geração.
- Adicionar configurações próprias para ativar a revisão, endpoint, modelo, chave, timeout e reuso opcional da chave do provider de imagem ativo quando compatível, além de um teste de conexão que não gere imagem.
- Não há **BREAKING changes**: com a revisão desativada, o comportamento atual permanece inalterado e os saves existentes recebem os novos campos com valores padrão seguros.

## Capabilities

### New Capabilities
- `text-llm-prompt-review`: revisão e reescrita do núcleo positivo e do negativo por LLM de texto consciente do provider e do modelo de imagem ativos, incluindo contexto determinístico, fallback e preservação do negativo único.
- `text-llm-settings`: configuração, persistência, privacidade, ativação global, reuso opcional de credencial e teste de conexão do LLM de texto.

### Modified Capabilities

(Nenhuma — `ai-providers` e a spec `prompt-building` da wave-0 preservam seus requirements; a nova etapa opcional os antecede e não muda seus contratos.)

## Impact

- **Código:** `Source/ApiClient.cs` (ponto central anterior ao dispatch), `Source/AvatarMod.cs` (settings, UI e descritor de capacidades), helpers puros novos para montar/revisar/parsear a troca com o LLM de texto e um harness de testes sem dependências de Verse/Unity.
- **Settings:** novos campos Scribe com default desativado; nenhuma mudança no enum `ApiProvider`, que permanece append-only.
- **Sistemas externos:** um endpoint OpenAI-compatible configurado pelo usuário receberá positivo, negativo e metadados do provider/modelo de imagem; nenhuma chamada externa será feita durante planejamento ou testes automatizados.
- **Dependências:** preferência por reutilizar `HttpWebRequest` e os helpers JSON atuais, sem novo pacote NuGet no MVP.
- **Ordem e isolamento:** a wave-0 deve ser concluída primeiro; esta change não altera seus seis artefatos modificados e será implementada somente depois de aprovação própria e da estabilização da baseline.
