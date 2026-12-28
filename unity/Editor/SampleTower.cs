using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// A tower to bring down: a concrete frame of columns and floor plates, with a wall panel and a pane of
    /// glass in every bay of every storey, under a <see cref="BreakableBuilding"/>. It is built the way a
    /// building should be for a collapse that reads well: from many pieces no larger than a bay, so a blow takes
    /// out a band of it, its floors break into plates and what is cut off comes down as a whole. Press Bake on
    /// it, press Play, and throw something heavy with a <see cref="RuptureProjectile"/> at it.
    /// </summary>
    public static class SampleTower
    {
        /// <summary>Below this weight (kg) the tower's loose pieces crumble to rubble instead of falling as bodies: what makes its collapse quick and dusty.</summary>
        public const float CrumbleBelow = 150f;

        /// <summary>How many times its own load a storey of the tower carries: little, as a tower on a few columns does, so it comes down once a band of them is taken out.</summary>
        public const float Safety = 1.15f;

        const float Bay = 3f, Storey = 3.2f, Slab = 0.25f, Column = 0.4f, Panel = 0.12f, Sill = 0.9f, Pane = 0.03f;

        /// <summary>Makes the tower at a point of the open scene and returns its root.</summary>
        /// <param name="position">Where its base stands, world space.</param>
        /// <param name="storeys">How many storeys it has.</param>
        /// <param name="baysWide">How many bays of 3 m it is wide.</param>
        /// <param name="baysDeep">How many bays of 3 m it is deep.</param>
        /// <returns>The tower, not baked yet.</returns>
        public static BreakableBuilding Create(Vector3 position, int storeys = 12, int baysWide = 4, int baysDeep = 3)
        {
            storeys = Mathf.Max(1, storeys); baysWide = Mathf.Max(1, baysWide); baysDeep = Mathf.Max(1, baysDeep);
            var root = new GameObject("Sample Tower");
            root.transform.position = position;
            var building = root.AddComponent<BreakableBuilding>();
            building.pieceMass = 300f;
            building.inside = SampleParts.Sample("Sample Concrete Inside");
            // The player is added here, before the bake, to carry the setting that makes the collapse crumble.
            var player = root.AddComponent<BakedBuilding>();
            player.debrisBelow = CrumbleBelow;
            player.safety = Safety;
            LandHeavily(player);

            var builder = new Builder(root, baysWide, baysDeep);
            for (int f = 0; f < storeys; f++)
            {
                float height = f * Storey;
                builder.Floor($"Floor {f}", height);
                builder.Frame(f, height);
                builder.Wall(f, height);
            }

            builder.Floor("Roof", storeys * Storey);
            return building;
        }

        // Four storeys that come down weigh hundreds of tonnes on a few thin columns: they cannot roll off in one
        // piece. So what is cut off splits wherever it lands, at a knock as well as at a blow, however far it leans,
        // and the underside of every part of it is crushed until nothing taller than a storey is left.
        static void LandHeavily(BakedBuilding player)
        {
            player.toppleLanding = 0f;
            player.breakSpeed = 1f;
            player.breakReach = 0.6f;
            player.splitAbove = 1.5f;
            player.crushAbove = 2.5f;
            player.crushDepth = 1f;
            player.crunch = 90;
            player.shedAbove = 1.5f;
            player.shedRate = 16f;
            // A frame that leans creaking on the rubble counts as at rest, so it lets go of its joints and comes down.
            player.stillSpeed = 0.5f;
        }

        [MenuItem("GameObject/Rupture/Sample Tower", false, 10)]
        static void Menu(MenuCommand command) => RuptureCreateMenu.Place(Create(Vector3.zero).gameObject, command);

        // Puts up its parts, a storey at a time.
        sealed class Builder
        {
            const float Clear = Storey - Slab;      // between two floors

            readonly GameObject root;
            readonly int wide, deep;                // bays
            readonly Material concrete = SampleParts.Sample("Sample Concrete"), stone = SampleParts.Sample("Sample Stone"), glass = SampleParts.Sample("Sample Tower Glass");
            readonly RuptureMaterial glassKind = BreakableBuildingBaker.Preset("Glass");

            /// <summary>Initializes a new instance of the <see cref="Builder"/> class.</summary>
            internal Builder(GameObject root, int wide, int deep)
            {
                this.root = root;
                this.wide = wide;
                this.deep = deep;
            }

            // One plate for each bay, so it breaks along the grid.
            internal void Floor(string name, float height)
            {
                for (int x = 0; x < wide; x++)
                    for (int z = 0; z < deep; z++)
                    {
                        var (atX, sizeX) = Plate(x, wide);
                        var (atZ, sizeZ) = Plate(z, deep);
                        Box($"{name} {x} {z}", new Vector3(atX, height + Slab / 2f, atZ), new Vector3(sizeX, Slab, sizeZ), concrete);
                    }
            }

            // A column at every point of the grid.
            internal void Frame(int storey, float height)
            {
                float middle = height + Slab + Clear / 2f;
                for (int x = 0; x <= wide; x++)
                    for (int z = 0; z <= deep; z++)
                        Box($"Column {storey} {x} {z}", new Vector3(Line(x, wide), middle, Line(z, deep)), new Vector3(Column, Clear, Column), concrete);
            }

            // In every bay of the outside a panel below and a pane above, between the columns.
            internal void Wall(int storey, float height)
            {
                float foot = height + Slab, acrossX = Across(wide) / 2f - Panel / 2f, acrossZ = Across(deep) / 2f - Panel / 2f;
                for (int x = 0; x < wide; x++)
                {
                    WallBay($"Front {storey} {x}", new Vector3(Line(x, wide) + Bay / 2f, foot, -acrossZ), false);
                    WallBay($"Back {storey} {x}", new Vector3(Line(x, wide) + Bay / 2f, foot, acrossZ), false);
                }

                for (int z = 0; z < deep; z++)
                {
                    WallBay($"Left {storey} {z}", new Vector3(-acrossX, foot, Line(z, deep) + Bay / 2f), true);
                    WallBay($"Right {storey} {z}", new Vector3(acrossX, foot, Line(z, deep) + Bay / 2f), true);
                }
            }

            // A panel from the floor to the sill, and a pane from the sill to the floor above.
            void WallBay(string name, Vector3 foot, bool alongZ)
            {
                Box($"Panel {name}", foot + Vector3.up * (Sill / 2f), Size(Sill, Panel), stone);
                var pane = Box($"Window {name}", foot + Vector3.up * ((Sill + Clear) / 2f), Size(Clear - Sill, Pane), glass);
                if (glassKind) pane.AddComponent<BreakableElement>().material = glassKind;

                Vector3 Size(float height, float thick) => alongZ ? new Vector3(thick, height, Bay - Column) : new Vector3(Bay - Column, height, thick);
            }

            GameObject Box(string name, Vector3 centre, Vector3 size, Material material) => SampleParts.Box(root, name, centre, size, material);

            // How far that many bays reach, outer columns and all.
            static float Across(int bays) => bays * Bay + Column;

            // Where a line of the grid stands, measured from the middle.
            static float Line(int i, int bays) => (i - bays / 2f) * Bay;

            // Where a floor plate has its middle and how far it reaches, one way: those at the rim cover the outer columns too.
            static (float middle, float size) Plate(int i, int bays)
            {
                float size = Bay + (i == 0 ? Column / 2f : 0f) + (i == bays - 1 ? Column / 2f : 0f);
                return (-Across(bays) / 2f + (i == 0 ? 0f : Column / 2f + i * Bay) + size / 2f, size);
            }
        }
    }
}
