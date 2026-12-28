// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Baked
{
    /// <summary>A loose part of a baked building, for <see cref="LeftBehind"/>: it freezes and goes as the building's rubble does.</summary>
    sealed class LeftBody : LeftPart
    {
        readonly BakedBody part;

        /// <summary>Initializes a new instance of the <see cref="LeftBody"/> class.</summary>
        /// <param name="part">The part.</param>
        internal LeftBody(BakedBody part)
            : base(part.rb) => this.part = part;

        /// <inheritdoc />
        internal override float Radius => part.radius;

        /// <inheritdoc />
        internal override bool Lies => part.Lies;

        /// <inheritdoc />
        internal override bool IsPushed => part.pushers > 0;

        /// <inheritdoc />
        protected override bool Stop() => part.building.rubble.Hold(part);

        /// <inheritdoc />
        protected override void LetGo() => part.building.bodies.Unfreeze(part);

        /// <inheritdoc />
        protected override void Remove() => part.building.rubble.TakeAway(part);
    }
}
