# Changelog

All notable changes to AI Portrait Forge will be documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/).

## [Unreleased]

## [1.2.0] - 2026-12-14

### Added

- **9th provider: Mistral AI (La Plateforme)** — image generation through Mistral's built-in `image_generation` tool on `POST /v1/chat/completions` (the same API that powers Mistral Vibe's image generation)
  - Orchestrator model picker in Mod Options: `ministral-3b-latest` (default — cheapest model in the catalog verified to reliably call the tool), `ministral-8b-latest`, `mistral-small-latest`, `mistral-medium-latest`, `mistral-large-latest`, plus free-form custom model IDs
  - Default = lowest cost possible: the image cost is fixed per generation (tool backend: Black Forest Labs Flux), so the cheapest chat model minimizes total cost
  - System message forces the tool call (models never answer text-only); the negative prompt is embedded once via "AVOID:" (the tool takes a single prompt)
  - Test Connection validates the key against `GET /v1/models` without spending an image generation
  - Image extracted from the tool message's presigned URL; PNG/JPEG magic-byte guard keeps the pixel-art portrait intact on any unsupported format
  - Both server error shapes surfaced verbatim (`message` and gateway `detail`, e.g. "Invalid model: …"), with an actionable hint when a model fails to call the tool
  - All request shapes, response structure, models and error paths verified against the live API (2026-12-14); the classic `/v1/agents` flow returns 403 for La Plateforme orgs without the Agents API, hence chat completions
  - Xenotype prompts use the natural-language (`pollinationsPrompt`) entries for Mistral

## [1.1.0] - 2026-12-12

### Added

- **8th provider: 1min.ai** — credit-based unified AI API (`POST https://api.1min.ai/api/features`)
  - Model picker in Mod Options: `qwen-image-2.1-turbo` (default — cheapest verified at ~30,000 credits ≈ $0.02/image, generates 480×576 native portrait size), `black-forest-labs/flux-2-klein-4b` (~48k credits), `meta/muse-image` (~30k, returns WEBP — rejected by the PNG guard), plus free-form custom model IDs
  - Test Connection validates the key against `/openai/v1/models` without spending credits
  - Image format guard: only PNG/JPEG bytes are saved (Unity cannot load WEBP); failures keep the existing pixel-art portrait intact
  - Server-side error messages (UNSUPPORTED_MODEL, MISSING_REQUIRED_FIELDS, FEATURE_RUN_COOLDOWN) surfaced verbatim for actionable feedback
  - Xenotype prompts use the natural-language (`pollinationsPrompt`) entries for 1min.ai
  - All request shapes, supported models and credit costs verified against the live API (2026-12-12); the official docs list several models the API no longer supports

### Fixed

- **Duplicated negative prompt in the manual generation flow** (Prompts window): the negative text was embedded in the positive prompt AND passed as the dedicated negative field, double-instructing every provider (pre-existing bug affecting Naga.ac/Pollinations/1min.ai text-only adapters most visibly). The negative now travels only via the negative field; adapters that need it inline embed it exactly once. (Implements wave-0-stabilization design D4; provider scan evidence from adversarial review.)

## [1.0.3] - 2026-07-20

### Added

- **Background removal toggle** — new checkbox in Mod Settings to enable/disable automatic background removal after AI portrait generation
- **Individual background removal** — right-click a pawn → "Remove background from this portrait" runs the remover on just that pawn's existing portrait
- **Batch background removal** — Mod Settings → "Remove background from all existing portraits" processes every PNG in the portrait folder at once

### Changed

- `TextureUtil.RemoveBackground()` is now gated by `settings.removeBackground` in all 3 generation call sites (auto-generator, manual regenerate, prompt window)

## [1.0.2] - 2026-07-19

### Fixed

- Duplicate `AIGenPromptDef` definitions causing RimWorld to skip 24 prompts
  - `AIGenPrompts.xml` and `AIGenPrompts_Pollinations.xml` shared identical `<defName>` values
  - RimWorld's `DefDatabase.AddAllInMods()` skips ALL duplicates, losing both prompts silently
  - Merged `<pollinationsPrompt>` fields into base `AIGenPrompts.xml` for all 24 defs:
    10 xenotypes (Dirtmole, Genie, Hussar, Sanguophage, Neanderthal, Pigskin, 
    Impid, Waster, Yttakin, Highmate), 9 cosmetics, and 5 structural defs
  - Deleted `AIGenPrompts_Pollinations.xml` to eliminate the source of duplication

## [1.0.1] - 2026-07-19

### Fixed

- `previewImage` XML error (removed tag; no preview file exists)
- Updated Krafs.Rimworld.Ref from 1.6.4817-beta to 1.6.4871 (matches game version)

## [1.0.0] - 2026-07-19

### Added

- AI-powered portrait generation for any pawn — humans, animals, mechs, creatures
- 6 API providers at launch: Google Gemini, OpenAI, Stable Diffusion, 
  Together AI, OpenRouter, Pollinations.ai
- 40+ art styles with configurable positive/negative prompts
- 22 creature-specific prompt templates
- Automatic background removal with transparent PNG output
- API key manager with Test Connection buttons
- Pixel-art fallback avatars when AI generation fails
- Mod support for 50+ content packs
- Comprehensive settings UI for fine-tuning all aspects of generation

### Changed

- Fork rebranded from "Avatar — Personas" to "AI Portrait Forge"
- Full codebase audit, bug fixes, and cleanup
- All references updated to sitariom.aiPortraitForge package ID
