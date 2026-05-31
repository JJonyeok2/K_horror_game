using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class RuntimeThreatSpawner : MonoBehaviour
    {
        [SerializeField] private GameLoopController gameLoop;
        [SerializeField] private Transform playerTarget;
        [SerializeField] private EnemyBrain ghostActor;
        [SerializeField] private EnemyBrain dokkaebiActor;
        [SerializeField] private EnemyBrain[] ghostActors;
        [SerializeField] private EnemyBrain[] dokkaebiActors;
        [SerializeField] private Transform ghostSpawnAnchor;
        [SerializeField] private Transform dokkaebiSpawnAnchor;
        [SerializeField] private Transform[] ghostSpawnAnchors;
        [SerializeField] private Transform[] dokkaebiSpawnAnchors;
        [SerializeField] private Light spawnCueLight;
        [SerializeField] private float evaluationIntervalSeconds = 0.45f;
        [SerializeField] private float gatePlaneZ = 54f;
        [SerializeField] private KoreanHorrorAudioCueBus audioCueBus;
        [SerializeField] private RouteThreatGraphProvider routeGraphProvider;

        private readonly ThreatDirector director = new ThreatDirector();
        private readonly EncounterPacingDirector pacingDirector = new EncounterPacingDirector();
        private float evaluationTimer;
        public NavigationRiskCueLog RiskCueLog { get; } = new NavigationRiskCueLog();

        private void Awake()
        {
            EnsureReferences();
            EnsureGhostControllers(GetGhostActors());
            EnsureDokkaebiControllers(GetDokkaebiActors());
            HideActors(GetGhostActors());
            HideActors(GetDokkaebiActors());
            SetCueVisible(false);
        }

        private void Update()
        {
            EnsureReferences();
            var targetTerritory = ResolvePlayerTerritory();

            evaluationTimer -= Time.deltaTime;
            if (evaluationTimer <= 0f)
            {
                EvaluateCurrent(targetTerritory);
                evaluationTimer = Mathf.Max(0.05f, evaluationIntervalSeconds);
            }

            TickActors(GetGhostActors(), targetTerritory);
            TickActors(GetDokkaebiActors(), targetTerritory);
        }

        public ThreatDirectorDecision EvaluateThreats(
            bool canSpawnThreats,
            int resentmentStage,
            GameMapId currentMap,
            TerritoryKind playerTerritory,
            bool runTimedOut = false)
        {
            var decision = director.Evaluate(new ThreatDirectorContext(
                currentMap,
                playerTerritory,
                resentmentStage,
                canSpawnThreats,
                CountActive(GetGhostActors()),
                CountActive(GetDokkaebiActors()),
                resentmentStage * 31,
                runTimedOut));

            ApplyDecision(decision);
            ReinforceMaximumThreatPool(canSpawnThreats, decision.Profile.Stage, currentMap, playerTerritory);
            return decision;
        }

        public EncounterPressureDecision EvaluateThreatsWithPacing(EncounterPacingContext context)
        {
            var decision = pacingDirector.Evaluate(context);
            RiskCueLog.RecordPressureDecision(decision);
            ApplyThreatAction(decision.Action, decision.Profile);
            return decision;
        }

        private void EvaluateCurrent(TerritoryKind targetTerritory)
        {
            if (gameLoop == null || gameLoop.State == null || gameLoop.ThreatGate == null)
            {
                return;
            }

            if (TryBuildPacingContext(targetTerritory, out var pacingContext))
            {
                EvaluateThreatsWithPacing(pacingContext);
                return;
            }

            EvaluateThreats(
                gameLoop.ThreatGate.CanSpawnThreats,
                gameLoop.Resentment.Stage(),
                gameLoop.State.CurrentMap,
                targetTerritory,
                gameLoop.Contract != null && gameLoop.Contract.IsTimedOut);
        }

        private void ApplyDecision(ThreatDirectorDecision decision)
        {
            if (decision == null)
            {
                SetCueVisible(false);
                return;
            }

            ApplyThreatAction(decision.Action, decision.Profile);
        }

        private void ApplyThreatAction(ThreatDirectorAction action, ThreatStageProfile profile)
        {
            if (profile == null)
            {
                SetCueVisible(false);
                return;
            }

            if (action == ThreatDirectorAction.SpawnGhost)
            {
                if (ActivateNextActor(
                    GetGhostActors(),
                    GetGhostSpawnAnchors(),
                    ghostSpawnAnchor,
                    EnemyKind.Ghost,
                    TerritoryKind.EstateInterior,
                    profile))
                {
                    RequestAudioCue(KoreanHorrorAudioCueBus.GhostNearby);
                }

                SetCueVisible(true);
                return;
            }

            if (action == ThreatDirectorAction.SpawnDokkaebi)
            {
                if (ActivateNextActor(
                    GetDokkaebiActors(),
                    GetDokkaebiSpawnAnchors(),
                    dokkaebiSpawnAnchor,
                    EnemyKind.Dokkaebi,
                    TerritoryKind.ForestApproach,
                    profile))
                {
                    RequestAudioCue(KoreanHorrorAudioCueBus.DokkaebiCue);
                }

                SetCueVisible(true);
                return;
            }

            if (action == ThreatDirectorAction.CueOnly)
            {
                RequestAudioCue(KoreanHorrorAudioCueBus.ThreatWarningCue);
            }

            SetCueVisible(action == ThreatDirectorAction.CueOnly);
        }

        private void ActivateActor(
            EnemyBrain actor,
            Transform spawnAnchor,
            EnemyKind enemyKind,
            TerritoryKind homeTerritory,
            ThreatStageProfile profile)
        {
            if (actor == null || spawnAnchor == null || playerTarget == null)
            {
                return;
            }

            var controller = EnsureControllerFor(actor, enemyKind);
            actor.transform.SetPositionAndRotation(spawnAnchor.position, spawnAnchor.rotation);
            actor.gameObject.SetActive(true);
            actor.Configure(enemyKind, profile, playerTarget, homeTerritory, spawnAnchor.position);
            actor.SetAutomaticTick(false);
            EnsureThreatPresenceCollider(actor, enemyKind);
            if (controller != null)
            {
                controller.Configure(actor, playerTarget, homeTerritory, spawnAnchor.position);
                controller.SetAutomaticTick(false);
            }
        }

        private void ReinforceMaximumThreatPool(
            bool canSpawnThreats,
            int resentmentStage,
            GameMapId currentMap,
            TerritoryKind playerTerritory)
        {
            if (!canSpawnThreats
                || currentMap != GameMapId.JonggaEstate
                || resentmentStage < ThreatStageProfile.MaxStage)
            {
                return;
            }

            var profile = ThreatStageProfile.ForStage(resentmentStage);
            var activatedGhost = false;
            var activatedDokkaebi = false;

            if (playerTerritory == TerritoryKind.EstateInterior)
            {
                activatedGhost = ActivateActorsUntilBudget(
                    GetGhostActors(),
                    GetGhostSpawnAnchors(),
                    ghostSpawnAnchor,
                    EnemyKind.Ghost,
                    TerritoryKind.EstateInterior,
                    profile);
            }
            else if (playerTerritory == TerritoryKind.ForestApproach)
            {
                if (CountActive(GetGhostActors()) == 0 && CountActiveThreats() < profile.MaxActiveThreats)
                {
                    activatedGhost = ActivateNextActor(
                        GetGhostActors(),
                        GetGhostSpawnAnchors(),
                        ghostSpawnAnchor,
                        EnemyKind.Ghost,
                        TerritoryKind.EstateInterior,
                        profile);
                }

                activatedDokkaebi = ActivateActorsUntilBudget(
                    GetDokkaebiActors(),
                    GetDokkaebiSpawnAnchors(),
                    dokkaebiSpawnAnchor,
                    EnemyKind.Dokkaebi,
                    TerritoryKind.ForestApproach,
                    profile);
            }

            if (activatedGhost)
            {
                RequestAudioCue(KoreanHorrorAudioCueBus.GhostNearby);
            }

            if (activatedDokkaebi)
            {
                RequestAudioCue(KoreanHorrorAudioCueBus.DokkaebiCue);
            }

            if (activatedGhost || activatedDokkaebi)
            {
                SetCueVisible(true);
            }
        }

        private void TickActor(EnemyBrain actor, TerritoryKind targetTerritory)
        {
            if (!IsActorActive(actor))
            {
                return;
            }

            var controller = actor.GetComponent<EnemyController>();
            if (controller != null)
            {
                controller.ManualTick(Time.deltaTime, targetTerritory);
                return;
            }

            actor.ManualTick(Time.deltaTime, targetTerritory);
        }

        private void TickActors(EnemyBrain[] actors, TerritoryKind targetTerritory)
        {
            foreach (var actor in actors)
            {
                TickActor(actor, targetTerritory);
            }
        }

        private TerritoryKind ResolvePlayerTerritory()
        {
            if (gameLoop == null || gameLoop.State == null)
            {
                return TerritoryKind.BongoHub;
            }

            if (gameLoop.State.CurrentMap != GameMapId.JonggaEstate)
            {
                return TerritoryKind.BongoHub;
            }

            if (playerTarget != null && playerTarget.position.z < gatePlaneZ)
            {
                return TerritoryKind.ForestApproach;
            }

            return TerritoryKind.EstateInterior;
        }

        private void EnsureReferences()
        {
            if (gameLoop == null)
            {
                gameLoop = FindObjectOfType<GameLoopController>();
            }

            if (playerTarget == null)
            {
                var player = FindObjectOfType<UnityPlayerController>();
                if (player != null)
                {
                    playerTarget = player.transform;
                }
            }

            if (audioCueBus == null)
            {
                audioCueBus = FindObjectOfType<KoreanHorrorAudioCueBus>();
            }

            if (routeGraphProvider == null)
            {
                routeGraphProvider = FindObjectOfType<RouteThreatGraphProvider>();
            }
        }

        private bool TryBuildPacingContext(TerritoryKind targetTerritory, out EncounterPacingContext context)
        {
            context = null;
            if (gameLoop == null
                || gameLoop.State == null
                || gameLoop.State.CurrentMap != GameMapId.JonggaEstate
                || routeGraphProvider == null
                || playerTarget == null)
            {
                return false;
            }

            var graph = routeGraphProvider.BuildGraph();
            var nearestNode = graph.FindNearestNode(playerTarget.position, targetTerritory);
            var carriedCargoValue = gameLoop.PlayerInventory != null ? gameLoop.PlayerInventory.TotalValue() : 0;
            if (gameLoop.LoadedCargoValue > carriedCargoValue)
            {
                carriedCargoValue = gameLoop.LoadedCargoValue;
            }

            context = new EncounterPacingContext(
                gameLoop.State.CurrentMap,
                targetTerritory,
                gameLoop.Resentment.Stage(),
                gameLoop.ThreatGate.CanSpawnThreats,
                CountActive(GetGhostActors()),
                CountActive(GetDokkaebiActors()),
                ResolveRunPhase(targetTerritory, carriedCargoValue),
                nearestNode != null ? nearestNode.Id : string.Empty,
                carriedCargoValue > 0,
                carriedCargoValue);
            return true;
        }

        private EncounterRunPhase ResolveRunPhase(TerritoryKind targetTerritory, int carriedCargoValue)
        {
            if (gameLoop != null && gameLoop.Contract != null && gameLoop.Contract.IsTimedOut)
            {
                return EncounterRunPhase.TimedOut;
            }

            if (gameLoop != null
                && gameLoop.Resentment != null
                && gameLoop.Resentment.Stage() >= ThreatStageProfile.MaxStage
                && gameLoop.ThreatGate != null
                && !gameLoop.ThreatGate.CanSpawnThreats)
            {
                return EncounterRunPhase.ShrineGrace;
            }

            if (carriedCargoValue > 0 && targetTerritory == TerritoryKind.ForestApproach)
            {
                return EncounterRunPhase.ExtractionReturn;
            }

            if (carriedCargoValue > 0)
            {
                return EncounterRunPhase.ShrineEscape;
            }

            return EncounterRunPhase.Approach;
        }

        private static bool IsActorActive(EnemyBrain actor)
        {
            return actor != null && actor.gameObject.activeSelf;
        }

        private EnemyBrain[] GetGhostActors()
        {
            return ResolveActors(ghostActors, ghostActor);
        }

        private EnemyBrain[] GetDokkaebiActors()
        {
            return ResolveActors(dokkaebiActors, dokkaebiActor);
        }

        private Transform[] GetGhostSpawnAnchors()
        {
            return ResolveAnchors(ghostSpawnAnchors, ghostSpawnAnchor);
        }

        private Transform[] GetDokkaebiSpawnAnchors()
        {
            return ResolveAnchors(dokkaebiSpawnAnchors, dokkaebiSpawnAnchor);
        }

        private static EnemyBrain[] ResolveActors(EnemyBrain[] pool, EnemyBrain fallback)
        {
            if (pool != null && pool.Length > 0)
            {
                return pool;
            }

            return fallback != null ? new[] { fallback } : new EnemyBrain[0];
        }

        private static Transform[] ResolveAnchors(Transform[] pool, Transform fallback)
        {
            if (pool != null && pool.Length > 0)
            {
                return pool;
            }

            return fallback != null ? new[] { fallback } : new Transform[0];
        }

        private static int CountActive(EnemyBrain[] actors)
        {
            var active = 0;
            foreach (var actor in actors)
            {
                if (IsActorActive(actor))
                {
                    active++;
                }
            }

            return active;
        }

        private int CountActiveThreats()
        {
            return CountActive(GetGhostActors()) + CountActive(GetDokkaebiActors());
        }

        private static void HideActor(EnemyBrain actor)
        {
            if (actor != null)
            {
                actor.gameObject.SetActive(false);
                actor.SetAutomaticTick(false);
                var controller = actor.GetComponent<EnemyController>();
                if (controller != null)
                {
                    controller.SetAutomaticTick(false);
                }
            }
        }

        private static void HideActors(EnemyBrain[] actors)
        {
            foreach (var actor in actors)
            {
                HideActor(actor);
            }
        }

        private bool ActivateNextActor(
            EnemyBrain[] actors,
            Transform[] anchors,
            Transform fallbackAnchor,
            EnemyKind enemyKind,
            TerritoryKind homeTerritory,
            ThreatStageProfile profile)
        {
            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (IsActorActive(actor))
                {
                    continue;
                }

                ActivateActor(actor, SelectAnchor(anchors, fallbackAnchor, i), enemyKind, homeTerritory, profile);
                return IsActorActive(actor);
            }

            return false;
        }

        private bool ActivateActorsUntilBudget(
            EnemyBrain[] actors,
            Transform[] anchors,
            Transform fallbackAnchor,
            EnemyKind enemyKind,
            TerritoryKind homeTerritory,
            ThreatStageProfile profile)
        {
            var activatedAny = false;
            while (CountActiveThreats() < profile.MaxActiveThreats)
            {
                var activeBefore = CountActive(actors);
                if (!ActivateNextActor(actors, anchors, fallbackAnchor, enemyKind, homeTerritory, profile))
                {
                    break;
                }

                activatedAny = true;
                if (CountActive(actors) <= activeBefore)
                {
                    break;
                }
            }

            return activatedAny;
        }

        private static Transform SelectAnchor(Transform[] anchors, Transform fallbackAnchor, int actorIndex)
        {
            if (anchors != null && anchors.Length > 0)
            {
                return anchors[Mathf.Clamp(actorIndex, 0, anchors.Length - 1)];
            }

            return fallbackAnchor;
        }

        private void SetCueVisible(bool visible)
        {
            if (spawnCueLight != null)
            {
                spawnCueLight.enabled = visible;
            }
        }

        private void RequestAudioCue(string cueKey)
        {
            if (audioCueBus == null)
            {
                audioCueBus = FindObjectOfType<KoreanHorrorAudioCueBus>();
            }

            if (audioCueBus != null)
            {
                audioCueBus.RequestCue(cueKey);
            }
        }

        private static void EnsureGhostControllers(EnemyBrain[] actors)
        {
            foreach (var actor in actors)
            {
                EnsureControllerFor(actor, EnemyKind.Ghost);
            }
        }

        private static void EnsureDokkaebiControllers(EnemyBrain[] actors)
        {
            foreach (var actor in actors)
            {
                EnsureControllerFor(actor, EnemyKind.Dokkaebi);
            }
        }

        private static EnemyController EnsureControllerFor(EnemyBrain actor, EnemyKind enemyKind)
        {
            if (actor == null)
            {
                return null;
            }

            var controller = actor.GetComponent<EnemyController>();
            if (controller == null && enemyKind == EnemyKind.Ghost)
            {
                controller = actor.gameObject.AddComponent<GhostEnemy>();
            }
            else if (controller == null && enemyKind == EnemyKind.Dokkaebi)
            {
                controller = actor.gameObject.AddComponent<DokkaebiEnemy>();
            }

            if (controller != null)
            {
                controller.SetAutomaticTick(false);
            }

            return controller;
        }

        private static void EnsureThreatPresenceCollider(EnemyBrain actor, EnemyKind enemyKind)
        {
            if (actor == null)
            {
                return;
            }

            var existingEnabledCollider = actor.GetComponentsInChildren<Collider>(true);
            foreach (var collider in existingEnabledCollider)
            {
                if (collider != null && collider.enabled)
                {
                    return;
                }
            }

            var capsule = actor.gameObject.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.center = enemyKind == EnemyKind.Dokkaebi
                ? new Vector3(0f, 0.9f, 0f)
                : new Vector3(0f, 1.0f, 0f);
            capsule.height = enemyKind == EnemyKind.Dokkaebi ? 1.9f : 2.05f;
            capsule.radius = enemyKind == EnemyKind.Dokkaebi ? 0.48f : 0.42f;
        }
    }
}
