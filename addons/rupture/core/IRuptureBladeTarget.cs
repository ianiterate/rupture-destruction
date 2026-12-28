// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>
    /// Something a <see cref="RuptureBlade"/> can cut. Breakable objects, their held pieces and baked buildings
    /// are; a game's own breakable implements this on the object that has its collider (or a parent of it),
    /// and the blade cuts it like the rest.
    /// </summary>
    public interface IRuptureBladeTarget
    {
        /// <summary>A blade passes through it. Cut what the blade's plane or slot reaches.</summary>
        /// <param name="cut">The cut: its plane, its slot and the blade's settings.</param>
        /// <returns>True if anything was cut.</returns>
        bool CutBy(in BladeCut cut);
    }
}
