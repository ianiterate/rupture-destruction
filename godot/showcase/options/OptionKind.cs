namespace Rupture.Showcase;

/// <summary>What an option is, and so how it is changed.</summary>
enum OptionKind
{
    /// <summary>On or off.</summary>
    Switch,

    /// <summary>A number, with a slider.</summary>
    Number,

    /// <summary>One of a list.</summary>
    Choice,

    /// <summary>Several numbers: a point, a size, a box.</summary>
    Numbers,

    /// <summary>A colour.</summary>
    Colour,

    /// <summary>A name.</summary>
    Text,

    /// <summary>What something is made of.</summary>
    Matter,

    /// <summary>A picture that is read: the one that is there, or none.</summary>
    Picture,
}
