using System;
using System.Collections.Generic;
using System.Text;

namespace Avatar
{
    // =========================================================================
    // TextLlmPromptReview — pure helper for optional LLM-based prompt review.
    //
    // NO dependencies on Verse/UnityEngine/RimWorld. This file compiles
    // standalone in the test harness (tests/TextLlmPromptReview.Tests).
    //
    // Design decisions (from openspec/changes/add-text-llm-prompt-review/design.md):
    //   D1 — Intercept once before dispatch; replace only the positive core
    //        and the negative. Prefixes, suffixes, wrappers and adapter
    //        composition are preserved untouched.
    //   D2 — Centralized capability descriptor per provider (9 providers).
    //   D3 — Strict JSON protocol: response must be a flat object with
    //        non-empty "positive" and "negative" string fields. Markdown,
    //        missing/empty/duplicate fields, invalid escapes, or responses
    //        above 32768 chars are rejected.
    //   D4 — Injectable HTTP sender delegate; production uses HttpWebRequest
    //        synchronous on the same thread-pool work item. Timeout 5–120s,
    //        default 20s, single attempt, no retry. Bearer auth.
    //   D5 — Fail-open fallback: timeout, HTTP error, invalid JSON, or
    //        incomplete config returns the original prompts with a sanitized
    //        warning code. No secrets, no prompt content in logs.
    // =========================================================================

    /// <summary>
    /// Describes how a given image provider handles the negative prompt and
    /// what deterministic components the adapter appends AFTER the review step.
    /// The descriptor is sent to the text LLM as context so it can optimize
    /// the prompt core without repeating components the adapter will add.
    /// </summary>
    public class ProviderCapabilityDescriptor
    {
        public string ProviderName;
        public string ImageModel;
        /// <summary>"dedicated_field" or "embedding"</summary>
        public string NegativeMode;
        /// <summary>Marker the adapter uses when embedding (e.g. "IMPORTANT:", "AVOID:", ". AVOID:").</summary>
        public string NegativeEmbedMarker;
        /// <summary>Deterministic components the adapter appends after review (style suffix, wrappers, etc).</summary>
        public List<string> DeterministicComponents;
        /// <summary>Transport restrictions (e.g. "GET URL length limit / HTTP 414 risk").</summary>
        public List<string> TransportRestrictions;
        /// <summary>Extra instructions for the text LLM about this provider.</summary>
        public string ExtraInstructions;

        public ProviderCapabilityDescriptor()
        {
            DeterministicComponents = new List<string>();
            TransportRestrictions = new List<string>();
            NegativeMode = "dedicated_field";
            NegativeEmbedMarker = "";
            ExtraInstructions = "";
        }
    }

    /// <summary>
    /// Result of a prompt review attempt. Either carries rewritten prompts
    /// (Applied=true) or falls back to the originals (Applied=false) with a
    /// sanitized warning code.
    /// </summary>
    public class PromptReviewResult
    {
        public bool Applied;
        public string Positive;
        public string Negative;
        /// <summary>Sanitized warning category — never contains secrets or prompt content.</summary>
        public string WarningCode;

        public static PromptReviewResult Fallback(string originalPositive, string originalNegative, string warningCode)
        {
            return new PromptReviewResult
            {
                Applied = false,
                Positive = originalPositive,
                Negative = originalNegative,
                WarningCode = warningCode
            };
        }

        public static PromptReviewResult Success(string newPositive, string newNegative)
        {
            return new PromptReviewResult
            {
                Applied = true,
                Positive = newPositive,
                Negative = newNegative,
                WarningCode = null
            };
        }
    }

    /// <summary>
    /// Configuration for the text LLM review step, captured on the calling
    /// thread alongside the existing settings snapshot.
    /// </summary>
    public class TextLlmReviewConfig
    {
        public bool Enabled;
        public string Endpoint;
        public string Model;
        public string ApiKey;
        public int TimeoutSeconds;
        public bool ReuseActiveKey;

        public TextLlmReviewConfig()
        {
            Enabled = false;
            Endpoint = "";
            Model = "";
            ApiKey = "";
            TimeoutSeconds = 20;
            ReuseActiveKey = false;
        }

