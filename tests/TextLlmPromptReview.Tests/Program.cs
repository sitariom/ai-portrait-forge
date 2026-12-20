using System;
using System.Collections.Generic;
using Avatar;
using Review = Avatar.TextLlmPromptReview;

namespace TextLlmPromptReview.Tests
{
    // =====================================================================
    // Console test harness — no NuGet, no Verse/Unity.
    // Arrange–Act–Assert pattern. Exit code 0 = all pass, 1 = any failure.
    // =====================================================================
    public static class Program
    {
        private static int _passed = 0;
        private static int _failed = 0;
        private static readonly List<string> _failures = new List<string>();

        public static int Main()
        {
            Console.WriteLine("=== TextLlmPromptReview Tests ===");
            Console.WriteLine();

            // --- Descriptor tests (D2) ---
            Test("Descriptor_StabilityAI_DedicatedField", Descriptor_StabilityAI_DedicatedField);
            Test("Descriptor_Gemini_Embedding_Important", Descriptor_Gemini_Embedding_Important);
            Test("Descriptor_OpenRouter_Embedding_Important", Descriptor_OpenRouter_Embedding_Important);
            Test("Descriptor_Pixazo_DedicatedField", Descriptor_Pixazo_DedicatedField);
            Test("Descriptor_NagaAc_Embedding_Avoid", Descriptor_NagaAc_Embedding_Avoid);
            Test("Descriptor_Pollinations_Embedding_Concise", Descriptor_Pollinations_Embedding_Concise);
            Test("Descriptor_Generic_DedicatedField", Descriptor_Generic_DedicatedField);
            Test("Descriptor_OneMinAI_Embedding_Avoid", Descriptor_OneMinAI_Embedding_Avoid);
            Test("Descriptor_OneMinAI_Qwen_HasDimensions", Descriptor_OneMinAI_Qwen_HasDimensions);
            Test("Descriptor_Mistral_Embedding_Avoid", Descriptor_Mistral_Embedding_Avoid);
            Test("Descriptor_ModelChange_UsesNewModel", Descriptor_ModelChange_UsesNewModel);

            // --- Request builder tests (D3) ---
            Test("Builder_ContainsModel", Builder_ContainsModel);
            Test("Builder_ContainsSystemAndUser", Builder_ContainsSystemAndUser);
            Test("Builder_EscapesSpecialChars", Builder_EscapesSpecialChars);
            Test("Builder_DescriptorInSystemMessage", Builder_DescriptorInSystemMessage);

            // --- Strict parser tests (D3) ---
            Test("Parser_ValidJson", Parser_ValidJson);
            Test("Parser_ValidJson_WithEscapes", Parser_ValidJson_WithEscapes);
            Test("Parser_RejectsMarkdown", Parser_RejectsMarkdown);
            Test("Parser_RejectsMissingPositive", Parser_RejectsMissingPositive);
            Test("Parser_RejectsMissingNegative", Parser_RejectsMissingNegative);
            Test("Parser_RejectsEmptyPositive", Parser_RejectsEmptyPositive);
            Test("Parser_RejectsEmptyNegative", Parser_RejectsEmptyNegative);
            Test("Parser_RejectsDuplicateField", Parser_RejectsDuplicateField);
            Test("Parser_RejectsNonStringValue", Parser_RejectsNonStringValue);
            Test("Parser_RejectsOversized", Parser_RejectsOversized);
            Test("Parser_RejectsEmpty", Parser_RejectsEmpty);
            Test("Parser_RejectsNotJsonObject", Parser_RejectsNotJsonObject);

            // --- JSON escape/unescape round-trip ---
            Test("JsonEscape_RoundTrip", JsonEscape_RoundTrip);
            Test("JsonUnescape_UnicodeEscape", JsonUnescape_UnicodeEscape);

            // --- Endpoint normalization (D4) ---
            Test("NormalizeEndpoint_BaseUrl", NormalizeEndpoint_BaseUrl);
            Test("NormalizeEndpoint_FullUrl", NormalizeEndpoint_FullUrl);
            Test("NormalizeEndpoint_TrailingSlash", NormalizeEndpoint_TrailingSlash);

            // --- Timeout clamping (D4) ---
            Test("ClampTimeout_BelowMin", ClampTimeout_BelowMin);
            Test("ClampTimeout_AboveMax", ClampTimeout_AboveMax);
            Test("ClampTimeout_InRange", ClampTimeout_InRange);

            // --- Config validation (D5/D6) ---
            Test("ConfigValidate_MissingEndpoint", ConfigValidate_MissingEndpoint);
            Test("ConfigValidate_MissingModel", ConfigValidate_MissingModel);
            Test("ConfigValidate_MissingApiKey", ConfigValidate_MissingApiKey);
            Test("ConfigValidate_OwnKey", ConfigValidate_OwnKey);
            Test("ConfigValidate_ReuseCompatibleKey", ConfigValidate_ReuseCompatibleKey);
            Test("ConfigValidate_ReuseIncompatible_FallsBackToOwn", ConfigValidate_ReuseIncompatible_FallsBackToOwn);

            // --- Review orchestration: disabled (D1/D5) ---
            Test("Review_Disabled_ZeroHttpCalls", Review_Disabled_ZeroHttpCalls);
            Test("Review_Disabled_ReturnsOriginals", Review_Disabled_ReturnsOriginals);

            // --- Review orchestration: config incomplete (D5) ---
            Test("Review_IncompleteConfig_NoHttp", Review_IncompleteConfig_NoHttp);

            // --- Review orchestration: success path (D1/D3) ---
            Test("Review_Success_RewritesCore", Review_Success_RewritesCore);
            Test("Review_Success_OnlyCoreAndNegative", Review_Success_OnlyCoreAndNegative);

            // --- Review orchestration: fallback paths (D5) ---
            Test("Review_Fallback_TransportError", Review_Fallback_TransportError);
            Test("Review_Fallback_TransportThrow", Review_Fallback_TransportThrow);
            Test("Review_Fallback_AuthFailed", Review_Fallback_AuthFailed);
            Test("Review_Fallback_RateLimited", Review_Fallback_RateLimited);
            Test("Review_Fallback_UrlTooLong", Review_Fallback_UrlTooLong);
            Test("Review_Fallback_HttpError", Review_Fallback_HttpError);
            Test("Review_Fallback_InvalidJson", Review_Fallback_InvalidJson);
            Test("Review_Fallback_Markdown", Review_Fallback_Markdown);
            Test("Review_Fallback_EmptyResponse", Review_Fallback_EmptyResponse);
            Test("Review_Fallback_InvalidApiEnvelope", Review_Fallback_InvalidApiEnvelope);

            // --- Review: echo test — payload identical to baseline (D7) ---
            Test("Review_Echo_PayloadIdenticalToBaseline", Review_Echo_PayloadIdenticalToBaseline);

            // --- Review: no retry on failure (D4) ---
            Test("Review_NoRetry_OnFailure", Review_NoRetry_OnFailure);

            // --- Review: model change between generations (spec scenario) ---
            Test("Review_ModelChange_UsesNewContext", Review_ModelChange_UsesNewContext);

            // --- Summary ---
            Console.WriteLine();
            Console.WriteLine("=== Results: " + _passed + " passed, " + _failed + " failed ===");
            if (_failed > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Failures:");
                foreach (string f in _failures)
                    Console.WriteLine("  ❌ " + f);
            }

            // --- Loopback acceptance harness (real HTTP on 127.0.0.1) ---
            int loopbackFailed = LoopbackTests.Run();

            return (_failed > 0 || loopbackFailed > 0) ? 1 : 0;
        }

