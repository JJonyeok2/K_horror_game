using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class RouteThreatGraph
    {
        private readonly Dictionary<string, RouteThreatNode> nodesById = new Dictionary<string, RouteThreatNode>(StringComparer.Ordinal);
        private readonly List<RouteThreatNode> nodes = new List<RouteThreatNode>();
        private readonly List<RouteThreatEdge> edges = new List<RouteThreatEdge>();
        private readonly Dictionary<string, List<RouteThreatEdge>> outgoingEdges = new Dictionary<string, List<RouteThreatEdge>>(StringComparer.Ordinal);

        public IReadOnlyList<RouteThreatNode> Nodes
        {
            get { return new ReadOnlyCollection<RouteThreatNode>(nodes); }
        }

        public IReadOnlyList<RouteThreatEdge> Edges
        {
            get { return new ReadOnlyCollection<RouteThreatEdge>(edges); }
        }

        public RouteThreatGraph AddNode(RouteThreatNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            if (nodesById.ContainsKey(node.Id))
            {
                throw new InvalidOperationException("Duplicate route node id: " + node.Id);
            }

            nodesById.Add(node.Id, node);
            nodes.Add(node);
            outgoingEdges.Add(node.Id, new List<RouteThreatEdge>());
            return this;
        }

        public RouteThreatGraph AddBidirectionalEdge(string fromId, string toId, RouteThreatTag tags, int riskScore)
        {
            AddDirectedEdge(fromId, toId, tags, riskScore);
            AddDirectedEdge(toId, fromId, tags, riskScore);
            return this;
        }

        public RouteThreatGraph AddDirectedEdge(string fromId, string toId, RouteThreatTag tags, int riskScore)
        {
            var from = GetNode(fromId);
            var to = GetNode(toId);
            var edge = new RouteThreatEdge(fromId, toId, Vector3.Distance(from.Position, to.Position), tags, riskScore);
            edges.Add(edge);
            outgoingEdges[fromId].Add(edge);
            return this;
        }

        public bool HasNode(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && nodesById.ContainsKey(id);
        }

        public RouteThreatNode GetNode(string id)
        {
            if (!HasNode(id))
            {
                throw new KeyNotFoundException("Missing route node: " + id);
            }

            return nodesById[id];
        }

        public bool TryFindPath(string startId, string destinationId, out IReadOnlyList<RouteThreatNode> path)
        {
            return TryFindPath(startId, destinationId, RouteThreatTag.None, out path);
        }

        public bool TryFindPath(
            string startId,
            string destinationId,
            RouteThreatTag requiredEdgeTag,
            out IReadOnlyList<RouteThreatNode> path)
        {
            path = Array.Empty<RouteThreatNode>();
            if (!HasNode(startId) || !HasNode(destinationId))
            {
                return false;
            }

            var visited = new HashSet<string>(StringComparer.Ordinal);
            var previous = new Dictionary<string, string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            visited.Add(startId);
            queue.Enqueue(startId);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == destinationId)
                {
                    path = BuildPath(startId, destinationId, previous);
                    return true;
                }

                foreach (var edge in outgoingEdges[current])
                {
                    if (!edge.HasTag(requiredEdgeTag) || visited.Contains(edge.ToId))
                    {
                        continue;
                    }

                    visited.Add(edge.ToId);
                    previous[edge.ToId] = current;
                    queue.Enqueue(edge.ToId);
                }
            }

            return false;
        }

        public float TotalDistance(IReadOnlyList<RouteThreatNode> path)
        {
            if (path == null || path.Count <= 1)
            {
                return 0f;
            }

            var total = 0f;
            for (var i = 0; i < path.Count - 1; i++)
            {
                total += DistanceBetween(path[i], path[i + 1]);
            }

            return total;
        }

        public RouteThreatNode FindNearestNode(Vector3 position, TerritoryKind? territory = null)
        {
            RouteThreatNode nearest = null;
            var nearestDistance = float.MaxValue;
            foreach (var node in nodes)
            {
                if (territory.HasValue && node.Territory != territory.Value)
                {
                    continue;
                }

                var distance = Vector3.SqrMagnitude(node.Position - position);
                if (nearest == null || distance < nearestDistance)
                {
                    nearest = node;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        public static RouteThreatGraph CreateJonggaEstateDefault()
        {
            var graph = new RouteThreatGraph();
            graph.AddNode(new RouteThreatNode("bongo_hub", "Bongo hub terminal", TerritoryKind.BongoHub, new Vector3(0f, 0.55f, -3f), RouteThreatTag.Extraction));
            graph.AddNode(new RouteThreatNode("return_bongo", "Return bongo cargo bay", TerritoryKind.ForestApproach, new Vector3(0f, 0.55f, 4.28f), RouteThreatTag.Extraction | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("estate_spawn", "Estate drop-off", TerritoryKind.ForestApproach, new Vector3(0f, 0.55f, 18f), RouteThreatTag.Forest | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("forest_approach", "Muddy forest approach", TerritoryKind.ForestApproach, new Vector3(0f, 0.55f, 34f), RouteThreatTag.Forest | RouteThreatTag.MainRoute | RouteThreatTag.Lure));
            graph.AddNode(new RouteThreatNode("forest_jangseung", "Jangseung warning bend", TerritoryKind.ForestApproach, new Vector3(-3.8f, 0.55f, 44f), RouteThreatTag.Forest | RouteThreatTag.SideRoute | RouteThreatTag.Lure));
            graph.AddNode(new RouteThreatNode("front_gate_choke", "Front gate choke", TerritoryKind.ForestApproach, new Vector3(0f, 0.55f, 53f), RouteThreatTag.Gate | RouteThreatTag.Choke | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("courtyard_main", "Outer courtyard", TerritoryKind.EstateInterior, new Vector3(0f, 0.55f, 65f), RouteThreatTag.Courtyard | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("main_house_entry", "Main house entry", TerritoryKind.EstateInterior, new Vector3(0f, 0.8f, 79.2f), RouteThreatTag.MainHouse | RouteThreatTag.Choke | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("main_house_paper_door", "Main house paper door", TerritoryKind.EstateInterior, new Vector3(-1.2f, 0.85f, 84.8f), RouteThreatTag.MainHouse | RouteThreatTag.PaperDoor | RouteThreatTag.Choke | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("kitchen_talisman", "Kitchen talisman room", TerritoryKind.EstateInterior, new Vector3(-3.4f, 0.72f, 90.4f), RouteThreatTag.MainHouse | RouteThreatTag.SideRoute));
            graph.AddNode(new RouteThreatNode("rear_hanok_gate_first", "Rear hanok gate first", TerritoryKind.EstateInterior, new Vector3(-8.9f, 0.8f, 100.3f), RouteThreatTag.RearRoute | RouteThreatTag.Choke | RouteThreatTag.SightlineBreak | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("rear_garden_turn", "Rear garden turn", TerritoryKind.EstateInterior, new Vector3(4f, 0.8f, 116f), RouteThreatTag.RearRoute | RouteThreatTag.SightlineBreak | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("rear_hanok_gate_second", "Rear hanok gate second", TerritoryKind.EstateInterior, new Vector3(4f, 0.8f, 116.6f), RouteThreatTag.RearRoute | RouteThreatTag.Choke | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("rear_hanok_gate_third", "Rear hanok gate third", TerritoryKind.EstateInterior, new Vector3(-8f, 0.8f, 133.4f), RouteThreatTag.RearRoute | RouteThreatTag.Choke | RouteThreatTag.SightlineBreak | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("shrine_threshold", "Shrine threshold", TerritoryKind.EstateInterior, new Vector3(-8f, 0.8f, 137.6f), RouteThreatTag.Shrine | RouteThreatTag.Choke | RouteThreatTag.MainRoute));
            graph.AddNode(new RouteThreatNode("shrine_altar", "Jongga shrine altar", TerritoryKind.EstateInterior, new Vector3(-8f, 0.9f, 141f), RouteThreatTag.Shrine | RouteThreatTag.MainRoute));

            graph.ConnectDefaultRoute();
            return graph;
        }

        private void ConnectDefaultRoute()
        {
            var main = RouteThreatTag.MainRoute;
            AddBidirectionalEdge("bongo_hub", "return_bongo", main | RouteThreatTag.Extraction, 1);
            AddBidirectionalEdge("return_bongo", "estate_spawn", main | RouteThreatTag.Extraction, 1);
            AddBidirectionalEdge("estate_spawn", "forest_approach", main | RouteThreatTag.Forest, 1);
            AddBidirectionalEdge("forest_approach", "front_gate_choke", main | RouteThreatTag.Forest | RouteThreatTag.Gate | RouteThreatTag.Choke, 2);
            AddBidirectionalEdge("forest_approach", "forest_jangseung", RouteThreatTag.SideRoute | RouteThreatTag.Forest | RouteThreatTag.Lure, 3);
            AddBidirectionalEdge("front_gate_choke", "courtyard_main", main | RouteThreatTag.Gate | RouteThreatTag.Choke, 2);
            AddBidirectionalEdge("courtyard_main", "main_house_entry", main | RouteThreatTag.Courtyard | RouteThreatTag.MainHouse, 2);
            AddBidirectionalEdge("main_house_entry", "main_house_paper_door", main | RouteThreatTag.MainHouse | RouteThreatTag.PaperDoor | RouteThreatTag.Choke, 3);
            AddBidirectionalEdge("main_house_paper_door", "kitchen_talisman", RouteThreatTag.SideRoute | RouteThreatTag.MainHouse | RouteThreatTag.PaperDoor, 2);
            AddBidirectionalEdge("main_house_paper_door", "rear_hanok_gate_first", main | RouteThreatTag.RearRoute | RouteThreatTag.SightlineBreak, 4);
            AddBidirectionalEdge("rear_hanok_gate_first", "rear_garden_turn", main | RouteThreatTag.RearRoute | RouteThreatTag.SightlineBreak, 4);
            AddBidirectionalEdge("rear_garden_turn", "rear_hanok_gate_second", main | RouteThreatTag.RearRoute | RouteThreatTag.Choke, 4);
            AddBidirectionalEdge("rear_hanok_gate_second", "rear_hanok_gate_third", main | RouteThreatTag.RearRoute | RouteThreatTag.SightlineBreak, 5);
            AddBidirectionalEdge("rear_hanok_gate_third", "shrine_threshold", main | RouteThreatTag.RearRoute | RouteThreatTag.Shrine | RouteThreatTag.Choke, 5);
            AddBidirectionalEdge("shrine_threshold", "shrine_altar", main | RouteThreatTag.Shrine | RouteThreatTag.Choke, 5);
        }

        private IReadOnlyList<RouteThreatNode> BuildPath(
            string startId,
            string destinationId,
            Dictionary<string, string> previous)
        {
            var reversed = new List<RouteThreatNode>();
            var current = destinationId;
            reversed.Add(GetNode(current));
            while (current != startId)
            {
                current = previous[current];
                reversed.Add(GetNode(current));
            }

            reversed.Reverse();
            return new ReadOnlyCollection<RouteThreatNode>(reversed);
        }

        private float DistanceBetween(RouteThreatNode from, RouteThreatNode to)
        {
            var edgesFromNode = outgoingEdges[from.Id];
            foreach (var edge in edgesFromNode)
            {
                if (edge.ToId == to.Id)
                {
                    return edge.Distance;
                }
            }

            return Vector3.Distance(from.Position, to.Position);
        }
    }
}
