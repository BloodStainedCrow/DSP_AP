using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.Packets;
using DSP_AP.GameLogic;
using DSP_AP.Services;
using DSP_AP.Utils;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine.UIElements.Collections;

namespace DSP_AP.Archipelago;

public class ArchipelagoClient
{
    #region Constants
    private const string Game = "Dyson Sphere Program";
    #endregion

    #region Static Fields
    public static bool Authenticated;
    public static ArchipelagoData ServerData = new();

    private const int ReceiptIndexKey = 1234567;
    #endregion

    #region Instance Fields
    public DeathLinkHandler DeathLinkHandler;
    private bool attemptingConnection;
    private ArchipelagoSession session;
    private readonly ConcurrentQueue<(GameHistoryData History, int Id, int Index, bool Goal)> receipts = new();
    internal MilestoneSettings Milestones { get; private set; } = new();
    #endregion

    /// <summary>
    /// call to connect to an Archipelago session. Connection info should already be set up on ServerData
    /// </summary>
    /// <returns></returns>
    public void Connect()
    {
        if (Authenticated || attemptingConnection) return;

        try
        {
            session = ArchipelagoSessionFactory.CreateSession(ServerData.Uri);
            SetupSession();
        }
        catch (Exception e)
        {
            Plugin.BepinLogger.LogError(e);
        }

        TryConnect();
    }

    /// <summary>
    /// add handlers for Archipelago events
    /// </summary>
    private void SetupSession()
    {
        session.MessageLog.OnMessageReceived += message => ArchipelagoConsole.LogMessage(message.ToString());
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
                        password: ServerData.Password,
                        requestSlotData: true
                    )));
        }
        catch (Exception e)
        {
            Plugin.BepinLogger.LogError(e);
            HandleConnectResult(new LoginFailure(e.ToString()));
            attemptingConnection = false;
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

            try
            {
                Milestones = MilestoneSettings.Parse(success.SlotData);
            }
            catch (InvalidOperationException error)
            {
                HandleConnectResult(new LoginFailure(error.Message));
                return;
            }
            ServerData.SetupSession(success.SlotData, session.RoomState.Seed);
            Authenticated = true;

            DeathLinkHandler = new(session.CreateDeathLinkService(), ServerData.SlotName);
            CheckLocationsAsync();
            outText = $"Successfully connected to {ServerData.Uri} as {ServerData.SlotName}!";

            ArchipelagoConsole.LogMessage(outText);
        }
        else
        {
            var failure = (LoginFailure)result;
            outText = $"Failed to connect to {ServerData.Uri} as {ServerData.SlotName}.";
            outText = failure.Errors.Aggregate(outText, (current, error) => current + $"\n    {error}");

            Plugin.BepinLogger.LogError(outText);

            Authenticated = false;
            Disconnect();
        }

        ArchipelagoConsole.LogMessage(outText);
        attemptingConnection = false;
    }

    /// <summary>
    /// something went wrong, or we need to properly disconnect from the server. cleanup and re null our session
    /// </summary>
    public void Disconnect()
    {
        Plugin.BepinLogger.LogDebug("disconnecting from server...");
        session?.Socket.DisconnectAsync();
        session = null;
        Authenticated = false;
    }

    public void SendMessage(string message)
    {
        session.Socket.SendPacketAsync(new SayPacket { Text = message });
    }


    public void CheckLocationsAsync()
    {
        if (Authenticated)
        {
            var connection = session;
            if (connection == null || GameMain.history == null)
                return;
            var locations = TechUnlockService.GetUnlockedTechIds()
                .Concat(MilestoneCheckService.GetCompletedLocations(Milestones))
                .Where(location => connection.Locations.AllLocations.Contains(location)).ToArray();
            connection.Locations.CompleteLocationChecksAsync(locations);
            ArchipelagoConsole.LogMessage($"Sent location checks to server!");
        }
        else
        {
            ArchipelagoConsole.LogMessage($"Server not connected. Locations will be sent on next server connect.");
        }
    }


    /// <summary>
    /// we received an item so reward it here
    /// </summary>
    /// <param name="helper">item helper which we can grab our item from</param>
    private void OnItemReceived(ReceivedItemsHelper helper)
    {
        var receivedItem = helper.DequeueItem();
        int item_id = (int)receivedItem.ItemId;
        if (MilestoneSettings.IsSupplyId(item_id))
        {
            receipts.Enqueue((GameMain.history, item_id, helper.Index, false));
            return;
        }

        bool goal = item_id > Plugin.GoalItemIDOffset;
        if (goal)
            item_id -= Plugin.GoalItemIDOffset;

        if (item_id > Plugin.ProgressiveItemOffset)
        {
            // This is a progressive item

            // Since this is a progressive item, this item id is the id of the base upgrade, offset by Plugin.ProgressiveItemOffset
            int times_recieved = helper.AllItemsReceived.Where(item_info =>
            {
                return item_info.ItemId == item_id;
            }).Count();

            item_id -= Plugin.ProgressiveItemOffset;
            // TODO: This assumes that all progressive upgrades will always be sequential tech_ids.
            // FIXME: Is this correct for the upgrades I currently have as progressive?
            item_id += times_recieved;
        }
        receipts.Enqueue((GameMain.history, item_id, helper.Index, goal));
    }

    public static void HandleQueue()
    {
        if (!GameMain.CurrentThreadIsMainThread())
            throw new Exception("WRONG THREAD");

        var client = Plugin.ArchipelagoClient;
        var history = GameMain.history;
        if (client == null || history == null || !Authenticated)
            return;

        var values = history.featureValues;
        while (client.receipts.TryDequeue(out var receipt))
        {
            if (!ReferenceEquals(history, receipt.History)
                || (values.TryGetValue(ReceiptIndexKey, out int index) && receipt.Index <= index))
                continue;
            if (MilestoneSettings.IsSupplyId(receipt.Id))
            {
                if (!client.Milestones.Supplies.ContainsKey(receipt.Id))
                {
                    Plugin.BepinLogger.LogError($"Missing DSP supply definition for item {receipt.Id}.");
                    return;
                }
                PendingSupplyAwards.Add(values, receipt.Id);
            }
            else
            {
                TechUnlockService.ApplyTechRewards(history, receipt.Id);
                if (receipt.Goal)
                    client.session?.SetGoalAchieved();
            }
            values[ReceiptIndexKey] = receipt.Index;
            ServerData.Index = receipt.Index;
        }
    }

    /// <summary>
    /// something went wrong with our socket connection
    /// </summary>
    /// <param name="e">thrown exception from our socket</param>
    /// <param name="message">message received from the server</param>
    private void OnSessionErrorReceived(Exception e, string message)
    {
        Plugin.BepinLogger.LogError(e);
        ArchipelagoConsole.LogMessage(message);
        session = null;
        Authenticated = false;
        attemptingConnection = false;
    }

    /// <summary>
    /// something went wrong closing our connection. disconnect and clean up
    /// </summary>
    /// <param name="reason"></param>
    private void OnSessionSocketClosed(string reason)
    {
        Plugin.BepinLogger.LogError($"Connection to Archipelago lost: {reason}");
        Disconnect();
        attemptingConnection = false;
    }
}