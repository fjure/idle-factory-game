using System;
using System.Collections.Generic;
using System.IO;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.EditMode
{
    public sealed class DynamicVisualPoolTests
    {
        private sealed class FakeVisual
        {
            public int Id;
            public bool Active;
        }

        [TestCase(12)]
        [TestCase(25)]
        [TestCase(50)]
        [TestCase(100)]
        [TestCase(200)]
        public void PoolScalesDynamicallyAcrossTargetFactorySizesWithoutFixedLimit(int count)
        {
            var nextId = 0;
            var pool = new DynamicVisualPool<FakeVisual>(
                () => new FakeVisual { Id = nextId++ },
                onRent: v => v.Active = true,
                onReturn: v => v.Active = false);

            var rented = new List<FakeVisual>(count);
            for (var i = 0; i < count; i++)
            {
                var item = pool.Rent();
                Assert.That(item.Active, Is.True);
                rented.Add(item);
            }

            var peak = pool.Snapshot();
            Assert.That(peak.Instantiated, Is.EqualTo(count));
            Assert.That(peak.Active, Is.EqualTo(count));
            Assert.That(peak.Available, Is.EqualTo(0));
            Assert.That(peak.HighWaterMark, Is.EqualTo(count));
            Assert.That(peak.GrowthEvents, Is.EqualTo(count));
            Assert.That(peak.ReuseCount, Is.EqualTo(0));

            for (var i = 0; i < rented.Count; i++)
            {
                pool.Return(rented[i]);
                Assert.That(rented[i].Active, Is.False);
            }

            rented.Clear();
            for (var i = 0; i < count; i++)
            {
                rented.Add(pool.Rent());
            }

            var reused = pool.Snapshot();
            Assert.That(reused.Instantiated, Is.EqualTo(count), "Reuse must not allocate extra instances.");
            Assert.That(reused.ReuseCount, Is.EqualTo(count));
            Assert.That(reused.HighWaterMark, Is.EqualTo(count));

            var scratch = new List<FakeVisual>();
            pool.ReturnAll(scratch);
            Assert.That(pool.ActiveCount, Is.EqualTo(0));
            Assert.That(pool.AvailableCount, Is.EqualTo(count));
        }

        [Test]
        public void PoolStartsLazyAndRejectsDoubleReturnAndCapOverrun()
        {
            var pool = new DynamicVisualPool<FakeVisual>(() => new FakeVisual(), maxCapacity: 2);
            Assert.That(pool.Instantiated, Is.EqualTo(0), "Pool must not eagerly allocate without initialCapacity.");

            var a = pool.Rent();
            var b = pool.Rent();
            Assert.Throws<InvalidOperationException>(() => pool.Rent());

            pool.Return(a);
            Assert.Throws<InvalidOperationException>(() => pool.Return(a));
            pool.Return(b);
            Assert.That(pool.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void ProductionF007ShadersExistAndContainNoDevToolsOrSpikeReferences()
        {
            var dir = Path.Combine(Application.dataPath, "IdleFactory", "Rendering", "Shaders");
            var expected = new[]
            {
                "F007Baked.shader",
                "F007BakedCommon.hlsl",
                "F007Blob.shader",
                "F007PoolDecal.shader"
            };

            foreach (var name in expected)
            {
                var path = Path.Combine(dir, name);
                Assert.That(File.Exists(path), Is.True, $"Missing production shader: {path}");
                var text = File.ReadAllText(path);
                Assert.That(text, Does.Not.Contain("DevTools"), $"{name} must not reference DevTools.");
                Assert.That(text, Does.Not.Contain("Spike"), $"{name} must not reference Spike shaders.");
                Assert.That(text, Does.Not.Contain("_X4_TOON"), $"{name} must not carry experimental toon branch.");
            }
        }
    }
}
