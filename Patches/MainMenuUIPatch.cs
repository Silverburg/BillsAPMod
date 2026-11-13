using HarmonyLib;
using PiggyBankBuster.UI;

namespace BillsAP.Patches;

[HarmonyPatch(typeof(MainMenuUI), nameof(MainMenuUI.SetVisible))]
    public static class SetVisiblePatch
    {
        static bool Prefix(ref MainMenuUI __instance, ref bool visible)
        {
            return true;
        }
    }