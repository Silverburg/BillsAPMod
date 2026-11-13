using System;
using System.Collections.Generic;
using HarmonyLib;
using PiggyBankBuster.Progression;

namespace BillsAP.Patches;

[HarmonyPatch(typeof(PiggyUnlockManager), nameof(PiggyUnlockManager.CommitFill), [typeof(float), typeof(int)])]
public static class CommitFillPatch1
{
    static bool Prefix(ref PiggyUnlockManager __instance, ref float amount, int billsPaid)
    {
        Plugin.BepInLog.LogInfo($"CommitFill {amount} {billsPaid} {__instance.UnlockedPiggyCount}");

        if (PiggyUnlockUpdates.PiggyCount == __instance.UnlockedPiggyCount-1)
        {
            Plugin.BepInLog.LogInfo(__instance.FillRequired);
            float amountLeft = __instance.FillRequired - __instance.CurrentFill;
            if(amount > amountLeft)
            {
                amount = amountLeft;
            }
            return true;
        }
        else if(PiggyUnlockUpdates.PiggyCount > __instance.UnlockedPiggyCount-1)
        {
            return true;
        }

        return false;
    }

    static void Postfix(PiggyUnlockManager __instance)
    {
        if(PiggyUnlockUpdates.PiggyCount > 0)
        {
            Plugin.ArchipelagoClient.TrySendLocationsByIds([__instance.UnlockedPiggyCount-2]);    
        }
    }
}

[HarmonyPatch(typeof(PiggyUnlockManager), nameof(PiggyUnlockManager.IsRungBillGated))]
public static class IsRungBillGatedPatch
{
    static void Postfix(ref PiggyUnlockManager __instance, ref bool __result)
    {
        if (PiggyUnlockUpdates.PiggyCount < __instance.UnlockedPiggyCount-1)
        {
            PiggyUnlockUpdates.LockedByProgressivePiggy = true;
            __result = true;
        }
    }
}

public static class PiggyUnlockUpdates
{
    public static int PiggyCount = 0;
    public static bool LockedByProgressivePiggy = false;
}