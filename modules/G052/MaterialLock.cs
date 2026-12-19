using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G052
{
    public enum LockReason { None = 0, ManualLock = 1, AutoRarity = 2 }
    public enum CraftCheckStatus { Allowed = 0, InvalidInput = 1, Overflow = 2, InsufficientStock = 3, BlockedByBatchProtection = 4, BlockedByMaterialLock = 5 }

    public sealed class MaterialLockConfig
    {
        public readonly int AutoProtectRarityTier;
        public readonly int BatchCountThreshold;
        public readonly bool AllowSingleCraftConfirm;
        public MaterialLockConfig(int autoProtectRarityTier, int batchCountThreshold, bool allowSingleCraftConfirm)
        {
            if (autoProtectRarityTier < 0) throw new ArgumentOutOfRangeException("autoProtectRarityTier");
            if (batchCountThreshold < 2) throw new ArgumentOutOfRangeException("batchCountThreshold");
            AutoProtectRarityTier = autoProtectRarityTier;
            BatchCountThreshold = batchCountThreshold;
            AllowSingleCraftConfirm = allowSingleCraftConfirm;
        }
    }

    public struct CraftIngredient
    {
        public readonly string ItemKey;
        public readonly int RarityTier;
        public readonly int PerUnitCount;
        public CraftIngredient(string itemKey, int rarityTier, int perUnitCount)
        {
            ItemKey = itemKey;
            RarityTier = rarityTier;
            PerUnitCount = perUnitCount;
        }
    }

    public sealed class CraftCheckResult
    {
        public readonly CraftCheckStatus Status;
        public readonly string BlockedItemKey;
        public readonly LockReason Reason;
        public readonly Dictionary<string, int> Consumed;
        public CraftCheckResult(CraftCheckStatus status, string blockedItemKey, LockReason reason, Dictionary<string, int> consumed)
        {
            Status = status;
            BlockedItemKey = blockedItemKey ?? string.Empty;
            Reason = reason;
            Consumed = consumed ?? new Dictionary<string, int>(StringComparer.Ordinal);
        }
    }

    public sealed class MaterialLockState
    {
        private readonly MaterialLockConfig config;
        private readonly Dictionary<string, int> stock = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> manualLocks = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> autoExemptions = new HashSet<string>(StringComparer.Ordinal);
        public MaterialLockState(MaterialLockConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            this.config = config;
        }
        public bool AddStock(string itemKey, int amount)
        {
            if (string.IsNullOrWhiteSpace(itemKey) || amount <= 0) return false;
            int current;
            stock.TryGetValue(itemKey, out current);
            if ((long)current + (long)amount > int.MaxValue) return false;
            stock[itemKey] = current + amount;
            return true;
        }
        public int GetStock(string itemKey)
        {
            int current;
            return string.IsNullOrWhiteSpace(itemKey) ? 0 : (stock.TryGetValue(itemKey, out current) ? current : 0);
        }
        public bool SetManualLock(string itemKey, bool locked)
        {
            if (string.IsNullOrWhiteSpace(itemKey)) return false;
            if (locked) { autoExemptions.Remove(itemKey); manualLocks.Add(itemKey); }
            else { manualLocks.Remove(itemKey); autoExemptions.Add(itemKey); }
            return true;
        }
        public LockReason GetProtection(string itemKey, int rarityTier)
        {
            if (string.IsNullOrWhiteSpace(itemKey) || rarityTier < 0) return LockReason.None;
            if (manualLocks.Contains(itemKey)) return LockReason.ManualLock;
            if (rarityTier >= config.AutoProtectRarityTier && !autoExemptions.Contains(itemKey)) return LockReason.AutoRarity;
            return LockReason.None;
        }
        public CraftCheckResult TryConsumeForCraft(IList<CraftIngredient> ingredients, int batchCount, bool confirmRareUse)
        {
            if (ingredients == null || ingredients.Count == 0 || batchCount <= 0) return new CraftCheckResult(CraftCheckStatus.InvalidInput, string.Empty, LockReason.None, null);
            Dictionary<string, int> required = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> maxRarity = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < ingredients.Count; i++)
            {
                CraftIngredient ing = ingredients[i];
                if (string.IsNullOrWhiteSpace(ing.ItemKey) || ing.RarityTier < 0 || ing.PerUnitCount <= 0) return new CraftCheckResult(CraftCheckStatus.InvalidInput, ing.ItemKey, LockReason.None, null);
                long need = (long)ing.PerUnitCount * (long)batchCount;
                int prev;
                required.TryGetValue(ing.ItemKey, out prev);
                if (need > int.MaxValue || (long)prev + need > int.MaxValue) return new CraftCheckResult(CraftCheckStatus.Overflow, ing.ItemKey, LockReason.None, null);
                required[ing.ItemKey] = prev + (int)need;
                int prevTier;
                if (!maxRarity.TryGetValue(ing.ItemKey, out prevTier) || ing.RarityTier > prevTier) maxRarity[ing.ItemKey] = ing.RarityTier;
            }
            bool isBatch = batchCount >= config.BatchCountThreshold;
            foreach (KeyValuePair<string, int> kv in required)
            {
                LockReason reason = GetProtection(kv.Key, maxRarity[kv.Key]);
                if (reason != LockReason.None)
                {
                    if (isBatch) return new CraftCheckResult(CraftCheckStatus.BlockedByBatchProtection, kv.Key, reason, null);
                    if (reason == LockReason.ManualLock || !config.AllowSingleCraftConfirm || !confirmRareUse) return new CraftCheckResult(CraftCheckStatus.BlockedByMaterialLock, kv.Key, reason, null);
                }
                if (GetStock(kv.Key) < kv.Value) return new CraftCheckResult(CraftCheckStatus.InsufficientStock, kv.Key, LockReason.None, null);
            }
            foreach (KeyValuePair<string, int> kv in required) stock[kv.Key] = stock[kv.Key] - kv.Value;
            return new CraftCheckResult(CraftCheckStatus.Allowed, string.Empty, LockReason.None, required);
        }
    }
}
