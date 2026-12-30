using HarmonyLib;
using System;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;

namespace SaleLoot
{
    [HarmonyPatch(typeof(SPInventoryVM), "InitializeInventory")]
    internal static class Patch_InitializeInventory
    {
        [HarmonyPostfix]
        private static void Postfix(SPInventoryVM __instance)
        {
            try { SaleLootLogic.OnInventoryReady(__instance, "InitializeInventory"); }
            catch (Exception ex) { SaleLootLog.Exc("Postfix_InitializeInventory", ex); }
        }
    }

    [HarmonyPatch(typeof(SPInventoryVM), "OnFinalize")]
    internal static class Patch_OnFinalize
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            try { SaleLootLogic.ClearPendingStage("SPInventoryVM.OnFinalize"); }
            catch (Exception ex) { SaleLootLog.Exc("Postfix_OnFinalize", ex); }
        }
    }
}
