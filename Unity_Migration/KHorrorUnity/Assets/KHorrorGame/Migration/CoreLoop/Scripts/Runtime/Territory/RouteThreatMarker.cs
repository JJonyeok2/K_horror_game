using System.Collections.Generic;
using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class RouteThreatMarker : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private TerritoryKind territory = TerritoryKind.EstateInterior;
        [SerializeField] private RouteThreatTag tags = RouteThreatTag.MainRoute;
        [SerializeField] private string[] connectedNodeIds = new string[0];
        [SerializeField] private int riskScore = 1;

        public string Id
        {
            get { return id; }
        }

        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(displayName) ? id : displayName; }
        }

        public TerritoryKind Territory
        {
            get { return territory; }
        }

        public RouteThreatTag Tags
        {
            get { return tags; }
        }

        public IReadOnlyList<string> ConnectedNodeIds
        {
            get { return connectedNodeIds; }
        }

        public int RiskScore
        {
            get { return riskScore; }
        }

        public RouteThreatNode ToNode()
        {
            return new RouteThreatNode(id, DisplayName, territory, transform.position, tags);
        }

        public void Configure(
            string newId,
            string newDisplayName,
            TerritoryKind newTerritory,
            RouteThreatTag newTags,
            int newRiskScore,
            params string[] newConnectedNodeIds)
        {
            id = newId;
            displayName = newDisplayName;
            territory = newTerritory;
            tags = newTags;
            riskScore = Mathf.Max(0, newRiskScore);
            connectedNodeIds = newConnectedNodeIds ?? new string[0];
        }

        public void ConfigureForTests(
            string newId,
            string newDisplayName,
            TerritoryKind newTerritory,
            RouteThreatTag newTags,
            params string[] newConnectedNodeIds)
        {
            Configure(newId, newDisplayName, newTerritory, newTags, 1, newConnectedNodeIds);
        }
    }
}
