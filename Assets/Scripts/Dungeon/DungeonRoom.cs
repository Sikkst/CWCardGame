namespace CardGamePrototype.Dungeon
{
    public enum DungeonRoomType { Battle, Event, Shop, Boss }

    /// <summary>Immutable identity and position of one room in a generated run.</summary>
    public sealed class DungeonRoom
    {
        public int FloorNumber { get; }
        public int RoomNumber { get; }
        public DungeonRoomType Type { get; }
        public FloorDefinition Floor { get; }
        public EncounterDefinition Encounter { get; }
        public DungeonEventDefinition Event { get; }
        public ShopDefinition Shop { get; }
        public bool IsBattle => Type == DungeonRoomType.Battle || Type == DungeonRoomType.Boss;
        public bool IsFinalBoss { get; }

        internal DungeonRoom(int floorNumber, int roomNumber, DungeonRoomType type,
            FloorDefinition floor = null, EncounterDefinition encounter = null, DungeonEventDefinition definition = null,
            bool isFinalBoss = false)
        {
            FloorNumber = floorNumber;
            RoomNumber = roomNumber;
            Type = type;
            Floor = floor;
            Encounter = encounter;
            Event = definition;
            Shop = type == DungeonRoomType.Shop ? floor?.Shop : null;
            IsFinalBoss = type == DungeonRoomType.Boss && isFinalBoss;
        }
    }
}
