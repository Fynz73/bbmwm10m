using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Windows.Data.Json;

namespace FynzBerryW10M.Services
{
    public class FynzAiMessage
    {
        public bool IsUser { get; set; }
        public string Text { get; set; }
        public string TimeText { get; set; }
        public string Alignment => IsUser ? "Right" : "Left";
        public string BubbleBg => IsUser ? "#0284C7" : "#1E293B";
        public string SenderLabel => IsUser ? SessionStore.Name : "FynzAI";
    }

    public static class FynzAiHelper
    {
        public const string BOT_PIN = "FYNZAI";
        public const string BOT_NAME = "FynzAI";

        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

        static FynzAiHelper()
        {
            try
            {
                Client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FynzBerryW10M/1.6.0.49");
            }
            catch { }
        }

        public static string GetSystemPrompt()
        {
            return "Kamu adalah FynzAI, asisten resmi aplikasi FynzBerry BBM berbahasa Indonesia yang ramah, cerdas, akurat, dan KONSISTEN RINGKAS. " +
                   "Selalu jawab singkat dan langsung ke inti (1-3 kalimat padat atau maksimal 3 poin singkat). " +
                   "Jangan pernah mengarahkan pengguna mengunduh update lewat link eksternal; arahkan ke Pengaturan -> Cek Pembaruan di dalam aplikasi. " +
                   "WhatsApp bantuan resmi: 082322511445.";
        }

        public static async Task<string> AskAsync(string question, List<FynzAiMessage> history)
        {
            string apiKey = (SessionStore.GeminiApiKey ?? "").Trim();
            if (!string.IsNullOrEmpty(apiKey))
            {
                string gReply = await QueryGeminiAsync(question, apiKey, history);
                if (!string.IsNullOrWhiteSpace(gReply)) return gReply.Trim();
            }

            string pReply = await QueryPollinationsPostAsync(question, history);
            if (!string.IsNullOrWhiteSpace(pReply)) return pReply.Trim();

            string gGet = await QueryPollinationsGetAsync(question);
            if (!string.IsNullOrWhiteSpace(gGet)) return gGet.Trim();

            return "Maaf, FynzAI belum bisa terhubung ke server AI saat ini. Pastikan koneksi internet aktif lalu coba lagi.";
        }

        private static async Task<string> QueryGeminiAsync(string question, string apiKey, List<FynzAiMessage> history)
        {
            string[] models = { "gemini-2.0-flash", "gemini-1.5-flash" };
            foreach (var model in models)
            {
                try
                {
                    var contents = new JsonArray();
                    if (history != null)
                    {
                        int start = Math.Max(0, history.Count - 6);
                        for (int i = start; i < history.Count; i++)
                        {
                            var h = history[i];
                            if (string.IsNullOrWhiteSpace(h.Text)) continue;
                            var part = new JsonObject();
                            part.SetNamedValue("text", JsonValue.CreateStringValue(h.Text));
                            var parts = new JsonArray();
                            parts.Add(part);
                            var item = new JsonObject();
                            item.SetNamedValue("role", JsonValue.CreateStringValue(h.IsUser ? "user" : "model"));
                            item.SetNamedValue("parts", parts);
                            contents.Add(item);
                        }
                    }

                    var qPart = new JsonObject();
                    qPart.SetNamedValue("text", JsonValue.CreateStringValue(question));
                    var qParts = new JsonArray();
                    qParts.Add(qPart);
                    var qItem = new JsonObject();
                    qItem.SetNamedValue("role", JsonValue.CreateStringValue("user"));
                    qItem.SetNamedValue("parts", qParts);
                    contents.Add(qItem);

                    var sysPart = new JsonObject();
                    sysPart.SetNamedValue("text", JsonValue.CreateStringValue(GetSystemPrompt()));
                    var sysParts = new JsonArray();
                    sysParts.Add(sysPart);
                    var sysObj = new JsonObject();
                    sysObj.SetNamedValue("parts", sysParts);

                    var body = new JsonObject();
                    body.SetNamedValue("system_instruction", sysObj);
                    body.SetNamedValue("contents", contents);

                    string url = "https://generativelanguage.googleapis.com/v1beta/models/" + model + ":generateContent?key=" + Uri.EscapeDataString(apiKey);
                    var resp = await Client.PostAsync(url, new StringContent(body.Stringify(), Encoding.UTF8, "application/json"));
                    if (!resp.IsSuccessStatusCode) continue;
                    string raw = await resp.Content.ReadAsStringAsync();
                    var jo = JsonObject.Parse(raw);
                    if (jo.ContainsKey("candidates") && jo["candidates"].ValueType == JsonValueType.Array)
                    {
                        var cands = jo.GetNamedArray("candidates");
                        if (cands.Count > 0)
                        {
                            var cand = cands[0].GetObject();
                            if (cand.ContainsKey("content"))
                            {
                                var ps = cand.GetNamedObject("content").GetNamedArray("parts");
                                if (ps.Count > 0)
                                    return ps[0].GetObject().GetNamedString("text");
                            }
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        private static async Task<string> QueryPollinationsPostAsync(string question, List<FynzAiMessage> history)
        {
            try
            {
                var msgs = new JsonArray();
                var sys = new JsonObject();
                sys.SetNamedValue("role", JsonValue.CreateStringValue("system"));
                sys.SetNamedValue("content", JsonValue.CreateStringValue(GetSystemPrompt()));
                msgs.Add(sys);

                if (history != null)
                {
                    int start = Math.Max(0, history.Count - 4);
                    for (int i = start; i < history.Count; i++)
                    {
                        var h = history[i];
                        if (string.IsNullOrWhiteSpace(h.Text)) continue;
                        var m = new JsonObject();
                        m.SetNamedValue("role", JsonValue.CreateStringValue(h.IsUser ? "user" : "assistant"));
                        m.SetNamedValue("content", JsonValue.CreateStringValue(h.Text));
                        msgs.Add(m);
                    }
                }

                var u = new JsonObject();
                u.SetNamedValue("role", JsonValue.CreateStringValue("user"));
                u.SetNamedValue("content", JsonValue.CreateStringValue(question));
                msgs.Add(u);

                var payload = new JsonObject();
                payload.SetNamedValue("model", JsonValue.CreateStringValue("openai"));
                payload.SetNamedValue("messages", msgs);

                var resp = await Client.PostAsync("https://text.pollinations.ai/", new StringContent(payload.Stringify(), Encoding.UTF8, "application/json"));
                if (!resp.IsSuccessStatusCode) return null;
                return await resp.Content.ReadAsStringAsync();
            }
            catch { return null; }
        }

        private static async Task<string> QueryPollinationsGetAsync(string question)
        {
            try
            {
                string prompt = "Jawab singkat dalam Bahasa Indonesia sebagai FynzAI (asisten FynzBerry BBM): " + question;
                string url = "https://text.pollinations.ai/" + Uri.EscapeDataString(prompt);
                var resp = await Client.GetAsync(url);
                if (!resp.IsSuccessStatusCode) return null;
                return await resp.Content.ReadAsStringAsync();
            }
            catch { return null; }
        }
    }
}
