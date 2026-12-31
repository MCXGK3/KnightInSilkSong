using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HutongGames.PlayMaker.Actions;
using KIS;
using Newtonsoft.Json;
using static KIS.SyncManager;

public class SlotData
{
    const string general = "General";
    const string gameplay = "GamePlay";
    string slot_setting_path => Path.Combine(KISHelper.GetSaveDataDirectory(slot.Value), "SlotSetting.cfg");
    string playerdata_path => Path.Combine(KISHelper.GetSaveDataDirectory(slot.Value), "PlayerData.json");
    string sync_config_path => Path.Combine(KISHelper.GetSaveDataDirectory(slot.Value), "SyncConfig.json");
    public SlotData(int slot)
    {
        this.slot = slot;
        slot_file = new(slot_setting_path, true);
        syncConfigVersion = slot_file.Bind(general, "SyncConfigVersion", 0, "Version of the saved sync rules");
        sync = slot_file.Bind<bool>(general, "Sync", false, "make knight sync with hornet in this save");
        // once_walljump = slot_file.Bind<bool>(gameplay, "OnceWallJump", true, "Use the one-time-use walljump instead of wall scrambling");
        // inf_jump_in_wind = slot_file.Bind<bool>(gameplay, "InfJumpInWind", true, "Jump infinitely in air columns instead of mantle");
        // pogoable_ring = slot_file.Bind<bool>(gameplay, "PogoableRing", true, "Make ring pogoable to replace the harpoon");
        // upward_superdash = slot_file.Bind<bool>(gameplay, "UpwardSuperDash", true, "Use upward superdash instead of upward harpoon");
    }
    int? slot = null;
    private readonly ConfigEntry<int> syncConfigVersion;
    ConfigFile slot_file;
    public ConfigEntry<bool> sync;
    // public ConfigEntry<bool> once_walljump;
    // public ConfigEntry<bool> inf_jump_in_wind;
    // public ConfigEntry<bool> pogoable_ring;
    // public ConfigEntry<bool> upward_superdash;
    internal List<SyncBaseInfo> baseInfos;
    public Knight.PlayerData playerData;
    private void Setting2Default()
    {
        // SyncConfig.json survives a slot reset, so its schema version must too.
        sync.Value = (bool)sync.DefaultValue;
    }
    public static void DeleteSave(int slot)
    {
        SlotData slotData = new(slot);
        slotData.Setting2Default();
        slotData.playerData = null;
        if (File.Exists(slotData.playerdata_path))
        {
            File.Delete(slotData.playerdata_path);
        }
    }
    public static SlotData CreateSave(int slot, bool sync_value)
    {

        SlotData slot_data = new(slot);
        slot_data.sync.Value = sync_value;
        if (File.Exists(slot_data.playerdata_path))
        {
            File.Delete(slot_data.playerdata_path);
        }
        slot_data.LoadSyncConfig();
        slot_data.playerData = new();
        if (!slot_data.sync.Value)
        {
            slot_data.playerData.AddGGPlayerDataOverrides();
            slot_data.playerData.royalCharmState = 4;
        }
        return slot_data;
    }
    public void LoadSave()
    {
        bool flag = false;
        if (File.Exists(playerdata_path) && playerData == null)
        {
            try
            {
                playerData = new();
                if (!sync.Value)
                {
                    playerData.AddGGPlayerDataOverrides();
                    playerData.royalCharmState = 4;
                }
                JsonUtility.FromJsonOverwrite(File.ReadAllText(playerdata_path), playerData);
                playerData.CalculateNotchesUsed();
                flag = true;
            }
            catch (Exception e)
            {
                ("Loading PlayerData Error: " + e).LogWarning();
                flag = false;
            }
        }
        if (!flag)
        {
            playerData = new();
            if (!sync.Value)
            {
                playerData.AddGGPlayerDataOverrides();
                playerData.royalCharmState = 4;
            }
        }
        Knight.PlayerData.instance = playerData;
        LoadSyncConfig();
        SyncManager.Instance.Initialize(baseInfos, sync.Value);
    }
    public void SaveSave()
    {
        if (playerData != null)
        {
            File.WriteAllText(playerdata_path, JsonUtility.ToJson(playerData, true));
        }
    }
    public void SaveSyncConfig()
    {
        if (baseInfos != null)
        {
            File.WriteAllText(sync_config_path, JsonConvert.SerializeObject(baseInfos, Formatting.Indented));
            // Once saved, an omitted rule is the player's choice.
            if (syncConfigVersion.Value < 1) syncConfigVersion.Value = 1;
        }
    }
    public void LoadSyncConfig()
    {
        if (File.Exists(sync_config_path))
        {
            try
            {
                baseInfos = JsonConvert.DeserializeObject<List<SyncBaseInfo>>(File.ReadAllText(sync_config_path));
                if (syncConfigVersion.Value < 1) UpgradeDreamNailRules(baseInfos);
                return;
            }
            catch (Exception e)
            {
                e.LogWarning();
            }
        }
        baseInfos = DefaultConfig();
        foreach (var info in baseInfos)
        {
            if (info.hdValue is long t1)
            {
                info.hdValue = (int)t1;
            }
            if (info.kdValue is long t2)
            {
                info.kdValue = (int)t2;
            }
        }

    }
}
