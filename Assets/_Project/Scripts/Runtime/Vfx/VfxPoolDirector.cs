using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 전투·공성 효과를 내는 곳(ART-10). 처음 Instance를 부를 때 한 번 만들어지고 씬이 바뀌어도 남는다.
    /// 효과마다 상한(PoolCap)만큼 처음 쓸 때 미리 만들어 두고 돌려 쓰므로, 맞을 때마다 오브젝트를 새로 만들지 않는다.
    /// 효과는 화면 연출일 뿐이다. 충돌체는 끄고, 그림자와 실시간 조명은 끈다(조명은 AllowLights인 효과만 남긴다).
    /// 전투가 끝나거나 씬이 바뀌면 켜진 효과를 모두 거둔다.
    /// </summary>
    public sealed class VfxPoolDirector : MonoBehaviour
    {
        const float PruneIntervalSeconds = 5f;

        sealed class CuePool
        {
            public VfxCueDefinition Cue;
            public int Key;
            public Transform Root;
            public readonly List<Effect> All = new List<Effect>();
            public readonly Stack<Effect> Idle = new Stack<Effect>();
        }

        sealed class Effect
        {
            public CuePool Pool;
            public GameObject Root;
            public ParticleSystem[] Systems;
            public Transform Follow;
            public Vector3 FollowOffset;
            public float ExpiresAt;
            public int Slot = -1;
        }

        static VfxPoolDirector instance;

        /// <summary>하나뿐인 Director. 없으면 Resources의 기본 예산으로 만든다.</summary>
        public static VfxPoolDirector Instance => instance != null ? instance : CreateDefault();

        /// <summary>이미 만들어져 있는지. 만들지 않고 확인만 할 때 쓴다.</summary>
        public static bool HasInstance => instance != null;

        VfxBudgetSettings budget;
        VfxSlotAllocator allocator;
        Effect[] slotEffects;
        Transform staging;
        readonly VfxSourceCooldownGate cooldowns = new VfxSourceCooldownGate();
        readonly Dictionary<VfxCueDefinition, CuePool> pools = new Dictionary<VfxCueDefinition, CuePool>();
        float nextPruneAt;
        Camera viewCamera;
        int cameraSearchFrame = -1;

        public static VfxPoolDirector CreateDefault()
        {
            var loaded = Resources.Load<VfxBudgetSettings>(VfxBudgetSettings.ResourcePath);
            return Create(loaded);
        }

        /// <summary>예산을 정해 새로 만든다. 이미 있던 Director는 없앤다. 테스트가 작은 예산을 넘길 때 쓴다.</summary>
        public static VfxPoolDirector Create(VfxBudgetSettings settings)
        {
            if (instance != null)
            {
                if (Application.isPlaying) Destroy(instance.gameObject);
                else DestroyImmediate(instance.gameObject);
                instance = null;
            }
            var root = new GameObject("VfxPoolDirector");
            var director = root.AddComponent<VfxPoolDirector>();
            director.Initialize(settings != null ? settings : VfxBudgetSettings.Create());
            if (Application.isPlaying) DontDestroyOnLoad(root);
            instance = director;
            return director;
        }

        /// <summary>Director가 있을 때만 켜진 효과를 모두 거둔다. 전투 종료 처리처럼 Director를 새로 만들 필요가 없는 곳에서 쓴다.</summary>
        public static void ReturnAllIfPresent()
        {
            if (instance != null) instance.ReturnAll();
        }

        public VfxBudgetSettings Budget => budget;
        public int Capacity => allocator.Capacity;
        public int ActiveCount => allocator.ActiveCount;

        /// <summary>이 효과가 지금 몇 개 켜져 있는지.</summary>
        public int ActiveCountOf(VfxCueDefinition cue) =>
            cue != null && pools.TryGetValue(cue, out CuePool pool) ? allocator.CountOf(pool.Key) : 0;

        /// <summary>이 효과를 위해 만들어 둔 오브젝트 수(켜진 것과 쉬는 것 합).</summary>
        public int PooledCountOf(VfxCueDefinition cue) =>
            cue != null && pools.TryGetValue(cue, out CuePool pool) ? pool.All.Count : 0;

        void Initialize(VfxBudgetSettings settings)
        {
            budget = settings;
            allocator = new VfxSlotAllocator(budget.MaxActiveEffects);
            slotEffects = new Effect[allocator.Capacity];
            var stagingObject = new GameObject("Staging");
            stagingObject.SetActive(false);
            staging = stagingObject.transform;
            staging.SetParent(transform, false);
        }

        void OnEnable() => SceneManager.activeSceneChanged += OnActiveSceneChanged;
        void OnDisable() => SceneManager.activeSceneChanged -= OnActiveSceneChanged;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void OnActiveSceneChanged(Scene previous, Scene next)
        {
            ReturnAll();
            cooldowns.Clear();
        }

        void Update()
        {
            float now = Time.time;
            for (int i = 0; i < slotEffects.Length; i++)
            {
                Effect effect = slotEffects[i];
                if (effect != null && now >= effect.ExpiresAt) Return(effect);
            }
            if (now >= nextPruneAt)
            {
                nextPruneAt = now + PruneIntervalSeconds;
                cooldowns.Prune(now);
            }
        }

        void LateUpdate()
        {
            for (int i = 0; i < slotEffects.Length; i++)
            {
                Effect effect = slotEffects[i];
                if (effect == null || effect.Follow == null || effect.Root == null) continue;
                effect.Root.transform.position = effect.Follow.position + effect.FollowOffset;
            }
        }

        // ---------- 내기 ----------

        /// <summary>
        /// 위치에 효과를 낸다. 낼 수 없으면(효과·프리팹 없음, 카메라에서 너무 멂, 같은 유닛의 대기 중) false.
        /// source는 대기 시간을 셀 유닛(보통 CharacterActor나 그 오브젝트)이다. null이면 대기로 막지 않는다.
        /// follow를 넘기면 효과가 끝날 때까지 그 위치(+ 지금의 차이)를 따라간다. 따라갈 대상이 사라져도 효과는 남은 시간 동안 그 자리에 있다.
        /// </summary>
        public bool Spawn(VfxCueDefinition cue, Vector3 position, Quaternion rotation, Object source = null, Transform follow = null)
        {
            if (cue == null || !cue.HasPrefab) return false;
            if (!IsVisibleFromCamera(cue, position)) return false;
            CuePool pool = PoolOf(cue);
            float now = Time.time;
            if (source != null && !cooldowns.TryPass(pool.Key, source.GetHashCode(), now, cue.PerSourceCooldownSeconds)) return false;

            int slot = allocator.Allocate(pool.Key, cue.PoolCap, out bool recycled);
            if (recycled && slotEffects[slot] != null) Stop(slotEffects[slot]);
            Effect effect = TakeIdle(pool);
            if (effect == null)
            {
                allocator.Release(slot);
                return false;
            }

            slotEffects[slot] = effect;
            effect.Slot = slot;
            effect.ExpiresAt = now + cue.LifetimeSeconds;
            effect.Follow = follow;
            effect.FollowOffset = follow != null ? position - follow.position : Vector3.zero;
            Transform root = effect.Root.transform;
            root.SetPositionAndRotation(position, rotation);
            effect.Root.SetActive(true);
            foreach (ParticleSystem system in effect.Systems)
            {
                if (system == null) continue;
                system.Clear(false);
                system.Play(false);
            }
            return true;
        }

        /// <summary>이 효과를 상한만큼 미리 만들어 둔다. 전투가 시작되기 전에 부르면 첫 효과에서 멈칫하지 않는다.</summary>
        public void Prewarm(VfxCueDefinition cue)
        {
            if (cue != null && cue.HasPrefab) PoolOf(cue);
        }

        /// <summary>켜진 효과를 모두 바로 멈추고 거둔다. 만들어 둔 오브젝트는 남겨 다시 쓴다.</summary>
        public void ReturnAll()
        {
            for (int i = 0; i < slotEffects.Length; i++)
                if (slotEffects[i] != null) Stop(slotEffects[i]);
            allocator.ReleaseAll();
        }

        // ---------- 내부 도움 ----------

        void Return(Effect effect)
        {
            int slot = effect.Slot;
            Stop(effect);
            allocator.Release(slot);
        }

        /// <summary>효과를 멈추고 쉬는 목록에 넣는다. 자리(allocator)는 부르는 쪽이 정리한다.</summary>
        void Stop(Effect effect)
        {
            if (effect.Slot >= 0 && effect.Slot < slotEffects.Length && slotEffects[effect.Slot] == effect)
                slotEffects[effect.Slot] = null;
            effect.Slot = -1;
            effect.Follow = null;
            if (effect.Root == null)
            {
                // 누가 직접 지운 효과는 목록에서 뺀다. 다음에 필요하면 새로 만든다.
                effect.Pool.All.Remove(effect);
                return;
            }
            foreach (ParticleSystem system in effect.Systems)
                if (system != null) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.Root.SetActive(false);
            effect.Pool.Idle.Push(effect);
        }

        Effect TakeIdle(CuePool pool)
        {
            while (pool.Idle.Count > 0)
            {
                Effect effect = pool.Idle.Pop();
                if (effect.Root != null) return effect;
                pool.All.Remove(effect);
            }
            return pool.All.Count < pool.Cue.PoolCap ? CreateEffect(pool) : null;
        }

        CuePool PoolOf(VfxCueDefinition cue)
        {
            if (pools.TryGetValue(cue, out CuePool pool)) return pool;
            var poolRoot = new GameObject($"Pool {cue.name}");
            poolRoot.transform.SetParent(transform, false);
            pool = new CuePool { Cue = cue, Key = pools.Count, Root = poolRoot.transform };
            pools.Add(cue, pool);
            for (int i = 0; i < cue.PoolCap; i++)
            {
                Effect effect = CreateEffect(pool);
                if (effect != null) pool.Idle.Push(effect);
            }
            return pool;
        }

        /// <summary>
        /// 꺼진 부모 아래에서 만들어 Awake·재생이 바로 돌지 않게 하고, 끈 채로 풀 아래로 옮긴다.
        /// 만든 효과는 쉬는 목록에 넣지 않고 돌려준다.
        /// </summary>
        Effect CreateEffect(CuePool pool)
        {
            GameObject root = Instantiate(pool.Cue.Prefab, staging, false);
            root.name = $"{pool.Cue.name} {pool.All.Count:00}";
            root.SetActive(false);
            root.transform.SetParent(pool.Root, false);
            PrepareForPresentation(root, pool.Cue.AllowLights);
            var effect = new Effect
            {
                Pool = pool,
                Root = root,
                Systems = root.GetComponentsInChildren<ParticleSystem>(true),
            };
            pool.All.Add(effect);
            return effect;
        }

        /// <summary>효과가 게임 규칙에 닿지 않게 충돌체를 끄고, 그림자와 (허용하지 않은) 조명을 끈다.</summary>
        static void PrepareForPresentation(GameObject root, bool allowLights)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            if (!allowLights)
                foreach (Light light in root.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (ParticleSystem system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = system.main;
                main.playOnAwake = false;
                // 끝나면 스스로 지우거나 끄지 않게 한다. 거두는 일은 Director가 한다.
                main.stopAction = ParticleSystemStopAction.None;
                if (!allowLights)
                {
                    ParticleSystem.LightsModule lights = system.lights;
                    lights.enabled = false;
                }
            }
        }

        bool IsVisibleFromCamera(VfxCueDefinition cue, Vector3 position)
        {
            if (cue.CullDistance <= 0f) return true;
            Camera view = ViewCamera();
            return view == null || VfxCullRule.IsWithin(position, view.transform.position, cue.CullDistance);
        }

        Camera ViewCamera()
        {
            if ((viewCamera == null || !viewCamera.isActiveAndEnabled) && cameraSearchFrame != Time.frameCount)
            {
                cameraSearchFrame = Time.frameCount;
                viewCamera = Camera.main;
            }
            return viewCamera != null && viewCamera.isActiveAndEnabled ? viewCamera : null;
        }
    }
}
