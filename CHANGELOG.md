# Changelog

All notable changes to AI Portrait Forge will be documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/).

## [1.3.0] - 2026-12-20

### Added

- **Text LLM Prompt Review** (optional, disabled by default) — before image generation, a configurable OpenAI-compatible text LLM reviews and rewrites the positive prompt core and negative prompt, optimized for the active image provider and model
  - New pure helper `Source/TextLlmPromptReview.cs` — zero Verse/Unity dependencies, fully unit-tested (78 tests in `tests/TextLlmPromptReview.Tests`: 59 unit with fakes + 19 real-HTTP loopback with `HttpListener` on 127.0.0.1)
  - Provider capability descriptor for all 9 providers: negative mode (dedicated field vs embedding), deterministic components the adapter appends after review, transport restrictions (e.g. Pollinations GET/414 risk)
  - Strict JSON protocol: response must be a flat `{positive, negative}` object — markdown, missing/empty/duplicate fields, and responses >32,768 chars are rejected
  - Central interception in `ApiClient.GeneratePortraitAsync` — only the positive core and negative are replaced; prefixes, suffixes, wrappers and adapter composition are preserved
  - Fail-open fallback: timeout, HTTP error (401/403/414/429/5xx), invalid JSON, or incomplete config → original prompts used, generation continues, sanitized warning logged (no secrets, no prompt content)
  - Configurable timeout 5–120s (default 20s), single attempt, no retry
  - Settings: enable toggle, endpoint, model, API key, timeout, optional key reuse (Mistral/OpenRouter only), privacy/cost warning, connection test (single minimal call, no image generated)
  - Endpoint normalization: accepts base URL or full `/chat/completions` URL
  - Preset buttons for Mistral AI and OpenRouter endpoints
  - Implements OpenSpec change `add-text-llm-prompt-review` (design decisions D1–D7)
- **VFE Medieval integration now loads** (wave-0 task 1 / D3): added the missing `IfModActive="OskarPotocki.VanillaFactionsExpanded.MedievalModule"` entry to `LoadFolders.xml` — 11 defs + 13 textures already in the repo were previously unread by the game. Folder↔LoadFolders audit (`scripts/audit_loadfolders.py`): 46 entries, zero orphans, zero phantoms.
- **Runtime-aware texture reference audit** (wave-0 task 4 / D5): new versioned script `scripts/audit_texture_refs.py` (report in `scripts/audit_texture_refs_report.txt`) modeling the real runtime resolution — null-field lifestage fallback, A–F gene/hediff variants, `m` mask suffix, ContentFinder external fallback. Scans 1,286 non-null path references.

### Fixed

- **Cross-world portrait contamination** (wave-0 task 3 / D1+D2): `GetStableWorldId` now validates the `.worldid` sidecar and the in-memory cache against the LIVE world id before any read/write — a sidecar or cache entry written by another world (recycled `thingIDNumber` across saves) is treated as absent and revalidated, never returned. `AvatarGameComponent.LoadedGame`/`FinalizeInit` invalidate `worldIdCache` on the main thread (no new locks; D1 guarantees repopulation revalidates). Legacy migrations (`MigrateLegacyPortraitForPawn`, `BulkMigrateLegacyPortraits`) defer when the world identity is ambiguous, without touching source PNGs. Legacy path formats remain readable.
- **Dathomirian face-paint newborn references** (wave-0 task 4.2): removed 8 `maleNewbornPath`/`femaleNewbornPath` fields pointing into the nonexistent typo'd directory `OuterRim/DiversityFacePaintHead/` — no newborn art exists; the fields are now null so the runtime inherits from the parent (newborn→child→adult fallback). Zero confirmed defects remain in the audit; 33 external-fallback candidates intentionally left for in-game classification.
- **Negative-prompt map comment** (wave-0 task 2 / D4): corrected the adapter map comment in `Prompts_Window.DoGenerate` — dedicated negative field: StabilityAI/Pixazo/Generic; adapter embedding: Gemini/OpenRouter (`IMPORTANT:`), NagaAc/Pollinations/OneMinAI/Mistral (`AVOID:`). No behavioral change; all 3 generation call sites verified passing the negative separately.
- **Documentation numbers** (wave-0 task 5 / D6): README/About now state the measured counts — 9 providers (8 named + Generic), 18 `PawnPortraitCategory` members, 45 `CreaturePromptDef`; removed the false `packageId: meathax.avatarPersonas` claim (real: `sitariom.aiPortraitForge`) and the obsolete "6 cloud API providers" text.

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
