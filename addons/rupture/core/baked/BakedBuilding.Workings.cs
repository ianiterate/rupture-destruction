// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Baked
{
    // The inner workings of a building, one class for each job, the lowest first: each asks only those above it in this list,
    // and the building (its settings, its clock, whom it tells). Nothing below may be asked for by what is above it.
    public partial class BakedBuilding
    {
        internal BuildingPieces pieces;
        internal BuildingLinks links;
        internal BrickRest brickRest;
        internal BuildingLevels levels;
        internal PieceHeat heat;
        internal PieceStrength strength;
        internal BuildingSections sections;
        internal BuildingBodies bodies;
        internal PartShapes partShapes;
        internal PartGroups groups;
        internal BuildingDebris debris;
        internal PieceBends bends;
        internal BuildingBends bendLook;
        internal PieceCracks cracked;
        internal BuildingCracks crackLook;
        internal BuildingMarks marks;
        internal FieldDrive fieldDrive;
        internal Connectivity connectivity;
        internal PieceBreaker breaker;
        internal PieceDamage damage;
        internal PieceReach reached;
        internal RubbleMemory memory;
        internal PartStrains strains;
        internal BuildingSway sway;
        internal BuildingPushes pushes;
        internal Footing footing;
        internal GivingWay givingWay;
        internal Toppling toppling;
        internal Storeys storeys;
        internal StrainParts strainParts;
        internal DeckRiders riders;
        internal BendSpans spans;
        internal StrainJoints joints;
        internal WholeLoads wholeLoads;
        internal FieldReach fieldReach;
        internal FieldLoads fieldLoads;
        internal StrainLoads loads;
        internal SpanSnapping snapping;
        internal BuildingStrain strainer;
        internal BuildingHeat heater;
        internal BuildingFields fields;
        internal OrderedCollapse collapse;
        internal PartRests rests;
        internal PartWeights weights;
        internal ProppedParts proppedParts;
        internal PartLandings landings;
        internal PartsInAir air;
        internal LeavingParts leaving;
        internal BuildingRubble rubble;
        internal BuildingStrikes strikes;
        internal HotLook hotLook;
        internal SawnPieces sawn;
        internal SawnLook sawnLook;
        internal BuildingSaw saw;
        internal BuildingDraw drawing;

        void MakeWorkings()
        {
            pieces = new BuildingPieces(this);
            links = new BuildingLinks(this);
            brickRest = new BrickRest(this);
            levels = new BuildingLevels(this);
            heat = new PieceHeat(this);
            strength = new PieceStrength(this);
            sections = new BuildingSections(this);
            bodies = new BuildingBodies(this);
            partShapes = new PartShapes(this);
            groups = new PartGroups(this);
            debris = new BuildingDebris(this);
            bends = new PieceBends(this);
            bendLook = new BuildingBends(this);
            cracked = new PieceCracks(this);
            crackLook = new BuildingCracks(this);
            marks = new BuildingMarks(this);
            sawn = new SawnPieces(this);
            sawnLook = new SawnLook(this);
            fieldDrive = new FieldDrive(this);
            connectivity = new Connectivity(this);
            breaker = new PieceBreaker(this);
            damage = new PieceDamage(this);
            reached = new PieceReach(this);
            memory = new RubbleMemory(this);
            strains = new PartStrains(this);
            sway = new BuildingSway(this);
            pushes = new BuildingPushes(this);
            footing = new Footing(this);
            givingWay = new GivingWay(this);
            toppling = new Toppling(this);
            storeys = new Storeys(this);
            strainParts = new StrainParts(this);
            riders = new DeckRiders(this);
            spans = new BendSpans(this);
            joints = new StrainJoints(this);
            wholeLoads = new WholeLoads(this);
            fieldReach = new FieldReach(this);
            fieldLoads = new FieldLoads(this);
            loads = new StrainLoads(this);
            snapping = new SpanSnapping(this);
            strainer = new BuildingStrain(this);
            heater = new BuildingHeat(this);
            fields = new BuildingFields(this);
            collapse = new OrderedCollapse(this);
            rests = new PartRests();
            weights = new PartWeights(this);
            proppedParts = new ProppedParts(this);
            landings = new PartLandings(this);
            air = new PartsInAir(this);
            leaving = new LeavingParts(this);
            rubble = new BuildingRubble(this);
            saw = new BuildingSaw(this);
            strikes = new BuildingStrikes(this);
            hotLook = new HotLook(this);
            drawing = new BuildingDraw(this);
        }
    }
}
