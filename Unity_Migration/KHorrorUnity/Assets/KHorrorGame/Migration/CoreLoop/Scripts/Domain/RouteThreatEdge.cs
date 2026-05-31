using System;

namespace KHorrorGame.Migration
{
    public sealed class RouteThreatEdge
    {
        public RouteThreatEdge(
            string fromId,
            string toId,
            float distance,
            RouteThreatTag tags,
            int riskScore)
        {
            if (string.IsNullOrWhiteSpace(fromId))
            {
                throw new ArgumentException("From route id is required.", nameof(fromId));
            }

            if (string.IsNullOrWhiteSpace(toId))
            {
                throw new ArgumentException("To route id is required.", nameof(toId));
            }

            FromId = fromId;
            ToId = toId;
            Distance = Math.Max(0f, distance);
            Tags = tags;
            RiskScore = Math.Max(0, riskScore);
        }

        public string FromId { get; }
        public string ToId { get; }
        public float Distance { get; }
        public RouteThreatTag Tags { get; }
        public int RiskScore { get; }

        public bool HasTag(RouteThreatTag tag)
        {
            return tag == RouteThreatTag.None || (Tags & tag) == tag;
        }
    }
}
