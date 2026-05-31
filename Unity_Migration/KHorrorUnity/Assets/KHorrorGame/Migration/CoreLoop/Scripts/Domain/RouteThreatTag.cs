using System;

namespace KHorrorGame.Migration
{
    [Flags]
    public enum RouteThreatTag
    {
        None = 0,
        MainRoute = 1 << 0,
        SideRoute = 1 << 1,
        Choke = 1 << 2,
        PaperDoor = 1 << 3,
        Forest = 1 << 4,
        Gate = 1 << 5,
        Courtyard = 1 << 6,
        MainHouse = 1 << 7,
        RearRoute = 1 << 8,
        Shrine = 1 << 9,
        Extraction = 1 << 10,
        SightlineBreak = 1 << 11,
        Lure = 1 << 12
    }
}
