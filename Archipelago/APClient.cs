using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using BillsAP.Patches;

namespace BillsAP.Archipelago;

public class ArchipelagoClient
{
    public const string APVersion = "0.5.0";
    private const string Game = "Bills Must Be Paid";

    public bool Authenticated;
    private bool _attemptingConnection;

    public static ArchipelagoData ServerData = new();
    private DeathLinkHandler DeathLinkHandler;
    private ArchipelagoSession session;

    /// <summary>
    /// call to connect to an Archipelago session. Connection info should already be set up on ServerData
    /// </summary>
    /// <returns></returns>
    public void Connect()
    {
        if (Authenticated || _attemptingConnection) return;

        try
        {
            session = ArchipelagoSessionFactory.CreateSession(ServerData.Uri);
            SetupSession();
        }
        catch (Exception e)
        {
            Plugin.BepInLog.LogError(e);
        }

        TryConnect();
    }

    public void TrySendLocationByName(string name)
    {
        session.Locations.CompleteLocationChecks(GetLocationIdByName(name));
    }

    public void TrySendLocationsByIds(long[] ids)
    {
        List<long> idsToSend = new List<long>{};
        foreach(long id in ids)
        {
            if (!HasLocationBeenChecked(id))
            {
                idsToSend.Add(id);
            }
        }

        if(idsToSend.Count > 0)
        {
            session.Locations.CompleteLocationChecks(idsToSend.ToArray());    
        }
    }

    public bool HasLocationBeenChecked(long id)
    {
        return session.Locations.AllLocationsChecked.Contains(id);
    }

    /// <summary>
    /// add handlers for Archipelago events
    /// </summary>
    private void SetupSession()
    {
        // session.MessageLog.OnMessageReceived += message => ArchipelagoConsole.LogMessage(message.ToString());
        session.MessageLog.OnMessageReceived += message => Plugin.BepInLog.LogInfo(message.ToString());
        session.Items.ItemReceived += OnItemReceived;
        session.Socket.ErrorReceived += OnSessionErrorReceived;
        session.Socket.SocketClosed += OnSessionSocketClosed;
    }

    /// <summary>
    /// attempt to connect to the server with our connection info
    /// </summary>
    private void TryConnect()
    {
        try
        {
            // it's safe to thread this function call but unity notoriously hates threading so do not use excessively
            ThreadPool.QueueUserWorkItem(
                _ => HandleConnectResult(
                    session.TryConnectAndLogin(
                        Game,
                        ServerData.SlotName,
                        ItemsHandlingFlags.AllItems, 
                        new Version(APVersion),
                        password: ServerData.Password,
                        requestSlotData: false // ServerData.NeedSlotData
                    )));
        }
        catch (Exception e)
        {
            Plugin.BepInLog.LogError(e);
            HandleConnectResult(new LoginFailure(e.ToString()));
            _attemptingConnection = false;
        }
    }

    /// <summary>
    /// handle the connection result and do things
    /// </summary>
    /// <param name="result"></param>
    private void HandleConnectResult(LoginResult result)
    {
        string outText;
        if (result.Successful)
        {
            var success = (LoginSuccessful)result;

            ServerData.SetupSession(success.SlotData, session.RoomState.Seed);
            Authenticated = true;

            DeathLinkHandler = new(session.CreateDeathLinkService(), ServerData.SlotName);
            session.Locations.CompleteLocationChecksAsync(ServerData.CheckedLocations.ToArray());
            outText = $"Successfully connected to {ServerData.Uri} as {ServerData.SlotName}!";

            Plugin.BepInLog.LogInfo(outText);
            // ArchipelagoConsole.LogMessage(outText);
        }
        else
        {
            var failure = (LoginFailure)result;
            outText = $"Failed to connect to {ServerData.Uri} as {ServerData.SlotName}.";
            outText = failure.Errors.Aggregate(outText, (current, error) => current + $"\n    {error}");

            Plugin.BepInLog.LogError(outText);

            Authenticated = false;
            Disconnect();
        }

        Plugin.BepInLog.LogInfo(outText);
        // ArchipelagoConsole.LogMessage(outText);
        _attemptingConnection = false;
    }

    /// <summary>
    /// something went wrong, or we need to properly disconnect from the server. cleanup and re null our session
    /// </summary>
    private void Disconnect()
    {
        Plugin.BepInLog.LogDebug("disconnecting from server...");
        session?.Socket.DisconnectAsync();
        session = null;
        Authenticated = false;
    }

    public void SendMessage(string message)
    {
        session.Socket.SendPacketAsync(new SayPacket { Text = message });
    }

    public string GetRoomHash()
    {
        return session.ConnectionInfo.Uuid;
    }

    /// <summary>
    /// we received an item so reward it here
    /// </summary>
    /// <param name="helper">item helper which we can grab our item from</param>
    private void OnItemReceived(ReceivedItemsHelper helper)
    {
        ItemInfo receivedItem = helper.DequeueItem();

        if (helper.Index <= ServerData.Index) return;

        ServerData.Index++;

        Plugin.BepInLog.LogInfo($"{receivedItem.ItemGame} -- {receivedItem.ItemId} -- {receivedItem.ItemName} -- {receivedItem.LocationDisplayName} -- {receivedItem.LocationGame} -- {receivedItem.LocationId} -- {receivedItem.LocationName} -- {receivedItem.Player}");

        switch (receivedItem.ItemDisplayName){
            case "Progressive Piggy":
                PiggyUnlockUpdates.PiggyCount++;
                return;
            case "Progressive Hammer":
                ShopManagerUpdates.hammerCount++;
                return;
        }

        CheckForGoal();
        // TODO reward the item here
        // if items can be received while in an invalid state for actually handling them, they can be placed in a local
        // queue/collection to be handled later
    }

    private void CheckForGoal()
    {
        if(PiggyUnlockUpdates.PiggyCount >= 3)
        {
            session.SetGoalAchieved();
        }
    }

    /// <summary>
    /// something went wrong with our socket connection
    /// </summary>
    /// <param name="e">thrown exception from our socket</param>
    /// <param name="message">message received from the server</param>
    private void OnSessionErrorReceived(Exception e, string message)
    {
        Plugin.BepInLog.LogError(e);
        Plugin.BepInLog.LogInfo(message);
        // ArchipelagoConsole.LogMessage(message);
    }

    /// <summary>
    /// something went wrong closing our connection. disconnect and clean up
    /// </summary>
    /// <param name="reason"></param>
    private void OnSessionSocketClosed(string reason)
    {
        Plugin.BepInLog.LogError($"Connection to Archipelago lost: {reason}");
        Disconnect();
    }

    private int GetLocationIdByName(string name)
    {
        //Hard coding for now, but put in actual data.
        switch (name)
        {
            case "Water Bill": return 17;
            default: return 18;
        }
    }
}