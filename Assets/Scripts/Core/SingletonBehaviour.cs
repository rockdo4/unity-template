using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Scripts.Core
{
    /// <summary>
    /// 씬이 바뀌어도 유지되는 단일 컴포넌트. <c>class AudioManager : SingletonBehaviour&lt;AudioManager&gt;</c>처럼 쓴다.
    /// 나중에 생긴 중복은 게임 오브젝트째 제거한다. 부모가 있으면 루트로 옮긴 뒤 유지한다.
    /// </summary>
    /// <remarks>
    /// Awake와 OnDestroy를 새로 정의하지 말고 <see cref="OnSingletonAwake"/>와 <see cref="OnSingletonDestroy"/>를 재정의한다.
    /// </remarks>
    [AutoStaticsCleanup]
    public abstract partial class SingletonBehaviour<T> : MonoBehaviour
        where T : SingletonBehaviour<T>
    {
        private static T _instance;

        /// <summary>
        /// 등록된 인스턴스. 없으면 null이며 새로 만들지 않는다.
        /// Awake에서 등록되므로 다른 오브젝트는 Start 이후에 사용한다.
        /// </summary>
        public static T Instance => _instance != null ? _instance : null;

        protected void Awake()
        {
            if (Instance != null)
            {
                // Destroy는 프레임 끝에 처리되므로, 그 전에 OnEnable과 Start가 실행되지 않게 끈다.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            _instance = (T)this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            OnSingletonAwake();
        }

        protected void OnDestroy()
        {
            if (!ReferenceEquals(_instance, this))
            {
                return;
            }

            OnSingletonDestroy();
            _instance = null;
        }

        /// <summary>인스턴스로 등록된 직후 한 번 호출된다. 제거되는 중복에서는 호출되지 않는다.</summary>
        protected virtual void OnSingletonAwake() { }

        /// <summary>등록된 인스턴스가 파괴될 때 호출된다.</summary>
        protected virtual void OnSingletonDestroy() { }
    }
}