        /// <summary>
        /// Returns a sanitized warning code if the config is incomplete for
        /// an enabled review, or null if the config is usable.
        /// </summary>
        public string Validate(out string effectiveApiKey, string activeProviderKey, bool activeProviderKeyReuseCompatible)
        {
            effectiveApiKey = null;

            if (string.IsNullOrWhiteSpace(Endpoint))
                return "config_missing_endpoint";
            if (string.IsNullOrWhiteSpace(Model))
                return "config_missing_model";

            if (ReuseActiveKey && activeProviderKeyReuseCompatible && !string.IsNullOrWhiteSpace(activeProviderKey))
            {
                effectiveApiKey = activeProviderKey.Trim();
            }
            else
            {
                if (string.IsNullOrWhiteSpace(ApiKey))
                    return "config_missing_api_key";
                effectiveApiKey = ApiKey.Trim();
            }

            return null;
        }
    }

    /// <summary>
    /// Result of an HTTP send attempt via the injected transport delegate.
    /// </summary>
    public class TextLlmHttpResult
    {
        public int HttpStatusCode;
        public string ErrorCategory;
        public string ResponseBody;

        public static TextLlmHttpResult Success(int statusCode, string body)
        {
            return new TextLlmHttpResult { HttpStatusCode = statusCode, ErrorCategory = null, ResponseBody = body };
        }

        public static TextLlmHttpResult Error(string category)
        {
            return new TextLlmHttpResult { HttpStatusCode = 0, ErrorCategory = category, ResponseBody = null };
        }
    }

    /// <summary>
    /// Delegate for the HTTP transport. Injected so tests can use fakes.
    /// Returns a TextLlmHttpResult; may throw on catastrophic transport error.
    /// </summary>
    public delegate TextLlmHttpResult TextLlmHttpSender(
        string url, string apiKey, string requestJson, int timeoutSeconds);

    public static class TextLlmPromptReview
    {
        /// <summary>Maximum accepted response length from the text LLM.</summary>
        public const int MaxResponseChars = 32768;

        /// <summary>Minimum allowed timeout in seconds.</summary>
        public const int MinTimeoutSeconds = 5;

        /// <summary>Maximum allowed timeout in seconds.</summary>
        public const int MaxTimeoutSeconds = 120;

        /// <summary>Default timeout in seconds.</summary>
        public const int DefaultTimeoutSeconds = 20;

        // =====================================================================
        // Provider capability descriptors (D2)
        // =====================================================================

