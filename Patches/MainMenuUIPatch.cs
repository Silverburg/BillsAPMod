using BillsAP.Archipelago;
using HarmonyLib;
using PiggyBankBuster.UI;

namespace BillsAP.Patches;

[HarmonyPatch(typeof(MainMenuUI), "HandleNewGameClicked")]
internal static class MainMenuNewGameClickedPatch
{
    private static bool Prefix()
    {
        if (Plugin.ArchipelagoClient != null &&
            Plugin.ArchipelagoClient.Authenticated)
        {
            return true; // Run the game's normal New Game behavior.
        }

        Plugin.BepInLog.LogWarning("Connect to Archipelago before starting a new game.");
        return false; // Block the game's normal behavior.
    }
}