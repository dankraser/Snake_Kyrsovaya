using System;
using System.Collections.Generic;
using System.IO;
using Snake.Models;

namespace Snake.Services
{
    // Хранит максимальный счёт для каждого режима (уровня сложности).
    public class RecordManager
    {
        private readonly ISaveList<Dictionary<string, int>> saver;
        private readonly string path;
        private readonly Dictionary<string, int> records;

        public RecordManager(ISaveList<Dictionary<string, int>>? saver = null, string? path = null)
        {
            this.saver = saver ?? new JsonRecordSaver();
            this.path = path ?? Path.Combine(AppContext.BaseDirectory, "records.json");
            records = this.saver.Load(this.path);
        }

        public int GetRecord(GameMode mode)
        {
            return records.TryGetValue(mode.ToString(), out int value) ? value : 0;
        }

        // Если счёт побил рекорд — запоминает и сохраняет в файл. Возвращает true при новом рекорде.
        public bool TryUpdate(GameMode mode, int score)
        {
            if (score <= GetRecord(mode)) return false;

            records[mode.ToString()] = score;
            saver.Save(records, path);
            return true;
        }
    }
}
