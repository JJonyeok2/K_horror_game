using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class ArtifactPickup : MonoBehaviour, IInteractable, IInteractionFailureReason
    {
        [SerializeField] private string displayName = "Artifact";
        [SerializeField] private int value = 100;
        [SerializeField] private float weight = 1f;
        [SerializeField] private int resentmentGain = 1;
        [SerializeField] private string[] tags = new string[0];
        [SerializeField] private int handSlots = 1;
        [SerializeField] private bool countResentmentOnPickup = true;
        [SerializeField] private GameLoopController gameLoop;

        public string InteractionLabel => "[E] 물건 줍기 - " + ArtifactAppraisal.BuildPromptSubject(BuildDefinition());

        private void Awake()
        {
            if (gameLoop == null)
            {
                gameLoop = FindObjectOfType<GameLoopController>();
            }
        }

        private void OnValidate()
        {
            value = Mathf.Max(value, 0);
            weight = Mathf.Max(weight, 0f);
            resentmentGain = Mathf.Max(resentmentGain, 0);
            handSlots = Mathf.Clamp(handSlots, 1, 2);
        }

        public bool CanInteract(UnityPlayerController actor)
        {
            if (actor == null)
            {
                return false;
            }

            if (actor.Inventory.FreeHandSlots() < handSlots)
            {
                return false;
            }

            return actor.Inventory.TotalWeight() + weight <= actor.Inventory.MaxWeight;
        }

        public string InvalidInteractionReason(UnityPlayerController actor)
        {
            if (actor == null)
            {
                return string.Empty;
            }

            if (actor.Inventory.FreeHandSlots() < handSlots)
            {
                return "Need " + handSlots + " free hand slots";
            }

            if (actor.Inventory.TotalWeight() + weight > actor.Inventory.MaxWeight)
            {
                return "Too heavy: " +
                       (actor.Inventory.TotalWeight() + weight).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
                       "/" +
                       actor.Inventory.MaxWeight.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
                       "kg";
            }

            return string.Empty;
        }

        public void Interact(UnityPlayerController actor)
        {
            if (actor == null)
            {
                return;
            }

            var definition = BuildDefinition();
            if (!actor.TryCollectArtifact(definition))
            {
                return;
            }

            if (countResentmentOnPickup && gameLoop != null)
            {
                gameLoop.RegisterArtifactPicked(definition);
            }

            Destroy(gameObject);
        }

        public void ApplyDefinition(ArtifactDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            displayName = definition.DisplayName;
            value = definition.Value;
            weight = definition.Weight;
            resentmentGain = definition.ResentmentGain;
            handSlots = definition.HandSlots;
            tags = new string[definition.Tags.Count];

            for (var i = 0; i < definition.Tags.Count; i++)
            {
                tags[i] = definition.Tags[i];
            }
        }

        private ArtifactDefinition BuildDefinition()
        {
            return new ArtifactDefinition(
                displayName,
                value,
                weight,
                resentmentGain,
                tags,
                handSlots);
        }
    }
}
