using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using System;
using TaleWorlds.Localization;

namespace SaleLoot
{
    // ВАЖНО: замени [SaleLootSettings] на угловые скобки
    public class SaleLootSettings : AttributeGlobalSettings<SaleLootSettings>
    {
        public override string Id => "SaleLoot.Settings";
        public override string DisplayName => new TextObject("{=SaleLoot_ModName}Sale Loot").ToString();
        public override string FolderName => "SaleLoot";
        public override string FormatType => "json2";

        private static string[] CreateSellPriceOptions()
        {
            return new string[]
            {
                "{=SaleLoot_PriceMode_Any}Any price",
                "{=SaleLoot_PriceMode_NotLoss}Not below average (white / green)",
                "{=SaleLoot_PriceMode_Profit}Above average (green)",
                "{=SaleLoot_PriceMode_HighProfit}High profit only (bright green)"
            };
        }

        private static string[] CreateBuyPriceOptions()
        {
            return new string[]
            {
                "{=SaleLoot_BuyMode_Disabled}Do not buy",
                "{=SaleLoot_BuyMode_Any}Any price (up to 2x market)",
                "{=SaleLoot_BuyMode_NotLoss}Not above average (white / green)",
                "{=SaleLoot_BuyMode_Profit}Below average (green)",
                "{=SaleLoot_BuyMode_HighProfit}Bargain only (bright green)"
            };
        }

        // ============================================================
        //  TIERS & GENERAL (GroupOrder = 0)
        // ============================================================

        private bool _enabled = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyBool("{=SaleLoot_Enabled_Name}Enable mod", Order = -1,
            RequireRestart = false, IsToggle = true,
            HintText = "{=SaleLoot_Enabled_Hint}Turn the mod on or off. When off, the 'Sell Loot' menu option is hidden and nothing else happens.")]
        public bool Enabled
        {
            get => _enabled;
            set { if (_enabled != value) { _enabled = value; OnPropertyChanged(nameof(Enabled)); } }
        }

