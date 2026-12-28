using NUnit.Framework;
using Rupture.Editor;

namespace Rupture.Tests
{
    /// <summary>The colours that show what the parts of a building carry.</summary>
    public class StrainColourTests
    {
        /// <summary>A part that carries what it was made for is green, halfway to its limit yellow and from its limit on red, however much margin the building has.</summary>
        /// <param name="safety">How many times its own load each part can carry.</param>
        [Test]
        public void AWholeBuildingIsGreenAndWhatIsAtItsLimitRed([Values(1.1f, 1.25f, 3f, 10f)] float safety)
        {
            float made = 1f / safety;
            var whole = LoadColour.Of(made, safety);
            Assert.That(whole.g, Is.GreaterThan(whole.r * 2f), "made for it");
            var half = LoadColour.Of((1f + made) * 0.5f, safety);
            Assert.That(half.r, Is.GreaterThan(0.9f), "halfway: yellow");
            Assert.That(half.g, Is.GreaterThan(0.7f), "halfway: yellow");
            foreach (float strain in new[] { 1f, 2.5f })
            {
                var over = LoadColour.Of(strain, safety);
                Assert.That(over.r, Is.GreaterThan(over.g * 2f), $"{strain} times its limit");
            }
        }

        /// <summary>The more a part carries, the more solid it is drawn, so what matters stands out.</summary>
        [Test]
        public void WhatCarriesMoreIsMoreSolid()
        {
            float was = 0f;
            for (float strain = 0f; strain <= 1f; strain += 0.1f)
            {
                float now = LoadColour.Of(strain, 3f).a;
                Assert.That(now, Is.GreaterThan(was), $"at {strain}");
                was = now;
            }
        }
    }
}
