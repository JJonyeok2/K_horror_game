using System;

namespace KHorrorGame.Migration
{
    public sealed class EncounterPacingContext
    {
        public EncounterPacingContext(
            GameMapId currentMap,
            TerritoryKind playerTerritory,
            int resentmentStage,
            bool canSpawnThreats,
            int activeGhostCount,
            int activeDokkaebiCount,
            EncounterRunPhase runPhase,
            string currentRouteNodeId,
            bool carryingCargo,
            int carriedCargoValue)
        {
            CurrentMap = currentMap;
            PlayerTerritory = playerTerritory;
            ResentmentStage = resentmentStage;
            CanSpawnThreats = canSpawnThreats;
            ActiveGhostCount = Math.Max(0, activeGhostCount);
            ActiveDokkaebiCount = Math.Max(0, activeDokkaebiCount);
            RunPhase = runPhase;
            CurrentRouteNodeId = currentRouteNodeId ?? string.Empty;
            CarryingCargo = carryingCargo;
            CarriedCargoValue = Math.Max(0, carriedCargoValue);
        }

        public GameMapId CurrentMap { get; }
        public TerritoryKind PlayerTerritory { get; }
        public int ResentmentStage { get; }
        public bool CanSpawnThreats { get; }
        public int ActiveGhostCount { get; }
        public int ActiveDokkaebiCount { get; }
        public EncounterRunPhase RunPhase { get; }
        public string CurrentRouteNodeId { get; }
        public bool CarryingCargo { get; }
        public int CarriedCargoValue { get; }
        public int ActiveThreatCount
        {
            get { return ActiveGhostCount + ActiveDokkaebiCount; }
        }
    }
}
