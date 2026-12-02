using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardGamePrototype.Battle
{
    /// <summary>Stores independent UTF-8 JSON results; interrupted writes never replace a completed result.</summary>
    public static class CardBalanceResultStore
    {
        private const long MaximumFileBytes = 4 * 1024 * 1024;

        /// <summary>Writes one uniquely named result beneath the supplied persistent-data directory.</summary>
        public static string Save(string directory, CardBalanceSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            data.Validate();
            string json = JsonUtility.ToJson(data, true);
            if (Encoding.UTF8.GetByteCount(json) > MaximumFileBytes) throw new IOException("Звіт завеликий для збереження.");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "balance-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "-" + Guid.NewGuid().ToString("N") + ".json");
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllText(temporary, json, new UTF8Encoding(false));
                File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            return path;
        }

        /// <summary>Loads the newest completed result without touching catalog assets or a running experiment.</summary>
        public static CardBalanceSaveData LoadLatest(string directory, out string path)
        {
            if (!Directory.Exists(directory)) throw new FileNotFoundException("Збережених результатів ще немає.");
            string[] files = Directory.GetFiles(directory, "balance-*.json");
            if (files.Length == 0) throw new FileNotFoundException("Збережених результатів ще немає.");
            Array.Sort(files, StringComparer.Ordinal);
            path = files[files.Length - 1];
            var info = new FileInfo(path);
            if (info.Length == 0 || info.Length > MaximumFileBytes) throw new InvalidDataException("Некоректний розмір файлу балансування.");
            CardBalanceSaveData data;
            try { data = JsonUtility.FromJson<CardBalanceSaveData>(File.ReadAllText(path, Encoding.UTF8)); }
            catch (ArgumentException exception) { throw new InvalidDataException("Не вдалося прочитати JSON результату.", exception); }
            if (data == null) throw new InvalidDataException("Порожній файл результату.");
            data.Validate();
            return data;
        }
    }
}