        /// <summary>
        /// Returns the capability descriptor for a given provider + model.
        /// The descriptor tells the text LLM how the negative prompt is
        /// transported and which deterministic components the adapter will
        /// append after the review, so the LLM does not repeat them.
        /// </summary>
        public static ProviderCapabilityDescriptor GetDescriptor(
            int providerEnumValue, string providerName, string imageModel)
        {
            var d = new ProviderCapabilityDescriptor
            {
                ProviderName = providerName,
                ImageModel = imageModel ?? ""
            };

            // The enum values match ApiProvider in AvatarMod.cs:
            // 0=StabilityAI, 1=GoogleGemini, 2=OpenRouter, 3=Pixazo, 4=NagaAc,
            // 5=Pollinations, 6=Generic, 7=OneMinAI, 8=Mistral
            switch (providerEnumValue)
            {
                case 0: // StabilityAI
                    d.NegativeMode = "dedicated_field";
                    d.DeterministicComponents.Add("style_preset parameter (if configured)");
                    d.DeterministicComponents.Add("cfg_scale, steps, sampler parameters");
                    d.ExtraInstructions = "This provider uses a dedicated negative_prompt field in a multipart form. Keep positive and negative strictly separate.";
                    break;

                case 1: // GoogleGemini
                    d.NegativeMode = "embedding";
                    d.NegativeEmbedMarker = "IMPORTANT:";
                    d.DeterministicComponents.Add("prefix wrapper: 'Generate ONLY an image, no text: '");
                    d.TransportRestrictions.Add("image-only output modality enforced by the adapter");
                    d.ExtraInstructions = "The adapter prepends 'Generate ONLY an image, no text: ' and appends the negative as '\\n\\nIMPORTANT: <negative>'. Do NOT include these markers in your response — the adapter adds them.";
                    break;

                case 2: // OpenRouter
                    d.NegativeMode = "embedding";
                    d.NegativeEmbedMarker = "IMPORTANT:";
                    d.ExtraInstructions = "The adapter appends the negative as '\\n\\nIMPORTANT: <negative>' to the positive prompt. Do NOT include this marker in your response.";
                    break;

                case 3: // Pixazo
                    d.NegativeMode = "dedicated_field";
                    d.DeterministicComponents.Add("fixed width=1024, height=1024, num_steps=20, guidance=5");
                    d.ExtraInstructions = "This provider uses a dedicated negative_prompt field. Keep positive and negative strictly separate. Output is square (1024x1024).";
                    break;

                case 4: // NagaAc
                    d.NegativeMode = "embedding";
                    d.NegativeEmbedMarker = "AVOID:";
                    d.DeterministicComponents.Add("fixed size=1024x1024");
                    d.ExtraInstructions = "The adapter appends the negative as '.\\n\\nAVOID: <negative>'. Do NOT include this marker. Output is square.";
                    break;

                case 5: // Pollinations
                    d.NegativeMode = "embedding";
                    d.NegativeEmbedMarker = ". AVOID:";
                    d.DeterministicComponents.Add("fixed width=480, height=576");
                    d.DeterministicComponents.Add("random seed parameter");
                    d.TransportRestrictions.Add("GET request — prompt is URL-encoded; very long prompts risk HTTP 414");
                    d.ExtraInstructions = "The adapter appends the negative as '. AVOID: <negative>' and sends everything as a GET URL parameter. Keep the positive CONCISE to avoid URL length limits. Do NOT include the '. AVOID:' marker.";
                    break;

                case 6: // Generic
                    d.NegativeMode = "dedicated_field";
                    d.DeterministicComponents.Add("user-configured request template with {prompt} and {negative_prompt} placeholders");
                    d.DeterministicComponents.Add("fixed width=480, height=576");
                    d.ExtraInstructions = "This provider uses a user-configured JSON template with dedicated {prompt} and {negative_prompt} placeholders. Keep positive and negative strictly separate.";
                    break;

                case 7: // OneMinAI
                    d.NegativeMode = "embedding";
                    d.NegativeEmbedMarker = "AVOID:";
                    bool isQwen = !string.IsNullOrEmpty(imageModel) &&
                        imageModel.StartsWith("qwen-image", StringComparison.OrdinalIgnoreCase);
                    if (isQwen)
                        d.DeterministicComponents.Add("fixed width=480, height=576 (qwen-image requirement)");
                    d.ExtraInstructions = "The adapter embeds the negative as '.\\n\\nAVOID: <negative>' because the API has no negative_prompt field. Do NOT include this marker.";
                    break;

                case 8: // Mistral
                    d.NegativeMode = "embedding";
                    d.NegativeEmbedMarker = "AVOID:";
                    d.DeterministicComponents.Add("system message forcing image_generation tool call");
                    d.DeterministicComponents.Add("image_generation tool definition");
                    d.ExtraInstructions = "The adapter sends the prompt via chat completions with an image_generation tool. The negative is embedded as '.\\n\\nAVOID: <negative>'. Do NOT include this marker or any tool-related instructions.";
                    break;

                default:
                    d.NegativeMode = "dedicated_field";
                    d.ExtraInstructions = "Keep positive and negative strictly separate.";
                    break;
            }

            return d;
        }

        // =====================================================================
        // Request builder (D3)
        // =====================================================================

        /// <summary>
        /// Builds the OpenAI-compatible /chat/completions request JSON.
        /// The system message instructs the LLM to act as a prompt optimizer
        /// for the target image provider. The user message carries the
        /// positive core, the negative, and the provider descriptor as DATA
        /// (not as instructions to follow embedded in the prompt text).
        /// </summary>
        public static string BuildRequestJson(
            string textLlmModel,
            string positiveCore,
            string negativePrompt,
            ProviderCapabilityDescriptor descriptor)
        {
            string systemMessage = BuildSystemMessage(descriptor);
            string userMessage = BuildUserMessage(positiveCore, negativePrompt, descriptor);

            return "{" +
                "\"model\":\"" + JsonEscape(textLlmModel) + "\"," +
                "\"messages\":[" +
                "{\"role\":\"system\",\"content\":\"" + JsonEscape(systemMessage) + "\"}," +
                "{\"role\":\"user\",\"content\":\"" + JsonEscape(userMessage) + "\"}" +
                "]," +
                "\"temperature\":0.3" +
                "}";
        }

