using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shrodinger
{
    public static class LevelRepository
    {
        public const string ResourcePath = "Levels/levels";
        public const string EditorAssetPath = "Assets/Resources/Levels/levels.json";

        private static LevelDatabase database;

        public static LevelDatabase Database => database ??= Load();

        public static IReadOnlyList<LevelDefinition> Levels => Database.Levels;

        public static int Count => Database.Levels.Count;

        public static LevelDefinition Get(int index)
        {
            if (Count == 0)
            {
                ResetToDefaults();
            }

            return Database.Levels[Mathf.Clamp(index, 0, Count - 1)];
        }

        public static int IndexOf(LevelDefinition level)
        {
            return level == null ? -1 : Database.Levels.IndexOf(level);
        }

        public static void SetLevels(List<LevelDefinition> levels)
        {
            database = new LevelDatabase { Levels = levels ?? new List<LevelDefinition>() };
            foreach (var level in database.Levels)
            {
                level.EnsureCollections();
            }
        }

        public static void Reload()
        {
            database = Load();
        }

        public static void ResetToDefaults()
        {
            database = new LevelDatabase { Levels = LevelDefaults.Create() };
        }

        public static void Save()
        {
            var json = JsonUtility.ToJson(Database, true);
#if UNITY_EDITOR
            var directory = Path.Combine(Application.dataPath, "Resources", "Levels");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "levels.json"), json);
            UnityEditor.AssetDatabase.Refresh();
#else
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "levels.json"), json);
#endif
        }

        private static LevelDatabase Load()
        {
#if !UNITY_EDITOR
            var runtimePath = Path.Combine(Application.persistentDataPath, "levels.json");
            if (File.Exists(runtimePath))
            {
                var runtimeDatabase = Parse(File.ReadAllText(runtimePath));
                if (runtimeDatabase != null)
                {
                    return runtimeDatabase;
                }
            }
#endif
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset != null)
            {
                var storedDatabase = Parse(asset.text);
                if (storedDatabase != null)
                {
                    return storedDatabase;
                }
            }

            return new LevelDatabase { Levels = LevelDefaults.Create() };
        }

        private static LevelDatabase Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            var result = JsonUtility.FromJson<LevelDatabase>(json);
            if (result?.Levels == null || result.Levels.Count == 0)
            {
                return null;
            }

            foreach (var level in result.Levels)
            {
                level.EnsureCollections();
            }

            return result;
        }
    }
}