        private int _maxWeaponTier = 4;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyInteger("{=SaleLoot_MaxWeaponTier_Name}Max weapon tier", 1, 6, "0", Order = 0,
            RequireRestart = false,
            HintText = "{=SaleLoot_MaxWeaponTier_Hint}Weapons of this tier and below will be sold. Weapons above will be kept.")]
        public int MaxWeaponTier
        {
            get => Clamp(_maxWeaponTier, 1, 6);
            set { int v = Clamp(value, 1, 6); if (_maxWeaponTier != v) { _maxWeaponTier = v; OnPropertyChanged(nameof(MaxWeaponTier)); } }
        }

        private int _maxAmmoTier = 4;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyInteger("{=SaleLoot_MaxAmmoTier_Name}Max ammo tier", 1, 6, "0", Order = 1,
            RequireRestart = false,
            HintText = "{=SaleLoot_MaxAmmoTier_Hint}Bows, crossbows, arrows, bolts, thrown weapons and shields of this tier and below will be sold.")]
        public int MaxAmmoTier
        {
            get => Clamp(_maxAmmoTier, 1, 6);
            set { int v = Clamp(value, 1, 6); if (_maxAmmoTier != v) { _maxAmmoTier = v; OnPropertyChanged(nameof(MaxAmmoTier)); } }
        }

        private int _maxArmorTier = 4;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyInteger("{=SaleLoot_MaxArmorTier_Name}Max armor tier", 1, 6, "0", Order = 2,
            RequireRestart = false,
            HintText = "{=SaleLoot_MaxArmorTier_Hint}Armor of this tier and below will be sold. Armor above will be kept.")]
        public int MaxArmorTier
        {
            get => Clamp(_maxArmorTier, 1, 6);
            set { int v = Clamp(value, 1, 6); if (_maxArmorTier != v) { _maxArmorTier = v; OnPropertyChanged(nameof(MaxArmorTier)); } }
        }

        private int _maxHorseArmorTier = 4;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyInteger("{=SaleLoot_MaxHorseArmorTier_Name}Max horse armor tier", 1, 6, "0", Order = 3,
            RequireRestart = false,
            HintText = "{=SaleLoot_MaxHorseArmorTier_Hint}Horse armor / harness of this tier and below will be sold. Above will be kept.")]
        public int MaxHorseArmorTier
        {
            get => Clamp(_maxHorseArmorTier, 1, 6);
            set { int v = Clamp(value, 1, 6); if (_maxHorseArmorTier != v) { _maxHorseArmorTier = v; OnPropertyChanged(nameof(MaxHorseArmorTier)); } }
        }

        private bool _showMessages = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyBool("{=SaleLoot_ShowMessages_Name}Chat Messages", Order = 10,
            RequireRestart = false,
            HintText = "{=SaleLoot_ShowMessages_Hint}Show SaleLoot results in the in-game chat.")]
        public bool ShowMessages
        {
            get => _showMessages;
            set { if (_showMessages != value) { _showMessages = value; OnPropertyChanged(nameof(ShowMessages)); } }
        }

        private bool _verboseLog = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Tiers}Tiers", GroupOrder = 0)]
        [SettingPropertyBool("{=SaleLoot_VerboseLog_Name}Verbose log file", Order = 11,
            RequireRestart = false,
            HintText = "{=SaleLoot_VerboseLog_Hint}Write every step to Configs/SaleLoot/saleloot.log. Very verbose. For diagnostics.")]
        public bool VerboseLog
        {
            get => _verboseLog;
            set { if (_verboseLog != value) { _verboseLog = value; OnPropertyChanged(nameof(VerboseLog)); } }
        }

        // ============================================================
        //  SMELTING MATERIALS (GroupOrder = 1)
        // ============================================================

        private bool _enableSmeltingFilter = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_EnableSmelting_Name}Enable smelting materials filter", Order = -3,
            RequireRestart = false, IsToggle = true)]
        public bool EnableSmeltingFilter
        {
            get => _enableSmeltingFilter;
            set { if (_enableSmeltingFilter != value) { _enableSmeltingFilter = value; OnPropertyChanged(nameof(EnableSmeltingFilter)); } }
        }

        private bool _protectCheckedMaterials = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_ProtectSmelting_Name}Keep items giving checked materials", Order = -2,
            RequireRestart = false,
            HintText = "{=SaleLoot_ProtectSmelting_Hint}Keep an item of any tier if smelting it yields at least one checked material.")]
        public bool ProtectCheckedMaterials
        {
            get => _protectCheckedMaterials;
            set { if (_protectCheckedMaterials != value) { _protectCheckedMaterials = value; OnPropertyChanged(nameof(ProtectCheckedMaterials)); } }
        }

        private bool _sellAboveTierIfNoMaterials = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_SellNoMaterials_Name}Sell items of any tier without checked materials", Order = -1,
            RequireRestart = false,
            HintText = "{=SaleLoot_SellNoMaterials_Hint}Sell a smeltable item of any tier if smelting it yields none of the checked materials.")]
        public bool SellAboveTierIfNoMaterials
        {
            get => _sellAboveTierIfNoMaterials;
            set { if (_sellAboveTierIfNoMaterials != value) { _sellAboveTierIfNoMaterials = value; OnPropertyChanged(nameof(SellAboveTierIfNoMaterials)); } }
        }

        private bool _smeltHardwood = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Wood_Name}Hardwood", Order = 0, RequireRestart = false)]
        public bool SmeltHardwood { get => _smeltHardwood; set { if (_smeltHardwood != value) { _smeltHardwood = value; OnPropertyChanged(nameof(SmeltHardwood)); } } }

        private bool _smeltCrudeIron = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Iron1_Name}Crude Iron", Order = 1, RequireRestart = false)]
        public bool SmeltCrudeIron { get => _smeltCrudeIron; set { if (_smeltCrudeIron != value) { _smeltCrudeIron = value; OnPropertyChanged(nameof(SmeltCrudeIron)); } } }

        private bool _smeltWroughtIron = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Iron2_Name}Wrought Iron", Order = 2, RequireRestart = false)]
        public bool SmeltWroughtIron { get => _smeltWroughtIron; set { if (_smeltWroughtIron != value) { _smeltWroughtIron = value; OnPropertyChanged(nameof(SmeltWroughtIron)); } } }

        private bool _smeltIron = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Iron3_Name}Iron", Order = 3, RequireRestart = false)]
        public bool SmeltIron { get => _smeltIron; set { if (_smeltIron != value) { _smeltIron = value; OnPropertyChanged(nameof(SmeltIron)); } } }

        private bool _smeltSteel = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Iron4_Name}Steel", Order = 4, RequireRestart = false)]
        public bool SmeltSteel { get => _smeltSteel; set { if (_smeltSteel != value) { _smeltSteel = value; OnPropertyChanged(nameof(SmeltSteel)); } } }
        private bool _smeltFineSteel = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Iron5_Name}Fine Steel", Order = 5, RequireRestart = false)]
        public bool SmeltFineSteel { get => _smeltFineSteel; set { if (_smeltFineSteel != value) { _smeltFineSteel = value; OnPropertyChanged(nameof(SmeltFineSteel)); } } }
        private bool _smeltThamaskeneSteel = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Smelting}Smelting", GroupOrder = 1)]
        [SettingPropertyBool("{=SaleLoot_Smelt_Iron6_Name}Thamaskene Steel", Order = 6, RequireRestart = false)]
        public bool SmeltThamaskeneSteel { get => _smeltThamaskeneSteel; set { if (_smeltThamaskeneSteel != value) { _smeltThamaskeneSteel = value; OnPropertyChanged(nameof(SmeltThamaskeneSteel)); } } }
        // ============================================================
        //  GOODS + ANIMALS (GroupOrder = 2)
        // ============================================================
        private bool _enableGoods = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_EnableGoods_Name}Sell goods", Order = -2,
        RequireRestart = false, IsToggle = true,
        HintText = "{=SaleLoot_EnableGoods_Hint}Turn on or off the whole Goods section. When off, no goods are ever sold, regardless of individual toggles.")]
        public bool EnableGoods
        {
            get => _enableGoods;
            set { if (_enableGoods != value) { _enableGoods = value; OnPropertyChanged(nameof(EnableGoods)); } }
        }
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _goodsPriceCondition = new Dropdown<string>(CreateSellPriceOptions(), selectedIndex: 2);
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyDropdown("{=SaleLoot_GoodsPriceMode_Name}Price condition", Order = -1,
        RequireRestart = false,
        HintText = "{=SaleLoot_GoodsPriceMode_Hint}Minimum profit color required to sell checked goods. Requires the Trade perk 'Appraiser' (level 25) to evaluate market prices; without it, all prices are treated as average.")]
        public Dropdown<string> GoodsPriceCondition
        {
            get => _goodsPriceCondition;
            set { if (_goodsPriceCondition != value) { _goodsPriceCondition = value; OnPropertyChanged(nameof(GoodsPriceCondition)); } }
        }
        private bool _goodWool = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_wool_Name}Wool", Order = 0, RequireRestart = false)]
        public bool GoodWool { get => _goodWool; set { if (_goodWool != value) { _goodWool = value; OnPropertyChanged(nameof(GoodWool)); } } }
        private bool _goodSilver = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_silver_Name}Silver Ore", Order = 1, RequireRestart = false)]
        public bool GoodSilver { get => _goodSilver; set { if (_goodSilver != value) { _goodSilver = value; OnPropertyChanged(nameof(GoodSilver)); } } }
        private bool _goodJewelry = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_jewelry_Name}Jewelry", Order = 2, RequireRestart = false)]
        public bool GoodJewelry { get => _goodJewelry; set { if (_goodJewelry != value) { _goodJewelry = value; OnPropertyChanged(nameof(GoodJewelry)); } } }
        private bool _goodSalt = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_salt_Name}Salt", Order = 3, RequireRestart = false)]
        public bool GoodSalt { get => _goodSalt; set { if (_goodSalt != value) { _goodSalt = value; OnPropertyChanged(nameof(GoodSalt)); } } }
        private bool _goodSpice = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_spice_Name}Spice", Order = 4, RequireRestart = false)]
        public bool GoodSpice { get => _goodSpice; set { if (_goodSpice != value) { _goodSpice = value; OnPropertyChanged(nameof(GoodSpice)); } } }
        private bool _goodCotton = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_cotton_Name}Raw Silk", Order = 5, RequireRestart = false)]
        public bool GoodCotton { get => _goodCotton; set { if (_goodCotton != value) { _goodCotton = value; OnPropertyChanged(nameof(GoodCotton)); } } }
        private bool _goodFlax = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_flax_Name}Flax", Order = 6, RequireRestart = false)]
        public bool GoodFlax { get => _goodFlax; set { if (_goodFlax != value) { _goodFlax = value; OnPropertyChanged(nameof(GoodFlax)); } } }
        private bool _goodClay = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_clay_Name}Clay", Order = 7, RequireRestart = false)]
        public bool GoodClay { get => _goodClay; set { if (_goodClay != value) { _goodClay = value; OnPropertyChanged(nameof(GoodClay)); } } }
        private bool _goodPottery = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_pottery_Name}Pottery", Order = 8, RequireRestart = false)]
        public bool GoodPottery { get => _goodPottery; set { if (_goodPottery != value) { _goodPottery = value; OnPropertyChanged(nameof(GoodPottery)); } } }
        private bool _goodLinen = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_linen_Name}Linen", Order = 9, RequireRestart = false)]
        public bool GoodLinen { get => _goodLinen; set { if (_goodLinen != value) { _goodLinen = value; OnPropertyChanged(nameof(GoodLinen)); } } }
        private bool _goodLeather = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_leather_Name}Leather", Order = 10, RequireRestart = false)]
        public bool GoodLeather { get => _goodLeather; set { if (_goodLeather != value) { _goodLeather = value; OnPropertyChanged(nameof(GoodLeather)); } } }
        private bool _goodVelvet = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_velvet_Name}Velvet", Order = 11, RequireRestart = false)]
        public bool GoodVelvet { get => _goodVelvet; set { if (_goodVelvet != value) { _goodVelvet = value; OnPropertyChanged(nameof(GoodVelvet)); } } }
        private bool _goodWine = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_wine_Name}Wine", Order = 12, RequireRestart = false)]
        public bool GoodWine { get => _goodWine; set { if (_goodWine != value) { _goodWine = value; OnPropertyChanged(nameof(GoodWine)); } } }
        private bool _goodOil = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_oil_Name}Oil", Order = 13, RequireRestart = false)]
        public bool GoodOil { get => _goodOil; set { if (_goodOil != value) { _goodOil = value; OnPropertyChanged(nameof(GoodOil)); } } }
        private bool _goodFur = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_fur_Name}Fur", Order = 14, RequireRestart = false)]
        public bool GoodFur { get => _goodFur; set { if (_goodFur != value) { _goodFur = value; OnPropertyChanged(nameof(GoodFur)); } } }
        private bool _goodHardwood = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_hardwood_Name}Hardwood", Order = 15, RequireRestart = false)]
        public bool GoodHardwood { get => _goodHardwood; set { if (_goodHardwood != value) { _goodHardwood = value; OnPropertyChanged(nameof(GoodHardwood)); } } }
        private bool _goodCharcoal = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_charcoal_Name}Charcoal", Order = 16, RequireRestart = false)]
        public bool GoodCharcoal { get => _goodCharcoal; set { if (_goodCharcoal != value) { _goodCharcoal = value; OnPropertyChanged(nameof(GoodCharcoal)); } } }
        private bool _goodIronOre = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_iron_ore_Name}Iron Ore", Order = 17, RequireRestart = false)]
        public bool GoodIronOre { get => _goodIronOre; set { if (_goodIronOre != value) { _goodIronOre = value; OnPropertyChanged(nameof(GoodIronOre)); } } }
        private bool _goodIron = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_iron_Name}Iron", Order = 18, RequireRestart = false)]
        public bool GoodIron { get => _goodIron; set { if (_goodIron != value) { _goodIron = value; OnPropertyChanged(nameof(GoodIron)); } } }
        private bool _goodSteel = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_steel_Name}Steel", Order = 19, RequireRestart = false)]
        public bool GoodSteel { get => _goodSteel; set { if (_goodSteel != value) { _goodSteel = value; OnPropertyChanged(nameof(GoodSteel)); } } }
        private bool _goodFineSteel = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_fine_steel_Name}Fine Steel", Order = 20, RequireRestart = false)]
        public bool GoodFineSteel { get => _goodFineSteel; set { if (_goodFineSteel != value) { _goodFineSteel = value; OnPropertyChanged(nameof(GoodFineSteel)); } } }
        private bool _goodThamaskeneSteel = false;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_thamaskene_steel_Name}Thamaskene Steel", Order = 21, RequireRestart = false)]
        public bool GoodThamaskeneSteel { get => _goodThamaskeneSteel; set { if (_goodThamaskeneSteel != value) { _goodThamaskeneSteel = value; OnPropertyChanged(nameof(GoodThamaskeneSteel)); } } }
        private bool _goodHides = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_hides_Name}Hides", Order = 22, RequireRestart = false)]
        public bool GoodHides { get => _goodHides; set { if (_goodHides != value) { _goodHides = value; OnPropertyChanged(nameof(GoodHides)); } } }
        private bool _goodPlanks = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_planks_Name}Planks", Order = 23, RequireRestart = false)]
        public bool GoodPlanks { get => _goodPlanks; set { if (_goodPlanks != value) { _goodPlanks = value; OnPropertyChanged(nameof(GoodPlanks)); } } }
        private bool _goodFelt = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_felt_Name}Felt", Order = 24, RequireRestart = false)]
        public bool GoodFelt { get => _goodFelt; set { if (_goodFelt != value) { _goodFelt = value; OnPropertyChanged(nameof(GoodFelt)); } } }
        private bool _goodTools = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_tools_Name}Tools", Order = 25, RequireRestart = false)]
        public bool GoodTools { get => _goodTools; set { if (_goodTools != value) { _goodTools = value; OnPropertyChanged(nameof(GoodTools)); } } }
        private bool _goodSheep = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_sheep_Name}Sheep", Order = 26, RequireRestart = false)]
        public bool GoodSheep { get => _goodSheep; set { if (_goodSheep != value) { _goodSheep = value; OnPropertyChanged(nameof(GoodSheep)); } } }
        private bool _goodCow = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_cow_Name}Cow", Order = 27, RequireRestart = false)]
        public bool GoodCow { get => _goodCow; set { if (_goodCow != value) { _goodCow = value; OnPropertyChanged(nameof(GoodCow)); } } }
        private bool _goodHog = true;
        [SettingPropertyGroup("{=SaleLoot_Group_Goods}Goods", GroupOrder = 2)]
        [SettingPropertyBool("{=SaleLoot_Good_hog_Name}Hog", Order = 28, RequireRestart = false)]
        public bool GoodHog { get => _goodHog; set { if (_goodHog != value) { _goodHog = value; OnPropertyChanged(nameof(GoodHog)); } } }
        // ============================================================
        //  FOOD: SELL (GroupOrder = 3)
        // ============================================================
        private bool _enableFood = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_EnableFood_Name}Sell surplus food", Order = -5,
        RequireRestart = false, IsToggle = true)]
        public bool EnableFood
        {
            get => _enableFood;
            set { if (_enableFood != value) { _enableFood = value; OnPropertyChanged(nameof(EnableFood)); } }
        }
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _foodPriceCondition = new Dropdown<string>(CreateSellPriceOptions(), selectedIndex: 2);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyDropdown("{=SaleLoot_GoodsPriceMode_Name}Price condition", Order = -4,
        RequireRestart = false,
        HintText = "{=SaleLoot_GoodsPriceMode_Hint}Minimum profit color required to sell checked food. Requires the Trade perk 'Appraiser' (level 25) to evaluate market prices; without it, all prices are treated as average.")]
        public Dropdown<string> FoodPriceCondition
        {
            get => _foodPriceCondition;
            set { if (_foodPriceCondition != value) { _foodPriceCondition = value; OnPropertyChanged(nameof(FoodPriceCondition)); } }
        }
        private int _keepFoodDays = 50;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyInteger("{=SaleLoot_KeepFoodDays_Name}Keep food for (days)", 1, 1000, "0", Order = -3,
        RequireRestart = false,
        HintText = "{=SaleLoot_KeepFoodDays_Hint}Minimum total food reserve calculated from your party's current daily consumption.")]
        public int KeepFoodDays
        {
            get => Clamp(_keepFoodDays, 1, 1000);
            set { int v = Clamp(value, 1, 1000); if (_keepFoodDays != v) { _keepFoodDays = v; OnPropertyChanged(nameof(KeepFoodDays)); } }
        }
        private int _keepFoodVarietyCount = 9;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyInteger("{=SaleLoot_KeepFoodVariety_Name}Keep food variety (types)", 1, 9, "0", Order = -2,
        RequireRestart = false,
        HintText = "{=SaleLoot_KeepFoodVariety_Hint}How many distinct food types to protect in your inventory for morale and Steward XP (prioritizes rarer/pricier foods).")]
        public int KeepFoodVarietyCount
        {
            get => Clamp(_keepFoodVarietyCount, 1, 9);
            set { int v = Clamp(value, 1, 9); if (_keepFoodVarietyCount != v) { _keepFoodVarietyCount = v; OnPropertyChanged(nameof(KeepFoodVarietyCount)); } }
        }
        private int _minPerFoodType = 50;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyInteger("{=SaleLoot_MinPerFoodType_Name}Minimum per protected food type", 0, 1000, "0", Order = -1,
        RequireRestart = false,
        HintText = "{=SaleLoot_MinPerFoodType_Hint}Minimum amount to keep for each protected food type.")]
        public int MinPerFoodType
        {
            get => Clamp(_minPerFoodType, 0, 1000);
            set { int v = Clamp(value, 0, 1000); if (_minPerFoodType != v) { _minPerFoodType = v; OnPropertyChanged(nameof(MinPerFoodType)); } }
        }
        private bool _foodGrain = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_grain_Name}Grain", Order = 0, RequireRestart = false)]
        public bool FoodGrain { get => _foodGrain; set { if (_foodGrain != value) { _foodGrain = value; OnPropertyChanged(nameof(FoodGrain)); } } }
        private bool _foodFish = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_fish_Name}Fish", Order = 1, RequireRestart = false)]
        public bool FoodFish { get => _foodFish; set { if (_foodFish != value) { _foodFish = value; OnPropertyChanged(nameof(FoodFish)); } } }
        private bool _foodMeat = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_meat_Name}Meat", Order = 2, RequireRestart = false)]
        public bool FoodMeat { get => _foodMeat; set { if (_foodMeat != value) { _foodMeat = value; OnPropertyChanged(nameof(FoodMeat)); } } }
        private bool _foodBeer = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_beer_Name}Beer", Order = 3, RequireRestart = false)]
        public bool FoodBeer { get => _foodBeer; set { if (_foodBeer != value) { _foodBeer = value; OnPropertyChanged(nameof(FoodBeer)); } } }
        private bool _foodCheese = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_cheese_Name}Cheese", Order = 4, RequireRestart = false)]
        public bool FoodCheese { get => _foodCheese; set { if (_foodCheese != value) { _foodCheese = value; OnPropertyChanged(nameof(FoodCheese)); } } }
        private bool _foodButter = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_butter_Name}Butter", Order = 5, RequireRestart = false)]
        public bool FoodButter { get => _foodButter; set { if (_foodButter != value) { _foodButter = value; OnPropertyChanged(nameof(FoodButter)); } } }
        private bool _foodGrape = false;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_grape_Name}Grapes", Order = 6, RequireRestart = false)]
        public bool FoodGrape { get => _foodGrape; set { if (_foodGrape != value) { _foodGrape = value; OnPropertyChanged(nameof(FoodGrape)); } } }
        private bool _foodOlives = false;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_olives_Name}Olives", Order = 7, RequireRestart = false)]
        public bool FoodOlives { get => _foodOlives; set { if (_foodOlives != value) { _foodOlives = value; OnPropertyChanged(nameof(FoodOlives)); } } }
        private bool _foodDateFruit = false;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodSell}Food: Sell", GroupOrder = 3)]
        [SettingPropertyBool("{=SaleLoot_Food_date_fruit_Name}Date Fruit", Order = 8, RequireRestart = false)]
        public bool FoodDateFruit { get => _foodDateFruit; set { if (_foodDateFruit != value) { _foodDateFruit = value; OnPropertyChanged(nameof(FoodDateFruit)); } } }
        // ============================================================
        //  FOOD: BUY (GroupOrder = 4)
        // ============================================================
        private bool _enableFoodBuy = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyBool("{=SaleLoot_EnableFoodBuy_Name}Buy provisions", Order = -12,
        RequireRestart = false, IsToggle = true)]
        public bool EnableFoodBuy
        {
            get => _enableFoodBuy;
            set { if (_enableFoodBuy != value) { _enableFoodBuy = value; OnPropertyChanged(nameof(EnableFoodBuy)); } }
        }
        private bool _useGoldReserve = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyBool("{=SaleLoot_UseGoldReserve_Name}Keep minimum gold reserve", Order = -11,
        RequireRestart = false,
        HintText = "{=SaleLoot_UseGoldReserve_Hint}Enable or disable the minimum gold reserve limit when auto-buying provisions.")]
        public bool UseGoldReserve
        {
            get => _useGoldReserve;
            set { if (_useGoldReserve != value) { _useGoldReserve = value; OnPropertyChanged(nameof(UseGoldReserve)); } }
        }
        private int _minGoldReserve = 100000;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_MinGoldReserve_Name}Do not buy if gold is below", 0, 1000000, "0", Order = -10,
        RequireRestart = false,
        HintText = "{=SaleLoot_MinGoldReserve_Hint}Keep at least this amount of denars in your treasury when auto-buying provisions.")]
        public int MinGoldReserve
        {
            get => Clamp(_minGoldReserve, 0, 1000000);
            set { int v = Clamp(value, 0, 1000000); if (_minGoldReserve != v) { _minGoldReserve = v; OnPropertyChanged(nameof(MinGoldReserve)); } }
        }
        private bool _useInventoryWeightLimit = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyBool("{=SaleLoot_UseInvWeight_Name}Limit buying by inventory weight", Order = -9,
        RequireRestart = false,
        HintText = "{=SaleLoot_UseInvWeight_Hint}Enable or disable stopping provision purchases when your inventory approaches carrying capacity.")]
        public bool UseInventoryWeightLimit
        {
            get => _useInventoryWeightLimit;
            set { if (_useInventoryWeightLimit != value) { _useInventoryWeightLimit = value; OnPropertyChanged(nameof(UseInventoryWeightLimit)); } }
        }
        private int _maxInventoryWeightPercent = 100;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_MaxInvWeight_Name}Max inventory load when buying (%)", 10, 100, "0", Order = -8,
        RequireRestart = false,
        HintText = "{=SaleLoot_MaxInvWeight_Hint}Stop buying provisions once your party inventory reaches this percentage of its carrying capacity.")]
        public int MaxInventoryWeightPercent
        {
            get => Clamp(_maxInventoryWeightPercent, 10, 100);
            set { int v = Clamp(value, 10, 100); if (_maxInventoryWeightPercent != v) { _maxInventoryWeightPercent = v; OnPropertyChanged(nameof(MaxInventoryWeightPercent)); } }
        }
        private bool _villageBuyOnly = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyBool("{=SaleLoot_VillageBuyOnly_Name}In villages, only buy provisions", Order = -7,
        RequireRestart = false,
        HintText = "{=SaleLoot_VillageBuyOnly_Hint}When clicking the mod option in a village, skip selling loot so village notables keep their gold and power.")]
        public bool VillageBuyOnly
        {
            get => _villageBuyOnly;
            set { if (_villageBuyOnly != value) { _villageBuyOnly = value; OnPropertyChanged(nameof(VillageBuyOnly)); } }
        }
        private bool _villageIgnorePrice = true;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy", GroupOrder = 4)]
        [SettingPropertyBool("{=SaleLoot_VillageIgnorePrice_Name}In villages, buy at any price (up to 2x market)", Order = -6,
        RequireRestart = false,
        HintText = "{=SaleLoot_VillageIgnorePrice_Hint}Ignore profit color condition in villages for enabled food items, while still capping purchase price at 2x base market value.")]
        public bool VillageIgnorePrice
        {
            get => _villageIgnorePrice;
            set { if (_villageIgnorePrice != value) { _villageIgnorePrice = value; OnPropertyChanged(nameof(VillageIgnorePrice)); } }
        }
        // --- 1. Grain ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyGrainMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_grain_Name}Grain", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value to prevent overpaying during sieges or famine. Profit colors require Trade perk 'Caravan Master' (25) or 'Market Dealer' (100).")]
        public Dropdown<string> BuyGrainMode { get => _buyGrainMode; set { if (_buyGrainMode != value) { _buyGrainMode = value; OnPropertyChanged(nameof(BuyGrainMode)); } } }
        private int _buyGrainDays = 50;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_grain_Name}Grain", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false,
        HintText = "{=SaleLoot_BuyDays_Hint}Target stock of this food type calculated from your party's current daily consumption.")]
        public int BuyGrainDays { get => Clamp(_buyGrainDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyGrainDays != v) { _buyGrainDays = v; OnPropertyChanged(nameof(BuyGrainDays)); } } }
        // --- 2. Fish ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyFishMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_fish_Name}Fish", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value to prevent overpaying during sieges or famine.")]
        public Dropdown<string> BuyFishMode { get => _buyFishMode; set { if (_buyFishMode != value) { _buyFishMode = value; OnPropertyChanged(nameof(BuyFishMode)); } } }
        private int _buyFishDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_fish_Name}Fish", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyFishDays { get => Clamp(_buyFishDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyFishDays != v) { _buyFishDays = v; OnPropertyChanged(nameof(BuyFishDays)); } } }
        // --- 3. Meat ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyMeatMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_meat_Name}Meat", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyMeatMode { get => _buyMeatMode; set { if (_buyMeatMode != value) { _buyMeatMode = value; OnPropertyChanged(nameof(BuyMeatMode)); } } }
        private int _buyMeatDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_meat_Name}Meat", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyMeatDays { get => Clamp(_buyMeatDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyMeatDays != v) { _buyMeatDays = v; OnPropertyChanged(nameof(BuyMeatDays)); } } }
        // --- 4. Beer ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyBeerMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_beer_Name}Beer", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyBeerMode { get => _buyBeerMode; set { if (_buyBeerMode != value) { _buyBeerMode = value; OnPropertyChanged(nameof(BuyBeerMode)); } } }
        private int _buyBeerDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_beer_Name}Beer", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyBeerDays { get => Clamp(_buyBeerDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyBeerDays != v) { _buyBeerDays = v; OnPropertyChanged(nameof(BuyBeerDays)); } } }
        // --- 5. Cheese ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyCheeseMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_cheese_Name}Cheese", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyCheeseMode { get => _buyCheeseMode; set { if (_buyCheeseMode != value) { _buyCheeseMode = value; OnPropertyChanged(nameof(BuyCheeseMode)); } } }
        private int _buyCheeseDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_cheese_Name}Cheese", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyCheeseDays { get => Clamp(_buyCheeseDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyCheeseDays != v) { _buyCheeseDays = v; OnPropertyChanged(nameof(BuyCheeseDays)); } } }
        // --- 6. Butter ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyButterMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_butter_Name}Butter", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyButterMode { get => _buyButterMode; set { if (_buyButterMode != value) { _buyButterMode = value; OnPropertyChanged(nameof(BuyButterMode)); } } }
        private int _buyButterDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_butter_Name}Butter", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyButterDays { get => Clamp(_buyButterDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyButterDays != v) { _buyButterDays = v; OnPropertyChanged(nameof(BuyButterDays)); } } }
        // --- 7. Grapes ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyGrapeMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 3);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_grape_Name}Grapes", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyGrapeMode { get => _buyGrapeMode; set { if (_buyGrapeMode != value) { _buyGrapeMode = value; OnPropertyChanged(nameof(BuyGrapeMode)); } } }
        private int _buyGrapeDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_grape_Name}Grapes", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyGrapeDays { get => Clamp(_buyGrapeDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyGrapeDays != v) { _buyGrapeDays = v; OnPropertyChanged(nameof(BuyGrapeDays)); } } }
        // --- 8. Olives ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyOlivesMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 1);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_olives_Name}Olives", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyOlivesMode { get => _buyOlivesMode; set { if (_buyOlivesMode != value) { _buyOlivesMode = value; OnPropertyChanged(nameof(BuyOlivesMode)); } } }
        private int _buyOlivesDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_olives_Name}Olives", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyOlivesDays { get => Clamp(_buyOlivesDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyOlivesDays != v) { _buyOlivesDays = v; OnPropertyChanged(nameof(BuyOlivesDays)); } } }
        // --- 9. Date Fruit ---
        // ВАЖНО: замени [string] на угловые скобки
        private Dropdown<string> _buyDateFruitMode = new Dropdown<string>(CreateBuyPriceOptions(), selectedIndex: 1);
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_date_fruit_Name}Date Fruit", GroupOrder = 4)]
        [SettingPropertyDropdown("{=SaleLoot_BuyMode_Name}Price condition", Order = 0, RequireRestart = false,
        HintText = "{=SaleLoot_BuyMode_Hint}Condition to buy this food. 'Any price' is capped at 2x base market value.")]
        public Dropdown<string> BuyDateFruitMode { get => _buyDateFruitMode; set { if (_buyDateFruitMode != value) { _buyDateFruitMode = value; OnPropertyChanged(nameof(BuyDateFruitMode)); } } }
        private int _buyDateFruitDays = 20;
        [SettingPropertyGroup("{=SaleLoot_Group_FoodBuy}Food: Buy/{=SaleLoot_Food_date_fruit_Name}Date Fruit", GroupOrder = 4)]
        [SettingPropertyInteger("{=SaleLoot_BuyDays_Name}Buy up to stock for (days)", 1, 1000, "0", Order = 1, RequireRestart = false)]
        public int BuyDateFruitDays { get => Clamp(_buyDateFruitDays, 1, 1000); set { int v = Clamp(value, 1, 1000); if (_buyDateFruitDays != v) { _buyDateFruitDays = v; OnPropertyChanged(nameof(BuyDateFruitDays)); } } }
        // ============================================================
        //  HELPERS
        // ============================================================
        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
        public bool IsGoodsIdEnabled(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            switch (id)
            {
                case "wool": return GoodWool;
                case "silver": return GoodSilver;
                case "jewelry": return GoodJewelry;
                case "salt": return GoodSalt;
                case "spice": return GoodSpice;
                case "cotton": return GoodCotton;
                case "flax": return GoodFlax;
                case "clay": return GoodClay;
                case "pottery": return GoodPottery;
                case "linen": return GoodLinen;
                case "leather": return GoodLeather;
                case "velvet": return GoodVelvet;
                case "wine": return GoodWine;
                case "oil": return GoodOil;
                case "fur": return GoodFur;
                case "hardwood": return GoodHardwood;
                case "charcoal": return GoodCharcoal;
                case "iron_ore": return GoodIronOre;
                case "iron": return GoodIron;
                case "steel": return GoodSteel;
                case "fine_steel": return GoodFineSteel;
                case "thamaskene_steel": return GoodThamaskeneSteel;
                case "hides": return GoodHides;
                case "planks": return GoodPlanks;
                case "felt": return GoodFelt;
                case "tools": return GoodTools;
                case "sheep": return GoodSheep;
                case "cow": return GoodCow;
                case "hog": return GoodHog;
                default: return false;
            }
        }
        public bool IsFoodIdEnabled(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            switch (id)
            {
                case "grain": return FoodGrain;
                case "fish": return FoodFish;
                case "meat": return FoodMeat;
                case "beer": return FoodBeer;
                case "cheese": return FoodCheese;
                case "butter": return FoodButter;
                case "grape": return FoodGrape;
                case "olives": return FoodOlives;
                case "date_fruit": return FoodDateFruit;
                default: return false;
            }
        }
        public bool TryGetFoodBuyRule(string id, out int modeIndex, out int targetDays)
        {
            modeIndex = 0;
            targetDays = 0;
            if (string.IsNullOrEmpty(id)) return false;
            switch (id)
            {
                case "grain": modeIndex = BuyGrainMode?.SelectedIndex ?? 0; targetDays = BuyGrainDays; return modeIndex > 0;
                case "fish": modeIndex = BuyFishMode?.SelectedIndex ?? 0; targetDays = BuyFishDays; return modeIndex > 0;
                case "meat": modeIndex = BuyMeatMode?.SelectedIndex ?? 0; targetDays = BuyMeatDays; return modeIndex > 0;
                case "beer": modeIndex = BuyBeerMode?.SelectedIndex ?? 0; targetDays = BuyBeerDays; return modeIndex > 0;
                case "cheese": modeIndex = BuyCheeseMode?.SelectedIndex ?? 0; targetDays = BuyCheeseDays; return modeIndex > 0;
                case "butter": modeIndex = BuyButterMode?.SelectedIndex ?? 0; targetDays = BuyButterDays; return modeIndex > 0;
                case "grape": modeIndex = BuyGrapeMode?.SelectedIndex ?? 0; targetDays = BuyGrapeDays; return modeIndex > 0;
                case "olives": modeIndex = BuyOlivesMode?.SelectedIndex ?? 0; targetDays = BuyOlivesDays; return modeIndex > 0;
                case "date_fruit": modeIndex = BuyDateFruitMode?.SelectedIndex ?? 0; targetDays = BuyDateFruitDays; return modeIndex > 0;
                default: return false;
            }
        }
    }
}