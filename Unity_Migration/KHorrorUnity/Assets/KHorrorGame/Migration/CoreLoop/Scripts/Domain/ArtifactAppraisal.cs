using System.Globalization;

namespace KHorrorGame.Migration
{
    public static class ArtifactAppraisal
    {
        public static string BuildPromptSubject(ArtifactDefinition definition)
        {
            if (definition == null)
            {
                return string.Empty;
            }

            var subject = definition.DisplayName +
                          " | Value " + definition.Value +
                          " | " + definition.Weight.ToString("0.0", CultureInfo.InvariantCulture) + "kg" +
                          " | " + definition.HandSlots + "H" +
                          " | Risk +" + definition.ResentmentGain;

            if (definition.HasTag(PaperDoorInteraction.TalismanTag))
            {
                subject += " | Talisman: seals paper doors";
            }

            if (definition.HasTag("shrine_item") || definition.ResentmentGain >= ThreatStageProfile.MaxStage)
            {
                subject += " | High risk";
            }

            return subject;
        }
    }
}
