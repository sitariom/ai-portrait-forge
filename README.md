# 🎨 AI Portrait Forge — RimWorld Mod

> **AI-generated portraits for ANY pawn. No local GPU required.**

Generate stunning AI portraits for your colonists, animals, mechanoids, and creatures using cloud APIs. Choose from **40 art styles**, **9 providers**, and customizable prompt templates, and watch your pawns come to life.

---

## ✨ Features

### 🖼️ AI Portrait Generation
- **Right-click any pawn** → "Generate Portrait" → AI creates a unique portrait
- **On-demand only** — no automatic API calls, no wasted credits
- **Automatic background removal** — every portrait gets a transparent background
- **Prompt editor** — tweak positive AND negative prompts before generating

### ☁️ 9 Cloud API Providers
| Provider | Tier | Best For |
|----------|------|----------|
| **Mistral AI** | La Plateforme (image tool, ~$0.02/image) | Cheapest verified default (Ministral 3B orchestrator, Flux backend), model picker |
| **1min.ai** | Credit-based (~$0.02/image) | Cheapest verified default (Qwen Image 2.1 Turbo), model picker |
| **Google Gemini** | Free tier | Recommended default |
| **Naga.ac** | Free tier | Flux/SDXL/DALL-E |
| **Pixazo** | Free tier | SDXL |
| **StabilityAI** | Paid | Professional img2img |
| **OpenRouter** | Paid | Multi-model access |
| **Pollinations.ai** | Free tier | Natural-language prompts, no key needed |
| **Generic / Custom** | Configurable | Any REST API |

