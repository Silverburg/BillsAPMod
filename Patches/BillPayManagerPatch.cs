using HarmonyLib;
using PiggyBankBuster.Economy;

namespace BillsAP.Patches;

[HarmonyPatch(typeof(BillManager), nameof(BillManager.TryPayBill))]
    public static class TryPayBillPatch
    {
    
        static void Postfix(BillManager __instance, bool __result)
        {
            if (__result)
            {
                Plugin.ArchipelagoClient.TrySendLocationsByIds([__instance.BillsPaidThisCycle+16]);
            }
            foreach(BillData bill in __instance.GetSaveData().bills)
            {
                Plugin.BepInLog.LogInfo($"BillTypeId: {bill.billTypeId} -- displayName: {bill.displayName} -- baseAmount: {bill.baseAmount} -- isPaid: {bill.isPaid}");
            }

            Plugin.BepInLog.LogInfo(__instance.BillsPaidThisCycle);
        }
    }