using System.Collections.Generic;
using System.Linq;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T651 (N2): the content-key check of a look switch judges what the profile renders. A mesh profile (look C) resolves the machine keys through its meshes and every other key through its
    /// sprite catalog; a sprite profile resolves everything through its catalog as before; a missing key is refused with the coded error, never answered from another profile or machine.
    /// </summary>
    public sealed class LookPresentationKeyResolverTests
    {
        private const string Code = "presentation.key.unresolved";
        private LookProfileTestKit kit;
        private readonly List<Object> owned = new List<Object>();

        [SetUp]
        public void SetUp() => kit = new LookProfileTestKit();

        [TearDown]
        public void TearDown()
        {
            kit.Dispose();
            foreach (var item in owned)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            owned.Clear();
        }

        private static LookProfile AssetC() => AssetDatabase.LoadAssetAtPath<LookProfile>(F007CArtIntegration.ProfilePath);

        // The check the bootstrap installs, over a stand-in content that names the given keys (the same composed resolver, the same coded error).
        private static System.Func<LookProfile, PresentationSpriteCatalog, string> Check(params string[] contentKeys) => (profile, catalog) =>
        {
            var resolver = new LookPresentationKeyResolver(profile, catalog);
            var missing = contentKeys.FirstOrDefault(k => !resolver.IsResolved(k));
            return missing == null ? null : Code + ": Presentation key '" + missing + "' does not resolve.";
        };

        private static string SpriteKeyOf(LookProfile profile) =>
            profile.RequirementTable.Rows.Select(r => r.Key).First(k => MeshMachineCatalog.For(k) == null && profile.SpriteCatalog.TryGet(k, out _));

        private LookProfileResolver ResolverOver(LookProfile profile, System.Func<LookProfile, PresentationSpriteCatalog, string> check)
        {
            var scene = kit.CatalogFor(LookProfileRequirementTable.F006(), true);
            var source = new FakeLookProfileSource().Hold(profile);
            var resolver = new LookProfileResolver(kit.F006(), scene, source, true, _ => { });
            Assert.That(resolver.Resolve(), Is.True, resolver.Error);
            resolver.SetContentKeyCheck(check);
            source.Select(profile.Id);
            return resolver;
        }

        [Test]
        public void AMeshProfileWithACompleteMeshCatalogPassesTheKeyCheckAndMachineKeysNeedNoSprites()
        {
            var profile = AssetC();
            Assert.That(profile.DrawsMeshes, Is.True);
            Assert.That(profile.SpriteCatalog.TryGet(MeshMachineCatalog.AssemblerKey, out _), Is.False, "look C registers no machine sprite: this is why the sprite-only check refused it");
            var spriteKey = SpriteKeyOf(profile);
            var resolver = ResolverOver(profile, Check(MeshMachineCatalog.AssemblerKey, MeshMachineCatalog.MinerKey, MeshMachineCatalog.SmelterKey, MeshMachineCatalog.PressKey, spriteKey));
            Assert.That(resolver.Active.Id, Is.EqualTo(LookProfile.PrototypeCId), resolver.Error);
            Assert.That(resolver.Error, Is.Empty);
        }

        [Test]
        public void AMeshProfileMissingAMachineMeshIsRefusedWithTheCodedErrorAndTheCurrentProfileStays()
        {
            var profile = AssetC();
            var kept = profile.MeshMachines.Where(b => b.key != MeshMachineCatalog.AssemblerKey).ToArray();
            var broken = LookProfile.Create(LookProfile.PrototypeCId, true, profile.SpriteCatalog, profile.RequirementTable, profile.PixelsPerUnit);
            owned.Add(broken);
            broken.ConfigureRendering(LookWorldRenderer.Universal, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
            broken.ConfigureMeshes(kept.Select(b => b.prefab).ToArray(), profile.WorldRendererAsset, profile.SortOrders, profile.MeshDepth);
            broken.ConfigureMeshMachines(kept);
            broken.ConfigureLayoutPitch(new LayoutPitchSettings { pitchWorld = new Vector2(2.9166667f, 2.25f) });
            Assert.That(new LookPresentationKeyResolver(broken, broken.SpriteCatalog).IsResolved(MeshMachineCatalog.AssemblerKey), Is.False, "a missing machine mesh is never answered by another machine");
            Assert.That(new LookPresentationKeyResolver(broken, broken.SpriteCatalog).IsResolved(MeshMachineCatalog.MinerKey), Is.True);

            // The profile itself is invalid (rule 3) before the content check; the check alone is judged on a profile the resolver accepts, so it uses the check directly.
            Assert.That(Check(MeshMachineCatalog.AssemblerKey)(broken, broken.SpriteCatalog), Does.StartWith(Code).And.Contain(MeshMachineCatalog.AssemblerKey));
            Assert.That(Check(MeshMachineCatalog.MinerKey)(broken, broken.SpriteCatalog), Is.Null);
        }

        [Test]
        public void AMeshProfileMissingANonMachineKeyIsRefusedWithTheCodedError()
        {
            var profile = AssetC();
            var resolver = ResolverOver(profile, Check(MeshMachineCatalog.AssemblerKey, "F003-NOT-A-REGISTERED-KEY"));
            Assert.That(resolver.Active.Id, Is.EqualTo(LookProfile.F006Id), "the switch is refused and the current profile stays");
            Assert.That(resolver.Error, Does.StartWith(Code).And.Contain("F003-NOT-A-REGISTERED-KEY"));
        }

        [Test]
        public void ASpriteProfileStillResolvesEveryKeyThroughItsCatalogAndAMissingSpriteKeyIsRefused()
        {
            var table = LookProfileTestKit.SmallTable();
            var lacking = kit.Profile(LookProfile.PrototypeBId, true, kit.CatalogFor(table, false, new[] { "T-GLYPH" }), table);
            var complete = kit.Profile(LookProfile.PrototypeAId, true, kit.CatalogFor(table, false), table);
            Assert.That(lacking.DrawsMeshes, Is.False);
            Assert.That(new LookPresentationKeyResolver(complete, complete.SpriteCatalog).IsResolved("T-GLYPH"), Is.True);
            Assert.That(new LookPresentationKeyResolver(lacking, lacking.SpriteCatalog).IsResolved("T-GLYPH"), Is.False);
            // A machine key is NOT answered by a mesh for a sprite profile: it needs its sprite.
            Assert.That(new LookPresentationKeyResolver(complete, complete.SpriteCatalog).IsResolved(MeshMachineCatalog.AssemblerKey), Is.False);
            Assert.That(Check("T-GLYPH")(lacking, lacking.SpriteCatalog), Does.StartWith(Code));
            Assert.That(Check("T-GLYPH")(complete, complete.SpriteCatalog), Is.Null);
        }
    }
}
