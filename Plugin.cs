using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using System.Threading.Tasks;
using PiggyBankBuster.Gameplay;
using BillsAP.Archipelago;

namespace BillsAP;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInProcess("Bills Must Be Paid.exe")]
public class Plugin : BasePlugin
{
    public static ManualLogSource BepInLog;

    public const string ModDisplayInfo = $"{MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION}";
    public static ArchipelagoClient ArchipelagoClient;

    public override async void Load()
    {

        // Plugin startup logic
        BepInLog = Log;

        ArchipelagoClient = new ArchipelagoClient();
        await connectAP("localhost", "38281", "TestBill");

        var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        harmony.PatchAll();

        BepInLog.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }

    public async Task connectAP(string host, string port, string slot)
    {
        ArchipelagoClient.ServerData.Uri = host+":"+port;
        ArchipelagoClient.ServerData.SlotName = slot;

        ArchipelagoClient.Connect();
    }

    public static void giveMoney(long money)
    {
        GameObject obj = GameObject.Find("MoneyManager");
        MoneyManager manager = obj.GetComponent<MoneyManager>();

        manager.AddMoneyNonRun(money);
    }
}