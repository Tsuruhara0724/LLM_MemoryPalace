using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace MemPalaceLLM
{
    // No prompts, generated text, participant IDs or credentials are retained here.
    public static class ClaudeCostLedger
    {
        [Serializable] private class Usage
        {
            public long input_tokens;
            public long output_tokens;
            public long cache_creation_input_tokens;
            public long cache_read_input_tokens;
        }
        [Serializable] private class Envelope
        {
            public string type;
            public string model;
            public Usage usage;
        }
        [Serializable] private class Entry
        {
            public string utc, testRun, model;
            public long httpStatus, inputTokens, outputTokens, cacheWriteTokens, cacheReadTokens;
            public bool priceKnown;
            public double estimatedUsd, runEstimatedUsd;
        }

        private static string runId = Guid.NewGuid().ToString("N");
        private static double total;
        private static int unpriced;
        public static double RunEstimatedUsd => total;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginRun()
        {
            runId = Guid.NewGuid().ToString("N");
            total = 0;
            unpriced = 0;
        }

        public static double EstimateHaikuUsd(long input, long output, long cacheWrite, long cacheRead)
        {
            // Haiku 4.5 standard USD/MTok, verified 2026-11-18.
            // We do not request caching; if a gateway adds writes, use the conservative 1h rate.
            return (input + output * 5d + cacheWrite * 2d + cacheRead * 0.1d) / 1000000d;
        }

        public static void Record(string json, long status)
        {
            Envelope response;
            try { response = JsonUtility.FromJson<Envelope>(json ?? ""); }
            catch (Exception) { response = null; }
            if (response?.type != "message" || response.usage == null)
            {
                unpriced++;
                Debug.LogWarning("[Claude cost] No usage returned; charge unknown, not counted as $0.");
                return;
            }
            var u = response.usage;
            var known = response.model != null && response.model.StartsWith("claude-haiku-4-5", StringComparison.Ordinal);
            var cost = known ? EstimateHaikuUsd(u.input_tokens, u.output_tokens,
                u.cache_creation_input_tokens, u.cache_read_input_tokens) : 0d;
            if (!known) unpriced++;
            total += cost;
            var entry = new Entry
            {
                utc = DateTime.UtcNow.ToString("o"), testRun = runId, model = response.model,
                httpStatus = status, inputTokens = u.input_tokens, outputTokens = u.output_tokens,
                cacheWriteTokens = u.cache_creation_input_tokens, cacheReadTokens = u.cache_read_input_tokens,
                priceKnown = known, estimatedUsd = cost, runEstimatedUsd = total
            };
            var amount = known ? "$" + cost.ToString("F6", CultureInfo.InvariantCulture) : "unknown model price";
            Debug.Log($"[Claude cost] {response.model}: input={u.input_tokens}, output={u.output_tokens}, " +
                $"call estimate={amount}; this Play test=${total.ToString("F6", CultureInfo.InvariantCulture)} USD; " +
                $"unpriced calls={unpriced}. Billing statement is authoritative.");
            try
            {
                var directory = Path.Combine(Application.persistentDataPath, "ApiCosts");
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, "claude-usage.jsonl"), JsonUtility.ToJson(entry) + Environment.NewLine);
            }
            catch (Exception ex) { Debug.LogWarning("[Claude cost] Could not save usage ledger: " + ex.GetType().Name); }
        }
    }
}
