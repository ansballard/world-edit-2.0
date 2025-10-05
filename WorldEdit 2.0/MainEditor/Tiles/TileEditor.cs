using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using WorldEdit_2_0.MainEditor.Models;

namespace WorldEdit_2_0.MainEditor.Tiles
{
    public class TileEditor : Editor
    {

        protected override Type WindowType => typeof(TileEditorWindow);

        protected override KeyCode DefaultKeyCode => KeyCode.F1;

        public override string EditorName => "WE_Settings_TileEditorKey".Translate();

        public List<BiomeDef> AvaliableBiomes { get; private set; } = DefDatabase<BiomeDef>.AllDefsListForReading;
        
        public void SetBiomeToWholeMap(BiomeDef biome, bool oceanAlso)
        {
            if (biome == null)
            {
                Messages.Message("SetToAllBiomes_InvalidBiomeMessage".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            var grid = Find.WorldGrid;
            if (oceanAlso)
            {
                foreach(var tile in grid.Tiles) {
                    // should handle secondary biome
                    tile.PrimaryBiome = biome;
                }
            }
            else
            {
                foreach (var tile in grid.Tiles.Where(tile => tile.PrimaryBiome != BiomeDefOf.Ocean && tile.PrimaryBiome != BiomeDefOf.Lake))
                {
                    tile.PrimaryBiome = biome;
                }
            }

            LongEventHandler.QueueLongEvent(delegate
            {
                WorldUpdater worldUpdater = WorldEditor.WorldEditorInstance.WorldUpdater;

                foreach (var layer in Layers)
                {
                    if (layer.Value != null)
                    {
                        worldUpdater.UpdateLayer(layer.Value);
                    }
                }
            }, "Updating...", doAsynchronously: false, null);
        }
    }
}
