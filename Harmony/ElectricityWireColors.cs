using HarmonyLib;
using UnityEngine;
using System.Reflection;
using System.Collections.Generic;

public class ElectricityWireColors : IModApi
{

    public void InitMod(Mod mod)
    {
        Log.Out(" Loading Patch: " + this.GetType().ToString());
        new Harmony(GetType().ToString()).PatchAll(Assembly.GetExecutingAssembly());
    }

    // Update wire pulse color value for parent connection of tile entity.
    // Doesn't actually update the color on the mesh (call `TogglePulse`)
    private static void UpdateWireColor(IWireNode wire, TileEntityPowered te)
    {
        if (te == null || wire == null) return;
        PowerItem pitem = te.GetPowerItem();
        if (pitem == null) return;
        if (pitem.Parent != null && pitem.PowerItemType == pitem.Parent.PowerItemType)
        {
            if (te.PowerItemType == PowerItem.PowerItemTypes.TripWireRelay)
            {
                wire.SetPulseColor(te.IsPowered ? Color.magenta : Color.cyan);
            }
            else if (te.PowerItemType == PowerItem.PowerItemTypes.ElectricWireRelay)
            {
                wire.SetPulseColor(te.IsPowered ? Color.red : Color.blue);
            }
            else
            {
                wire.SetPulseColor(te.IsPowered ? Color.yellow : Color.gray);
            }
        }
        else
        {
            wire.SetPulseColor(te.IsPowered ? Color.yellow : Color.gray);
        }
    }

    // Each tile entity only has one parent connection but unfortunately
    // vanilla game doesn't keep track of it on the tile entity object.
    // Unfortunately also only the power item has the parent connection.
    private static void UpdateParentWire(PowerItem item)
    {
        if (item == null || item.Parent == null) return;
        TileEntityPowered parentTileEntity = item.Parent.TileEntity;
        if (parentTileEntity == null) return;
        List<IWireNode> wires = parentTileEntity.currentWireNodes;
        if (wires == null) return;

        World world = GameManager.Instance == null ? null : GameManager.Instance.World;
        if (world == null) return;
        WireManager wireManager = WireManager.HasInstance ? WireManager.Instance : null;
        bool showPulse = wireManager != null && wireManager.ShowPulse;

        foreach (IWireNode wire in wires)
        {
            if (wire == null) continue;
            TileEntityPowered tileEntity =
                world.GetTileEntity(new Vector3i(wire.GetEndPosition())) as TileEntityPowered;
            if (tileEntity == null) continue;

            UpdateWireColor(wire, tileEntity);
            if (wireManager != null)
                wire.TogglePulse(showPulse);
        }
    }

    // This is mainly here to ensure correctness
    // Also needed when map is initially loaded
    [HarmonyPatch(typeof(FastWireNode))]
    [HarmonyPatch("TogglePulse")]
    public class FastWireNode_SetPulseColor
    {
        static void Prefix(FastWireNode __instance, bool isOn)
        {
            if (isOn == false) return;
            if (GameManager.Instance == null || GameManager.Instance.World == null) return;
            World world = GameManager.Instance.World;
            Vector3i pos = new Vector3i(__instance.GetEndPosition());
            if (world.GetTileEntity(pos) is TileEntityPowered tileEntity)
            {
                UpdateWireColor(__instance, tileEntity);
            }
        }
    }

    // Update pulse color when power changed
    // Called when wires get dis/reconnected
    [HarmonyPatch(typeof(PowerConsumer))]
    [HarmonyPatch("IsPoweredChanged")]
    public class PowerConsumer_IsPoweredChanged
    {
        static void Postfix(PowerConsumer __instance)
        {
            UpdateParentWire(__instance);
        }
    }

    // Update pulse color when power changed
    // Called when wires get dis/reconnected
    [HarmonyPatch(typeof(PowerItem))]
    [HarmonyPatch("IsPoweredChanged")]
    public class PowerItem_IsPoweredChanged
    {
        static void Postfix(PowerItem __instance)
        {
            UpdateParentWire(__instance);
        }
    }

    // Update pulse color when power is triggered
    [HarmonyPatch(typeof(PowerTrigger))]
    [HarmonyPatch("HandlePowerUpdate")]
    public class PowerTrigger_HandlePowerUpdate
    {
        static void Postfix(PowerTrigger __instance)
        {
            UpdateParentWire(__instance);
        }
    }

}
