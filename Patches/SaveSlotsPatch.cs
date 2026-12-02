using HarmonyLib;
using PiggyBankBuster.Persistence;

namespace BillsAP.Patches;

[HarmonyPatch(typeof(SaveSlots), nameof(SaveSlots.GetFileName))]
    public static class GetFileNamePatch
    {
        static void Postfix(ref string __result)
        {
            if (Plugin.ArchipelagoClient != null &&
                Plugin.ArchipelagoClient.Authenticated)
            {
                __result = Plugin.ArchipelagoClient.GetRoomHash(); // Run the game's normal New Game behavior.
            }
            Plugin.BepInLog.LogInfo($"File name: {__result}");
        }
    }

[HarmonyPatch(typeof(SaveSlots), nameof(SaveSlots.GetSlotPath))]
    public static class GetFilePathPatch
    {
        static void Postfix(ref string __result)
        {
            __result = __result.Insert(__result.LastIndexOf('\\'),"\\AP_Save");
            Plugin.BepInLog.LogInfo($"Slot path: {__result}");
        }
    }