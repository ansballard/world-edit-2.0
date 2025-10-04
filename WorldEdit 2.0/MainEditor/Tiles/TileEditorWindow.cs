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
using LudeonTK;

namespace WorldEdit_2_0.MainEditor.Tiles
{
    public class TileEditorWindow : EditWindow
    {
        enum SetType : byte
        {
            Temperature = 0,
            Elevation,
            Rainfall,
            Swampiness
        }

        private TileEditor tileEditor;

        private WorldEditor worldEditor => WorldEditor.WorldEditorInstance;

        public override Vector2 InitialSize => new Vector2(600, 780);
        private Vector2 scrollPosition = Vector2.zero;
        private Vector2 scrollPositionNaturalRocks = Vector2.zero;

        private BiomeDef selectedBiome;

        private Hilliness selectedHilliness;

        private int biomeDefSize;

        private List<LayerSubMesh> terrainSubMeshes;
        private List<LayerSubMesh> hillinessSubMeshes;

        private WorldUpdater worldUpdater => worldEditor.WorldUpdater;

        private string temperatureTmpField;
        private float temperature;
        private bool enableTemperatureChange;

        private string elevationTmpField;
        private float elevation;
        private bool enableElevationChange;

        private string rainfallTmpField;
        private float rainfall;
        private bool enableRainfallChange;

        private string swampinessTmpField;
        private float swampiness;
        private bool enableSwampinessChange;

        private int selectedTileId = -1;
        public int SelectedTileId => selectedTileId;
 
        private CustomRock customRockData = null;
        private bool randomizeRocks;

        private GameComponent_CustomNaturalRocks customNaturalRocks => Current.Game.GetComponent<GameComponent_CustomNaturalRocks>();
        private List<ThingDef> customRocksTmp;

        private IntRange brushRadius = new IntRange();
        private bool brushEnabled = false;

