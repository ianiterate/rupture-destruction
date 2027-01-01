using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The fields of the Breakable Object: in groups that fold away, and only those that do something as it is set.
    public partial class BreakableObjectEditor
    {
        // The Inspector's groups, in the order they are drawn. A field in none of them is drawn last.
        static readonly (string heading, string[] fields)[] Groups =
        {
            ("What it is made of", new[]
            {
                nameof(BreakableObject.material), nameof(BreakableObject.toughness), nameof(BreakableObject.breakOnCollision),
                nameof(BreakableObject.holdTogether), nameof(BreakableObject.fixedTo), nameof(BreakableObject.looseBricksFall), nameof(BreakableObject.bricksStickOut), nameof(BreakableObject.skinnedCut), nameof(BreakableObject.followBones),
            }),
            ("Damage", new[] { nameof(BreakableObject.brokenBy), nameof(BreakableObject.damageAddsUp), nameof(BreakableObject.ignoreBelow), nameof(BreakableObject.showCracks), nameof(BreakableObject.showDents), nameof(BreakableObject.blowsBreakSteel) }),
            ("Loose pieces", new[]
            {
                nameof(BreakableObject.pieceLife), nameof(BreakableObject.lifeFromRest), nameof(BreakableObject.pieceEnd), nameof(BreakableObject.endTime),
                nameof(BreakableObject.breakAgain), nameof(BreakableObject.againPieces), nameof(BreakableObject.againMinSize), nameof(BreakableObject.brokenVersions),
            }),
            ("How it breaks", new[]
            {
                nameof(BreakableObject.ownStyle), nameof(BreakableObject.style), nameof(BreakableObject.pieces), nameof(BreakableObject.seed),
                nameof(BreakableObject.unevenness), nameof(BreakableObject.crackWidth), nameof(BreakableObject.openSpeed), nameof(BreakableObject.bricks),
                nameof(BreakableObject.cutAhead), nameof(BreakableObject.focus), nameof(BreakableObject.focusStrength), nameof(BreakableObject.focusSize),
                nameof(BreakableObject.points), nameof(BreakableObject.slices),
            }),
            ("Surface and broken faces", new[]
            {
                nameof(BreakableObject.keepSurface), nameof(BreakableObject.cutTogether), nameof(BreakableObject.inside), nameof(BreakableObject.insides),
                nameof(BreakableObject.insideScale), nameof(BreakableObject.useInsideRegion), nameof(BreakableObject.insideRegion), nameof(BreakableObject.smoothInside),
            }),
            ("Separate parts and open meshes", new[]
            {
                nameof(BreakableObject.separateIslands), nameof(BreakableObject.islandSize), nameof(BreakableObject.combineIslands),
                nameof(BreakableObject.closeHoles), nameof(BreakableObject.sheetThickness), nameof(BreakableObject.shell),
            }),
            ("Clusters and filters", new[]
            {
                nameof(BreakableObject.clusters), nameof(BreakableObject.dropInside), nameof(BreakableObject.dropSmallerThan),
                nameof(BreakableObject.useBreakRegion), nameof(BreakableObject.breakRegion),
            }),
        };

        // When a field does something, for those that do not always.
        static readonly Dictionary<string, Func<BreakableObjectEditor, bool>> ByOther = new()
        {
            [nameof(BreakableObject.style)] = e => e.On(nameof(BreakableObject.ownStyle)),
            [nameof(BreakableObject.cutTogether)] = e => e.Breakable.TryGetComponent<MeshFilter>(out _),
            [nameof(BreakableObject.insideRegion)] = e => e.On(nameof(BreakableObject.useInsideRegion)),
            [nameof(BreakableObject.skinnedCut)] = e => e.Breakable.TryGetComponent<SkinnedMeshRenderer>(out _),
            [nameof(BreakableObject.followBones)] = e => e.On(nameof(BreakableObject.holdTogether)) && e.Breakable.TryGetComponent<SkinnedMeshRenderer>(out _),
            [nameof(BreakableObject.fixedTo)] = e => e.On(nameof(BreakableObject.holdTogether)),
            [nameof(BreakableObject.looseBricksFall)] = e => e.On(nameof(BreakableObject.holdTogether)) && e.OfBrick(),
            [nameof(BreakableObject.bricksStickOut)] = e => e.On(nameof(BreakableObject.holdTogether)) && e.On(nameof(BreakableObject.looseBricksFall)) && e.OfBrick(),
            [nameof(BreakableObject.breakRegion)] = e => e.On(nameof(BreakableObject.useBreakRegion)),
            [nameof(BreakableObject.ignoreBelow)] = e => e.On(nameof(BreakableObject.damageAddsUp)),
            [nameof(BreakableObject.againPieces)] = e => e.Breakable.breakAgain > 0,
            [nameof(BreakableObject.againMinSize)] = e => e.Breakable.breakAgain > 0,
            [nameof(BreakableObject.pieceEnd)] = e => e.Breakable.pieceLife > 0f,
            [nameof(BreakableObject.lifeFromRest)] = e => e.Breakable.pieceLife > 0f,
            [nameof(BreakableObject.endTime)] = e => e.Breakable.pieceLife > 0f && e.Breakable.pieceEnd is PieceEnd.Sink or PieceEnd.Shrink,
            [nameof(BreakableObject.islandSize)] = e => e.On(nameof(BreakableObject.separateIslands)),
            [nameof(BreakableObject.combineIslands)] = e => e.On(nameof(BreakableObject.separateIslands)),
            [nameof(BreakableObject.sheetThickness)] = e => e.On(nameof(BreakableObject.closeHoles)),
            [nameof(BreakableObject.shell)] = e => e.On(nameof(BreakableObject.closeHoles)),
        };

        // (All of these are shown while the objects selected are cut in different patterns.)
        static readonly Dictionary<string, Func<FracturePattern, bool>> ByPattern = new()
        {
            [nameof(BreakableObject.pieces)] = PatternRules.UsesCount,
            [nameof(BreakableObject.unevenness)] = PatternRules.UsesUnevenness,
            [nameof(BreakableObject.focusStrength)] = PatternRules.UsesCrowding,
            [nameof(BreakableObject.focusSize)] = PatternRules.UsesCrowding,
            [nameof(BreakableObject.focus)] = pattern => PatternRules.UsesCrowding(pattern) || pattern == FracturePattern.Radial,
            [nameof(BreakableObject.bricks)] = pattern => pattern == FracturePattern.Bricks,
        };

        // Of an object as it is set now, whether by itself or by its material. Voronoi without either.
        static FracturePattern PatternOf(BreakableObject one)
        {
            var style = one.ownStyle ? one.style : one.material ? one.material.style : null;
            return style?.pattern ?? FracturePattern.Voronoi;
        }

        static bool Uses(BreakableObject one, FracturePattern pattern) => PatternOf(one) == pattern;

        // The pattern every selected object is cut in, or null when they differ.
        FracturePattern? CommonPattern()
        {
            var first = PatternOf(Breakable);
            return Array.TrueForAll(targets, one => Uses((BreakableObject)one, first)) ? first : null;
        }

        // (Without a material it is concrete.)
        bool OfBrick() => Array.Exists(targets, one => ((BreakableObject)one).Material.behaviour == BreakBehaviour.Masonry);

        bool On(string field)
        {
            var property = serializedObject.FindProperty(field);
            return property.boolValue || property.hasMultipleDifferentValues;
        }

        // Whether a field does anything with the settings as they stand.
        bool Applies(string field, FracturePattern? pattern)
        {
            if (ByOther.TryGetValue(field, out var other)) return other(this);
            if (!pattern.HasValue || !ByPattern.TryGetValue(field, out var uses)) return true;
            return uses(pattern.Value) && !(field == nameof(BreakableObject.pieces) && AllSizedByCell());
        }

        void DrawFields(FracturePattern? pattern)
        {
            var drawn = new HashSet<string> { "m_Script", nameof(BreakableObject.baked) };
            foreach (var (heading, fields) in Groups)
            {
                drawn.UnionWith(fields);
                EditorGUILayout.Space();
                if (!Open(heading)) continue;
                foreach (var field in fields) DrawField(field, pattern);
            }

            // Anything added to the component since: never hidden for want of a group.
            var it = serializedObject.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
                if (!drawn.Contains(it.name)) EditorGUILayout.PropertyField(it, true);
        }

        void DrawField(string field, FracturePattern? pattern)
        {
            bool one = !serializedObject.isEditingMultipleObjects;
            switch (field)
            {
                case nameof(BreakableObject.slices):
                    if (one && pattern == FracturePattern.Slices) SliceButtons(Breakable);
                    return;
                case nameof(BreakableObject.points):
                    if (one && pattern == FracturePattern.Custom) PointButtons(Breakable);
                    return;
            }

            if (!Applies(field, pattern)) return;
            RuptureGUI.FieldWithUnit(serializedObject.FindProperty(field));
            if (field == nameof(BreakableObject.ownStyle)) PatternLine(pattern, one);
            if (field == nameof(BreakableObject.cutAhead) && one && Breakable.cutAhead && !Breakable.Cutting.CutsAhead)
                EditorGUILayout.HelpBox("With Skinned Cut set to In Pose (or with no bones) a skinned mesh is cut when struck, in the pose it holds, and breaks a moment later when the cut is done.", MessageType.None);
        }

        // While the object has no style of its own: the pattern it is cut in, and where that comes from.
        void PatternLine(FracturePattern? pattern, bool one)
        {
            if (!pattern.HasValue || On(nameof(BreakableObject.ownStyle))) return;
            string comesFrom = one && !Breakable.material ? "no material: concrete" : "from its material";
            EditorGUILayout.LabelField(new GUIContent("Pattern", "The pattern its material sets. Turn on Own Style to set another here."), new GUIContent($"{pattern.Value} ({comesFrom})"));
        }
    }
}
