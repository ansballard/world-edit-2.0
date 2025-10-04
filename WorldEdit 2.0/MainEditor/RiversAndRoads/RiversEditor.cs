using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using WorldEdit_2_0.MainEditor.Models;
using WorldEdit_2_0.MainEditor.Tiles;

namespace WorldEdit_2_0.MainEditor.RiversAndRoads
{
    public class RiversEditor : Editor
    {
        protected override Type WindowType => typeof(RiversEditorWindow);

        protected override KeyCode DefaultKeyCode => KeyCode.F2;

        public override string EditorName => "WE_Settings_RiversEditorKey".Translate();

        public List<RiverDef> AvaliableRivers { get; private set; }

        private WorldEditor worldEditor => WorldEditor.WorldEditorInstance;

        public WorldDrawLayer RiversLayer { get; private set; }
        public List<LayerSubMesh> SingleTileSubMesh { get; private set; }

        public RiversEditor()
        {
            AvaliableRivers = DefDatabase<RiverDef>.AllDefsListForReading;
        }

        public override void WorldFinalizeInit()
        {
            base.WorldFinalizeInit();

            RiversLayer = WorldEditor.WorldEditorInstance.GetEditor<TileEditor>().Layers?["WorldLayer_Rivers"];
            SingleTileSubMesh = WorldEditor.WorldEditorInstance.GetEditor<TileEditor>().LayersSubMeshes?["WorldLayer_SelectedTile"];
        }

        public List<PlanetTile> FindOceansOrLakesAround(PlanetTile rootTile)
        {
            if (rootTile.tileId < 0)
            {
                Messages.Message($"RiversEditorWindow_CreateSource_NoTile".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return null;
            }

            if (Find.WorldGrid[rootTile.tileId].PrimaryBiome == BiomeDefOf.Ocean || Find.WorldGrid[rootTile.tileId].PrimaryBiome == BiomeDefOf.Lake)
            {
                Messages.Message($"RiversEditorWindow_CreateSource_WaterTile".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return null;
            }

            List<PlanetTile> outList = new List<PlanetTile>();
            Find.WorldGrid.GetTileNeighbors(rootTile, outList);

            IEnumerable<PlanetTile> oceanOrLakeTiles = outList.Where(tile => (
                    Find.WorldGrid[tile.tileId].PrimaryBiome == BiomeDefOf.Ocean ||
                    Find.WorldGrid[tile.tileId].PrimaryBiome == BiomeDefOf.Lake
                ));
            List<PlanetTile> oceanOrLakeTileList = oceanOrLakeTiles.ToList();

            if (oceanOrLakeTileList.Count == 0)
            {
                Messages.Message($"RiversEditorWindow_CreateSource_NoOceansOrLakes".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return null;
            }

            return oceanOrLakeTileList;
        }

        public void RemoveAllRivers()
        {
            for (int i = 0; i < Find.WorldGrid.TilesCount; i++)
            {
                SurfaceTile tile = Find.WorldGrid[i];

                tile.potentialRivers = null;
            }

            worldEditor.WorldUpdater.UpdateLayer(RiversLayer);

            Messages.Message($"RiversEditorWindow_RemoveAllRiversInfo".Translate(), MessageTypeDefOf.NeutralEvent, false);
        }

        public void CreateRiver(PlanetTile startTile, PlanetTile endTile, RiverDef river)
        {
            WorldGrid worldGrid = Find.WorldGrid;
            var path = new WorldPathing(worldGrid.Surface).FindPath(startTile, endTile, null);
            
            for (int i = 0; i < path.NodesLeftCount - 1; i++)
            {
                worldGrid.OverlayRiver(path.Peek(i), path.Peek(i + 1), river);
            }
            
            worldEditor.WorldUpdater.UpdateLayer(RiversLayer);
        }

        public void RemoveRiver(PlanetTile startTile, PlanetTile endTile)
        {
            WorldGrid worldGrid = Find.WorldGrid;
            var path = new WorldPathing(worldGrid.Surface).FindPath(startTile, endTile, null);
            for (int i = 0; i < path.NodesLeftCount - 1; i++)
            {
                var tile = worldGrid[path.Peek(i)];
                if (tile is SurfaceTile)
                {
                    (tile as SurfaceTile).potentialRivers = null;
                }
            }

            var lastTile = worldGrid[endTile];
            if (lastTile is SurfaceTile)
            {
                (lastTile as SurfaceTile).potentialRivers = null;
            }

            worldEditor.WorldUpdater.UpdateLayer(RiversLayer);
        }
    }
}
