using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;

namespace MossOnSlabs;

/// <summary>
/// The game draws moss on top of a block at the height of a full block. On a half block it then
/// floats half a block too high. This mod lowers it, just before it is drawn.
/// Only the client draws, so a player can use the mod alone. On a server it does nothing itself, but world
/// generators such as Wildwood see that moss on half blocks is fine.
/// </summary>
public class MossOnSlabsModSystem : ModSystem
{
    private const string HarmonyId = "mossonslabs";

    private Harmony? harmony;

    public override void StartClientSide(ICoreClientAPI api)
    {
        MethodInfo? drawMethod = AccessTools.Method(typeof(SurfaceLayerTesselator), "Tesselate");
        bool canPatch = drawMethod != null && LowerMossPatch.FindGameFields();
        if (!canPatch)
        {
            // Floating moss is ugly but harmless. An error while drawing would break the whole world.
            Mod.Logger.Warning("This game version draws moss differently. Moss will float above half blocks.");
            return;
        }

        // The blocks are only complete when the world has loaded, so measure them then.
        api.Event.BlockTexturesLoaded += () => LowerMossPatch.MeasureHalfBlocks(api);

        // A prefix is an extra method that runs directly before the game's own method.
        harmony = new Harmony(HarmonyId);
        MethodInfo prefix = AccessTools.Method(typeof(LowerMossPatch), nameof(LowerMossPatch.BeforeDrawing));
        harmony.Patch(drawMethod, prefix: new HarmonyMethod(prefix));
    }

    public override void Dispose()
    {
        // Undo the change when the player leaves the world.
        harmony?.UnpatchAll(HarmonyId);
        LowerMossPatch.ForgetHalfBlocks();
    }
}

/// <summary>
/// The change to the game's drawing code. Several threads draw at the same time, so this only reads
/// shared data and only changes "vars", which belongs to one thread.
/// </summary>
public static class LowerMossPatch
{
    // The bit for the lower side of a block. Moss that lies on top of a block is drawn as the
    // lower side of the empty space above it.
    private static readonly int DownBit = BlockFacing.DOWN.Flag;

    // How far the top of each block lies below full height. The position in the list is the block id.
    // It is 0 for everything except half blocks.
    private static float[] missingHeightByBlockId = Array.Empty<float>();

    // Reads the list of blocks around the current one. The game keeps that field to itself,
    // so reading it needs Harmony's help.
    private static AccessTools.FieldRef<ChunkTesselator, Block[]>? getNearbyBlocks;

    /// <summary>Checks that everything needed exists in this game version.</summary>
    public static bool FindGameFields()
    {
        string[] neededFields = { "tct", "extIndex3d", "finalY", "drawFaceFlags" };
        foreach (string fieldName in neededFields)
        {
            if (AccessTools.Field(typeof(TCTCache), fieldName) == null)
            {
                return false;
            }
        }

        FieldInfo? nearbyBlocksField = AccessTools.Field(typeof(ChunkTesselator), "currentChunkBlocksExt");
        if (nearbyBlocksField == null || nearbyBlocksField.FieldType != typeof(Block[]))
        {
            return false;
        }

        getNearbyBlocks = AccessTools.FieldRefAccess<ChunkTesselator, Block[]>(nearbyBlocksField);
        return true;
    }

    /// <summary>Writes down how much lower than a full block each half block is.</summary>
    public static void MeasureHalfBlocks(ICoreClientAPI api)
    {
        float[] missingHeights = new float[api.World.Blocks.Count];
        foreach (Block block in api.World.Blocks)
        {
            bool isHalfBlock = block?.Code?.Domain == "terrainslabs";
            if (!isHalfBlock || block!.CollisionBoxes == null || block.CollisionBoxes.Length == 0)
            {
                continue;
            }

            // The collision boxes are the real shape. Here 1 is the height of a full block.
            float top = 0f;
            foreach (Cuboidf box in block.CollisionBoxes)
            {
                top = Math.Max(top, box.Y2);
            }

            missingHeights[block.Id] = Math.Clamp(1f - top, 0f, 1f);
        }

        // Replace the whole list at once. A thread that is drawing sees the old one or the new one.
        missingHeightByBlockId = missingHeights;
    }

    public static void ForgetHalfBlocks()
    {
        missingHeightByBlockId = Array.Empty<float>();
    }

    /// <summary>Runs before the game draws a thin layer such as moss.</summary>
    public static void BeforeDrawing(TCTCache vars)
    {
        // The game stores the sides it will NOT draw as 1 and the others as 0.
        bool liesOnTop = (vars.drawFaceFlags & DownBit) == 0;
        if (!liesOnTop || getNearbyBlocks == null)
        {
            return;
        }

        // The block that carries the moss.
        Block? carrier = getNearbyBlocks(vars.tct)[vars.extIndex3d];
        float[] missingHeights = missingHeightByBlockId;
        if (carrier == null || carrier.Id >= missingHeights.Length)
        {
            return;
        }

        // Blocks with their own shape and an open top are already drawn correctly by the game.
        bool hasOwnShape = carrier.DrawType == EnumDrawType.JSON || carrier.DrawType == EnumDrawType.JSONAndSnowLayer;
        bool isCorrectAlready = hasOwnShape && !carrier.SideSolid[BlockFacing.UP.Index];
        if (isCorrectAlready)
        {
            return;
        }

        // The game sets finalY anew for every block, so there is no need to change it back.
        vars.finalY -= missingHeights[carrier.Id];
    }
}
