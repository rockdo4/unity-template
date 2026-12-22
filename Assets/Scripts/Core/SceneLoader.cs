using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scripts.Core
{
    /// <summary>
    /// 씬을 비동기로 불러온다. 한 번에 하나만 불러올 수 있다.
    /// <see cref="SceneManager"/>를 직접 호출한 로딩은 추적하지 않는다.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class SceneLoader
    {
        // 유니티는 활성화 직전까지 0.9를 보고하고, 활성화가 끝나면 1을 보고한다.
        private const float ActivationProgress = 0.9f;

        private static AsyncOperation _operation;

        /// <summary>
        /// 이 클래스로 시작한 로딩이 진행 중인지 여부. 유니티의 실제 로딩 상태를 그대로 읽으므로,
        /// 기다리던 쪽이 취소되거나 예외가 나도 로딩이 끝날 때까지 true다.
        /// </summary>
        public static bool IsLoading => _operation is { isDone: false };

        /// <summary>
        /// 씬을 불러오고 활성화될 때까지 기다린다.
        /// </summary>
        /// <param name="sceneName">빌드 목록에 있는 씬의 이름 또는 경로.</param>
        /// <param name="mode">현재 씬을 대체할지(Single), 추가할지(Additive).</param>
        /// <param name="progress">
        /// 0~1의 진행률. 1은 데이터를 다 읽었다는 뜻이고 활성화가 남아 있을 수 있다. 완료 여부는 반환된 작업으로 판단한다.
        /// 정상 완료하면 마지막 값은 항상 1이다.
        /// </param>
        /// <param name="cancellationToken">
        /// 시작 전에 취소되어 있으면 씬을 불러오지 않는다. 시작한 뒤에 취소하면 기다리기만 멈춘다.
        /// 유니티는 시작한 로딩을 멈출 수 없으므로 씬은 끝까지 로드되고 활성화되며, 그동안 <see cref="IsLoading"/>은 true다.
        /// </param>
        /// <exception cref="ArgumentException">씬 이름이 비었거나 빌드 목록에 없다.</exception>
        /// <exception cref="InvalidOperationException">다른 씬을 불러오는 중이다.</exception>
        /// <exception cref="OperationCanceledException">취소되었다.</exception>
        public static async UniTask LoadAsync(
            string sceneName,
            LoadSceneMode mode = LoadSceneMode.Single,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsLoading)
            {
                throw new InvalidOperationException(
                    $"다른 씬을 불러오는 중이라 '{sceneName}' 씬을 불러올 수 없습니다."
                );
            }

            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                throw new ArgumentException(
                    $"'{sceneName}' 씬을 찾을 수 없습니다. 빌드 목록에 있는지 확인하세요.",
                    nameof(sceneName)
                );
            }

            var operation = SceneManager.LoadSceneAsync(sceneName, mode);
            _operation = operation;

            var reported = -1f;
            while (!operation.isDone)
            {
                Report(Mathf.Clamp01(operation.progress / ActivationProgress));
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }

            Report(1f);

            void Report(float value)
            {
                if (progress == null || value <= reported)
                {
                    return;
                }

                reported = value;
                progress.Report(value);
            }
        }
    }
}