        public TileEditorWindow(TileEditor tileEditor)
        {
            resizeable = false;
            this.tileEditor = tileEditor;

            biomeDefSize = tileEditor.AvaliableBiomes.Count * 25;

            terrainSubMeshes = tileEditor.LayersSubMeshes?["WorldLayer_Terrain"];
            hillinessSubMeshes = tileEditor.LayersSubMeshes?["WorldLayer_Hills"];
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;

            WidgetRow row = new WidgetRow(0, 0, UIDirection.RightThenDown, 580);
            if (row.ButtonText(Translator.Translate("TileEditorWindow_UpdateAllTiles"), Translator.Translate("TileEditorWindow_UpdateAllTilesInfo")))
            {
                foreach(var layer in tileEditor.Layers)
                {
                    worldUpdater.UpdateLayer(layer.Value);
                }
            }
            if (row.ButtonText(Translator.Translate("TileEditorWindow_UpdateHillsLayer"), Translator.Translate("TileEditorWindow_UpdateHillsLayerInfo")))
            {
                worldUpdater.UpdateLayer(tileEditor.Layers["WorldLayer_Hills"]);
            }
            if (row.ButtonText(Translator.Translate("TileEditorWindow_UpdateTerrainLayer"), Translator.Translate("TileEditorWindow_UpdateTerrainLayerInfo")))
            {
                worldUpdater.UpdateLayer(tileEditor.Layers["WorldLayer_Terrain"]);
            }

            Widgets.Label(new Rect(80, 25, 50, 20), Translator.Translate("TileEditorWindow_Biome"));
            Rect scrollRect = new Rect(0, 45, 250, 220);
            Rect scrollVertRect = new Rect(0, 0, scrollRect.x, biomeDefSize);
            int yButtonPos = 5;
            try
            {
                Widgets.BeginScrollView(scrollRect, ref scrollPosition, scrollVertRect);
                Text.Font = GameFont.Small;
                if (Widgets.ButtonText(new Rect(0, yButtonPos, 230, 20),
                        Translator.Translate("TileEditorWindow_NoText")))
                {
                    selectedBiome = null;
                }

                if (selectedBiome == null)
                {
                    GUI.color = Color.white;
                    Widgets.DrawBox(new Rect(0, yButtonPos, 230, 20), 2);
                }

                yButtonPos += 25;
                foreach (BiomeDef def in tileEditor.AvaliableBiomes)
                {
                    Rect buttonRect = new Rect(0, yButtonPos, 230, 20);

                    if (Widgets.ButtonText(buttonRect, def.label))
                    {
                        selectedBiome = def;
                    }

                    if (def == selectedBiome)
                    {
                        GUI.color = Color.white;
                        Widgets.DrawBox(buttonRect, 2);
                    }

                    yButtonPos += 22;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            if (Widgets.ButtonText(new Rect(0, 275, 250, 20), "TileEditorWindow_SetBiomeToWholeMap".Translate()))
            {
                tileEditor.SetBiomeToWholeMap(selectedBiome, false);
            }

            Widgets.Label(new Rect(380, 25, 50, 20), Translator.Translate("TileEditorWindow_Hilliness"));
            yButtonPos = 50;
            foreach (Hilliness hilliness in Enum.GetValues(typeof(Hilliness)))
            {
                if (Widgets.RadioButtonLabeled(new Rect(260, yButtonPos, 310, 20), hilliness == Hilliness.Undefined ? "TileEditorWindow_Undefined".Translate().RawText : hilliness.GetLabel(), hilliness == selectedHilliness))
                {
                    selectedHilliness = hilliness;
                }
                yButtonPos += 25;
            }

            yButtonPos = 300;
            Widgets.Label(new Rect(0, yButtonPos, 250, 20), "TileEditorWindow_CurrentTileInfo".Translate(selectedTileId));
            yButtonPos = 320;
            DrawTileParameter(Translator.Translate("TileEditorWindow_Temperature"), ref temperatureTmpField, ref temperature, ref yButtonPos, ref enableTemperatureChange, SetType.Temperature);
            DrawTileParameter(Translator.Translate("TileEditorWindow_Elevation"), ref elevationTmpField, ref elevation, ref yButtonPos, ref enableElevationChange, SetType.Elevation);
            DrawTileParameter(Translator.Translate("TileEditorWindow_Rainfall"), ref rainfallTmpField, ref rainfall, ref yButtonPos, ref enableRainfallChange, SetType.Rainfall);
            DrawTileParameter(Translator.Translate("TileEditorWindow_Swampiness"), ref swampinessTmpField, ref swampiness, ref yButtonPos, ref enableSwampinessChange, SetType.Swampiness);

            if (Widgets.RadioButtonLabeled(new Rect(0, yButtonPos, 250, 20), $"{Translator.Translate("TileEditorWindow_BrushEnable")} - {brushRadius.min} / {brushRadius.max}", brushEnabled))
            {
                brushEnabled = !brushEnabled;
            }
            yButtonPos += 25;
            Widgets.IntRange(new Rect(0, yButtonPos, 250, 20), 3424354, ref brushRadius, 0, 100, Translator.Translate("TileEditorWindow_BrushSettings"));

            //right side
            if (customRockData != null)
            {
                yButtonPos = 300;

                if (Widgets.ButtonText(new Rect(260, yButtonPos, 310, 20), Translator.Translate("TileEditorWindow_AddNewNaturalRock")))
                {
                    List<FloatMenuOption> list = new List<FloatMenuOption>();
                    foreach (var thing in (from d in DefDatabase<ThingDef>.AllDefs
                                           where d.category == ThingCategory.Building && d.building.isNaturalRock && !d.building.isResourceRock && !d.IsSmoothed
                                           select d))
                        list.Add(new FloatMenuOption(thing.LabelCap, delegate
                        {
                            customRocksTmp.Add(thing);
                        }));
                    Find.WindowStack.Add(new FloatMenu(list));
                }

                yButtonPos += 25;

                int size = customRocksTmp.Count * 22;
                Rect scrollRectFact = new Rect(260, yButtonPos, 310, 190);
                Rect scrollVertRectFact = new Rect(0, 0, scrollRectFact.x, size);
                try
                {
                    Widgets.BeginScrollView(scrollRectFact, ref scrollPositionNaturalRocks, scrollVertRectFact);
                    int y = 0;
                    for (int i = 0; i < customRocksTmp.Count; i++)
                    {
                        ThingDef d = customRocksTmp[i];
                        Widgets.Label(new Rect(0, y, 280, 20), d.LabelCap);
                        if (Widgets.ButtonText(new Rect(290, y, 20, 20), "X"))
                        {
                            customRocksTmp.Remove(d);
                        }

                        y += 22;
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }

                yButtonPos += 200;

                if (Widgets.RadioButtonLabeled(new Rect(270, yButtonPos, 240, 25), Translator.Translate("TileEditorWindow_HasCaves"), customRockData.Caves == true))
                {
                    customRockData.Caves = !customRockData.Caves;
                }

                yButtonPos += 25;

                if (Widgets.RadioButtonLabeled(new Rect(270, yButtonPos, 240, 40), Translator.Translate("TileEditorWindow_VanillaRocks"), randomizeRocks))
                {
                    randomizeRocks = !randomizeRocks;
                }
            }

            DrawCustom(inRect, yButtonPos);
        }

        private void DrawCustom(Rect inRect, float lastPos)
        {

        }

        private void DrawTileParameter(string label, ref string tmpField, ref float param, ref int yButtonPos, ref bool enableGetter, SetType setType)
        {
            Widgets.Label(new Rect(0, yButtonPos, 100, 20), label);
            tmpField = Widgets.TextField(new Rect(110, yButtonPos, 140, 20), tmpField);
            if (float.TryParse(tmpField, out float value))
            {
                param = value;
            }
            yButtonPos += 25;
            if (Widgets.ButtonText(new Rect(0, yButtonPos, 250, 20), Translator.Translate("TileEditorWindow_SetToAllMap")))
            {
                SetToAllMap(setType);
            }
            yButtonPos += 25;
            if (Widgets.ButtonText(new Rect(0, yButtonPos, 250, 20), Translator.Translate("TileEditorWindow_SetToAllBiome")))
            {
                SetToAllBiomes(setType);
            }
            yButtonPos += 25;
            enableGetter ^= Widgets.RadioButtonLabeled(new Rect(0, yButtonPos, 250, 20), "TileEditorWindow_Enable".Translate(), enableGetter);
            yButtonPos += 25;
        }


        public override void WindowUpdate()
        {
            if (Input.GetKey(KeyCode.Mouse1))
            {
                if(brushEnabled)
                {
                    RadiusTile();
                }
                else
                {
                    PlanetTile tile = GenWorld.MouseTile();

                    SingleTile(tile);
                }
            }

            int clickTileId = Find.WorldSelector.SelectedTile;
            if (clickTileId >= 0 && clickTileId != selectedTileId)
            {
                selectedTileId = clickTileId;
                UpdateTileInfo(clickTileId);
            }

        }

        private void SingleTile(PlanetTile tile)
        {
            if (tile.tileId >= 0)
            {
                SurfaceTile surfaceTile = Find.WorldGrid[tile.tileId];

                if (surfaceTile != null)
                {
                    if (selectedBiome != null)
                    {
                        if (selectedBiome != surfaceTile.PrimaryBiome)
                        {
                            surfaceTile.PrimaryBiome = selectedBiome;

                            if (selectedBiome == BiomeDefOf.Ocean || selectedBiome == BiomeDefOf.Lake)
                            {
                                surfaceTile.elevation = -400f;
                            }

                            worldEditor.WorldUpdater.RenderSingleTile(surfaceTile.tile, surfaceTile.PrimaryBiome.DrawMaterial, terrainSubMeshes);
                        }
                    }

                    if (selectedHilliness != Hilliness.Undefined)
                    {
                        if (tile.Tile.hilliness != selectedHilliness)
                        {
                            tile.Tile.hilliness = selectedHilliness;
                            bool needsRecache;
                            Find.WorldPathGrid.RecalculatePerceivedMovementDifficultyAt(tile, out needsRecache);
                            worldEditor.WorldUpdater.RenderSingleHill(tile.tileId, hillinessSubMeshes);
                        }
                    }

                    if (randomizeRocks)
                    {
                        if (customNaturalRocks.ResourceData.Keys.Contains(tile.tileId))
                        {
                            customNaturalRocks.ResourceData.Remove(tile.tileId);
                        }
                    }
                    else
                    {
                        if (customRocksTmp != null)
                        {
                            customRockData.Rocks = new List<ThingDef>(customRocksTmp);
                            if (!customNaturalRocks.ResourceData.Keys.Contains(tile.tileId))
                            {
                                customNaturalRocks.ResourceData.Add(tile.tileId, customRockData);
                            }
                        }
                    }

                    if(enableTemperatureChange)
                        tile.Tile.temperature = temperature;

                    if(enableElevationChange)
                        tile.Tile.elevation = elevation;

                    if(enableRainfallChange)
                        tile.Tile.rainfall = rainfall;

                    if (enableSwampinessChange)
                        tile.Tile.swampiness = swampiness;
                }
            }
        }

        private void RadiusTile()
        {
            PlanetTile planetTile = GenWorld.MouseTile();
            
            List<PlanetTile> startTiles = new List<PlanetTile>();
            startTiles.Add(planetTile);
            List<PlanetTile> radiusTiles = new List<PlanetTile>();
            
            var worldPathing = new WorldPathing(planetTile.Layer);
            
            worldPathing.FloodPathsWithCost(startTiles, (tile1, tile2) => 0, (t) => t.Tile.hilliness == Hilliness.Impassable, (t, dist) =>
            {
                if (dist > brushRadius.max)
                    return true;
            
                if (dist >= brushRadius.min)
                {
                    radiusTiles.Add(t);
                }
            
                return false;
            });
            
            foreach(var tile in radiusTiles)
            {
                GetCustomRocksFor(tile);
            
                SingleTile(tile);
            }
        }

        private void UpdateTileInfo(int tileId)
        {
            Tile tile = Find.WorldGrid[tileId];

            temperatureTmpField = tile.temperature.ToString();
            swampinessTmpField = tile.swampiness.ToString();
            rainfallTmpField = tile.rainfall.ToString();
            elevationTmpField = tile.elevation.ToString();

            temperature = tile.temperature;
            swampiness = tile.swampiness;
            rainfall = tile.rainfall;
            elevation = tile.elevation;

            GetCustomRocksFor(tileId);

            customRocksTmp = new List<ThingDef>(customRockData.Rocks);
        }

        private void GetCustomRocksFor(int tileId)
        {
            if (customNaturalRocks.ResourceData.ContainsKey(tileId))
            {
                customRockData = customNaturalRocks.ResourceData[tileId];
            }
            else
            {
                customRockData = new CustomRock(tileId, Find.World.NaturalRockTypesIn(tileId).ToList(), Find.World.HasCaves(tileId));
            }
        }

        private string GetString(SetType setType)
        {
            switch(setType)
            {
                case SetType.Temperature:
                    return "SetType_Temperature".Translate();
                case SetType.Elevation:
                    return "SetType_Elevation".Translate();
                case SetType.Rainfall:
                    return "SetType_Rainfall".Translate();
                case SetType.Swampiness:
                    return "SetType_Swampiness".Translate();
                default:
                    {
                        Log.Error($"Invalid {setType} type");
                        return "";
                    }
            }
        }

        private void SetToAllMap(SetType type)
        {
            WorldGrid grid = Find.WorldGrid;

            switch (type)
            {
                case SetType.Temperature:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome != BiomeDefOf.Ocean && tile.PrimaryBiome != BiomeDefOf.Lake).ToList().ForEach(tile => tile.temperature = temperature);

                        Messages.Message("SetToAllMap_Message".Translate(GetString(type), temperature), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
                case SetType.Elevation:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome != BiomeDefOf.Ocean && tile.PrimaryBiome != BiomeDefOf.Lake).ToList().ForEach(tile => tile.elevation = elevation);

                        Messages.Message("SetToAllMap_Message".Translate(GetString(type), elevation), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
                case SetType.Rainfall:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome != BiomeDefOf.Ocean && tile.PrimaryBiome != BiomeDefOf.Lake).ToList().ForEach(tile => tile.rainfall = rainfall);

                        Messages.Message("SetToAllMap_Message".Translate(GetString(type), rainfall), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
                case SetType.Swampiness:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome != BiomeDefOf.Ocean && tile.PrimaryBiome != BiomeDefOf.Lake).ToList().ForEach(tile => tile.swampiness = swampiness);

                        Messages.Message("SetToAllMap_Message".Translate(GetString(type), swampiness), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
            }
        }

        private void SetToAllBiomes(SetType type)
        {
            if (selectedBiome == null)
            {
                Messages.Message("SetToAllBiomes_InvalidBiomeMessage".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            WorldGrid grid = Find.WorldGrid;

            switch (type)
            {
                case SetType.Temperature:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome == selectedBiome).ToList().ForEach(tile => tile.temperature = temperature);

                        Messages.Message("SetToAllBiomes_Message".Translate(GetString(type), temperature, selectedBiome.defName), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
                case SetType.Elevation:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome == selectedBiome).ToList().ForEach(tile => tile.elevation = elevation);

                        Messages.Message("SetToAllBiomes_Message".Translate(GetString(type), elevation, selectedBiome.defName), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
                case SetType.Rainfall:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome == selectedBiome).ToList().ForEach(tile => tile.rainfall = rainfall);

                        Messages.Message("SetToAllBiomes_Message".Translate(GetString(type), rainfall, selectedBiome.defName), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
                case SetType.Swampiness:
                    {
                        grid.Tiles.Where(tile => tile.PrimaryBiome == selectedBiome).ToList().ForEach(tile => tile.swampiness = swampiness);

                        Messages.Message("SetToAllBiomes_Message".Translate(GetString(type), swampiness, selectedBiome.defName), MessageTypeDefOf.NeutralEvent, false);

                        break;
                    }
            }
        }
    }
}
