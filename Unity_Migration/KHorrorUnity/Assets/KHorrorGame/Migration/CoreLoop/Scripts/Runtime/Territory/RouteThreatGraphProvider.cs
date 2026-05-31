using System;
using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class RouteThreatGraphProvider : MonoBehaviour
    {
        [SerializeField] private bool includeInactiveMarkers = true;

        public RouteThreatGraph BuildGraph()
        {
            var graph = new RouteThreatGraph();
            var markers = GetComponentsInChildren<RouteThreatMarker>(includeInactiveMarkers);
            Array.Sort(markers, (left, right) => string.Compare(left.Id, right.Id, StringComparison.Ordinal));

            foreach (var marker in markers)
            {
                graph.AddNode(marker.ToNode());
            }

            foreach (var marker in markers)
            {
                foreach (var connectedId in marker.ConnectedNodeIds)
                {
                    if (graph.HasNode(connectedId))
                    {
                        graph.AddBidirectionalEdge(marker.Id, connectedId, marker.Tags, marker.RiskScore);
                    }
                }
            }

            return graph;
        }
    }
}
