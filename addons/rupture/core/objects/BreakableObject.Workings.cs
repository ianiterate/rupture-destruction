// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    // The inner workings of a breakable object, one class for each job, the lowest first: each asks only those above it in
    // this list, and the object (its settings, whether it has broken, whom it tells). Nothing below may be asked for by what
    // is above it. Each is made when it is first asked for, for the Editor asks an object for its cut without waking it.
    public partial class BreakableObject
    {
        ObjectSolid solid;
        ObjectSources sources;
        PieceLooks looks;
        CutPattern pattern;
        ObjectCutting cutting;
        PieceBones bones;
        PieceThrow throwing;
        ReadyPieces ahead;
        PieceMaker maker;
        BreakingAgain again;
        ObjectFooting footing;
        ObjectBacking backing;
        HeldPieces held;
        ObjectCracks cracks;
        ObjectDents dents;
        WholeObject whole;
        ObjectWeakness weakness;
        ObjectHeat heat;
        BlowCosts costs;
        BlowDamage blowDamage;
        PreparedVersion version;
        ObjectBreaking breaking;
        ObjectSlicing slicing;
        WaitingBlow waiting;
        ObjectBlows blows;
        ObjectInField inField;

        internal ObjectSolid Solid => solid ??= new ObjectSolid(this);

        internal ObjectSources Sources => sources ??= new ObjectSources(this);

        internal PieceLooks Looks => looks ??= new PieceLooks(this);

        internal CutPattern Pattern => pattern ??= new CutPattern(this);

        internal ObjectCutting Cutting => cutting ??= new ObjectCutting(this);

        /// <summary>Whether it is brick that stands by resting on what is under it (see <see cref="looseBricksFall"/>).</summary>
        internal bool OfRestingBricks => looseBricksFall && holdTogether && Material.behaviour == BreakBehaviour.Masonry;

        internal PieceBones Bones => bones ??= new PieceBones(this);

        internal PieceThrow Throwing => throwing ??= new PieceThrow(this);

        internal ReadyPieces Ahead => ahead ??= new ReadyPieces(this);

        internal PieceMaker Maker => maker ??= new PieceMaker(this);

        internal BreakingAgain Again => again ??= new BreakingAgain(this);

        internal ObjectFooting Footing => footing ??= new ObjectFooting(this);

        internal ObjectBacking Backing => backing ??= new ObjectBacking(this);

        internal HeldPieces Held => held ??= new HeldPieces(this);

        internal ObjectCracks Cracks => cracks ??= new ObjectCracks(this);

        internal ObjectDents Dents => dents ??= new ObjectDents(this);

        internal WholeObject Whole => whole ??= new WholeObject(this);

        internal ObjectWeakness Weakness => weakness ??= new ObjectWeakness();

        internal ObjectHeat Heat => heat ??= new ObjectHeat(this);

        internal BlowCosts Costs => costs ??= new BlowCosts(this);

        internal BlowDamage BlowDamage => blowDamage ??= new BlowDamage(this);

        internal PreparedVersion Version => version ??= new PreparedVersion(this);

        internal ObjectBreaking Breaking => breaking ??= new ObjectBreaking(this);

        internal ObjectSlicing Slicing => slicing ??= new ObjectSlicing(this);

        internal WaitingBlow Waiting => waiting ??= new WaitingBlow(this);

        internal ObjectBlows Blows => blows ??= new ObjectBlows(this);

        internal ObjectInField InField => inField ??= new ObjectInField(this);
    }
}
