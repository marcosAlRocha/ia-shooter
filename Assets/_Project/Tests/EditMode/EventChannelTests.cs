using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    public class EventChannelTests
    {
        [Test]
        public void GameEvent_Raise_InvokesAllListeners()
        {
            GameEventSO evt = ScriptableObject.CreateInstance<GameEventSO>();
            int a = 0, b = 0;
            evt.RegisterListener(() => a++);
            evt.RegisterListener(() => b++);

            evt.Raise();

            Assert.AreEqual(1, a);
            Assert.AreEqual(1, b);
            Object.DestroyImmediate(evt);
        }

        [Test]
        public void GameEvent_Unregister_StopsCalls()
        {
            GameEventSO evt = ScriptableObject.CreateInstance<GameEventSO>();
            int calls = 0;
            System.Action listener = () => calls++;
            evt.RegisterListener(listener);
            evt.UnregisterListener(listener);

            evt.Raise();

            Assert.AreEqual(0, calls);
            Assert.AreEqual(0, evt.ListenerCount);
            Object.DestroyImmediate(evt);
        }

        [Test]
        public void GameEvent_DuplicateRegistration_IsIgnored()
        {
            GameEventSO evt = ScriptableObject.CreateInstance<GameEventSO>();
            int calls = 0;
            System.Action listener = () => calls++;
            evt.RegisterListener(listener);
            evt.RegisterListener(listener);

            evt.Raise();

            Assert.AreEqual(1, calls);
            Object.DestroyImmediate(evt);
        }

        [Test]
        public void GameEvent_ListenerUnregisteringItselfDuringRaise_DoesNotThrow()
        {
            GameEventSO evt = ScriptableObject.CreateInstance<GameEventSO>();
            int calls = 0;
            System.Action self = null;
            self = () => { calls++; evt.UnregisterListener(self); };
            evt.RegisterListener(self);
            evt.RegisterListener(() => calls++);

            Assert.DoesNotThrow(() => evt.Raise());
            Assert.AreEqual(2, calls);
            Object.DestroyImmediate(evt);
        }

        [Test]
        public void IntEvent_Raise_PassesValue()
        {
            IntEventSO evt = ScriptableObject.CreateInstance<IntEventSO>();
            int received = -1;
            evt.RegisterListener(v => received = v);

            evt.Raise(42);

            Assert.AreEqual(42, received);
            Object.DestroyImmediate(evt);
        }

        [Test]
        public void FloatEvent_Raise_PassesValue()
        {
            FloatEventSO evt = ScriptableObject.CreateInstance<FloatEventSO>();
            float received = 0f;
            evt.RegisterListener(v => received = v);

            evt.Raise(0.75f);

            Assert.AreEqual(0.75f, received);
            Object.DestroyImmediate(evt);
        }
    }
}
