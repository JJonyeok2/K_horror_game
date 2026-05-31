using System;
using UnityEngine;

namespace KHorrorGame.Migration
{
    public sealed class RouteThreatNode
    {
        public RouteThreatNode(
            string id,
            string displayName,
            TerritoryKind territory,
            Vector3 position,
            RouteThreatTag tags)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Route node id is required.", nameof(id));
            }

            Id = id;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
            Territory = territory;
            Position = position;
            Tags = tags;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public TerritoryKind Territory { get; }
        public Vector3 Position { get; }
        public RouteThreatTag Tags { get; }

        public bool HasTag(RouteThreatTag tag)
        {
            return tag == RouteThreatTag.None || (Tags & tag) == tag;
        }
    }
}
