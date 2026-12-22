using System.Collections;
using NUnit.Framework;
using Scripts.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.Runtime
{
    public class SingletonBehaviourTests
    {
        [TearDown]
        public void TearDown()
        {
            if (SampleSingleton.Instance != null)
            {
                Object.DestroyImmediate(SampleSingleton.Instance.gameObject);
            }
        }

        [Test]
        public void Instance_WhenNoneExists_IsNullAndCreatesNothing()
        {
            Assert.That(SampleSingleton.Instance, Is.Null);
            Assert.That(Object.FindAnyObjectByType<SampleSingleton>(), Is.Null);
        }

        [Test]
        public void Awake_WhenChild_MovesToRootAndPersists()
        {
            var parent = new GameObject("Parent");
            var child = new GameObject("Child");
            child.transform.SetParent(parent.transform);

            var singleton = child.AddComponent<SampleSingleton>();

            Assert.That(SampleSingleton.Instance, Is.SameAs(singleton));
            Assert.That(child.transform.parent, Is.Null);
            Assert.That(child.scene.name, Is.EqualTo("DontDestroyOnLoad"));
            Object.DestroyImmediate(parent);
        }

        [UnityTest]
        public IEnumerator Awake_WhenDuplicate_RemovesLaterOneOnly()
        {
            var first = new GameObject("First").AddComponent<SampleSingleton>();
            var second = new GameObject("Second").AddComponent<SampleSingleton>();
            yield return null;

            Assert.That(second == null, Is.True);
            Assert.That(SampleSingleton.Instance, Is.SameAs(first));
            Assert.That(first.AwakeCount, Is.EqualTo(1));
            Assert.That(second.AwakeCount, Is.Zero);
            Assert.That(second.EnableCount, Is.Zero);
        }

        [Test]
        public void OnDestroy_ReleasesInstanceAndAllowsNewOne()
        {
            var first = new GameObject("First").AddComponent<SampleSingleton>();
            Object.DestroyImmediate(first.gameObject);
            Assert.That(ReferenceEquals(SampleSingleton.Instance, null), Is.True);

            var second = new GameObject("Second").AddComponent<SampleSingleton>();
            Assert.That(SampleSingleton.Instance, Is.SameAs(second));
        }

        private class SampleSingleton : SingletonBehaviour<SampleSingleton>
        {
            public int AwakeCount { get; private set; }
            public int EnableCount { get; private set; }

            private void OnEnable() => EnableCount++;

            protected override void OnSingletonAwake() => AwakeCount++;
        }
    }
}
