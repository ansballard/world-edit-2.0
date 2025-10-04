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
using Newtonsoft.Json;

namespace WorldEdit_2_0.MainEditor.Tiles
{
    public class TileEditor : Editor
    {

        protected override Type WindowType => typeof(TileEditorWindow);

        protected override KeyCode DefaultKeyCode => KeyCode.F1;

        public override string EditorName => "WE_Settings_TileEditorKey".Translate();

        public List<BiomeDef> AvaliableBiomes { get; private set; }

        public Dictionary<string, WorldDrawLayer> Layers { get; private set; }
        public Dictionary<string, List<LayerSubMesh>> LayersSubMeshes { get; private set; }

        public TileEditor()
        {
            AvaliableBiomes = DefDatabase<BiomeDef>.AllDefsListForReading;
        }

        public override void WorldFinalizeInit()
        {
            // FieldInfo fieldlayers = typeof(WorldRenderer).GetField("layers", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo fieldMeshes = typeof(WorldDrawLayer).GetField("subMeshes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.Static);

            // var tempLayers = fieldlayers.GetValue(Find.World.renderer) as List<WorldDrawLayer> ?? new List<WorldDrawLayer>();
            var tempLayers = Find.World.renderer.AllDrawLayers.ToList();
            Layers = new Dictionary<string, WorldDrawLayer>(tempLayers.Count);
            LayersSubMeshes = new Dictionary<string, List<LayerSubMesh>>(tempLayers.Count);
            Log.Message($"ANSB fieldMeshes: #{JsonConvert.SerializeObject(fieldMeshes)}");
            foreach (var layer in tempLayers)
            {
                var name = layer.GetType().Name;
                var mesh = fieldMeshes?.GetValue(layer);
                Log.Message($"ANSB layer.name: #{name}");
                Log.Message($"ANSB fieldMeshes: #{JsonConvert.SerializeObject(fieldMeshes)}");
                Log.Message($"ANSB mesh: #{JsonConvert.SerializeObject(mesh)}");
                if (!Layers.ContainsKey(name))
                {
                    Layers.Add(name, layer as WorldDrawLayer);
                    var meshes = fieldMeshes?.GetValue(layer) as List<LayerSubMesh> ?? new List<LayerSubMesh>();
                    LayersSubMeshes.Add(name, meshes);
                }
            }
        }

        public void SetBiomeToWholeMap(BiomeDef biome, bool oceanAlso)
        {
            if (biome == null)
            {
                Messages.Message("SetToAllBiomes_InvalidBiomeMessage".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            WorldGrid grid = Find.WorldGrid;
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
                    LayersSubMeshes?[layer.Key].Clear();

                    worldUpdater.UpdateLayer(layer.Value);
                }
            }, "Updating...", doAsynchronously: false, null);
        }
    }
}
