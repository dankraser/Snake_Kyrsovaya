using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Snake.Services
{
    // Рекорды в JSON: { "Classic": 12, "Advanced": 9 }
    public class JsonRecordSaver : ISaveList<Dictionary<string, int>>
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public Dictionary<string, int> Load(string path)
        {
            if (!File.Exists(path))
                return new Dictionary<string, int>();

            try
            {
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<Dictionary<string, int>>(json, Options)
                       ?? new Dictionary<string, int>();
            }
            catch (JsonException)
            {
                // Повреждённый файл не должен ронять игру — начинаем с пустых рекордов.
                return new Dictionary<string, int>();
            }
        }

        public void Save(Dictionary<string, int> data, string path)
        {
            File.WriteAllText(path, JsonSerializer.Serialize(data, Options));
        }
    }
}
