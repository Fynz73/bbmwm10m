using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Storage;

namespace FynzBerryW10M.Services
{
    public static class LocalCache
    {
        private static readonly Dictionary<string, string> Memory = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static string SafeName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "cache_empty.json";
            var chars = key.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-') chars[i] = '_';
            }
            return "fb_" + new string(chars) + ".json";
        }

        public static string Signature(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "0:0";
            return raw.Length + ":" + raw.GetHashCode();
        }

        public static async Task<string> ReadAsync(string key)
        {
            if (Memory.TryGetValue(key, out var mem)) return mem;
            try
            {
                var folder = ApplicationData.Current.LocalFolder;
                var item = await folder.TryGetItemAsync(SafeName(key));
                if (item is StorageFile file)
                {
                    string text = await FileIO.ReadTextAsync(file);
                    Memory[key] = text;
                    return text;
                }
            }
            catch { }
            return null;
        }

        public static async Task WriteAsync(string key, string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            Memory[key] = json;
            try
            {
                var folder = ApplicationData.Current.LocalFolder;
                var file = await folder.CreateFileAsync(SafeName(key), CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteTextAsync(file, json);
            }
            catch { }
        }
    }
}
