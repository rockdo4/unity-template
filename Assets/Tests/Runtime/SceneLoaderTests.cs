using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Scripts.Core;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tests.Runtime
{
    public class SceneLoaderTests
    {
        private string _scenePath;

        [SetUp]
        public void SetUp()
        {
            if (SceneManager.sceneCountInBuildSettings == 0)
            {
                Assert.Ignore("빌드 목록에 씬이 없습니다.");
            }

            _scenePath = SceneUtility.GetScenePathByBuildIndex(0);
        }

        [UnityTearDown]
        public IEnumerator TearDown() =>
            UniTask.ToCoroutine(async () =>
            {
                await UniTask.WaitWhile(() => SceneLoader.IsLoading);
                var scene = SceneManager.GetSceneByPath(_scenePath);
                if (scene.isLoaded && SceneManager.sceneCount > 1)
                {
                    await SceneManager.UnloadSceneAsync(scene).ToUniTask();
                }
            });

        [UnityTest]
        public IEnumerator LoadAsync_LoadsSceneAndReportsIncreasingProgressUpToOne() =>
            UniTask.ToCoroutine(async () =>
            {
                var progress = new RecordingProgress();

                await SceneLoader.LoadAsync(_scenePath, LoadSceneMode.Additive, progress);

                Assert.That(SceneManager.GetSceneByPath(_scenePath).isLoaded, Is.True);
                Assert.That(SceneLoader.IsLoading, Is.False);
                Assert.That(progress.Values, Is.Ordered.Ascending);
                Assert.That(progress.Values, Is.All.InRange(0f, 1f));
                Assert.That(progress.Values[^1], Is.EqualTo(1f));
            });

        [UnityTest]
        public IEnumerator LoadAsync_WhenSceneIsNotInBuild_ThrowsWithoutLoading() =>
            UniTask.ToCoroutine(async () =>
            {
                var exception = await Catch(SceneLoader.LoadAsync("없는 씬"));

                Assert.That(exception, Is.InstanceOf<ArgumentException>());
                Assert.That(exception.Message, Does.Contain("없는 씬"));
                Assert.That(SceneLoader.IsLoading, Is.False);
            });

        [UnityTest]
        public IEnumerator LoadAsync_WhileLoading_ThrowsAndKeepsFirstLoad() =>
            UniTask.ToCoroutine(async () =>
            {
                var first = SceneLoader.LoadAsync(_scenePath, LoadSceneMode.Additive);

                var exception = await Catch(SceneLoader.LoadAsync(_scenePath, LoadSceneMode.Additive));
                await first;

                Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
                Assert.That(SceneManager.GetSceneByPath(_scenePath).isLoaded, Is.True);
            });

        [UnityTest]
        public IEnumerator LoadAsync_WhenCanceledBeforeStart_DoesNotLoad() =>
            UniTask.ToCoroutine(async () =>
            {
                var exception = await Catch(
                    SceneLoader.LoadAsync(
                        _scenePath,
                        LoadSceneMode.Additive,
                        cancellationToken: new CancellationToken(true)
                    )
                );

                Assert.That(exception, Is.InstanceOf<OperationCanceledException>());
                Assert.That(SceneLoader.IsLoading, Is.False);
                Assert.That(SceneManager.GetSceneByPath(_scenePath).IsValid(), Is.False);
            });

        [UnityTest]
        public IEnumerator LoadAsync_WhenCanceledAfterStart_StopsWaitingButUnityFinishesLoading() =>
            UniTask.ToCoroutine(async () =>
            {
                using var source = new CancellationTokenSource();
                var load = SceneLoader.LoadAsync(_scenePath, LoadSceneMode.Additive, cancellationToken: source.Token);

                source.Cancel();
                Assert.That(SceneLoader.IsLoading, Is.True);
                Assert.That(await Catch(load), Is.InstanceOf<OperationCanceledException>());

                await UniTask.WaitWhile(() => SceneLoader.IsLoading);
                Assert.That(SceneManager.GetSceneByPath(_scenePath).isLoaded, Is.True);
            });

        [UnityTest]
        public IEnumerator LoadAsync_WhenProgressThrows_CanLoadAgainAfterUnityFinishes() =>
            UniTask.ToCoroutine(async () =>
            {
                var exception = await Catch(
                    SceneLoader.LoadAsync(_scenePath, LoadSceneMode.Additive, new ThrowingProgress())
                );
                Assert.That(exception, Is.InstanceOf<NotSupportedException>());
                Assert.That(SceneLoader.IsLoading, Is.True);

                await UniTask.WaitWhile(() => SceneLoader.IsLoading);
                await SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(_scenePath)).ToUniTask();
                await SceneLoader.LoadAsync(_scenePath, LoadSceneMode.Additive);
                Assert.That(SceneManager.GetSceneByPath(_scenePath).isLoaded, Is.True);
            });

        private static async UniTask<Exception> Catch(UniTask task)
        {
            try
            {
                await task;
                return null;
            }
            catch (Exception exception)
            {
                return exception;
            }
        }

        private class RecordingProgress : IProgress<float>
        {
            public List<float> Values { get; } = new();

            public void Report(float value) => Values.Add(value);
        }

        private class ThrowingProgress : IProgress<float>
        {
            public void Report(float value) => throw new NotSupportedException();
        }
    }
}