        // =================================================================
        // Test runner
        // =================================================================
        private static void Test(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine("  ✅ " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                _failures.Add(name + ": " + ex.Message);
                Console.WriteLine("  ❌ " + name + " — " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("Assert failed: " + message);
        }

        private static void AssertEqual(string expected, string actual, string what)
        {
            if (expected != actual)
                throw new Exception(what + " — expected '" + expected + "' but got '" + actual + "'");
        }

        // =================================================================
        // Fake HTTP sender helpers
        // =================================================================

        private static TextLlmHttpSender FakeSenderSuccess(string llmContentJson)
        {
            return (url, key, body, timeout) =>
            {
                string envelope = "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"" +
                    Review.JsonEscape(llmContentJson) + "\"}}]}";
                return TextLlmHttpResult.Success(200, envelope);
            };
        }

        private static TextLlmHttpSender FakeSenderHttpError(int statusCode)
        {
            return (url, key, body, timeout) =>
                TextLlmHttpResult.Success(statusCode, "{\"error\":\"fake\"}");
        }

        private static TextLlmHttpSender FakeSenderTransportError()
        {
            return (url, key, body, timeout) => TextLlmHttpResult.Error("transport_error");
        }

        private static TextLlmHttpSender FakeSenderThrow()
        {
            return (url, key, body, timeout) =>
            {
                throw new InvalidOperationException("network down");
            };
        }

        private static TextLlmReviewConfig MakeEnabledConfig()
        {
            return new TextLlmReviewConfig
            {
                Enabled = true,
                Endpoint = "https://api.example.com/v1",
                Model = "test-llm-model",
                ApiKey = "test-key-123",
                TimeoutSeconds = 20,
                ReuseActiveKey = false
            };
        }

        // =================================================================
        // Descriptor tests (D2)
        // =================================================================

        private static void Descriptor_StabilityAI_DedicatedField()
        {
            var d = Review.GetDescriptor(0, "StabilityAI", "sdxl");
            AssertEqual("dedicated_field", d.NegativeMode, "StabilityAI negative mode");
            Assert(d.DeterministicComponents.Count > 0, "StabilityAI should list deterministic components");
        }

        private static void Descriptor_Gemini_Embedding_Important()
        {
            var d = Review.GetDescriptor(1, "GoogleGemini", "gemini-3.1-flash-image");
            AssertEqual("embedding", d.NegativeMode, "Gemini negative mode");
            AssertEqual("IMPORTANT:", d.NegativeEmbedMarker, "Gemini embed marker");
            Assert(d.ExtraInstructions.Contains("Generate ONLY an image"), "Gemini should mention image-only wrapper");
        }

        private static void Descriptor_OpenRouter_Embedding_Important()
        {
            var d = Review.GetDescriptor(2, "OpenRouter", "some-model");
            AssertEqual("embedding", d.NegativeMode, "OpenRouter negative mode");
            AssertEqual("IMPORTANT:", d.NegativeEmbedMarker, "OpenRouter embed marker");
        }

        private static void Descriptor_Pixazo_DedicatedField()
        {
            var d = Review.GetDescriptor(3, "Pixazo", "sdxl-base");
            AssertEqual("dedicated_field", d.NegativeMode, "Pixazo negative mode");
        }

        private static void Descriptor_NagaAc_Embedding_Avoid()
        {
            var d = Review.GetDescriptor(4, "NagaAc", "flux-1-schnell:free");
            AssertEqual("embedding", d.NegativeMode, "NagaAc negative mode");
            AssertEqual("AVOID:", d.NegativeEmbedMarker, "NagaAc embed marker");
        }

        private static void Descriptor_Pollinations_Embedding_Concise()
        {
            var d = Review.GetDescriptor(5, "Pollinations", "zimage");
            AssertEqual("embedding", d.NegativeMode, "Pollinations negative mode");
            AssertEqual(". AVOID:", d.NegativeEmbedMarker, "Pollinations embed marker");
            Assert(d.TransportRestrictions.Count > 0, "Pollinations should have transport restrictions (GET/414)");
            Assert(d.ExtraInstructions.Contains("CONCISE") || d.ExtraInstructions.Contains("concise"),
                "Pollinations should instruct concise prompts");
        }

        private static void Descriptor_Generic_DedicatedField()
        {
            var d = Review.GetDescriptor(6, "Generic", "custom");
            AssertEqual("dedicated_field", d.NegativeMode, "Generic negative mode");
        }

        private static void Descriptor_OneMinAI_Embedding_Avoid()
        {
            var d = Review.GetDescriptor(7, "OneMinAI", "black-forest-labs/flux-2-klein-4b");
            AssertEqual("embedding", d.NegativeMode, "OneMinAI negative mode");
            AssertEqual("AVOID:", d.NegativeEmbedMarker, "OneMinAI embed marker");
        }

        private static void Descriptor_OneMinAI_Qwen_HasDimensions()
        {
            var d = Review.GetDescriptor(7, "OneMinAI", "qwen-image-2.1-turbo");
            AssertEqual("embedding", d.NegativeMode, "OneMinAI negative mode");
            bool hasDim = false;
            foreach (var c in d.DeterministicComponents)
                if (c.Contains("480") && c.Contains("576")) { hasDim = true; break; }
            Assert(hasDim, "qwen-image models should list 480x576 dimensions");
        }

        private static void Descriptor_Mistral_Embedding_Avoid()
        {
            var d = Review.GetDescriptor(8, "Mistral", "ministral-3b-latest");
            AssertEqual("embedding", d.NegativeMode, "Mistral negative mode");
            AssertEqual("AVOID:", d.NegativeEmbedMarker, "Mistral embed marker");
        }

        private static void Descriptor_ModelChange_UsesNewModel()
        {
            var dA = Review.GetDescriptor(8, "Mistral", "model-A");
            var dB = Review.GetDescriptor(8, "Mistral", "model-B");
            AssertEqual("model-A", dA.ImageModel, "First descriptor model");
            AssertEqual("model-B", dB.ImageModel, "Second descriptor model");
            Assert(dA.ImageModel != dB.ImageModel, "Descriptors must not share model context");
        }

        // =================================================================
        // Request builder tests (D3)
        // =================================================================

        private static void Builder_ContainsModel()
        {
            var d = Review.GetDescriptor(0, "StabilityAI", "sdxl");
            string json = Review.BuildRequestJson("my-llm-model", "a portrait", "bad stuff", d);
            Assert(json.Contains("\"model\":\"my-llm-model\""), "Request should contain the text LLM model name");
        }

        private static void Builder_ContainsSystemAndUser()
        {
            var d = Review.GetDescriptor(0, "StabilityAI", "sdxl");
            string json = Review.BuildRequestJson("m", "pos", "neg", d);
            Assert(json.Contains("\"role\":\"system\""), "Should have system message");
            Assert(json.Contains("\"role\":\"user\""), "Should have user message");
        }

        private static void Builder_EscapesSpecialChars()
        {
            var d = Review.GetDescriptor(0, "StabilityAI", "sdxl");
            string json = Review.BuildRequestJson("m", "portrait with \"quotes\" and\nnewline", "neg\\back", d);
            Assert(json.Contains("\\\"quotes\\\""), "Quotes should be escaped");
            Assert(json.Contains("\\n"), "Newlines should be escaped");
            Assert(json.Contains("\\\\back"), "Backslashes should be escaped");
        }

        private static void Builder_DescriptorInSystemMessage()
        {
            var d = Review.GetDescriptor(5, "Pollinations", "zimage");
            string json = Review.BuildRequestJson("m", "pos", "neg", d);
            Assert(json.Contains("Pollinations"), "System message should name the provider");
            Assert(json.Contains("zimage"), "System message should name the model");
        }

        // =================================================================
        // Strict parser tests (D3)
        // =================================================================

        private static void Parser_ValidJson()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":\"a nice portrait\",\"negative\":\"blurry, low res\"}",
                out pos, out neg, out warn);
            Assert(ok, "Valid JSON should parse. Warning: " + warn);
            AssertEqual("a nice portrait", pos, "positive");
            AssertEqual("blurry, low res", neg, "negative");
        }