**Mistral AI notes**: image generation runs through Mistral's built-in `image_generation` tool on `/v1/chat/completions` (the same API that powers Mistral Vibe) — the selected chat model orchestrates the call and the image comes from the tool's Flux (Black Forest Labs) backend. Pick the orchestrator in Mod Options: `ministral-3b-latest` (default — cheapest model in the catalog that reliably calls the tool), `ministral-8b-latest`, `mistral-small-latest`, `mistral-medium-latest`, `mistral-large-latest`, or any custom model ID. The image cost is fixed per generation, so the cheapest orchestrator minimizes total cost. Test Connection validates your key against the free models endpoint. Get an API key at [console.mistral.ai](https://console.mistral.ai/api-keys/).

**1min.ai notes**: pick your model in Mod Options — `qwen-image-2.1-turbo` (default, cheapest verified at ~30k credits/image), `black-forest-labs/flux-2-klein-4b` (~48k credits) or any custom model ID. Test Connection validates your key without spending credits. Get an API key at [1min.ai](https://app.1min.ai/) (Profile → API).

### 🤖 Text LLM Prompt Review (Optional)

Before sending prompts to the image provider, an optional **text LLM** can review and rewrite the positive core and negative prompt — optimized for the **active image provider and model**. Configure any OpenAI-compatible `/chat/completions` endpoint (Mistral, OpenRouter, or your own).

- **Disabled by default** — enable in Mod Options → "Text LLM Prompt Review"
- **Provider-aware** — the LLM receives context about the active image provider's negative-prompt mode (dedicated field vs embedding), deterministic components the adapter appends later, and transport restrictions
- **Fail-open** — on timeout, HTTP error, or invalid response, the original prompts are used and generation continues uninterrupted
- **Privacy notice** — when enabled, prompt data is sent to a second service before image generation
- **Key reuse** — optionally reuse the active image provider's key (Mistral/OpenRouter only)
- **Connection test** — validates endpoint/model/key with a single minimal call (no image generated)

**Presets**: Mistral AI (`https://api.mistral.ai/v1`) and OpenRouter (`https://openrouter.ai/api/v1`) quick-fill buttons in settings.

### 🎨 40 Art Styles

**Classic**: Realistic, Noir, Steampunk, Cyberpunk, Pop Art, Claymation, Ukiyo-e, Pixel Art

**Anime**: Studio Ghibli, Modern Anime, Tensura (Slime), Akira Toriyama (DBZ), Eiichiro Oda (One Piece), Naruto

**Cartoon**: Pixar 3D, Cartoon Network 2D, Avatar/Korra, Courage, Adventure Time, Steven Universe, Simpsons/Futurama, Rick & Morty, Star Wars, Invincible

**Fantasy**: D&D RPG, Frank Frazetta, Alan Lee (Tolkien), Gerald Brom, Larry Elmore, Pathfinder RPG, Yoshitaka Amano, Final Fantasy, Mutsumi Inomata (Tales), Ricardo Manga

**Comic**: Western Comic Book, Erica Awano, Turma da Mônica, Moebius

### 🐾 All Pawn Types Supported
- **Humans** — 17 dynamic placeholders (age, body type, mood, personality, traits, health, implants...)
- **Animals** — mammals, birds, reptiles
- **Insects** — megaspiders, insectoids
- **Dragons** — from any mod
- **Aquatic** — fish, krakens, sea creatures
- **Plants / Dryads** — treants, fungoids
- **Mechanoids** — scythers, centipedes, modded mechs
- **Supernatural Entities** — undead, demons, celestials, elementals, aberrations, mutants, constructs, slimes, anomaly entities
- **Other / Unknown** — fallback for any modded creature

### 🎯 Customizable Prompt Templates
9 editable positive + negative template pairs in Mod Options (humanoid + 8 creature-category slots covering the 18 `PawnPortraitCategory` members), plus 45 `CreaturePromptDef` entries for specific races.

### 🎮 Pixel-Art Base Avatars
- Vanilla-style pixel art for human pawns (50+ layered sprites)
- Color-coded fallback avatars for creatures (always clickable)
- Compatible with **50+ mods** (Vanilla Expanded, Star Wars, Alpha Genes, etc.)

---

## ⚙️ Setup

1. Subscribe to **Harmony** (required dependency)
2. Get a free API key from [Google AI Studio](https://aistudio.google.com/apikey) (or Naga.ac / Pixazo)
3. Open **Mod Options → AI Portrait Forge**
4. Select your API provider → paste your key
5. Choose an art style
6. In-game: **right-click any pawn → Generate Portrait**

---

## 📸 Screenshots

| Pixel-art avatar | AI generated portrait |
|:---:|:---:|
| Base avatar shown immediately on click | Right-click → Generate → AI creates portrait |

---

## 🙏 Credits & Thanks

**AI Portrait Forge** is a fork of two original projects:

| Original | Author | Steam Workshop |
|----------|--------|---------------|
| [Avatar - Personas](https://steamcommunity.com/sharedfiles/filedetails/?id=3111373293) | **Meathax** | Original pixel-art avatar system, mod compatibility, and rendering engine |
| [Avatar](https://steamcommunity.com/sharedfiles/filedetails/?id=3726781409) | **bolphen** | Original codebase foundation and Steam Workshop distribution |

**This fork is a direct descendant of Avatar - Personas**, preserving compatibility with existing saves and mod lists. The real packageId is `sitariom.aiPortraitForge` (see `About/About.xml`).

**Also thanks to:**
- [Harmony](https://github.com/pardeike/HarmonyRimWorld) by **Brrainz** — patching library
- [RimWorld](https://rimworldgame.com) by **Ludeon Studios** — the game that makes all this possible

**What changed from the original:**
- ❌ Removed local ComfyUI/SDXL pipeline (~14GB downloads, GPU required)
- ✅ Added 9 cloud API providers (no GPU, no downloads)
- ✅ 40 art styles (up from 7)
- ✅ 18 creature categories (PawnPortraitCategory) with 45 CreaturePromptDef entries and per-category templates
- ✅ 9 customizable positive + negative prompt templates
- ✅ Full prompt editor (positive + negative, both editable)
- ✅ Automatic background removal (transparent PNG output)
- ✅ API provider selector + key management in UI
- ✅ 100% on-demand generation (no auto API calls)
- ✅ Expanded mod compatibility

---

## 📦 Build

```bash
dotnet restore Source/Avatar.csproj
dotnet build Source/Avatar.csproj -v:q -clp:summary
```

Output: `1.6/Assemblies/Avatar.dll`

---

**License**: Same as original project.
