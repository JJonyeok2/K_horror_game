using UnityEngine;

namespace KHorrorGame.Migration
{
    public enum PaperDoorState
    {
        Intact,
        Torn,
        Sealed
    }

    [RequireComponent(typeof(Collider))]
    public sealed class PaperDoorInteraction : MonoBehaviour, IInteractable
    {
        public const string TalismanTag = "talisman";
        public const float DefaultSealSeconds = 18f;
        private const string InteractionProxyName = "PaperDoorInteractionProxy";

        [SerializeField] private string displayName = "paper door";
        [SerializeField] private PaperDoorState state = PaperDoorState.Intact;
        [SerializeField] private float sealSeconds = DefaultSealSeconds;
        [SerializeField] private int tearIntegrity = 1;
        [SerializeField] private GameLoopController gameLoop;

        private int remainingIntegrity;
        private float sealRemainingSeconds;
        private Collider cachedCollider;
        private BoxCollider interactionProxyCollider;

        public PaperDoorState State => state;
        public bool BlocksLineOfSight => state != PaperDoorState.Torn;
        public float SealRemainingSeconds => Mathf.Max(sealRemainingSeconds, 0f);
        public string LastFeedbackMessage { get; private set; } = string.Empty;
        public string InteractionLabel
        {
            get
            {
                switch (state)
                {
                    case PaperDoorState.Sealed:
                        return "[E] sealed " + displayName + " | ghost blocked " + Mathf.CeilToInt(SealRemainingSeconds) + "s";
                    case PaperDoorState.Torn:
                        return "[E] torn " + displayName + " | sightline open";
                    default:
                        return "[E] tear / seal " + displayName + " | talisman blocks ghosts";
                }
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            ResolveGameLoop();
            RefreshColliderState();
        }

        private void OnValidate()
        {
            sealSeconds = Mathf.Max(0.1f, sealSeconds);
            tearIntegrity = Mathf.Max(1, tearIntegrity);
        }

        private void Update()
        {
            ManualTick(Time.deltaTime);
        }

        public void Configure(string newDisplayName, float newSealSeconds = DefaultSealSeconds, int newTearIntegrity = 1)
        {
            displayName = string.IsNullOrEmpty(newDisplayName) ? displayName : newDisplayName;
            sealSeconds = Mathf.Max(0.1f, newSealSeconds);
            tearIntegrity = Mathf.Max(1, newTearIntegrity);
            remainingIntegrity = tearIntegrity;
            RefreshColliderState();
        }

        public bool CanInteract(UnityPlayerController actor)
        {
            return actor != null && state == PaperDoorState.Intact;
        }

        public void Interact(UnityPlayerController actor)
        {
            if (!CanInteract(actor))
            {
                return;
            }

            if (actor.Inventory.TryRemoveFirstByTag(TalismanTag, out _))
            {
                actor.RefreshHeldItemViews();
                SealForSeconds(sealSeconds);
                ReportSealed();
                return;
            }

            TearOpen();
            ReportTorn();
        }

        public void SealForSeconds(float seconds)
        {
            state = PaperDoorState.Sealed;
            sealRemainingSeconds = Mathf.Max(seconds, 0.1f);
            RefreshColliderState();
        }

        public void ManualTick(float deltaSeconds)
        {
            if (state != PaperDoorState.Sealed)
            {
                return;
            }

            sealRemainingSeconds -= Mathf.Max(deltaSeconds, 0f);
            if (sealRemainingSeconds > 0f)
            {
                return;
            }

            state = PaperDoorState.Intact;
            remainingIntegrity = Mathf.Max(tearIntegrity, 1);
            RefreshColliderState();
        }

        public bool BlocksEnemyPassage(EnemyKind enemyKind)
        {
            return state == PaperDoorState.Sealed || state == PaperDoorState.Intact;
        }

        public bool TryApplyMonsterAttack(EnemyKind enemyKind)
        {
            EnsureInitialized();
            if (state == PaperDoorState.Sealed)
            {
                return false;
            }

            if (state == PaperDoorState.Torn)
            {
                return true;
            }

            remainingIntegrity--;
            if (remainingIntegrity <= 0)
            {
                TearOpen();
            }

            return state == PaperDoorState.Torn;
        }

        public void TearOpen()
        {
            state = PaperDoorState.Torn;
            sealRemainingSeconds = 0f;
            RefreshColliderState();
        }

        private void ReportSealed()
        {
            var seconds = Mathf.CeilToInt(SealRemainingSeconds);
            LastFeedbackMessage = displayName + " sealed // ghost blocked " + seconds + "s";
            ResolveGameLoop();
            if (gameLoop != null)
            {
                gameLoop.RegisterPaperDoorSealed(displayName, SealRemainingSeconds);
            }
        }

        private void ReportTorn()
        {
            LastFeedbackMessage = displayName + " torn // sightline open";
            ResolveGameLoop();
            if (gameLoop != null)
            {
                gameLoop.RegisterPaperDoorTorn(displayName);
            }
        }

        private void EnsureInitialized()
        {
            cachedCollider = cachedCollider != null ? cachedCollider : GetComponent<Collider>();
            EnsureInteractionProxy();
            if (remainingIntegrity <= 0)
            {
                remainingIntegrity = Mathf.Max(tearIntegrity, 1);
            }
        }

        private void RefreshColliderState()
        {
            EnsureInitialized();
            if (cachedCollider != null)
            {
                cachedCollider.enabled = state != PaperDoorState.Torn;
            }
        }

        private void EnsureInteractionProxy()
        {
            if (interactionProxyCollider != null)
            {
                return;
            }

            var proxyTransform = transform.Find(InteractionProxyName);
            if (proxyTransform == null)
            {
                proxyTransform = new GameObject(InteractionProxyName).transform;
                proxyTransform.SetParent(transform, false);
            }

            interactionProxyCollider = proxyTransform.GetComponent<BoxCollider>();
            if (interactionProxyCollider == null)
            {
                interactionProxyCollider = proxyTransform.gameObject.AddComponent<BoxCollider>();
            }

            proxyTransform.localPosition = Vector3.zero;
            proxyTransform.localRotation = Quaternion.identity;
            proxyTransform.localScale = Vector3.one;
            interactionProxyCollider.isTrigger = true;

            var scale = transform.localScale;
            var xIsThinAxis = Mathf.Abs(scale.x) <= Mathf.Abs(scale.z);
            interactionProxyCollider.size = xIsThinAxis
                ? new Vector3(8f, 1.18f, 1.18f)
                : new Vector3(1.18f, 1.18f, 8f);
        }

        private void ResolveGameLoop()
        {
            if (gameLoop == null)
            {
                gameLoop = FindObjectOfType<GameLoopController>();
            }
        }
    }
}
