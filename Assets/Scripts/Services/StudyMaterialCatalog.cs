using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    internal sealed class StudyMaterialCatalog
    {
        [Serializable]
        private sealed class Manifest
        {
            public string version;
            public bool developmentOnly;
            public List<Entry> items;
        }

        [Serializable]
        internal sealed class Entry
        {
            public string word;
            public string story;
            public string storyAudioResourcePath;
        }

        private readonly Dictionary<string, Entry> entries;

        public string Version { get; }
        public bool DevelopmentOnly { get; }
        public Entry this[string word] => entries[word.Trim()];

        private StudyMaterialCatalog(Manifest manifest, Dictionary<string, Entry> entries)
        {
            Version = manifest.version.Trim();
            DevelopmentOnly = manifest.developmentOnly;
            this.entries = entries;
        }

        public static AudioClip LoadStoryAudio(string resourcePath)
        {
            return string.IsNullOrWhiteSpace(resourcePath) ? null : Resources.Load<AudioClip>(resourcePath);
        }

        public static bool TryLoad(
            IReadOnlyList<WordEntry> pool, bool useTestMaterials, out StudyMaterialCatalog catalog, out string error)
        {
            catalog = null;
            var resourcePath = useTestMaterials ? "StudyMaterials/Test" : "StudyMaterials/Formal";
            var asset = Resources.Load<TextAsset>(resourcePath);
            Manifest manifest;
            try
            {
                manifest = asset == null ? null : JsonUtility.FromJson<Manifest>(asset.text);
            }
            catch (ArgumentException ex)
            {
                error = $"Invalid study material manifest {resourcePath}: {ex.Message}";
                return false;
            }

            if (manifest?.items == null || string.IsNullOrWhiteSpace(manifest.version) ||
                manifest.developmentOnly != useTestMaterials)
            {
                error = $"Missing or invalid study material manifest: {resourcePath}. Check its version and developmentOnly flag.";
                return false;
            }

            var entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in manifest.items)
            {
                if (string.IsNullOrWhiteSpace(entry?.word) || !entries.TryAdd(entry.word.Trim(), entry))
                {
                    error = $"Study material manifest {resourcePath} has an empty or duplicate word.";
                    return false;
                }
            }

            if (pool == null || pool.Count != 32 || entries.Count != pool.Count)
            {
                error = $"Study material manifest {resourcePath} must cover exactly the 32 pre-test words.";
                return false;
            }

            foreach (var word in pool)
            {
                if (!entries.TryGetValue(word.word.Trim(), out var entry) ||
                    string.IsNullOrWhiteSpace(entry.story) ||
                    (!useTestMaterials && entry.story.Contains("[TEST MATERIAL]")) ||
                    LoadStoryAudio(entry.storyAudioResourcePath) == null ||
                    (!useTestMaterials && string.Equals(entry.storyAudioResourcePath,
                        "StudyMaterials/TestStoryAudio", StringComparison.OrdinalIgnoreCase)))
                {
                    error = $"Missing story or usable local audio for {word.word} in {resourcePath}.";
                    return false;
                }

                if (!useTestMaterials && Resources.Load<Texture2D>(WordImageCatalog.BuildResourcePath(word.word)) == null)
                {
                    error = $"Missing formal word picture for {word.word}.";
                    return false;
                }
            }

            catalog = new StudyMaterialCatalog(manifest, entries);
            error = string.Empty;
            return true;
        }
    }
}
