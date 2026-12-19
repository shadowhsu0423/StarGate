using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G055
{
    public enum AffixError
    {
        None, InvalidInput, UnknownAffix, DuplicateAffix,
        ConflictGroup, MaterialMismatch, SourceMismatch, CapacityExceeded, WeightOverflow
    }

    public sealed class AffixRule
    {
        public string Id { get; private set; }
        public string ConflictGroup { get; private set; }
        public string[] AllowedMaterials { get; private set; }
        public string[] AllowedSources { get; private set; }
        public int Weight { get; private set; }
        public AffixRule(string id, string conflictGroup, string[] allowedMaterials, string[] allowedSources, int weight)
        {
            Id = id ?? string.Empty;
            ConflictGroup = conflictGroup ?? string.Empty;
            AllowedMaterials = Copy(allowedMaterials);
            AllowedSources = Copy(allowedSources);
            Weight = weight;
        }
        internal static string[] Copy(string[] src)
        {
            if (src == null || src.Length == 0) return new string[0];
            string[] dst = new string[src.Length];
            Array.Copy(src, dst, src.Length);
            return dst;
        }
    }

    public sealed class AffixEvalResult
    {
        public bool Ok { get; private set; }
        public AffixError Error { get; private set; }
        public string FailedAffixId { get; private set; }
        public string[] AppliedIds { get; private set; }
        public int TotalWeight { get; private set; }
        internal AffixEvalResult(bool ok, AffixError error, string failedId, string[] appliedIds, int totalWeight)
        {
            Ok = ok;
            Error = error;
            FailedAffixId = failedId ?? string.Empty;
            AppliedIds = AffixRule.Copy(appliedIds);
            TotalWeight = totalWeight;
        }
    }

    public static class AffixPool
    {
        public static AffixEvalResult TryApplyBatch(AffixRule[] catalog, string material, string source, int maxAffixes, string[] existingIds, string[] candidateIds)
        {
            string[] safeExisting = AffixRule.Copy(existingIds);
            if (catalog == null || string.IsNullOrWhiteSpace(material) || string.IsNullOrWhiteSpace(source) || maxAffixes < 0)
                return new AffixEvalResult(false, AffixError.InvalidInput, string.Empty, safeExisting, 0);
            Dictionary<string, AffixRule> map = new Dictionary<string, AffixRule>(StringComparer.Ordinal);
            for (int i = 0; i < catalog.Length; i++)
            {
                AffixRule r = catalog[i];
                if (r == null || string.IsNullOrWhiteSpace(r.Id) || r.Weight < 0 || map.ContainsKey(r.Id))
                    return new AffixEvalResult(false, AffixError.InvalidInput, r == null ? string.Empty : r.Id, safeExisting, 0);
                map.Add(r.Id, r);
            }
            List<string> working = new List<string>();
            HashSet<string> usedIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> usedGroups = new HashSet<string>(StringComparer.Ordinal);
            long weight = 0;
            for (int i = 0; i < safeExisting.Length; i++)
            {
                AffixError err = Add(map, safeExisting[i], null, null, maxAffixes, working, usedIds, usedGroups, ref weight);
                if (err != AffixError.None) return new AffixEvalResult(false, err, safeExisting[i], safeExisting, 0);
            }
            int baseWeight = (int)weight;
            string[] safeCandidates = AffixRule.Copy(candidateIds);
            for (int i = 0; i < safeCandidates.Length; i++)
            {
                AffixError err = Add(map, safeCandidates[i], material, source, maxAffixes, working, usedIds, usedGroups, ref weight);
                if (err != AffixError.None) return new AffixEvalResult(false, err, safeCandidates[i], safeExisting, baseWeight);
            }
            return new AffixEvalResult(true, AffixError.None, string.Empty, working.ToArray(), (int)weight);
        }

        public static AffixRule[] FilterCompatible(AffixRule[] catalog, string material, string source, int maxAffixes, string[] existingIds)
        {
            AffixEvalResult baseRes = TryApplyBatch(catalog, material, source, maxAffixes, existingIds, null);
            if (!baseRes.Ok || baseRes.AppliedIds.Length >= maxAffixes) return new AffixRule[0];
            List<AffixRule> list = new List<AffixRule>();
            for (int i = 0; i < catalog.Length; i++)
                if (TryApplyBatch(catalog, material, source, maxAffixes, existingIds, new string[] { catalog[i].Id }).Ok)
                    list.Add(catalog[i]);
            return list.ToArray();
        }

        private static AffixError Add(Dictionary<string, AffixRule> map, string id, string material, string source, int maxAffixes, List<string> working, HashSet<string> usedIds, HashSet<string> usedGroups, ref long weight)
        {
            if (string.IsNullOrWhiteSpace(id)) return AffixError.InvalidInput;
            AffixRule rule;
            if (!map.TryGetValue(id, out rule)) return AffixError.UnknownAffix;
            if (usedIds.Contains(id)) return AffixError.DuplicateAffix;
            if (working.Count >= maxAffixes) return AffixError.CapacityExceeded;
            if (!string.IsNullOrWhiteSpace(rule.ConflictGroup) && usedGroups.Contains(rule.ConflictGroup)) return AffixError.ConflictGroup;
            if (material != null && !Matches(rule.AllowedMaterials, material)) return AffixError.MaterialMismatch;
            if (source != null && !Matches(rule.AllowedSources, source)) return AffixError.SourceMismatch;
            if (weight + (long)rule.Weight > int.MaxValue) return AffixError.WeightOverflow;
            working.Add(id);
            usedIds.Add(id);
            if (!string.IsNullOrWhiteSpace(rule.ConflictGroup)) usedGroups.Add(rule.ConflictGroup);
            weight += rule.Weight;
            return AffixError.None;
        }

        private static bool Matches(string[] allowed, string value)
        {
            if (allowed == null || allowed.Length == 0) return true;
            for (int i = 0; i < allowed.Length; i++)
                if (string.Equals(allowed[i], value, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
