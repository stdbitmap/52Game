using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum MapRoomKind
    {
        Start,
        Battle,
        RareReward,
        Boss,
        Reward,
        Event
    }

    /// <summary>地图中的一个房间，出边只通向下一层。</summary>
    public sealed class MapRoom
    {
        internal MapRoom(int id, int floor, int column, MapRoomKind kind, List<int> nextRoomIds,
            float? horizontalPosition = null, RunLevelDefinition content = null)
        {
            Id = id;
            Floor = floor;
            Column = column;
            Kind = kind;
            NextRoomIds = new List<int>(nextRoomIds).AsReadOnly();
            HorizontalPosition = horizontalPosition;
            Content = content;
        }

        public int Id { get; }
        public int Floor { get; }
        public int Column { get; }
        public MapRoomKind Kind { get; }
        public IReadOnlyList<int> NextRoomIds { get; }
        public float? HorizontalPosition { get; }
        public RunLevelDefinition Content { get; }
    }

    /// <summary>从起点通向首领的只读地图。</summary>
    public sealed partial class RunMap
    {
        // 25 层用于历史内容回放。现行剧本使用分期地图。
        public const int FloorCount = 25;
        public const int PhasedFloorCount = 30;
        public const int PhasedRareFloor = 16;

        private const int CenterColumn = 2;
        private readonly Dictionary<int, MapRoom> _rooms = new Dictionary<int, MapRoom>();

        private RunMap(IReadOnlyList<MapRoom>[] layers)
        {
            Layers = Array.AsReadOnly(layers);
            foreach (var layer in Layers)
            {
                foreach (var room in layer)
                {
                    _rooms.Add(room.Id, room);
                }
            }
        }

        /// <summary>按楼层从起点到首领排列。每层按纵列从左到右排列。</summary>
        public IReadOnlyList<IReadOnlyList<MapRoom>> Layers { get; }

        /// <summary>按房间 ID 查询。不存在时返回 null。</summary>
        public MapRoom GetRoom(int roomId) => _rooms.TryGetValue(roomId, out var room) ? room : null;

        public static RunMap Generate(RunRandom random) => Generate(random, Array.Empty<RunLevelDefinition>(), compactRoutes: true);

        internal static RunMap CreatePracticeMap(RunLevelDefinition[] rooms)
        {
            if (rooms == null || rooms.Length < 2 || rooms[0]?.Kind != MapRoomKind.Start)
                throw new ArgumentException("A practice route needs a starting room and at least one following room.", nameof(rooms));

            var layers = new IReadOnlyList<MapRoom>[rooms.Length];
            for (int index = 0; index < rooms.Length; index++)
            {
                var room = rooms[index];
                int floor = index + 1;
                var exits = new List<int>();
                if (floor < rooms.Length)
                    exits.Add(floor + 1);
                layers[index] = Array.AsReadOnly(new[] { new MapRoom(floor, floor, CenterColumn,
                    room.Kind, exits, horizontalPosition: 0.5f, content: room) });
            }
            return new RunMap(layers);
        }

        internal static RunMap Generate(RunRandom random, IReadOnlyList<RunLevelDefinition> levels, bool compactRoutes)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var columnsByLayer = new int[FloorCount][];
            var firstIds = new int[FloorCount];
            int nextId = 1;
            for (int index = 0; index < FloorCount; index++)
            {
                columnsByLayer[index] = CreateColumns(RoomKindAt(index + 1), random, compactRoutes);
                firstIds[index] = nextId;
                nextId += columnsByLayer[index].Length;
            }

            var layers = new IReadOnlyList<MapRoom>[FloorCount];
            for (int index = 0; index < FloorCount; index++)
            {
                int floor = index + 1;
                int[] columns = columnsByLayer[index];
                var exits = new List<int>[columns.Length];
                for (int position = 0; position < exits.Length; position++)
                {
                    exits[position] = new List<int>();
                }

                if (floor < FloorCount)
                {
                    ConnectLayers(exits, columnsByLayer[index + 1].Length, firstIds[index + 1], random, compactRoutes);
                }

                var rooms = new MapRoom[columns.Length];
                for (int position = 0; position < rooms.Length; position++)
                {
                    // 剧本可指定每层事件类型，分岔与汇合仍由本局路线随机生成。
                    MapRoomKind kind = levels.Count == 0 ? RoomKindAt(floor, position, random) : levels[index].Kind;
                    rooms[position] = new MapRoom(firstIds[index] + position, floor, columns[position], kind, exits[position]);
                }
                layers[index] = Array.AsReadOnly(rooms);
            }

            return new RunMap(layers);
        }

        private static MapRoomKind RoomKindAt(int floor) => floor switch
        {
            1 => MapRoomKind.Start,
            11 => MapRoomKind.RareReward,
            FloorCount => MapRoomKind.Boss,
            _ => MapRoomKind.Battle
        };

        private static MapRoomKind RoomKindAt(int floor, int position, RunRandom random)
        {
            var fixedKind = RoomKindAt(floor);
            if (fixedKind != MapRoomKind.Battle || position == 0)
            {
                return fixedKind;
            }

            return random.Next(8) switch
            {
                0 => MapRoomKind.Reward,
                1 or 2 => MapRoomKind.Event,
                _ => MapRoomKind.Battle
            };
        }

        private static int[] CreateColumns(MapRoomKind kind, RunRandom random, bool compactRoutes)
        {
            if (kind != MapRoomKind.Battle)
            {
                return new[] { CenterColumn };
            }

            int roomCount = 2 + random.Next(compactRoutes ? 2 : 3);
            var columns = new[] { 0, 1, 2, 3, 4 };
            random.Shuffle(columns);
            Array.Resize(ref columns, roomCount);
            Array.Sort(columns);
            return columns;
        }

        private static void ConnectLayers(List<int>[] exits, int nextRoomCount, int firstNextId, RunRandom random, bool compactRoutes)
        {
            int source = 0;
            int target = 0;
            int lastSource = exits.Length - 1;
            int lastTarget = nextRoomCount - 1;

            // 左右顺序只向前移动。每个房间至少参与一条连线，分岔与合流不会形成交叉线。
            while (true)
            {
                exits[source].Add(firstNextId + target);
                if (source == lastSource && target == lastTarget)
                {
                    return;
                }

                if (source == lastSource)
                {
                    target++;
                }
                else if (target == lastTarget)
                {
                    source++;
                }
                else
                {
                    // 只移动下一层索引为分岔，只移动当前层索引为合流，同时移动为直连。
                    int step = compactRoutes
                        ? CompactConnectionStep(lastSource - source, lastTarget - target, random)
                        : random.Next(3);
                    if (step != 0)
                    {
                        source++;
                    }
                    if (step != 1)
                    {
                        target++;
                    }
                }
            }
        }

        private static int CompactConnectionStep(int sources, int targets, RunRandom random)
        {
            // 两层等宽时直连，只在房间数发生变化时增加必要的分岔或汇合。
            if (sources < targets && random.Next(targets) < targets - sources)
            {
                return 0;
            }
            if (sources > targets && random.Next(sources) < sources - targets)
            {
                return 1;
            }

            return 2;
        }
    }
}
