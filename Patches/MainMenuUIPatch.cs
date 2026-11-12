using HarmonyLib;
using PiggyBankBuster.Config;
using PiggyBankBuster.DebugConsole;
using PiggyBankBuster.Progression;
using PiggyBankBuster.UI;
using UnityEngine;

namespace BillsAP;

[HarmonyPatch(typeof(MainMenuUI), nameof(MainMenuUI.SetVisible))]
    public static class SetVisiblePatch
    {
        static bool Prefix(ref MainMenuUI __instance, ref bool visible)
        {
            return true;
        }
    }