        private static void Parser_ValidJson_WithEscapes()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":\"line1\\nline2 \\\"quoted\\\"\",\"negative\":\"tab\\there\"}",
                out pos, out neg, out warn);
            Assert(ok, "JSON with escapes should parse. Warning: " + warn);
            Assert(pos.Contains("\n"), "Unescaped newline expected");
            Assert(pos.Contains("\"quoted\""), "Unescaped quotes expected");
            Assert(neg.Contains("\t"), "Unescaped tab expected");
        }

        private static void Parser_RejectsMarkdown()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "```json\n{\"positive\":\"p\",\"negative\":\"n\"}\n```",
                out pos, out neg, out warn);
            Assert(!ok, "Markdown fences should be rejected");
            AssertEqual("markdown_rejected", warn, "warning code");
        }

        private static void Parser_RejectsMissingPositive()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"negative\":\"n\"}", out pos, out neg, out warn);
            Assert(!ok, "Missing positive should be rejected");
        }

        private static void Parser_RejectsMissingNegative()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":\"p\"}", out pos, out neg, out warn);
            Assert(!ok, "Missing negative should be rejected");
        }

        private static void Parser_RejectsEmptyPositive()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":\"\",\"negative\":\"n\"}", out pos, out neg, out warn);
            Assert(!ok, "Empty positive should be rejected");
            AssertEqual("empty_positive", warn, "warning code");
        }

        private static void Parser_RejectsEmptyNegative()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":\"p\",\"negative\":\"\"}", out pos, out neg, out warn);
            Assert(!ok, "Empty negative should be rejected");
            AssertEqual("empty_negative", warn, "warning code");
        }

        private static void Parser_RejectsDuplicateField()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":\"p1\",\"positive\":\"p2\",\"negative\":\"n\"}",
                out pos, out neg, out warn);
            Assert(!ok, "Duplicate fields should be rejected");
        }

        private static void Parser_RejectsNonStringValue()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(
                "{\"positive\":123,\"negative\":\"n\"}", out pos, out neg, out warn);
            Assert(!ok, "Non-string positive should be rejected");
        }

        private static void Parser_RejectsOversized()
        {
            string big = new string('x', Review.MaxResponseChars + 1);
            string pos, neg, warn;
            bool ok = Review.TryParseResponse(big, out pos, out neg, out warn);
            Assert(!ok, "Oversized response should be rejected");
            AssertEqual("response_too_large", warn, "warning code");
        }

        private static void Parser_RejectsEmpty()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse("", out pos, out neg, out warn);
            Assert(!ok, "Empty response should be rejected");
            AssertEqual("empty_response", warn, "warning code");
        }

        private static void Parser_RejectsNotJsonObject()
        {
            string pos, neg, warn;
            bool ok = Review.TryParseResponse("just some text", out pos, out neg, out warn);
            Assert(!ok, "Non-JSON should be rejected");
            AssertEqual("not_json_object", warn, "warning code");
        }

        // =================================================================
        // JSON escape/unescape
        // =================================================================

        private static void JsonEscape_RoundTrip()
        {
            string original = "line1\nline2\t\"quoted\"\\backslash\\";
            string escaped = Review.JsonEscape(original);
            string unescaped = Review.JsonUnescape(escaped);
            AssertEqual(original, unescaped, "round-trip");
        }

        private static void JsonUnescape_UnicodeEscape()
        {
            string result = Review.JsonUnescape("caf\\u00e9");
            AssertEqual("café", result, "unicode unescape");
        }

        // =================================================================
        // Endpoint normalization (D4)
        // =================================================================

        private static void NormalizeEndpoint_BaseUrl()
        {
            AssertEqual(
                "https://api.mistral.ai/v1/chat/completions",
                Review.NormalizeEndpoint("https://api.mistral.ai/v1"),
                "base URL normalization");
        }

        private static void NormalizeEndpoint_FullUrl()
        {
            AssertEqual(
                "https://api.mistral.ai/v1/chat/completions",
                Review.NormalizeEndpoint("https://api.mistral.ai/v1/chat/completions"),
                "full URL should pass through");
        }

        private static void NormalizeEndpoint_TrailingSlash()
        {
            AssertEqual(
                "https://api.mistral.ai/v1/chat/completions",
                Review.NormalizeEndpoint("https://api.mistral.ai/v1/"),
                "trailing slash normalization");
        }

        // =================================================================
        // Timeout clamping (D4)
        // =================================================================

        private static void ClampTimeout_BelowMin()
        {
            AssertEqual("5", Review.ClampTimeout(1).ToString(), "clamp below min");
        }

        private static void ClampTimeout_AboveMax()
        {
            AssertEqual("120", Review.ClampTimeout(999).ToString(), "clamp above max");
        }

        private static void ClampTimeout_InRange()
        {
            AssertEqual("20", Review.ClampTimeout(20).ToString(), "in-range unchanged");
        }

        // =================================================================
        // Config validation (D5/D6)
        // =================================================================

        private static void ConfigValidate_MissingEndpoint()
        {
            var c = MakeEnabledConfig();
            c.Endpoint = "";
            string key;
            string warn = c.Validate(out key, null, false);
            AssertEqual("config_missing_endpoint", warn, "warning");
        }

        private static void ConfigValidate_MissingModel()
        {
            var c = MakeEnabledConfig();
            c.Model = "";
            string key;
            string warn = c.Validate(out key, null, false);
            AssertEqual("config_missing_model", warn, "warning");
        }

        private static void ConfigValidate_MissingApiKey()
        {
            var c = MakeEnabledConfig();
            c.ApiKey = "";
            string key;
            string warn = c.Validate(out key, null, false);
            AssertEqual("config_missing_api_key", warn, "warning");
        }

        private static void ConfigValidate_OwnKey()
        {
            var c = MakeEnabledConfig();
            string key;
            string warn = c.Validate(out key, null, false);
            Assert(warn == null, "Valid config should pass. Got: " + warn);
            AssertEqual("test-key-123", key, "effective key");
        }

        private static void ConfigValidate_ReuseCompatibleKey()
        {
            var c = MakeEnabledConfig();
            c.ApiKey = "";
            c.ReuseActiveKey = true;
            string key;
            string warn = c.Validate(out key, "active-provider-key", true);
            Assert(warn == null, "Reuse should satisfy key requirement. Got: " + warn);
            AssertEqual("active-provider-key", key, "effective key should be the active provider key");
        }

        private static void ConfigValidate_ReuseIncompatible_FallsBackToOwn()
        {
            var c = MakeEnabledConfig();
            c.ReuseActiveKey = true;
            string key;
            string warn = c.Validate(out key, "active-provider-key", false);
            Assert(warn == null, "Should fall back to own key. Got: " + warn);
            AssertEqual("test-key-123", key, "effective key should be own key when reuse incompatible");
        }

        // =================================================================
        // Review orchestration — disabled (D1/D5)
        // =================================================================

        private static void Review_Disabled_ZeroHttpCalls()
        {
            int callCount = 0;
            var sender = new TextLlmHttpSender((url, key, body, timeout) =>
            {
                callCount++;
                return TextLlmHttpResult.Success(200, "{}");
            });

            var config = MakeEnabledConfig();
            config.Enabled = false;

            var result = Review.Review(
                config, "orig pos", "orig neg", 0, "StabilityAI", "sdxl", null, false, sender);

            AssertEqual("0", callCount.ToString(), "HTTP call count when disabled");
            Assert(!result.Applied, "Should not apply when disabled");
        }

        private static void Review_Disabled_ReturnsOriginals()
        {
            var sender = FakeSenderSuccess("{\"positive\":\"new\",\"negative\":\"new\"}");
            var config = MakeEnabledConfig();
            config.Enabled = false;

            var result = Review.Review(
                config, "orig pos", "orig neg", 0, "StabilityAI", "sdxl", null, false, sender);

            AssertEqual("orig pos", result.Positive, "positive should be original");
            AssertEqual("orig neg", result.Negative, "negative should be original");
            AssertEqual("disabled", result.WarningCode, "warning code");
        }

        // =================================================================
        // Review orchestration — incomplete config (D5)
        // =================================================================

        private static void Review_IncompleteConfig_NoHttp()
        {
            int callCount = 0;
            var sender = new TextLlmHttpSender((url, key, body, timeout) =>
            {
                callCount++;
                return TextLlmHttpResult.Success(200, "{}");
            });

            var config = MakeEnabledConfig();
            config.Endpoint = "";

            var result = Review.Review(
                config, "orig pos", "orig neg", 0, "StabilityAI", "sdxl", null, false, sender);

            AssertEqual("0", callCount.ToString(), "No HTTP when config incomplete");
            Assert(!result.Applied, "Should fall back");
            AssertEqual("config_missing_endpoint", result.WarningCode, "warning code");
        }

        // =================================================================
        // Review orchestration — success (D1/D3)
        // =================================================================

        private static void Review_Success_RewritesCore()
        {
            var sender = FakeSenderSuccess("{\"positive\":\"optimized portrait\",\"negative\":\"optimized neg\"}");
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl", null, false, sender);

            Assert(result.Applied, "Should apply on valid response");
            AssertEqual("optimized portrait", result.Positive, "rewritten positive");
            AssertEqual("optimized neg", result.Negative, "rewritten negative");
            Assert(result.WarningCode == null, "No warning on success");
        }

        private static void Review_Success_OnlyCoreAndNegative()
        {
            var sender = FakeSenderSuccess("{\"positive\":\"new core\",\"negative\":\"new neg\"}");
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl", null, false, sender);

            Assert(result.Applied, "Should apply");
            AssertEqual("new core", result.Positive, "only core is replaced");
            AssertEqual("new neg", result.Negative, "only negative is replaced");
        }

        // =================================================================
        // Review orchestration — fallback paths (D5)
        // =================================================================

        private static void Review_Fallback_TransportError()
        {
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, FakeSenderTransportError());
            Assert(!result.Applied, "Should fall back on transport error");
            AssertEqual("orig pos", result.Positive, "original positive preserved");
            AssertEqual("orig neg", result.Negative, "original negative preserved");
        }

        private static void Review_Fallback_TransportThrow()
        {
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, FakeSenderThrow());
            Assert(!result.Applied, "Should fall back when sender throws");
            AssertEqual("transport_error", result.WarningCode, "warning code");
            AssertEqual("orig pos", result.Positive, "original preserved");
        }

        private static void Review_Fallback_AuthFailed()
        {
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, FakeSenderHttpError(401));
            Assert(!result.Applied, "Should fall back on 401");
            AssertEqual("auth_failed", result.WarningCode, "warning code");
        }

        private static void Review_Fallback_RateLimited()
        {
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, FakeSenderHttpError(429));
            Assert(!result.Applied, "Should fall back on 429");
            AssertEqual("rate_limited", result.WarningCode, "warning code");
        }

        private static void Review_Fallback_UrlTooLong()
        {
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, FakeSenderHttpError(414));
            Assert(!result.Applied, "Should fall back on 414");
            AssertEqual("url_too_long", result.WarningCode, "warning code");
        }

        private static void Review_Fallback_HttpError()
        {
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, FakeSenderHttpError(500));
            Assert(!result.Applied, "Should fall back on 500");
            AssertEqual("http_error", result.WarningCode, "warning code");
        }

        private static void Review_Fallback_InvalidJson()
        {
            var sender = FakeSenderSuccess("not valid json at all");
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, sender);
            Assert(!result.Applied, "Should fall back on invalid JSON");
            AssertEqual("orig pos", result.Positive, "original preserved");
        }

        private static void Review_Fallback_Markdown()
        {
            var sender = FakeSenderSuccess("```json\n{\"positive\":\"p\",\"negative\":\"n\"}\n```");
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, sender);
            Assert(!result.Applied, "Should fall back on markdown");
            AssertEqual("markdown_rejected", result.WarningCode, "warning code");
        }

        private static void Review_Fallback_EmptyResponse()
        {
            var sender = FakeSenderSuccess("");
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, sender);
            Assert(!result.Applied, "Should fall back on empty content");
        }

        private static void Review_Fallback_InvalidApiEnvelope()
        {
            var sender = new TextLlmHttpSender((url, key, body, timeout) =>
                TextLlmHttpResult.Success(200, "{\"unexpected\":\"shape\"}"));
            var result = Review.Review(
                MakeEnabledConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl",
                null, false, sender);
            Assert(!result.Applied, "Should fall back on invalid API envelope");
            AssertEqual("invalid_api_response", result.WarningCode, "warning code");
        }

        // =================================================================
        // Echo test — payload identical to baseline (D7)
        // =================================================================

        private static void Review_Echo_PayloadIdenticalToBaseline()
        {
            string originalPos = "A front-facing portrait of a 25-year-old human female, isolated on solid white background";
            string originalNeg = "background, scenery, blurry, low res";

            string echoJson = "{\"positive\":\"" + Review.JsonEscape(originalPos) +
                "\",\"negative\":\"" + Review.JsonEscape(originalNeg) + "\"}";
            var sender = FakeSenderSuccess(echoJson);

            var result = Review.Review(
                MakeEnabledConfig(), originalPos, originalNeg, 0, "StabilityAI", "sdxl",
                null, false, sender);

            Assert(result.Applied, "Echo should be accepted as valid");
            AssertEqual(originalPos, result.Positive, "Echo positive must be identical");
            AssertEqual(originalNeg, result.Negative, "Echo negative must be identical");
        }

        // =================================================================
        // No retry on failure (D4)
        // =================================================================

        private static void Review_NoRetry_OnFailure()
        {
            int callCount = 0;
            var sender = new TextLlmHttpSender((url, key, body, timeout) =>
            {
                callCount++;
                return TextLlmHttpResult.Success(500, "{}");
            });

            Review.Review(
                MakeEnabledConfig(), "pos", "neg", 0, "StabilityAI", "sdxl",
                null, false, sender);

            AssertEqual("1", callCount.ToString(), "Exactly one HTTP call — no retry");
        }

        // =================================================================
        // Model change between generations (spec scenario)
        // =================================================================

        private static void Review_ModelChange_UsesNewContext()
        {
            string capturedBody1 = null, capturedBody2 = null;
            int callNum = 0;
            var sender = new TextLlmHttpSender((url, key, body, timeout) =>
            {
                callNum++;
                if (callNum == 1) capturedBody1 = body;
                else capturedBody2 = body;
                string content = "{\"positive\":\"p\",\"negative\":\"n\"}";
                string envelope = "{\"choices\":[{\"message\":{\"content\":\"" +
                    Review.JsonEscape(content) + "\"}}]}";
                return TextLlmHttpResult.Success(200, envelope);
            });

            var config = MakeEnabledConfig();

            Review.Review(config, "pos", "neg", 8, "Mistral", "model-A", null, false, sender);
            Review.Review(config, "pos", "neg", 8, "Mistral", "model-B", null, false, sender);

            Assert(capturedBody1 != null && capturedBody2 != null, "Both calls should have been captured");
            Assert(capturedBody1.Contains("model-A"), "First call should reference model-A");
            Assert(capturedBody2.Contains("model-B"), "Second call should reference model-B");
            Assert(!capturedBody2.Contains("model-A"), "Second call must NOT reference model-A");
        }
    }
}
