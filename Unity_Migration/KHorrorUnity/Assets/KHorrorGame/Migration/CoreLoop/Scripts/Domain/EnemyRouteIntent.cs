using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace KHorrorGame.Migration
{
    public sealed class EnemyRouteIntent
    {
        private readonly IReadOnlyList<string> viableResponses;

        public EnemyRouteIntent(
            EnemyRouteIntentType intentType,
            EnemyKind enemyKind,
            string sourceNodeId,
            string targetNodeId,
            string readableCue,
            IEnumerable<string> responses)
        {
            IntentType = intentType;
            EnemyKind = enemyKind;
            SourceNodeId = sourceNodeId ?? string.Empty;
            TargetNodeId = targetNodeId ?? string.Empty;
            ReadableCue = readableCue ?? string.Empty;
            viableResponses = new ReadOnlyCollection<string>(new List<string>(responses ?? Array.Empty<string>()));
        }

        public EnemyRouteIntentType IntentType { get; }
        public EnemyKind EnemyKind { get; }
        public string SourceNodeId { get; }
        public string TargetNodeId { get; }
        public string ReadableCue { get; }
        public IReadOnlyList<string> ViableResponses
        {
            get { return viableResponses; }
        }

        public static EnemyRouteIntent None(EnemyKind enemyKind, string reason)
        {
            return new EnemyRouteIntent(
                EnemyRouteIntentType.None,
                enemyKind,
                string.Empty,
                string.Empty,
                reason,
                Array.Empty<string>());
        }
    }
}
