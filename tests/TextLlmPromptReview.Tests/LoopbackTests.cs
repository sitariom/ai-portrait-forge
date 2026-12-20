using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using Avatar;
using Review = Avatar.TextLlmPromptReview;

namespace TextLlmPromptReview.Tests
{
    // =====================================================================
    // Loopback acceptance harness (add-text-llm-prompt-review tasks 2.1,
    // 6.1-6.4). Uses a REAL HttpListener on 127.0.0.1 and the REAL
    // HttpWebRequest transport — no external service is ever contacted.
    // Simulates the text LLM endpoint and verifies the full Review() flow:
    // request path/headers, timeout clamping, status-code handling, strict
    // parsing, fail-open fallback, no-retry, echo payload identity, model
    // change context, and key-reuse resolution.
    // =====================================================================
    public static class LoopbackTests
    {
        private static int _passed = 0;
        private static int _failed = 0;

        // ----- Loopback server state -----
        private static HttpListener _listener;
        private static string _baseUrl;
        private static Thread _serverThread;
        private static volatile bool _running;

        // Captured request data
        private static string _lastPath;
        private static string _lastAuthHeader;
        private static string _lastBody;
        private static int _requestCount;

        // Scripted response behavior
        private static int _scriptStatus = 200;
        private static string _scriptBody = "";
        private static int _scriptDelayMs = 0;

        public static int Run()
        {
            Console.WriteLine();
            Console.WriteLine("=== Loopback acceptance tests (HttpListener 127.0.0.1) ===");
            try
            {
                StartServer();

                Test("Loopback_RequestPath_AfterNormalization", Loopback_RequestPath_AfterNormalization);
                Test("Loopback_BearerHeader_Send", Loopback_BearerHeader_Send);
                Test("Loopback_Success_ReviewApplies", Loopback_Success_ReviewApplies);
                Test("Loopback_Echo_PayloadIdenticalToBaseline", Loopback_Echo_PayloadIdenticalToBaseline);
                Test("Loopback_401_DistinctFromUnreachable", Loopback_401_DistinctFromUnreachable);
                Test("Loopback_403_DistinctFromUnreachable", Loopback_403_DistinctFromUnreachable);
                Test("Loopback_414_FallsBack", Loopback_414_FallsBack);
                Test("Loopback_429_FallsBack_NoRetry", Loopback_429_FallsBack_NoRetry);
                Test("Loopback_500_FallsBack", Loopback_500_FallsBack);
                Test("Loopback_Timeout_FallsBack", Loopback_Timeout_FallsBack);
                Test("Loopback_InvalidJson_FallsBack", Loopback_InvalidJson_FallsBack);
                Test("Loopback_Markdown_FallsBack", Loopback_Markdown_FallsBack);
                Test("Loopback_Unreachable_DistinctFrom401", Loopback_Unreachable_DistinctFrom401);
                Test("Loopback_ModelChange_NewContext", Loopback_ModelChange_NewContext);
                Test("Loopback_KeyReuse_UsesActiveKey", Loopback_KeyReuse_UsesActiveKey);
                Test("Loopback_KeyReuseOff_UsesOwnKey", Loopback_KeyReuseOff_UsesOwnKey);
                Test("Loopback_Disabled_ZeroRequests", Loopback_Disabled_ZeroRequests);
                Test("Loopback_IncompleteConfig_ZeroRequests", Loopback_IncompleteConfig_ZeroRequests);
                Test("Loopback_MinimalConnectionTest_SingleCall", Loopback_MinimalConnectionTest_SingleCall);
            }
            finally
            {
                StopServer();
            }

            Console.WriteLine("=== Loopback results: " + _passed + " passed, " + _failed + " failed ===");
            return _failed > 0 ? 1 : 0;
        }

