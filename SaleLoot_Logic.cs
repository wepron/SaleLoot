using Helpers;
using System;
using System.Collections;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace SaleLoot
{
    internal enum LootCategory
    {
        None,
        Weapon,
        Ammo,
        Armor,
        HorseArmor,
        Goods,
        Animal
    }

    internal static class SaleLootLogic
    {
        private class Candidate : IComparable
        {
            public SPItemVM VM;
            public int Price;
            public int MaxSellCount;
            public bool UsePriceFilter;
            public int MinProfitType;

            public int CompareTo(object obj)
            {
                if (obj is Candidate other)
                    return Price.CompareTo(other.Price);
                return 0;
            }
        }

        private class FoodEntry : IComparable
        {
            public SPItemVM VM;
            public string FoodKey;
            public int Count;
            public int Price;
            public int Reserved;
            public bool IsSellable;

            public int CompareTo(object obj)
            {
                if (obj is FoodEntry other)
                    return Price.CompareTo(other.Price);
                return 0;
            }
        }

        private class BuyCandidate : IComparable
        {
            public SPItemVM VM;
            public string FoodId;
            public int Price;
            public int ModeIndex;
            public int NeededUnits;

            public int CompareTo(object obj)
            {
                if (obj is BuyCandidate other)
                    return Price.CompareTo(other.Price);
                return 0;
            }
        }

        private static bool _pendingStage = false;
        private static string _pendingSettlementId = null;
        private static MethodInfo _processSellItemMethod = null;
        private static MethodInfo _processBuyItemMethod = null;
        private static FieldInfo _invLogicField = null;

        public static void ClearPendingStage(string reason)
        {
            if (_pendingStage)
            {
                SaleLootLog.Write("ClearPendingStage: reason=" + reason);
                _pendingStage = false;
                _pendingSettlementId = null;
            }
        }

        public static void OpenTradeAndStage(Settlement settlement)
        {
            try
            {
                var settings = SaleLootSettings.Instance;
                if (settings == null || !settings.Enabled)
                {
                    SaleLootLog.Write("OpenTradeAndStage: mod disabled, abort.");
                    return;
                }

                if (settlement == null || (!settlement.IsTown && !settlement.IsVillage))
                {
                    SaleLootLog.Write("OpenTradeAndStage: invalid settlement, abort.");
                    return;
                }

                _pendingStage = true;
                _pendingSettlementId = settlement.StringId;
                SaleLootLog.Write("OpenTradeAndStage: settlement=" + settlement.Name + " flag set, opening trade screen.");

                InventoryScreenHelper.ActivateTradeWithCurrentSettlement();
                SaleLootLog.Write("OpenTradeAndStage: trade screen opened.");
            }
            catch (Exception ex)
            {
                ClearPendingStage("exception in OpenTradeAndStage");
                SaleLootLog.Exc("OpenTradeAndStage", ex);
                Msg("SaleLoot error: " + ex.Message, SaleLootSettings.Instance);
            }
        }

        internal static void OnInventoryReady(SPInventoryVM vm, string caller)
        {
            try
            {
                if (!_pendingStage)
                {
                    SaleLootLog.Write("OnInventoryReady(" + caller + "): no pending stage, ignore.");
                    return;
                }
                if (vm == null)
                {
                    SaleLootLog.Write("OnInventoryReady(" + caller + "): vm null, ignore.");
                    return;
                }

                var s = SaleLootSettings.Instance;
                if (s == null || !s.Enabled)
                {
                    ClearPendingStage("mod disabled");
                    return;
                }

                var currentSettlement = Settlement.CurrentSettlement;
                if (currentSettlement == null || !string.Equals(currentSettlement.StringId, _pendingSettlementId, StringComparison.Ordinal))
                {
                    ClearPendingStage("settlement mismatch");
                    return;
                }

                int rightCount = -1;
                int leftCount = -1;
                try { rightCount = vm.RightItemListVM != null ? vm.RightItemListVM.Count : -1; } catch { }
                try { leftCount = vm.LeftItemListVM != null ? vm.LeftItemListVM.Count : -1; } catch { }

                int merchantGold = -1;
                try { merchantGold = vm.LeftInventoryOwnerGold; } catch { }

                var inv = TryGetInventoryLogic(vm);

                SaleLootLog.Write("OnInventoryReady(" + caller + "): rightCount=" + rightCount
                    + " leftCount=" + leftCount
                    + " LeftInventoryOwnerGold=" + merchantGold
                    + " inv=" + (inv != null ? "ok" : "null"));

                if (rightCount <= 0 && leftCount <= 0)
                {
                    SaleLootLog.Write("OnInventoryReady: both lists empty, waiting for next call.");
                    return;
                }
                if (merchantGold < 0)
                {
                    SaleLootLog.Write("OnInventoryReady: merchant gold < 0, waiting for next call.");
                    return;
                }

                ClearPendingStage("conditions met");
                SaleLootLog.Write("OnInventoryReady: conditions met, running ApplyTradeOperations.");

                ApplyTradeOperations(vm, inv, currentSettlement, merchantGold);
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnInventoryReady(" + caller + ")", ex);
            }
        }

        private static InventoryLogic TryGetInventoryLogic(SPInventoryVM vm)
        {
            try
            {
                if (_invLogicField == null)
                {
                    _invLogicField = typeof(SPInventoryVM).GetField(
                        "_inventoryLogic",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                }
                return _invLogicField?.GetValue(vm) as InventoryLogic;
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("TryGetInventoryLogic", ex);
                return null;
            }
        }

        private static int GetMinRequiredProfitType(int selectedIndex)
        {
            switch (selectedIndex)
            {
                case 1: return (int)SPItemVM.ProfitTypes.Default;     // 0
                case 2: return (int)SPItemVM.ProfitTypes.Profit;      // 1
                case 3: return (int)SPItemVM.ProfitTypes.HighProfit;  // 2
                default: return -99;
            }
        }

        private static float GetDailyFoodConsumption()
        {
            float dailyConsumption = 0f;
            try
            {
                if (MobileParty.MainParty != null)
                {
                    float fc = MobileParty.MainParty.FoodChange;
                    if (fc < 0f) dailyConsumption = -fc;
                }
            }
            catch { }

            if (dailyConsumption <= 0.01f && MobileParty.MainParty != null)
            {
                int healthy = MobileParty.MainParty.MemberRoster.TotalHealthyCount;
                dailyConsumption = Math.Max(0.05f, healthy * 0.05f);
            }

            return dailyConsumption > 0.01f ? dailyConsumption : 0.05f;
        }

        private static void ApplyTradeOperations(SPInventoryVM vm, InventoryLogic invLogic, Settlement settlement, int initialMerchantGold)
        {
            var settings = SaleLootSettings.Instance;
            if (settings == null || !settings.Enabled) return;

            bool isVillage = settlement != null && settlement.IsVillage;
            bool skipSelling = isVillage && settings.VillageBuyOnly;
            long soldValueTotal = 0;
            int soldUnitsTotal = 0;
            float soldWeightTotal = 0f;
            bool savedEntire = vm.IsEntireStackModifierActive;
            bool savedFive = vm.IsFiveStackModifierActive;
            vm.IsEntireStackModifierActive = false;
            vm.IsFiveStackModifierActive = false;
            try
            {
                if (!skipSelling)
                {
                    ApplyStagingSell(vm, invLogic, settings, initialMerchantGold, out soldUnitsTotal, out soldValueTotal, out soldWeightTotal);
                }
                else
                {
                    SaleLootLog.Write("ApplyTradeOperations: village buy-only mode active, skipping sell stage.");
                }
                long boughtValueTotal = 0;
                int boughtUnitsTotal = 0;
                if (settings.EnableFoodBuy)
                {
                    ApplyFoodBuying(vm, invLogic, settings, isVillage, soldValueTotal, soldWeightTotal, out boughtUnitsTotal, out boughtValueTotal);
                }
                if (soldUnitsTotal == 0 && boughtUnitsTotal == 0)
                {
                    if (skipSelling)
                        Msg("{=SaleLoot_Msg_NoFoodToBuy}No suitable provisions to buy.", settings);
                    else
                        Msg("{=SaleLoot_Msg_Nothing}No suitable loot to sell.", settings);
                }
            }
            finally
            {
                vm.IsEntireStackModifierActive = savedEntire;
                vm.IsFiveStackModifierActive = savedFive;
            }
        }
        // ============================================================
        //  STAGE 1: SELLING LOOT & SURPLUS
        // ============================================================


        // ============================================================
        //  STAGE 1: SELLING LOOT & SURPLUS
        // ============================================================
        private static void ApplyStagingSell(
        SPInventoryVM vm,
        InventoryLogic invLogic,
        SaleLootSettings settings,
        int initialMerchantGold,
        out int stagedUnits,
        out long stagedValue,
        out float stagedWeight)
        {
            stagedUnits = 0;
            stagedValue = 0;
            stagedWeight = 0f;
            try
            {
                if (vm == null || vm.RightItemListVM == null || vm.RightItemListVM.Count == 0) return;
                int goodsMinProfit = GetMinRequiredProfitType(settings.GoodsPriceCondition?.SelectedIndex ?? 0);
                int foodMinProfit = GetMinRequiredProfitType(settings.FoodPriceCondition?.SelectedIndex ?? 1);

                var lockedKeys = GetLockedKeys();
                if (_processSellItemMethod == null)
                {
                    _processSellItemMethod = typeof(SPInventoryVM).GetMethod(
                    "ProcessSellItem",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                }
                if (_processSellItemMethod == null)
                {
                    SaleLootLog.Write("ApplyStagingSell: could not resolve ProcessSellItem, abort.");
                    return;
                }

                int rejectedNotTransferable = 0;
                int rejectedLocked = 0;
                int rejectedNotMerch = 0;
                int rejectedTier = 0;
                int rejectedSmelting = 0;
                int rejectedProfit = 0;
                int rejectedFoodReserve = 0;
                int rejectedLockKey = 0;

                var candidates = new ArrayList();
                var allFoodEntries = new ArrayList();

                foreach (var itemVM in vm.RightItemListVM)
                {
                    if (itemVM == null) continue;
                    var eq = itemVM.ItemRosterElement.EquipmentElement;
                    var item = eq.Item;
                    if (item == null) continue;

                    if (item.IsFood)
                    {
                        int fCount = 0;
                        try { fCount = itemVM.ItemCount; } catch { }
                        if (fCount <= 0) continue;
                        int fPrice = 0;
                        try { fPrice = itemVM.ItemCost; } catch { }
                        bool isLocked = !itemVM.IsTransferable || itemVM.IsLocked || item.NotMerchandise || IsLocked(lockedKeys, itemVM.ItemRosterElement);
                        bool toggleEnabled = settings.EnableFood && settings.IsFoodIdEnabled(item.StringId);
                        string fKey = item.ItemCategory != null ? item.ItemCategory.StringId : item.StringId;
                        allFoodEntries.Add(new FoodEntry
                        {
                            VM = itemVM,
                            FoodKey = fKey ?? string.Empty,
                            Count = fCount,
                            Price = fPrice > 0 ? fPrice : 1,
                            Reserved = 0,
                            IsSellable = !isLocked && toggleEnabled && fPrice > 0
                        });
                        continue;
                    }

                    if (!itemVM.IsTransferable) { rejectedNotTransferable++; continue; }
                    if (itemVM.IsLocked) { rejectedLocked++; continue; }
                    if (item.NotMerchandise) { rejectedNotMerch++; continue; }

                    var cat = GetCategory(item);
                    if (cat == LootCategory.None) continue;

                    if (cat == LootCategory.Goods || cat == LootCategory.Animal)
                    {
                        if (!settings.EnableGoods) continue;
                        if (IsLocked(lockedKeys, itemVM.ItemRosterElement)) { rejectedLockKey++; continue; }
                        if (!settings.IsGoodsIdEnabled(item.StringId)) continue;
                        if (goodsMinProfit > -99 && itemVM.ProfitType < goodsMinProfit)
                        {
                            rejectedProfit++;
                            continue;
                        }
                        int goodsPrice = 0;
                        try { goodsPrice = itemVM.ItemCost; } catch { }
                        if (goodsPrice <= 0) continue;
                        int availGoods = 0;
                        try { availGoods = itemVM.ItemCount; } catch { }
                        if (availGoods <= 0) continue;

                        candidates.Add(new Candidate
                        {
                            VM = itemVM,
                            Price = goodsPrice,
                            MaxSellCount = availGoods,
                            UsePriceFilter = goodsMinProfit > -99,
                            MinProfitType = goodsMinProfit
                        });
                        continue;
                    }

                    if (IsLocked(lockedKeys, itemVM.ItemRosterElement)) { rejectedLockKey++; continue; }
                    int maxTier = GetMaxTier(cat, settings);
                    int itemTier = GetTierForUi(item);
                    bool passesTier = itemTier <= maxTier;
                    bool shouldSell = passesTier;

                    if (settings.EnableSmeltingFilter)
                    {
                        bool isSmeltable = TryGetSmeltingMaterials(item, out int[] materials);
                        if (isSmeltable)
                        {
                            bool hasDesiredMaterial = HasAnyCheckedMaterial(materials, settings);
                            if (hasDesiredMaterial && settings.ProtectCheckedMaterials)
                            {
                                shouldSell = false;
                                rejectedSmelting++;
                                continue;
                            }
                            if (!hasDesiredMaterial && !passesTier && settings.SellAboveTierIfNoMaterials)
                            {
                                shouldSell = true;
                            }
                        }
                    }

                    if (!shouldSell)
                    {
                        rejectedTier++;
                        continue;
                    }

                    int price = 0;
                    try { price = itemVM.ItemCost; } catch { }
                    if (price <= 0) continue;
                    int availEq = 0;
                    try { availEq = itemVM.ItemCount; } catch { }
                    if (availEq <= 0) continue;

                    candidates.Add(new Candidate
                    {
                        VM = itemVM,
                        Price = price,
                        MaxSellCount = availEq,
                        UsePriceFilter = false,
                        MinProfitType = -99
                    });
                }

                if (settings.EnableFood && allFoodEntries.Count > 0)
                {
                    EvaluateFoodSurplus(allFoodEntries, settings, foodMinProfit, candidates, ref rejectedFoodReserve, ref rejectedProfit);
                }

                if (candidates.Count == 0) return;
                candidates.Sort();

                foreach (object obj in candidates)
                {
                    var c = obj as Candidate;
                    if (c == null || c.VM == null) continue;

                    // Проверяем реальное золото города перед каждым предметом
                    if (vm.LeftInventoryOwnerGold <= 0) break;

                    int available = 0;
                    try { available = c.VM.ItemCount; } catch { }
                    int allowedCount = Math.Min(available, c.MaxSellCount);
                    if (allowedCount <= 0) continue;

                    var itemObj = c.VM.ItemRosterElement.EquipmentElement.Item;
                    float unitWeight = itemObj != null && itemObj.Weight > 0f ? itemObj.Weight : 0f;

                    int soldThisStack = 0;
                    long stackCost = 0;
                    bool stoppedByProfit = false;

                    while (soldThisStack < allowedCount && vm.LeftInventoryOwnerGold > 0)
                    {
                        int realGold = vm.LeftInventoryOwnerGold;
                        int curProfit = 0;
                        int curUnitPrice = 0;
                        try
                        {
                            curProfit = c.VM.ProfitType;
                            curUnitPrice = c.VM.ItemCost;
                        }
                        catch { }

                        if (c.UsePriceFilter && c.MinProfitType > -99 && curProfit < c.MinProfitType)
                        {
                            stoppedByProfit = true;
                            break;
                        }

                        if (curUnitPrice <= 0 || curUnitPrice > realGold)
                            break;

                        int remainingAllowed = allowedCount - soldThisStack;
                        int maxByBudget = Math.Min(remainingAllowed, realGold / curUnitPrice);
                        if (maxByBudget <= 0) break;

                        // Если фильтр цены включён и прибыль высокая — продаём по 10 шт., иначе по 1 шт.
                        // Без фильтра цены продаём сразу весь доступный по бюджету кусок (но если уйдём в минус — откатим и добьём по 1 шт.)
                        int step = (!c.UsePriceFilter)
                            ? maxByBudget
                            : ((maxByBudget > 20 && curProfit > c.MinProfitType) ? 10 : 1);

                        try
                        {
                            int goldBefore = vm.LeftInventoryOwnerGold;
                            c.VM.TransactionCount = step;
                            _processSellItemMethod.Invoke(vm, new object[] { c.VM, false });
                            int goldAfter = vm.LeftInventoryOwnerGold;
                            // ЗАЩИТА: если золото города ушло в минус — откатываем сделку!
                            if (goldAfter < 0)
                            {
                                c.VM.TransactionCount = step;
                                c.VM.ExecuteBuy(step);
                                // Если пытались продать пачку > 1 шт., пробуем продавать по 1 штуке в следующих итерациях
                                if (step > 1)
                                {
                                    // Чтобы не зациклиться, если даже 1 штука не влезает, продадим вручную по 1 шт.
                                    while (soldThisStack < allowedCount && vm.LeftInventoryOwnerGold > 0)
                                    {
                                        int gBeforeSingle = vm.LeftInventoryOwnerGold;
                                        if (c.VM.ItemCost <= 0 || c.VM.ItemCost > gBeforeSingle) break;
                                        c.VM.TransactionCount = 1;
                                        _processSellItemMethod.Invoke(vm, new object[] { c.VM, false });
                                        int gAfterSingle = vm.LeftInventoryOwnerGold;
                                        if (gAfterSingle < 0)
                                        {
                                            c.VM.ExecuteBuySingle();
                                            break;
                                        }
                                        soldThisStack += 1;
                                        stackCost += (gBeforeSingle - gAfterSingle);
                                    }
                                }
                                break;
                            }
                            long actualCost = goldBefore - goldAfter;
                            soldThisStack += step;
                            stackCost += actualCost;
                            // Проверка цвета прибыли после продажи 1 штуки
                            if (c.UsePriceFilter && c.MinProfitType > -99 && step == 1 && c.VM.ItemCount > 0 && c.VM.ProfitType < c.MinProfitType)
                            {
                                int gBeforeUndo = vm.LeftInventoryOwnerGold;
                                c.VM.ExecuteBuySingle();
                                int gAfterUndo = vm.LeftInventoryOwnerGold;
                                soldThisStack -= 1;
                                stackCost -= (gAfterUndo - gBeforeUndo);
                                stoppedByProfit = true;
                                break;
                            }
                        }
                        catch (Exception ex)
                        {
                            SaleLootLog.Exc("ApplyStagingSell step invoke", ex);
                            break;
                        }
                    }
                    if (soldThisStack > 0)
                    {
                        stagedUnits += soldThisStack;
                        stagedValue += stackCost;
                        stagedWeight += soldThisStack * unitWeight;
                    }
                    if (stoppedByProfit && soldThisStack < allowedCount)
                    {
                        rejectedProfit++;
                    }
                }
                if (stagedUnits > 0)
                {
                    Msg("{=SaleLoot_Msg_Staged}Staged {COUNT} items for sale ({GOLD} denars). Review and confirm in the trade window.",
                    settings,
                    "COUNT", stagedUnits.ToString(),
                    "GOLD", stagedValue.ToString());
                    SendSkippedSummary(
                    settings,
                    rejectedLocked + rejectedLockKey,
                    rejectedNotMerch + rejectedNotTransferable,
                    rejectedTier,
                    rejectedSmelting,
                    rejectedProfit,
                    rejectedFoodReserve);
                }
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("ApplyStagingSell", ex);
            }
        }







        // ============================================================
        //  STAGE 2: BUYING PROVISIONS
        // ============================================================
        private static void ApplyFoodBuying(
        SPInventoryVM vm,
        InventoryLogic invLogic,
        SaleLootSettings settings,
        bool isVillage,
        long pendingSellIncome,
        float freedSellWeight,
        out int boughtUnits,
        out long boughtValue)
        {
            boughtUnits = 0;
            boughtValue = 0;
            try
            {
                if (vm == null || vm.LeftItemListVM == null || vm.LeftItemListVM.Count == 0) return;
                if (_processBuyItemMethod == null)
                {
                    _processBuyItemMethod = typeof(ItemVM).GetMethod(
                    "ProcessBuyItem",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                }
                // Считаем доступное золото с учётом тумблера UseGoldReserve
                long playerGold = 0;
                try { playerGold = Hero.MainHero != null ? Hero.MainHero.Gold : 0; } catch { }
                long effectiveGold = playerGold + pendingSellIncome;
                long goldReserve = settings.UseGoldReserve ? settings.MinGoldReserve : 0;
                long spendableGold = effectiveGold - goldReserve;
                if (spendableGold <= 0)
                {
                    SaleLootLog.Write("ApplyFoodBuying: effectiveGold=" + effectiveGold + " <= goldReserve=" + goldReserve + ", skip buying.");
                    return;
                }
                // Считаем свободный вес с учётом тумблера UseInventoryWeightLimit и освобождённого от продажи веса
                float freeWeight = float.MaxValue;
                if (settings.UseInventoryWeightLimit)
                {
                    try
                    {
                        if (MobileParty.MainParty != null)
                        {
                            float capacity = MobileParty.MainParty.InventoryCapacity;
                            float currentWeight = Math.Max(0f, MobileParty.MainParty.TotalWeightCarried - freedSellWeight);
                            float maxAllowedWeight = capacity * (settings.MaxInventoryWeightPercent / 100f);
                            freeWeight = maxAllowedWeight - currentWeight;
                        }
                    }
                    catch { }
                    if (freeWeight <= 0.01f)
                    {
                        SaleLootLog.Write("ApplyFoodBuying: inventory weight limit reached (" + settings.MaxInventoryWeightPercent + "%), skip buying.");
                        return;
                    }
                }
                // Считаем, сколько каждого вида еды УЖЕ есть у игрока (после этапа продажи!)
                var ownedFoodById = new Hashtable(StringComparer.Ordinal);
                if (vm.RightItemListVM != null)
                {
                    foreach (var rItem in vm.RightItemListVM)
                    {
                        if (rItem == null) continue;
                        var it = rItem.ItemRosterElement.EquipmentElement.Item;
                        if (it == null || !it.IsFood) continue;
                        int cnt = 0;
                        try { cnt = rItem.ItemCount; } catch { }
                        if (cnt <= 0) continue;
                        string id = it.StringId ?? string.Empty;
                        int prev = ownedFoodById.Contains(id) ? (int)ownedFoodById[id] : 0;
                        ownedFoodById[id] = prev + cnt;
                    }
                }
                float dailyConsumption = GetDailyFoodConsumption();
                var buyCandidates = new ArrayList();
                foreach (var leftItemVM in vm.LeftItemListVM)
                {
                    if (leftItemVM == null || !leftItemVM.IsTransferable) continue;
                    var item = leftItemVM.ItemRosterElement.EquipmentElement.Item;
                    if (item == null || !item.IsFood || item.NotMerchandise) continue;
                    string id = item.StringId ?? string.Empty;
                    if (!settings.TryGetFoodBuyRule(id, out int modeIndex, out int targetDays))
                        continue;
                    if (isVillage && settings.VillageIgnorePrice)
                        modeIndex = 1;
                    int targetUnits = (int)Math.Ceiling(dailyConsumption * targetDays);
                    int alreadyOwned = ownedFoodById.Contains(id) ? (int)ownedFoodById[id] : 0;
                    int needed = targetUnits - alreadyOwned;
                    if (needed <= 0) continue;
                    int availableAtMerchant = 0;
                    try { availableAtMerchant = leftItemVM.ItemCount; } catch { }
                    if (availableAtMerchant <= 0) continue;
                    int unitPrice = 0;
                    try { unitPrice = leftItemVM.ItemCost; } catch { }
                    if (unitPrice <= 0) continue;
                    if (!PassesBuyPriceCondition(leftItemVM, item, unitPrice, modeIndex))
                        continue;
                    buyCandidates.Add(new BuyCandidate
                    {
                        VM = leftItemVM,
                        FoodId = id,
                        Price = unitPrice,
                        ModeIndex = modeIndex,
                        NeededUnits = Math.Min(needed, availableAtMerchant)
                    });
                }
                if (buyCandidates.Count == 0) return;
                buyCandidates.Sort();
                foreach (object obj in buyCandidates)
                {
                    var bc = obj as BuyCandidate;
                    if (bc == null || bc.VM == null) continue;
                    if (spendableGold <= 0 || (settings.UseInventoryWeightLimit && freeWeight <= 0.01f)) break;
                    var item = bc.VM.ItemRosterElement.EquipmentElement.Item;
                    float unitWeight = item != null && item.Weight > 0f ? item.Weight : 1f;
                    int maxByWeight = settings.UseInventoryWeightLimit
                    ? (int)Math.Floor(freeWeight / unitWeight)
                    : int.MaxValue;
                    if (maxByWeight <= 0) continue;
                    int limitUnits = Math.Min(bc.NeededUnits, maxByWeight);
                    int boughtThisStack = 0;
                    long stackCost = 0;
                    while (boughtThisStack < limitUnits && spendableGold > 0 && (!settings.UseInventoryWeightLimit || freeWeight >= unitWeight))
                    {
                        int curUnitPrice = 0;
                        try { curUnitPrice = bc.VM.ItemCost; } catch { }
                        if (curUnitPrice <= 0 || curUnitPrice > spendableGold) break;
                        if (!PassesBuyPriceCondition(bc.VM, item, curUnitPrice, bc.ModeIndex))
                            break;
                        int remainingUnits = limitUnits - boughtThisStack;
                        int maxByGold = (int)Math.Min((long)remainingUnits, spendableGold / curUnitPrice);
                        int maxByW = settings.UseInventoryWeightLimit
                        ? (int)Math.Floor(freeWeight / unitWeight)
                        : int.MaxValue;
                        int maxStep = Math.Min(maxByGold, maxByW);
                        if (maxStep <= 0) break;
                        int step = (maxStep > 20 && bc.ModeIndex >= 3 && bc.VM.ProfitType >= 2) ? 10 : 1;
                        try
                        {
                            long stepCost = (long)step * curUnitPrice;
                            if (invLogic != null)
                            {
                                try
                                {
                                    int exact = invLogic.GetItemTotalPrice(bc.VM.ItemRosterElement, step, out _, true);
                                    if (exact > 0) stepCost = exact;
                                }
                                catch { }
                            }
                            if (stepCost > spendableGold)
                            {
                                step = 1;
                                stepCost = curUnitPrice;
                                if (stepCost > spendableGold) break;
                            }
                            bc.VM.TransactionCount = step;
                            if (_processBuyItemMethod != null)
                                _processBuyItemMethod.Invoke(null, new object[] { bc.VM, false });
                            else
                                bc.VM.ExecuteBuy(step);
                            boughtThisStack += step;
                            stackCost += stepCost;
                            spendableGold -= stepCost;
                            if (settings.UseInventoryWeightLimit)
                                freeWeight -= (step * unitWeight);
                            if (step == 1)
                            {
                                int nextPrice = 0;
                                try { nextPrice = bc.VM.ItemCost; } catch { }
                                if (nextPrice > 0 && !PassesBuyPriceCondition(bc.VM, item, nextPrice, bc.ModeIndex))
                                {
                                    bc.VM.ExecuteSellSingle();
                                    boughtThisStack -= 1;
                                    stackCost -= stepCost;
                                    spendableGold += stepCost;
                                    if (settings.UseInventoryWeightLimit)
                                        freeWeight += unitWeight;
                                    break;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            SaleLootLog.Exc("ApplyFoodBuying step invoke", ex);
                            break;
                        }
                    }
                    if (boughtThisStack > 0)
                    {
                        boughtUnits += boughtThisStack;
                        boughtValue += stackCost;
                        SaleLootLog.Write("  [food-buy] " + bc.VM.ItemDescription + ": bought " + boughtThisStack + " units for " + stackCost + " denars");
                    }
                }
                if (boughtUnits > 0)
                {
                    Msg("{=SaleLoot_Msg_BoughtFood}Staged {COUNT} provisions to buy ({GOLD} denars).",
                    settings,
                    "COUNT", boughtUnits.ToString(),
                    "GOLD", boughtValue.ToString());
                }
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("ApplyFoodBuying", ex);
            }
        }
        private static bool PassesBuyPriceCondition(SPItemVM itemVM, ItemObject item, int currentUnitPrice, int modeIndex)
        {
            if (itemVM == null || item == null || currentUnitPrice <= 0) return false;
            if (modeIndex == 1)
            {
                int baseMarketValue = item.Value > 0 ? item.Value : 1;
                return currentUnitPrice <= baseMarketValue * 2;
            }
            int minProfit = GetMinRequiredProfitType(modeIndex - 1);
            return itemVM.ProfitType >= minProfit;
        }
        // ============================================================
        //  SMART CHAT SUMMARY
        // ============================================================
        private static void SendSkippedSummary(
        SaleLootSettings settings,
        int lockedCount,
        int notForSaleCount,
        int overTierCount,
        int smeltingCount,
        int profitCount,
        int foodReserveCount)
        {
            if (settings != null && !settings.ShowMessages) return;
            var parts = new ArrayList();
            if (lockedCount > 0)
                parts.Add(FormatPart("{=SaleLoot_Skip_Locked}{N} locked", lockedCount));
            if (notForSaleCount > 0)
                parts.Add(FormatPart("{=SaleLoot_Skip_NotForSale}{N} not-for-sale", notForSaleCount));
            if (overTierCount > 0)
                parts.Add(FormatPart("{=SaleLoot_Skip_OverTier}{N} over tier", overTierCount));
            if (smeltingCount > 0)
                parts.Add(FormatPart("{=SaleLoot_Skip_Smelt}{N} for smelting", smeltingCount));
            if (profitCount > 0)
                parts.Add(FormatPart("{=SaleLoot_Skip_Profit}{N} low profit", profitCount));
            if (foodReserveCount > 0)
                parts.Add(FormatPart("{=SaleLoot_Skip_Food}{N} food reserve", foodReserveCount));
            if (parts.Count == 0) return;
            var joined = string.Join(", ", (string[])parts.ToArray(typeof(string)));
            Msg("{=SaleLoot_Msg_SkippedDynamic}Skipped: {DETAILS}.", settings, "DETAILS", joined);
        }
        private static string FormatPart(string template, int count)
        {
            var to = new TextObject(template);
            to.SetTextVariable("N", count.ToString());
            return to.ToString();
        }
        // ============================================================
        //  FOOD SURPLUS EVALUATION
        // ============================================================
        private static void EvaluateFoodSurplus(
        ArrayList allFoodEntries,
        SaleLootSettings settings,
        int foodMinProfit,
        ArrayList candidates,
        ref int rejectedFoodReserve,
        ref int rejectedProfit)
        {
            try
            {
                float dailyConsumption = GetDailyFoodConsumption();
                int requiredTotalFood = (int)Math.Ceiling(dailyConsumption * settings.KeepFoodDays);
                allFoodEntries.Sort();
                int protectedTypesGoal = settings.KeepFoodVarietyCount;
                int minPerType = settings.MinPerFoodType;
                var protectedCategories = new Hashtable(StringComparer.Ordinal);
                if (protectedTypesGoal > 0 && minPerType > 0)
                {
                    for (int i = allFoodEntries.Count - 1; i >= 0; i--)
                    {
                        var fe = allFoodEntries[i] as FoodEntry;
                        if (fe == null || fe.Count <= 0) continue;
                        if (!protectedCategories.Contains(fe.FoodKey))
                        {
                            if (protectedCategories.Count >= protectedTypesGoal)
                                continue;
                            protectedCategories[fe.FoodKey] = 0;
                        }
                        int alreadyReservedForKey = (int)protectedCategories[fe.FoodKey];
                        int needForKey = minPerType - alreadyReservedForKey;
                        if (needForKey > 0)
                        {
                            int take = Math.Min(fe.Count - fe.Reserved, needForKey);
                            if (take > 0)
                            {
                                fe.Reserved += take;
                                protectedCategories[fe.FoodKey] = alreadyReservedForKey + take;
                            }
                        }
                    }
                }
                int currentReservedTotal = 0;
                for (int i = 0; i < allFoodEntries.Count; i++)
                {
                    var fe = allFoodEntries[i] as FoodEntry;
                    if (fe != null) currentReservedTotal += fe.Reserved;
                }
                int extraNeededForDays = requiredTotalFood - currentReservedTotal;
                if (extraNeededForDays > 0)
                {
                    for (int i = 0; i < allFoodEntries.Count && extraNeededForDays > 0; i++)
                    {
                        var fe = allFoodEntries[i] as FoodEntry;
                        if (fe == null) continue;
                        int free = fe.Count - fe.Reserved;
                        if (free > 0)
                        {
                            int take = Math.Min(free, extraNeededForDays);
                            fe.Reserved += take;
                            extraNeededForDays -= take;
                        }
                    }
                }
                for (int i = 0; i < allFoodEntries.Count; i++)
                {
                    var fe = allFoodEntries[i] as FoodEntry;
                    if (fe == null || fe.VM == null) continue;
                    int surplus = fe.Count - fe.Reserved;
                    if (fe.Reserved > 0 && fe.IsSellable)
                    {
                        rejectedFoodReserve++;
                    }
                    if (!fe.IsSellable || surplus <= 0) continue;
                    if (foodMinProfit > -99 && fe.VM.ProfitType < foodMinProfit)
                    {
                        rejectedProfit++;
                        continue;
                    }
                    candidates.Add(new Candidate
                    {
                        VM = fe.VM,
                        Price = fe.Price,
                        MaxSellCount = surplus,
                        UsePriceFilter = foodMinProfit > -99,
                        MinProfitType = foodMinProfit
                    });
                }
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("EvaluateFoodSurplus", ex);
            }
        }
        // ============================================================
        //  SMELTING / CATEGORY / TIER / LOCKS
        // ============================================================
        private static bool TryGetSmeltingMaterials(ItemObject item, out int[] materials)
        {
            materials = null;
            if (item == null) return false;
            try
            {
                var smithingModel = Campaign.Current?.Models?.SmithingModel;
                if (smithingModel == null) return false;
                materials = smithingModel.GetSmeltingOutputForItem(item);
                if (materials == null || materials.Length < 8) return false;
                for (int i = 0; i <= 7; i++)
                {
                    if (materials[i] > 0)
                        return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("TryGetSmeltingMaterials", ex);
                return false;
            }
        }
        private static bool HasAnyCheckedMaterial(int[] materials, SaleLootSettings s)
        {
            if (materials == null || materials.Length < 8 || s == null) return false;
            if (s.SmeltCrudeIron && materials[1] > 0) return true;
            if (s.SmeltWroughtIron && materials[2] > 0) return true;
            if (s.SmeltIron && materials[3] > 0) return true;
            if (s.SmeltSteel && materials[4] > 0) return true;
            if (s.SmeltFineSteel && materials[5] > 0) return true;
            if (s.SmeltThamaskeneSteel && materials[6] > 0) return true;
            if (s.SmeltHardwood && materials[7] > 0) return true;
            return false;
        }
        private static LootCategory GetCategory(ItemObject item)
        {
            if (item == null) return LootCategory.None;
            var t = item.ItemType;
            switch (t)
            {
                case ItemObject.ItemTypeEnum.OneHandedWeapon:
                case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                case ItemObject.ItemTypeEnum.Polearm:
                    return LootCategory.Weapon;
                case ItemObject.ItemTypeEnum.Bow:
                case ItemObject.ItemTypeEnum.Crossbow:
                case ItemObject.ItemTypeEnum.Arrows:
                case ItemObject.ItemTypeEnum.Bolts:
                case ItemObject.ItemTypeEnum.Thrown:
                case ItemObject.ItemTypeEnum.Shield:
                case ItemObject.ItemTypeEnum.Sling:
                case ItemObject.ItemTypeEnum.SlingStones:
                case ItemObject.ItemTypeEnum.Pistol:
                case ItemObject.ItemTypeEnum.Musket:
                case ItemObject.ItemTypeEnum.Bullets:
                    return LootCategory.Ammo;
                case ItemObject.ItemTypeEnum.HeadArmor:
                case ItemObject.ItemTypeEnum.BodyArmor:
                case ItemObject.ItemTypeEnum.ChestArmor:
                case ItemObject.ItemTypeEnum.LegArmor:
                case ItemObject.ItemTypeEnum.HandArmor:
                case ItemObject.ItemTypeEnum.Cape:
                    return LootCategory.Armor;
                case ItemObject.ItemTypeEnum.HorseHarness:
                    return LootCategory.HorseArmor;
                case ItemObject.ItemTypeEnum.Goods:
                    return LootCategory.Goods;
                case ItemObject.ItemTypeEnum.Animal:
                    return LootCategory.Animal;
            }
            switch (t.ToString())
            {
                case "OneHandedWeapon":
                case "TwoHandedWeapon":
                case "Polearm":
                    return LootCategory.Weapon;
                case "Bow":
                case "Crossbow":
                case "Arrows":
                case "Bolts":
                case "Thrown":
                case "Shield":
                case "Sling":
                case "SlingStones":
                case "Pistol":
                case "Musket":
                case "Bullets":
                    return LootCategory.Ammo;
                case "HeadArmor":
                case "BodyArmor":
                case "ChestArmor":
                case "LegArmor":
                case "HandArmor":
                case "Cape":
                    return LootCategory.Armor;
                case "HorseHarness":
                case "HorseArmor":
                    return LootCategory.HorseArmor;
                case "Goods":
                    return LootCategory.Goods;
                case "Animal":
                    return LootCategory.Animal;
                default:
                    return LootCategory.None;
            }
        }
        private static int GetTierForUi(ItemObject item)
        {
            if (item == null) return 0;
            try
            {
                string s = item.Tier.ToString();
                if (s.Length > 4 && s.StartsWith("Tier", StringComparison.Ordinal) && int.TryParse(s.Substring(4), out int n))
                    return n;
                return (int)item.Tier + 1;
            }
            catch
            {
                try { return (int)item.Tier + 1; } catch { return 0; }
            }
        }
        private static int GetMaxTier(LootCategory cat, SaleLootSettings s)
        {
            if (s == null) return -1;
            switch (cat)
            {
                case LootCategory.Weapon: return s.MaxWeaponTier;
                case LootCategory.Ammo: return s.MaxAmmoTier;
                case LootCategory.Armor: return s.MaxArmorTier;
                case LootCategory.HorseArmor: return s.MaxHorseArmorTier;
                case LootCategory.Goods:
                case LootCategory.Animal: return int.MaxValue;
                default: return -1;
            }
        }
        private static Hashtable GetLockedKeys()
        {
            var set = new Hashtable(StringComparer.Ordinal);
            try
            {
                var campaign = Campaign.Current;
                if (campaign == null) return set;
                var getBehaviorGeneric = typeof(Campaign).GetMethod("GetCampaignBehavior", Type.EmptyTypes);
                if (getBehaviorGeneric == null) return set;
                var getTrackerMethod = getBehaviorGeneric.MakeGenericMethod(typeof(IViewDataTracker));
                var tracker = getTrackerMethod.Invoke(campaign, null);
                if (tracker == null) return set;
                var mi = tracker.GetType().GetMethod("InventoryGetLocks")
                ?? tracker.GetType().GetMethod("GetInventoryLocks");
                if (mi == null) return set;
                var ids = mi.Invoke(tracker, null) as IEnumerable;
                if (ids == null) return set;
                foreach (var id in ids)
                {
                    if (id is string str && !string.IsNullOrWhiteSpace(str))
                        set[str] = true;
                }
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("GetLockedKeys", ex);
            }
            return set;
        }
        private static bool IsLocked(Hashtable keys, ItemRosterElement e)
        {
            if (keys == null || keys.Count == 0) return false;
            try
            {
                var item = e.EquipmentElement.Item;
                if (item == null) return false;
                string baseKey = item.StringId ?? string.Empty;
                string modId = e.EquipmentElement.ItemModifier?.StringId;
                string modKey = baseKey + (modId ?? string.Empty);
                return keys.Contains(baseKey) || (modKey.Length > 0 && keys.Contains(modKey));
            }
            catch
            {
                return false;
            }
        }
        private static void Msg(string text, SaleLootSettings settings, params string[] keyValues)
        {
            try
            {
                var to = new TextObject(text);
                if (keyValues != null)
                {
                    for (int i = 0; i + 1 < keyValues.Length; i += 2)
                        to.SetTextVariable(keyValues[i], keyValues[i + 1]);
                }
                string final = to.ToString();
                SaleLootLog.Write("[CHAT] " + final);
                if (settings != null && !settings.ShowMessages) return;
                InformationManager.DisplayMessage(new InformationMessage(final, Colors.Yellow));
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("Msg", ex);
            }
        }
    }
}