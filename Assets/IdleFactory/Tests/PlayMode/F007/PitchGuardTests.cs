using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T610 review F2: the deck and the depot links are built on the F006 lattice (the Tilemap cell size, the planner's edges and pivots, the link tiles and lanes). Given a
    /// layout of another pitch, <see cref="FactoryDeckView"/> and <see cref="DepotLinkView"/> fail closed: each logs <see cref="FactoryWorldLayout.F006LatticeOnlyCode"/>
    /// once and draws nothing, instead of drawing misaligned; when an F006 layout returns they draw again.
    /// </summary>
    public sealed class PitchGuardTests
    {
        private readonly DeckTestRig rig = new DeckTestRig();

        [TearDown]
        public void TearDown() => rig.Dispose();

        [Test]
        public void TheDeckAndTheLinkViewsRefuseALayoutOfAnotherPitchLogOnceAndDrawAgainOnF006()
        {
            var catalog = rig.Catalog();
            var grid = rig.NewGrid(catalog, DenseLayouts.Shipped(3, LayoutPitch.F006));
            var deck = rig.NewDeck(catalog, rig.Settings(), grid);
            var linkHost = new GameObject("pitch-guard-links");
            rig.Owned.Add(linkHost);
            var links = linkHost.AddComponent<DepotLinkView>();
            links.Configure(catalog);
            links.Bind(grid);

            Assert.That(deck.PitchUnsupported, Is.False);
            Assert.That(links.PitchUnsupported, Is.False);
            Assert.That(deck.Plan, Is.Not.Null);
            Assert.That(links.Plan, Is.Not.Null);
            var deckTiles = DeckTestRig.TileCount(deck.BaseTilemap);
            var linkTiles = DeckTestRig.TileCount(links.Tilemap);
            Assert.That(deckTiles, Is.GreaterThan(0));
            Assert.That(linkTiles, Is.GreaterThan(0));

            using (var captured = new CapturedLog())
            {
                grid.SetLayout(DenseLayouts.Shipped(3, DenseLayouts.Dense));
                Assert.That(deck.PitchUnsupported, Is.True);
                Assert.That(links.PitchUnsupported, Is.True);
                Assert.That(deck.Plan, Is.Null, "no deck plan for a lattice it cannot place");
                Assert.That(links.Plan, Is.Null);
                Assert.That(DeckTestRig.TileCount(deck.BaseTilemap), Is.Zero, "nothing of the F006 deck stays drawn");
                Assert.That(DeckTestRig.TileCount(deck.DeckTilemap), Is.Zero);
                Assert.That(DeckTestRig.TileCount(links.Tilemap), Is.Zero);
                Assert.That(links.DepotRenderer == null || !links.DepotRenderer.enabled, Is.True);

                // Another unsupported layout, and a render: still refused, and not logged again.
                grid.SetLayout(DenseLayouts.Shipped(3, DenseLayouts.DenseBays));
                grid.Render(DeckTestRig.Frame(12, i => SlotCondition.Occupied));
                Assert.That(deck.PitchUnsupported && links.PitchUnsupported, Is.True);

                Assert.That(captured.Errors, Has.Count.EqualTo(2), "one error per view: " + string.Join(" | ", captured.Errors));
                Assert.That(captured.Errors, Has.All.StartWith(FactoryWorldLayout.F006LatticeOnlyCode));
                Assert.That(captured.Errors[0] + captured.Errors[1], Does.Contain("FactoryDeckView").And.Contain("DepotLinkView"));
            }

            // Back to an F006 layout: both draw again.
            grid.SetLayout(DenseLayouts.Shipped(3, LayoutPitch.F006));
            Assert.That(deck.PitchUnsupported, Is.False);
            Assert.That(links.PitchUnsupported, Is.False);
            Assert.That(DeckTestRig.TileCount(deck.BaseTilemap), Is.EqualTo(deckTiles));
            Assert.That(DeckTestRig.TileCount(links.Tilemap), Is.EqualTo(linkTiles));
        }
    }
}