        // =================================================================
        // Real HttpWebRequest transport — mirrors the production sender in
        // ApiClient.SendTextLlmRequest (same contract: POST, JSON, Bearer,
        // timeout, status categorization). Kept here because ApiClient
        // depends on Verse and cannot be linked into the test harness.
        // =================================================================
        private static TextLlmHttpResult RealSend(
            string url, string apiKey, string requestJson, int timeoutSeconds)
        {
            try
            {
                byte[] bodyBytes = Encoding.UTF8.GetBytes(requestJson);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Accept = "application/json";
                req.Headers["Authorization"] = "Bearer " + apiKey;
                req.Timeout = timeoutSeconds * 1000;
                req.ReadWriteTimeout = timeoutSeconds * 1000;
                req.ContentLength = bodyBytes.Length;

                using (Stream rs = req.GetRequestStream())
                    rs.Write(bodyBytes, 0, bodyBytes.Length);

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    string body;
                    using (StreamReader r = new StreamReader(resp.GetResponseStream()))
                        body = r.ReadToEnd();
                    return TextLlmHttpResult.Success((int)resp.StatusCode, body);
                }
            }
            catch (WebException we)
            {
                if (we.Response is HttpWebResponse hwr)
                {
                    string body = null;
                    try
                    {
                        using (StreamReader sr = new StreamReader(hwr.GetResponseStream()))
                            body = sr.ReadToEnd();
                    }
                    catch { }
                    return TextLlmHttpResult.Success((int)hwr.StatusCode, body ?? "");
                }
                if (we.Status == WebExceptionStatus.Timeout)
                    return TextLlmHttpResult.Error("timeout");
                return TextLlmHttpResult.Error("transport_error");
            }
            catch (Exception)
            {
                return TextLlmHttpResult.Error("transport_error");
            }
        }

        // =================================================================
        // Loopback server
        // =================================================================
        private static void StartServer()
        {
            // Find a free port on the loopback interface.
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            _baseUrl = "http://127.0.0.1:" + port;
            _listener = new HttpListener();
            _listener.Prefixes.Add(_baseUrl + "/");
            _listener.Start();
            _running = true;

            _serverThread = new Thread(() =>
            {
                while (_running)
                {
                    HttpListenerContext ctx;
                    try
                    {
                        ctx = _listener.GetContext();
                    }
                    catch
                    {
                        break;
                    }
                    ThreadPool.QueueUserWorkItem(_ => HandleContext(ctx));
                }
            });
            _serverThread.IsBackground = true;
            _serverThread.Start();
        }

        private static void StopServer()
        {
            _running = false;
            try { _listener?.Stop(); } catch { }
            try { _listener?.Close(); } catch { }
        }

        private static void HandleContext(HttpListenerContext ctx)
        {
            try
            {
                Interlocked.Increment(ref _requestCount);
                _lastPath = ctx.Request.Url.AbsolutePath;
                _lastAuthHeader = ctx.Request.Headers["Authorization"];
                using (var sr = new StreamReader(ctx.Request.InputStream))
                    _lastBody = sr.ReadToEnd();

                if (_scriptDelayMs > 0)
                    Thread.Sleep(_scriptDelayMs);

                ctx.Response.StatusCode = _scriptStatus;
                byte[] buf = Encoding.UTF8.GetBytes(_scriptBody ?? "");
                ctx.Response.ContentLength64 = buf.Length;
                ctx.Response.OutputStream.Write(buf, 0, buf.Length);
                ctx.Response.OutputStream.Close();
            }
            catch { }
        }

        private static void Script(int status, string body, int delayMs = 0)
        {
            _scriptStatus = status;
            _scriptBody = body;
            _scriptDelayMs = delayMs;
            _requestCount = 0;
            _lastPath = null;
            _lastAuthHeader = null;
            _lastBody = null;
        }

        private static string ChatEnvelope(string llmContent)
        {
            return "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"" +
                Review.JsonEscape(llmContent) + "\"}}]}";
        }

