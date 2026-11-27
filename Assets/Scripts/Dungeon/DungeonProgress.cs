using System;
using System.Collections.Generic;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Generated linear route and its enter/complete lifecycle, independent of scenes.</summary>
    public sealed class DungeonProgress
    {
        public int FloorCount { get; }
        public const int RoomsPerFloor = 10;
        public IReadOnlyList<DungeonRoom> Rooms { get; }
        public int TotalRoomCount => Rooms.Count;
        public int CompletedRoomCount { get; private set; }
        public bool IsCompleted => CompletedRoomCount == Rooms.Count;
        public DungeonRoom CurrentRoom => IsCompleted ? null : Rooms[CompletedRoomCount];
        public bool IsRoomEntered { get; private set; }

        private DungeonProgress(List<DungeonRoom> rooms, int floorCount)
        {
            Rooms = rooms.AsReadOnly();
            FloorCount = floorCount;
        }

        /// <summary>Layout-only generation, defaulting to one floor. Each floor has one shop and a boss in room 10.</summary>
        public static DungeonProgress Generate(Random random, int floorCount = 1)
        {
            return GenerateRooms(random, null, floorCount);
        }

        /// <summary>Assigns each combat room a stable encounter from its floor's content.</summary>
        public static DungeonProgress Generate(Random random, DungeonDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            return GenerateRooms(random, definition, definition.Floors.Count);
        }

        private static DungeonProgress GenerateRooms(Random random, DungeonDefinition definition, int floorCount)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (floorCount < 1) throw new ArgumentOutOfRangeException(nameof(floorCount));
            var rooms = new List<DungeonRoom>(checked(floorCount * RoomsPerFloor));
            for (int floor = 1; floor <= floorCount; floor++)
            {
                FloorDefinition content = definition != null ? definition.Floors[floor - 1] : null;
                int shopRoom = random.Next(1, RoomsPerFloor);
                for (int room = 1; room <= RoomsPerFloor; room++)
                {
                    // Provisional balance: a 25% event chance in the remaining eight rooms.
                    DungeonRoomType type = room == RoomsPerFloor ? DungeonRoomType.Boss
                        : room == shopRoom ? DungeonRoomType.Shop
                        : random.Next(4) == 0 ? DungeonRoomType.Event : DungeonRoomType.Battle;
                    EncounterDefinition encounter = content == null ? null
                        : type == DungeonRoomType.Boss ? content.Boss
                        : type == DungeonRoomType.Battle ? content.Encounters[random.Next(content.Encounters.Count)] : null;
                    DungeonEventDefinition eventDefinition = content != null && type == DungeonRoomType.Event
                        ? content.Events[random.Next(content.Events.Count)] : null;
                    rooms.Add(new DungeonRoom(floor, room, type, content, encounter, eventDefinition,
                        isFinalBoss: type == DungeonRoomType.Boss && floor == floorCount));
                }
            }
            return new DungeonProgress(rooms, floorCount);
        }

        /// <summary>Enters the current room once. Stale room references cannot enter another room.</summary>
        public bool TryEnterRoom(DungeonRoom room)
        {
            if (room == null || IsRoomEntered || !ReferenceEquals(room, CurrentRoom)) return false;
            IsRoomEntered = true;
            return true;
        }

        /// <summary>Completes only the entered room; repeated callbacks cannot skip the next room.</summary>
        public bool TryCompleteRoom(DungeonRoom room)
        {
            if (room == null || !IsRoomEntered || !ReferenceEquals(room, CurrentRoom)) return false;
            CompletedRoomCount++;
            IsRoomEntered = false;
            return true;
        }
    }
}