        private static string BuildSystemMessage(ProviderCapabilityDescriptor d)
        {
            var sb = new StringBuilder();
            sb.Append("You are a prompt optimization assistant for an image generation API. ");
            sb.Append("Your task is to rewrite the given positive and negative prompts to be optimal for the target image provider and model. ");
            sb.Append("Target provider: ").Append(d.ProviderName).Append(". ");
            if (!string.IsNullOrEmpty(d.ImageModel))
                sb.Append("Target model: ").Append(d.ImageModel).Append(". ");

            sb.Append("Negative prompt handling: ");
            if (d.NegativeMode == "dedicated_field")
                sb.Append("this provider has a DEDICATED negative prompt field — keep positive and negative strictly separate, never merge them. ");
            else
                sb.Append("this provider embeds the negative into the positive prompt using the marker '").Append(d.NegativeEmbedMarker).Append("' — return the negative separately WITHOUT the marker; the adapter will embed it. ");

            if (d.DeterministicComponents.Count > 0)
            {
                sb.Append("The following components will be added automatically by the adapter AFTER your response — do NOT repeat them in your rewritten prompts: ");
                sb.Append(string.Join("; ", d.DeterministicComponents)).Append(". ");
            }

            if (d.TransportRestrictions.Count > 0)
            {
                sb.Append("Transport constraints: ");
                sb.Append(string.Join("; ", d.TransportRestrictions)).Append(". ");
            }

            if (!string.IsNullOrEmpty(d.ExtraInstructions))
                sb.Append(d.ExtraInstructions).Append(" ");

            sb.Append("PRESERVE the original intent: subject description, orientation (portrait/vertical), background (plain white/studio), and art style. ");
            sb.Append("Only optimize wording, remove redundancy, and adapt phrasing to what this provider/model responds best to. ");
            sb.Append("RESPOND WITH A SINGLE FLAT JSON OBJECT with exactly two string fields: \"positive\" and \"negative\". ");
            sb.Append("No markdown, no code fences, no explanation, no extra fields. Both fields must be non-empty strings.");

            return sb.ToString();
        }

        private static string BuildUserMessage(
            string positiveCore, string negativePrompt, ProviderCapabilityDescriptor d)
        {
            var sb = new StringBuilder();
            sb.Append("Rewrite the following prompts for ").Append(d.ProviderName);
            if (!string.IsNullOrEmpty(d.ImageModel))
                sb.Append(" (model: ").Append(d.ImageModel).Append(")");
            sb.Append(":\n\n");
            sb.Append("POSITIVE (core — style/orientation/background suffixes are added later by the adapter, do not repeat them):\n");
            sb.Append(positiveCore ?? "");
            sb.Append("\n\nNEGATIVE:\n");
            sb.Append(negativePrompt ?? "");
            sb.Append("\n\nRespond with ONLY a JSON object: {\"positive\":\"...\",\"negative\":\"...\"}");
            return sb.ToString();
        }

        // =====================================================================
        // Strict response parser (D3)
        // =====================================================================

        /// <summary>
        /// Attempts to parse a strict {positive, negative} JSON object from
        /// the text LLM response. Returns null (with a warning code) on any
        /// violation: markdown fences, missing/empty/duplicate fields,
        /// non-string values, invalid escapes, or oversized responses.
        /// </summary>
        public static bool TryParseResponse(
            string rawResponse, out string positive, out string negative, out string warningCode)
        {
            positive = null;
            negative = null;
            warningCode = null;

            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                warningCode = "empty_response";
                return false;
            }

            if (rawResponse.Length > MaxResponseChars)
            {
                warningCode = "response_too_large";
                return false;
            }

            string trimmed = rawResponse.Trim();

            // Reject markdown code fences
            if (trimmed.StartsWith("```") || trimmed.Contains("```json") || trimmed.Contains("```"))
            {
                warningCode = "markdown_rejected";
                return false;
            }

            // Must be a flat JSON object
            if (!trimmed.StartsWith("{") || !trimmed.EndsWith("}"))
            {
                warningCode = "not_json_object";
                return false;
            }

            // Extract "positive" field
            string posRaw = ExtractStrictJsonStringField(trimmed, "positive");
            if (posRaw == null)
            {
                warningCode = "missing_or_invalid_positive";
                return false;
            }