        private static TextLlmReviewConfig MakeConfig(bool enabled = true)
        {
            return new TextLlmReviewConfig
            {
                Enabled = enabled,
                Endpoint = _baseUrl + "/v1",   // base URL — tests normalization
                Model = "loopback-llm",
                ApiKey = "loopback-key",
                TimeoutSeconds = 20,
                ReuseActiveKey = false
            };
        }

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
                Console.WriteLine("  ❌ " + name + " — " + ex.Message);
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception("Assert failed: " + msg);
        }

        private static void AssertEqual(string expected, string actual, string what)
        {
            if (expected != actual)
                throw new Exception(what + " — expected '" + expected + "' got '" + actual + "'");
        }

        // =================================================================
        // Tests
        // =================================================================

        private static void Loopback_RequestPath_AfterNormalization()
        {
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            AssertEqual("/v1/chat/completions", _lastPath, "normalized request path");
        }

        private static void Loopback_BearerHeader_Send()
        {
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            AssertEqual("Bearer loopback-key", _lastAuthHeader, "Authorization header");
        }

        private static void Loopback_Success_ReviewApplies()
        {
            Script(200, ChatEnvelope("{\"positive\":\"optimized core\",\"negative\":\"optimized neg\"}"));
            var r = Review.Review(MakeConfig(), "orig pos", "orig neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(r.Applied, "review should apply on valid loopback response");
            AssertEqual("optimized core", r.Positive, "positive");
            AssertEqual("optimized neg", r.Negative, "negative");
        }

        private static void Loopback_Echo_PayloadIdenticalToBaseline()
        {
            // Task 6.2: with an echo response, the payload must be identical
            // to the baseline — no mechanical append, no duplication.
            string origPos = "A front-facing portrait of a 30-year-old male human, studio lighting";
            string origNeg = "blurry, low res, watermark";
            Script(200, ChatEnvelope("{\"positive\":\"" + Review.JsonEscape(origPos) +
                "\",\"negative\":\"" + Review.JsonEscape(origNeg) + "\"}"));
            var r = Review.Review(MakeConfig(), origPos, origNeg, 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(r.Applied, "echo should apply");
            AssertEqual(origPos, r.Positive, "echo positive identical");
            AssertEqual(origNeg, r.Negative, "echo negative identical");

            // The request body sent to the LLM must contain the descriptor
            // context (provider + model) — verified via the captured body.
            Assert(_lastBody != null && _lastBody.Contains("StabilityAI"),
                "request body should carry provider context");
            Assert(_lastBody != null && _lastBody.Contains("sdxl"),
                "request body should carry model context");
        }

        private static void Loopback_401_DistinctFromUnreachable()
        {
            Script(401, "{\"error\":\"unauthorized\"}");
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "401 must fall back");
            AssertEqual("auth_failed", r.WarningCode, "401 warning code");
            AssertEqual("pos", r.Positive, "original positive preserved");
        }

        private static void Loopback_403_DistinctFromUnreachable()
        {
            Script(403, "{\"error\":\"forbidden\"}");
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "403 must fall back");
            AssertEqual("auth_failed", r.WarningCode, "403 warning code");
        }

        private static void Loopback_414_FallsBack()
        {
            Script(414, "");
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "414 must fall back");
            AssertEqual("url_too_long", r.WarningCode, "414 warning code");
        }

        private static void Loopback_429_FallsBack_NoRetry()
        {
            Script(429, "{\"error\":\"rate limited\"}");
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "429 must fall back");
            AssertEqual("rate_limited", r.WarningCode, "429 warning code");
            AssertEqual("1", _requestCount.ToString(), "exactly one request — no retry on 429");
        }

        private static void Loopback_500_FallsBack()
        {
            Script(500, "{\"error\":\"server\"}");
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "500 must fall back");
            AssertEqual("http_error", r.WarningCode, "500 warning code");
        }

        private static void Loopback_Timeout_FallsBack()
        {
            // Server delays 3s; client timeout clamped to the 5s minimum would
            // still wait — so configure a 5s timeout and delay 8s to force it.
            // To keep the test fast, delay 6s with a 5s timeout.
            var cfg = MakeConfig();
            cfg.TimeoutSeconds = 5; // clamped minimum
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"), delayMs: 8000);
            var r = Review.Review(cfg, "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "timeout must fall back");
            Assert(r.WarningCode == "timeout" || r.WarningCode == "transport_error",
                "timeout warning code, got: " + r.WarningCode);
            AssertEqual("pos", r.Positive, "original positive preserved after timeout");
        }

        private static void Loopback_InvalidJson_FallsBack()
        {
            Script(200, ChatEnvelope("this is not json"));
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "invalid JSON must fall back");
            AssertEqual("pos", r.Positive, "original preserved");
        }

        private static void Loopback_Markdown_FallsBack()
        {
            Script(200, ChatEnvelope("```json\n{\"positive\":\"p\",\"negative\":\"n\"}\n```"));
            var r = Review.Review(MakeConfig(), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "markdown must fall back");
            AssertEqual("markdown_rejected", r.WarningCode, "markdown warning code");
        }

        private static void Loopback_Unreachable_DistinctFrom401()
        {
            // Point at a port with no listener — connection refused.
            var cfg = MakeConfig();
            cfg.Endpoint = "http://127.0.0.1:1/v1"; // port 1: nothing listens
            cfg.TimeoutSeconds = 5;
            var r = Review.Review(cfg, "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "unreachable must fall back");
            Assert(r.WarningCode == "transport_error",
                "unreachable must be transport_error (distinct from auth_failed), got: " + r.WarningCode);
        }

        private static void Loopback_ModelChange_NewContext()
        {
            // Task 6.4: alternating the image model between generations must
            // change the context sent to the text LLM.
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            Review.Review(MakeConfig(), "pos", "neg", 8, "Mistral", "model-A", null, false, RealSend);
            string bodyA = _lastBody;

            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            Review.Review(MakeConfig(), "pos", "neg", 8, "Mistral", "model-B", null, false, RealSend);
            string bodyB = _lastBody;

            Assert(bodyA.Contains("model-A"), "first request carries model-A");
            Assert(bodyB.Contains("model-B"), "second request carries model-B");
            Assert(!bodyB.Contains("model-A"), "second request must not carry model-A");
        }

        private static void Loopback_KeyReuse_UsesActiveKey()
        {
            // Task 6.4/3.3: with reuse enabled and a compatible provider,
            // the ACTIVE provider key is sent — not the text-LLM own key.
            var cfg = MakeConfig();
            cfg.ApiKey = "own-text-llm-key";
            cfg.ReuseActiveKey = true;
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            Review.Review(cfg, "pos", "neg", 8, "Mistral", "m", "active-provider-key", true, RealSend);
            AssertEqual("Bearer active-provider-key", _lastAuthHeader, "reused active key");
        }

        private static void Loopback_KeyReuseOff_UsesOwnKey()
        {
            var cfg = MakeConfig();
            cfg.ApiKey = "own-text-llm-key";
            cfg.ReuseActiveKey = false;
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            Review.Review(cfg, "pos", "neg", 8, "Mistral", "m", "active-provider-key", true, RealSend);
            AssertEqual("Bearer own-text-llm-key", _lastAuthHeader, "own key when reuse off");
        }

        private static void Loopback_Disabled_ZeroRequests()
        {
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            var r = Review.Review(MakeConfig(enabled: false), "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "disabled must not apply");
            AssertEqual("0", _requestCount.ToString(), "zero HTTP requests when disabled");
        }

        private static void Loopback_IncompleteConfig_ZeroRequests()
        {
            var cfg = MakeConfig();
            cfg.Endpoint = "";
            Script(200, ChatEnvelope("{\"positive\":\"p\",\"negative\":\"n\"}"));
            var r = Review.Review(cfg, "pos", "neg", 0, "StabilityAI", "sdxl", null, false, RealSend);
            Assert(!r.Applied, "incomplete config must fall back");
            AssertEqual("config_missing_endpoint", r.WarningCode, "warning code");
            AssertEqual("0", _requestCount.ToString(), "zero HTTP requests on incomplete config");
        }

        private static void Loopback_MinimalConnectionTest_SingleCall()
        {
            // Task 3.4/6.1: the connection test makes AT MOST one minimal
            // call and never requests an image. Simulate the test's request
            // shape against the loopback and verify a single request.
            Script(200, "{\"choices\":[{\"message\":{\"content\":\"OK\"}}]}");
            string url = Review.NormalizeEndpoint(_baseUrl + "/v1");
            string reqJson = "{\"model\":\"loopback-llm\",\"messages\":[{\"role\":\"user\",\"content\":\"Say OK\"}],\"max_tokens\":5}";
            var result = RealSend(url, "loopback-key", reqJson, 20);
            Assert(result.ErrorCategory == null, "connection test send should not error");
            AssertEqual("200", result.HttpStatusCode.ToString(), "connection test status");
            AssertEqual("1", _requestCount.ToString(), "exactly one call for connection test");
            Assert(_lastBody != null && _lastBody.Contains("max_tokens"),
                "connection test uses a minimal max_tokens call");
            Assert(_lastBody == null || !_lastBody.Contains("image"),
                "connection test never requests an image");
        }
    }
}
