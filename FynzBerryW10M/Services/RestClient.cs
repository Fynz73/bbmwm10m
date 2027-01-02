using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace FynzBerryW10M.Services
{
    public static class RestClient
    {
        private static readonly HttpClient Client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        static RestClient()
        {
            try
            {
                Client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FynzBerryW10M/1.6");
            }
            catch { }
        }

        public static async Task<string> GetAsync(string url)
        {
            try
            {
                var resp = await Client.GetAsync(url);
                if (!resp.IsSuccessStatusCode) return null;
                return await resp.Content.ReadAsStringAsync();
            }
            catch { return null; }
        }

        public static async Task<string> PostAsync(string url, string jsonBody)
        {
            try
            {
                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                var resp = await Client.PostAsync(url, content);
                if (!resp.IsSuccessStatusCode) return null;
                return await resp.Content.ReadAsStringAsync();
            }
            catch { return null; }
        }

        public static async Task<bool> PutAsync(string url, string jsonBody)
        {
            try
            {
                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                var resp = await Client.PutAsync(url, content);
                return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public static async Task<bool> PatchAsync(string url, string jsonBody)
        {
            try
            {
                var req = new HttpRequestMessage(new HttpMethod("PATCH"), url)
                {
                    Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
                };
                var resp = await Client.SendAsync(req);
                return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public static async Task<bool> DeleteAsync(string url)
        {
            try
            {
                var resp = await Client.DeleteAsync(url);
                return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }
    }
}