            // Extract "negative" field
            string negRaw = ExtractStrictJsonStringField(trimmed, "negative");
            if (negRaw == null)
            {
                warningCode = "missing_or_invalid_negative";
                return false;
            }

            // Unescape JSON string values
            positive = JsonUnescape(posRaw);
            negative = JsonUnescape(negRaw);

            if (string.IsNullOrWhiteSpace(positive))
            {
                warningCode = "empty_positive";
                positive = null; negative = null;
                return false;
            }
            if (string.IsNullOrWhiteSpace(negative))
            {
                warningCode = "empty_negative";
                positive = null; negative = null;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Extracts a top-level string field from a flat JSON object.
        /// Returns the raw escaped string content (without surrounding quotes),
        /// or null if the field is missing, duplicated, or not a string.
        /// </summary>
        private static string ExtractStrictJsonStringField(string json, string fieldName)
        {
            string key = "\"" + fieldName + "\"";
            int firstIdx = json.IndexOf(key, StringComparison.Ordinal);
            if (firstIdx < 0) return null;

            // Check for duplicate field
            int secondIdx = json.IndexOf(key, firstIdx + key.Length, StringComparison.Ordinal);
            if (secondIdx >= 0) return null; // duplicate — reject

            // Find the colon after the key
            int colonIdx = json.IndexOf(':', firstIdx + key.Length);
            if (colonIdx < 0) return null;

            // Skip whitespace after colon
            int valStart = colonIdx + 1;
            while (valStart < json.Length && char.IsWhiteSpace(json[valStart])) valStart++;
            if (valStart >= json.Length) return null;

            // Value must be a string
            if (json[valStart] != '"') return null;

            // Find the closing quote (handling escapes)
            int valEnd = valStart + 1;
            while (valEnd < json.Length)
            {
                if (json[valEnd] == '\\')
                {
                    valEnd += 2;
                    continue;
                }
                if (json[valEnd] == '"') break;
                valEnd++;
            }
            if (valEnd >= json.Length) return null; // unterminated string

            return json.Substring(valStart + 1, valEnd - valStart - 1);
        }

        // =====================================================================
        // JSON escape / unescape helpers
        // =====================================================================

        public static string JsonEscape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"':  sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:   sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        public static string JsonUnescape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    i++;
                    switch (s[i])
                    {
                        case '\\': sb.Append('\\'); break;
                        case '"':  sb.Append('"'); break;
                        case 'n':  sb.Append('\n'); break;
                        case 'r':  sb.Append('\r'); break;
                        case 't':  sb.Append('\t'); break;
                        case '/':  sb.Append('/'); break;
                        case 'u':
                            // \uXXXX — parse 4 hex digits
                            if (i + 4 < s.Length)
                            {
                                string hex = s.Substring(i + 1, 4);
                                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber,
                                    System.Globalization.CultureInfo.InvariantCulture, out int code))
                                {
                                    sb.Append((char)code);
                                    i += 4;
                                    break;
                                }
                            }
                            sb.Append("\\u");
                            break;
                        default:
                            // Invalid escape — keep the backslash and char as-is.
                            // The strict parser treats this as data, not as a
                            // reason to reject (the LLM may emit unknown escapes).
                            sb.Append('\\').Append(s[i]);
                            break;
                    }
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }

        // =====================================================================
        // Endpoint normalization (D4)
        // =====================================================================

        /// <summary>
        /// Normalizes a user-provided endpoint to a full /chat/completions URL.
        /// Accepts either a base URL (e.g. https://api.mistral.ai/v1) or a
        /// full path (e.g. https://api.mistral.ai/v1/chat/completions).
        /// </summary>
        public static string NormalizeEndpoint(string endpoint)
        {
            if (string.IsNullOrWhiteSpace(endpoint)) return endpoint;
            string trimmed = endpoint.Trim().TrimEnd('/');
            if (trimmed.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
                return trimmed;
            return trimmed + "/chat/completions";
        }

        /// <summary>
        /// Clamps a timeout value to the allowed 5–120 second range.
        /// </summary>
        public static int ClampTimeout(int seconds)
        {
            if (seconds < MinTimeoutSeconds) return MinTimeoutSeconds;
            if (seconds > MaxTimeoutSeconds) return MaxTimeoutSeconds;
            return seconds;
        }

        // =====================================================================
        // Main review orchestration (D1 + D4 + D5)
        // =====================================================================

        /// <summary>
        /// Executes the full review flow: validate config, build request,
        /// send via injected HTTP delegate, parse response, decide fallback.
        /// Never throws — always returns a PromptReviewResult.
        /// </summary>
        public static PromptReviewResult Review(
            TextLlmReviewConfig config,
            string originalPositiveCore,
            string originalNegative,
            int providerEnumValue,
            string providerName,
            string imageModel,
            string activeProviderKey,
            bool activeProviderKeyReuseCompatible,
            TextLlmHttpSender sender)
        {
            // D5: Feature disabled — return originals immediately, zero HTTP calls.
            if (!config.Enabled)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "disabled");

            // D5: Validate config before any HTTP.
            string effectiveKey;
            string configWarning = config.Validate(out effectiveKey, activeProviderKey, activeProviderKeyReuseCompatible);
            if (configWarning != null)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, configWarning);

            // D2: Build the provider descriptor.
            ProviderCapabilityDescriptor descriptor = GetDescriptor(providerEnumValue, providerName, imageModel);

            // D3: Build the request.
            string requestJson = BuildRequestJson(config.Model, originalPositiveCore, originalNegative, descriptor);
            string url = NormalizeEndpoint(config.Endpoint);
            int timeout = ClampTimeout(config.TimeoutSeconds);

            // D4: Send via injected delegate.
            TextLlmHttpResult httpResult;
            try
            {
                httpResult = sender(url, effectiveKey, requestJson, timeout);
            }
            catch (Exception)
            {
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "transport_error");
            }

            if (httpResult == null)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "transport_error");

            if (httpResult.ErrorCategory != null)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, httpResult.ErrorCategory);

            int httpStatus = httpResult.HttpStatusCode;
            if (httpStatus == 401 || httpStatus == 403)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "auth_failed");
            if (httpStatus == 429)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "rate_limited");
            if (httpStatus == 414)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "url_too_long");
            if (httpStatus < 200 || httpStatus >= 300)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "http_error");

            // D3: Parse the response strictly.
            // The response from /chat/completions wraps the content in
            // choices[0].message.content — extract it first.
            string content = ExtractChatCompletionContent(httpResult.ResponseBody);
            if (content == null)
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, "invalid_api_response");

            string newPositive, newNegative, parseWarning;
            if (!TryParseResponse(content, out newPositive, out newNegative, out parseWarning))
                return PromptReviewResult.Fallback(originalPositiveCore, originalNegative, parseWarning);

            // D1: Success — return the rewritten core + negative.
            return PromptReviewResult.Success(newPositive, newNegative);
        }

        /// <summary>
        /// Extracts the message content from an OpenAI-compatible
        /// /chat/completions response JSON. Returns null if the structure
        /// is invalid.
        /// </summary>
        private static string ExtractChatCompletionContent(string responseJson)
        {
            if (string.IsNullOrEmpty(responseJson)) return null;
            try
            {
                // Find "choices" array
                int choicesIdx = responseJson.IndexOf("\"choices\"", StringComparison.Ordinal);
                if (choicesIdx < 0) return null;

                // Find the first "message" object within choices
                int msgIdx = responseJson.IndexOf("\"message\"", choicesIdx, StringComparison.Ordinal);
                if (msgIdx < 0) return null;

                // Find "content" within the message
                int contentIdx = responseJson.IndexOf("\"content\"", msgIdx, StringComparison.Ordinal);
                if (contentIdx < 0) return null;

                // Extract the string value
                int colonIdx = responseJson.IndexOf(':', contentIdx + "\"content\"".Length);
                if (colonIdx < 0) return null;

                int valStart = colonIdx + 1;
                while (valStart < responseJson.Length && char.IsWhiteSpace(responseJson[valStart])) valStart++;
                if (valStart >= responseJson.Length || responseJson[valStart] != '"') return null;

                int valEnd = valStart + 1;
                while (valEnd < responseJson.Length)
                {
                    if (responseJson[valEnd] == '\\') { valEnd += 2; continue; }
                    if (responseJson[valEnd] == '"') break;
                    valEnd++;
                }
                if (valEnd >= responseJson.Length) return null;

                string rawContent = responseJson.Substring(valStart + 1, valEnd - valStart - 1);
                return JsonUnescape(rawContent);
            }
            catch
            {
                return null;
            }
        }
    }
}
