using System.Collections;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Scripts.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tests.Editor
{
    /// <summary>도메인 리로드 없이 플레이를 다시 시작했을 때 static 상태가 초기화되는지 확인한다.</summary>
    public class PlayModeReentryTests
    {
        [SetUp]
        public void SetUp()
        {
            if (
                !EditorSettings.enterPlayModeOptionsEnabled
                || !EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload)
            )
            {
                Assert.Ignore("도메인 리로드가 켜져 있으면 static 상태가 남지 않아 확인할 것이 없습니다.");
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (EditorApplication.isPlaying)
            {
                yield return new ExitPlayMode();
            }

            foreach (var singleton in Resources.FindObjectsOfTypeAll<ReentrySingleton>())
            {
                Object.DestroyImmediate(singleton.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Singleton_LeftFromPreviousPlay_IsNotReturned()
        {
            yield return new EnterPlayMode();
            // 플레이가 끝나도 파괴되지 않는 오브젝트라 OnDestroy가 참조를 해제하지 않는다.
            var previous = new GameObject("Previous") { hideFlags = HideFlags.HideAndDontSave };
            var singleton = previous.AddComponent<ReentrySingleton>();
            Assert.That(ReentrySingleton.Instance, Is.SameAs(singleton));
            yield return new ExitPlayMode();

            yield return new EnterPlayMode();
            Assert.That(singleton != null, Is.True, "이전 플레이의 오브젝트가 남아 있어야 의미 있는 확인이다.");
            Assert.That(ReentrySingleton.Instance, Is.Null);
        }

        [UnityTest]
        public IEnumerator SceneLoader_InterruptedByPlayExit_CanLoadInNextPlay()
        {
            var path = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled)?.path;
            if (path == null)
            {
                Assert.Ignore("빌드 목록에 씬이 없습니다.");
            }

            yield return new EnterPlayMode();
            SceneLoader.LoadAsync(path, LoadSceneMode.Additive).Forget();
            Assert.That(SceneLoader.IsLoading, Is.True);
            yield return new ExitPlayMode();

            yield return new EnterPlayMode();
            Assert.That(SceneLoader.IsLoading, Is.False);
        }

        private class ReentrySingleton : SingletonBehaviour<ReentrySingleton> { }
    }
}
