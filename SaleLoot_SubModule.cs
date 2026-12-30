using HarmonyLib;
using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace SaleLoot
{
    public class SaleLootSubModule : MBSubModuleBase
    {
        private Harmony _harmony;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                _harmony = new Harmony("com.saleloot.patch");
                _harmony.PatchAll(typeof(SaleLootSubModule).Assembly);

                SaleLootLog.Clear();
                SaleLootLog.Write("==== SaleLoot submodule loaded ====");

                InformationManager.DisplayMessage(new InformationMessage("Sale Loot loaded.", Colors.Yellow));
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnSubModuleLoad", ex);
                try { InformationManager.DisplayMessage(new InformationMessage("Sale Loot load error: " + ex.Message, Colors.Red)); } catch { }
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
            try
            {
                SaleLootLog.Write("==== SaleLoot submodule unloaded ====");
                _harmony?.UnpatchAll("com.saleloot.patch");
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnSubModuleUnloaded", ex);
            }
        }

        protected override void OnGameStart(Game game, IGameStarter starterObject)
        {
            base.OnGameStart(game, starterObject);
            try
            {
                if (game.GameType is Campaign)
                {
                    var starter = (CampaignGameStarter)starterObject;
                    starter.AddBehavior(new SaleLootBehavior());
                    SaleLootLog.Write("SaleLootBehavior added.");
                }
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnGameStart", ex);
            }
        }
    }

    public class SaleLootBehavior : CampaignBehaviorBase
    {
        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        }

        public override void SyncData(IDataStore dataStore) { }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            try
            {
                string townText = new TextObject("{=SaleLoot_MenuOption}Sell Loot").ToString();
                starter.AddGameMenuOption(
                    "town",
                    "saleloot_sell_option",
                    townText,
                    OnTownMenuCondition,
                    OnMenuConsequence,
                    false, 4, false, null);

                string villageText = new TextObject("{=SaleLoot_VillageMenuOption}Buy Provisions").ToString();
                starter.AddGameMenuOption(
                    "village",
                    "saleloot_village_buy_option",
                    villageText,
                    OnVillageMenuCondition,
                    OnMenuConsequence,
                    false, 3, false, null);

                SaleLootLog.Write("Menu options registered on 'town' and 'village'.");
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnSessionLaunched", ex);
            }
        }

        private bool OnTownMenuCondition(MenuCallbackArgs args)
        {
            try
            {
                var settings = SaleLootSettings.Instance;
                if (settings == null || !settings.Enabled)
                    return false;

                var s = Settlement.CurrentSettlement;
                if (s == null || !s.IsTown || s.Town == null)
                    return false;

                args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                return true;
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnTownMenuCondition", ex);
                return false;
            }
        }

        private bool OnVillageMenuCondition(MenuCallbackArgs args)
        {
            try
            {
                var settings = SaleLootSettings.Instance;
                if (settings == null || !settings.Enabled || !settings.EnableFoodBuy)
                    return false;

                var s = Settlement.CurrentSettlement;
                if (s == null || !s.IsVillage || s.Village == null)
                    return false;

                args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                return true;
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnVillageMenuCondition", ex);
                return false;
            }
        }

        private void OnMenuConsequence(MenuCallbackArgs args)
        {
            try
            {
                var settings = SaleLootSettings.Instance;
                if (settings == null || !settings.Enabled) return;

                SaleLootLog.Write(">>> OnMenuConsequence: user clicked menu option.");
                SaleLootLogic.OpenTradeAndStage(Settlement.CurrentSettlement);
            }
            catch (Exception ex)
            {
                SaleLootLog.Exc("OnMenuConsequence", ex);
            }
        }
    }
}
