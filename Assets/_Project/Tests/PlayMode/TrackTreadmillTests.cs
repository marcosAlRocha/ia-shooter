using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class TrackTreadmillTests
    {
        private const int COUNT = 6;
        private const float LENGTH = 12f;

        private GameObject host;
        private Transform[] segments;
        private TrackTreadmill treadmill;

        [SetUp]
        public void SetUp()
        {
            WorldScroll.Speed = 0f;
            host = new GameObject("TreadmillTest");
            host.SetActive(false);
            treadmill = host.AddComponent<TrackTreadmill>();

            segments = new Transform[COUNT];
            for (int i = 0; i < COUNT; i++)
            {
                GameObject segment = new GameObject($"Segment{i}");
                segment.transform.SetParent(host.transform, false);
                segments[i] = segment.transform;
            }

            typeof(TrackTreadmill).GetField("segments", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(treadmill, segments);
            host.SetActive(true); // Awake posiciona
        }

        [TearDown]
        public void TearDown()
        {
            WorldScroll.Speed = 0f;
            UnityEngine.Object.DestroyImmediate(host);
        }

        [UnityTest]
        public IEnumerator Segments_StartContiguous_CoveringTheViewport()
        {
            yield return null;

            for (int i = 0; i < COUNT; i++) Assert.AreEqual(-6f + i * LENGTH, segments[i].position.z, 1e-4f);
            Assert.AreEqual(COUNT, treadmill.SegmentCount);
        }

        [UnityTest]
        public IEnumerator Tick_MovesTheTrackAtTheWorldScrollSpeed()
        {
            yield return null;
            WorldScroll.Speed = 4f;

            treadmill.Tick(0.5f);

            Assert.AreEqual(-6f - 2f, segments[0].position.z, 1e-4f);
            Assert.AreEqual(-6f + LENGTH - 2f, segments[1].position.z, 1e-4f);
        }

        [UnityTest]
        public IEnumerator StoppedWorld_KeepsTheTrackStill()
        {
            yield return null;
            WorldScroll.Speed = 0f;

            treadmill.Tick(5f);

            Assert.AreEqual(-6f, segments[0].position.z);
            Assert.AreEqual(0f, treadmill.Offset);
        }

        [UnityTest]
        public IEnumerator SegmentThatLeavesInFront_ComesBackAtTheEndOfTheQueue()
        {
            yield return null;
            WorldScroll.Speed = 6f;

            treadmill.Tick(2f); // 12 m: exatamente um segmento

            // O segmento 0 saiu pela frente e reapareceu onde estava o fim da fila; a pista é a mesma de antes.
            for (int i = 0; i < COUNT; i++) Assert.AreEqual(-6f + i * LENGTH, segments[i].position.z, 1e-3f);
            Assert.AreEqual(0f, treadmill.Offset, 1e-3f);

            treadmill.Tick(1f); // 6 m: meio segmento
            Assert.AreEqual(6f, treadmill.Offset, 1e-3f);
            Assert.AreEqual(-12f, segments[0].position.z, 1e-3f, "segmento 0 já está atrás da tropa");
        }

        [UnityTest]
        public IEnumerator NeverLeavesGapsOrOverlaps_AtAnyOffset()
        {
            yield return null;
            WorldScroll.Speed = 5.3f;
            System.Random random = new System.Random(7);

            for (int step = 0; step < 500; step++)
            {
                treadmill.Tick((float)random.NextDouble() * 0.2f);

                for (int i = 1; i < COUNT; i++)
                {
                    Assert.AreEqual(LENGTH, segments[i].position.z - segments[i - 1].position.z, 1e-3f, $"emenda {i} no passo {step}");
                }
            }
        }

        [UnityTest]
        public IEnumerator Track_AlwaysCoversTheVisibleAndSpawnArea()
        {
            yield return null;
            WorldScroll.Speed = 7f;

            for (int step = 0; step < 300; step++)
            {
                treadmill.Tick(0.1f);

                float start = segments[0].position.z - LENGTH / 2f;
                float end = segments[COUNT - 1].position.z + LENGTH / 2f;
                Assert.LessOrEqual(start, -6f, "cobre a área atrás da tropa");
                Assert.GreaterOrEqual(end, 45f, "cobre a linha de spawn (Z = 40) e a vista inteira");
            }
        }

        [UnityTest]
        public IEnumerator AfterAnEnormousDistance_PositionsStayExact()
        {
            yield return null;
            WorldScroll.Speed = 5f;

            for (int i = 0; i < 20000; i++) treadmill.Tick(1f); // 100.000 m

            for (int i = 0; i < COUNT; i++) Assert.AreEqual(treadmill.CenterZ(i), segments[i].position.z, 1e-3f);
            Assert.That(treadmill.Offset, Is.InRange(0f, LENGTH));
            Assert.AreEqual(LENGTH, segments[1].position.z - segments[0].position.z, 1e-3f, "sem erro acumulado");
        }

        [UnityTest]
        public IEnumerator ResetTrack_ReturnsToTheStart()
        {
            yield return null;
            WorldScroll.Speed = 3f;
            treadmill.Tick(1.7f);

            treadmill.ResetTrack();

            Assert.AreEqual(0f, treadmill.Offset);
            Assert.AreEqual(-6f, segments[0].position.z, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Tick_AllocatesNothing()
        {
            yield return null;
            WorldScroll.Speed = 5f;
            for (int i = 0; i < 30; i++) treadmill.Tick(0.016f);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) treadmill.Tick(0.016f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
        }
    }
}
