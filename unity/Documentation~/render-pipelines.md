# Render pipelines

Rupture works under the Built-in Render Pipeline, the Universal Render Pipeline (URP) and the High
Definition Render Pipeline (HDRP). Nothing has to be set: it looks at the pipeline the project uses.

| Built-in | Universal | High Definition |
| --- | --- | --- |
| ![Built-in](images/pipeline-builtin.jpg) | ![Universal](images/pipeline-urp.jpg) | ![High Definition](images/pipeline-hdrp.jpg) |

The same test scene in each: the sample column, pane and building, broken. (The HDRP picture is brighter
only because the test scene has no exposure set up.)

## What differs

| | Built-in | Universal | High Definition |
| --- | --- | --- | --- |
| Your own materials on breakable things | Yes | Yes | Yes |
| The package's materials (Broken Inside, Sample Stone, Sample Glass) | Yes, a Standard set | Yes | Yes, an HDRP/Lit set |
| Dust | Yes | Yes | Yes |
| A baked building's loose pieces, with **Merge Draws** off | Instanced, a call per kind of piece | The same; a piece alone of its kind is drawn without instancing | As under Universal |
| Small debris | Instanced, one draw call per kind | One or two draw calls for all of it | Instanced, one draw call per kind |
| The demo scenes | Yes | Yes | Yes |

**Your own materials.** Pieces are drawn with the material the object already has, and the faces a break
opens with its **Inside** material. Rupture never swaps a shader, so any shader of your pipeline works,
including your own.

**The package's materials.** `Packages/com.ianiterate.rupture/Materials` holds each of them three times: the Universal ones
in the folder itself, and sets in `BuiltIn` and `HDRP`. A new Breakable Object, the sample objects and the
bake pick the set for the pipeline in use. `RupturePipeline.Current` says which that is.

**Debris.** Under URP every small piece of debris is drawn in one or two draw calls with Rupture's own
shader. Under the other two it is drawn with each material's own shader, instanced, which is one draw call
for each kind of debris (a material and a shape). That is a handful of calls in practice.

**Dust.** One plain unlit shader that needs none of the pipelines' libraries, so it is the same everywhere.
Under HDRP it is not affected by fog or exposure.

## The demo scenes

A sample's materials come in three sets, in folders named `URP`, `BuiltIn` and `HDRP`. When the sample is
imported, the set for your pipeline is copied over the materials the scenes use, so the scenes need no
change. If you change the project's pipeline later, choose
**Window > Rupture > Fit Sample Materials To Render Pipeline**.

Under HDRP, add a Volume with a sky and exposure to a demo scene to light it as you like: the scenes ship
with a plain directional light and ambient colour, which every pipeline reads.

## Another pipeline

Under a custom render pipeline Rupture still breaks things and draws the pieces with your materials. The
package's own materials have no set for it, so give your objects an **Inside** material of your own.
