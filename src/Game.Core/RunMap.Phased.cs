using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    [Flags]
    public enum RouteStage
    {
        Early = 1,
        Middle = 2,
        Late = 4,
        All = Early | Middle | Late
    }

    /// <summary>各时期可出现的关卡，以及开局、稀有奖励和首领的固定内容。</summary>
    public sealed class RunRouteDefinition
    {
        private readonly Dictionary<(RouteStage, MapRoomKind), RunLevelDefinition[]> _pools =
            new Dictionary<(RouteStage, MapRoomKind), RunLevelDefinition[]>();

        public RunRouteDefinition(IEnumerable<(RunLevelDefinition Room, RouteStage Stages)> rooms,
            Func<int, int, long?> ordinaryTarget = null, Func<RouteStage, string> stageIntro = null)
        {
            Rooms = Array.AsReadOnly((rooms ?? throw new ArgumentNullException(nameof(rooms))).ToArray());
            OrdinaryTarget = ordinaryTarget;
            StageIntro = stageIntro;
            foreach (var kind in new[] { MapRoomKind.Start, MapRoomKind.RareReward, MapRoomKind.Boss })
            {
                var anchors = Rooms.Where(item => item.Room.Kind == kind).Select(item => item.Room).ToArray();
                if (anchors.Length != 1)
                    throw new ArgumentException("A route needs exactly one room of each fixed kind.", nameof(rooms));
                _pools.Add((RouteStage.All, kind), anchors);
            }
            foreach (var stage in new[] { RouteStage.Early, RouteStage.Middle, RouteStage.Late })
            {
                foreach (var kind in new[] { MapRoomKind.Battle, MapRoomKind.Event, MapRoomKind.Reward })
                {
                    var pool = Rooms.Where(item => item.Room.Kind == kind && (item.Stages & stage) != 0)
                        .Select(item => item.Room).ToArray();
                    if (pool.Length == 0)
                        throw new ArgumentException("Each stage needs battles, events and rewards.", nameof(rooms));
                    _pools.Add((stage, kind), pool);
                }
            }
        }

        public IReadOnlyList<(RunLevelDefinition Room, RouteStage Stages)> Rooms { get; }
        internal Func<int, int, long?> OrdinaryTarget { get; }
        internal Func<RouteStage, string> StageIntro { get; }

        internal IReadOnlyList<RunLevelDefinition> Candidates(int floor, MapRoomKind kind) =>
            _pools[(kind is MapRoomKind.Start or MapRoomKind.RareReward or MapRoomKind.Boss
                ? RouteStage.All : RunMap.StageForFloor(floor), kind)];
    }

    public sealed partial class RunMap
    {
        private const int StageLength = 10;

        public bool HasStages => Layers.Count == PhasedFloorCount;

        public static RouteStage StageForFloor(int floor) => floor <= StageLength ? RouteStage.Early
            : floor <= StageLength * 2 ? RouteStage.Middle : RouteStage.Late;

        internal static RunMap GeneratePhased(RunRandom random, RunRouteDefinition route)
        {
            var kinds = new MapRoomKind[PhasedFloorCount][];
            var firstIds = new int[PhasedFloorCount];
            int nextId = 1;
            for (int index = 0; index < kinds.Length; index++)
            {
                int floor = index + 1;
                int width = floor switch
                {
                    1 or PhasedRareFloor or PhasedFloorCount => 1,
                    PhasedRareFloor - 1 or PhasedFloorCount - 1 => 2,
                    2 or PhasedRareFloor + 1 => 2 + random.Next(2),
                    _ => 2 + random.Next(3)
                };
                kinds[index] = new MapRoomKind[width];
                firstIds[index] = nextId;
                nextId += width;
            }
            kinds[0][0] = MapRoomKind.Start;
            kinds[PhasedRareFloor - 1][0] = MapRoomKind.RareReward;
            kinds[PhasedFloorCount - 1][0] = MapRoomKind.Boss;
            for (int first = 0; first < kinds.Length; first += StageLength)
                AssignStageKinds(kinds, first, random);

            var lastUsedFloor = new Dictionary<RunLevelDefinition, int>();
            var layers = new IReadOnlyList<MapRoom>[kinds.Length];
            for (int index = 0; index < layers.Length; index++)
            {
                int floor = index + 1;
                var rooms = new MapRoom[kinds[index].Length];
                var exits = rooms.Select(_ => new List<int>()).ToArray();
                if (floor < layers.Length)
                    ConnectPhasedLayers(exits, kinds[index + 1].Length, firstIds[index + 1], random);

                for (int column = 0; column < rooms.Length; column++)
                {
                    var kind = kinds[index][column];
                    var candidates = route.Candidates(floor, kind);
                    int LastUse(RunLevelDefinition item) => lastUsedFloor.TryGetValue(item, out int value) ? value : 0;
                    int oldest = candidates.Min(LastUse);
                    var choices = candidates.Where(item => LastUse(item) == oldest).ToArray();
                    var content = choices[random.Next(choices.Length)];
                    lastUsedFloor[content] = floor;
                    rooms[column] = new MapRoom(firstIds[index] + column, floor, column, kind, exits[column],
                        (column + 1f) / (rooms.Length + 1), content);
                }
                layers[index] = Array.AsReadOnly(rooms);
            }
            return new RunMap(layers);
        }

        private static void AssignStageKinds(MapRoomKind[][] kinds, int first, RunRandom random)
        {
            var floors = Enumerable.Range(first, StageLength).Where(index => kinds[index].Length > 1).ToArray();
            int nodes = floors.Sum(index => kinds[index].Length);
            int battles = 0;
            var extraBattleSlots = new List<(int Floor, int Column)>();
            for (int index = 0; index < floors.Length; index += 3)
            {
                // 每组三个普通层含挑战层、补给层和混合层，所有路线都会走到前两种。
                var group = floors.Skip(index).Take(3).ToArray();
                random.Shuffle(group);
                var ordered = group.OrderBy(floor => kinds[floor].Length).ToArray();
                int mixed = ordered[2];
                int battle = ordered[random.Next(2)];
                Array.Fill(kinds[battle], MapRoomKind.Battle);
                kinds[mixed][0] = MapRoomKind.Battle;
                battles += kinds[battle].Length + 1;
                // 最后一个节点留给抉择或奖励。混合层较宽，两边的整数配额都有余量。
                for (int column = 1; column < kinds[mixed].Length - 1; column++)
                    extraBattleSlots.Add((mixed, column));
            }

            random.Shuffle(extraBattleSlots);
            int remaining = (nodes + 1) / 2 - battles;
            for (int index = 0; index < remaining; index++)
            {
                var slot = extraBattleSlots[index];
                kinds[slot.Floor][slot.Column] = MapRoomKind.Battle;
            }

            var nonBattles = new List<(int Floor, int Column)>();
            foreach (int floor in floors)
                for (int column = 0; column < kinds[floor].Length; column++)
                    if (kinds[floor][column] != MapRoomKind.Battle)
                        nonBattles.Add((floor, column));
            random.Shuffle(nonBattles);
            int events = (nodes * 3 + 5) / 10;
            for (int index = 0; index < nonBattles.Count; index++)
            {
                var slot = nonBattles[index];
                kinds[slot.Floor][slot.Column] = index < events ? MapRoomKind.Event : MapRoomKind.Reward;
            }
            foreach (int floor in floors)
                random.Shuffle(kinds[floor]);
        }

        private static void ConnectPhasedLayers(List<int>[] exits, int targets, int firstTarget, RunRandom random)
        {
            int sources = exits.Length;
            int groups = Math.Min(sources, targets);
            int nodes = Math.Max(sources, targets);
            var sizes = Enumerable.Range(0, groups)
                .Select(index => nodes / groups + (index < nodes % groups ? 1 : 0)).ToArray();
            random.Shuffle(sizes);

            var incoming = new int[targets];
            int next = 0;
            for (int group = 0; group < groups; group++)
            {
                for (int count = 0; count < sizes[group]; count++)
                {
                    int source = sources <= targets ? group : next;
                    int target = sources <= targets ? next : group;
                    exits[source].Add(firstTarget + target);
                    incoming[target]++;
                    next++;
                }
            }

            if (groups == 1 || random.Next(2) == 0)
                return;

            // 先铺好连通的骨架，再在相邻的连线之间留一条有时可走的岔道。
            var openings = new List<(int Source, int Target)>();
            for (int source = 0; source < sources; source++)
            {
                if (exits[source].Count >= 3)
                    continue;
                int left = source == 0 ? firstTarget : exits[source - 1][exits[source - 1].Count - 1];
                int right = source == sources - 1 ? firstTarget + targets - 1 : exits[source + 1][0];
                for (int target = left; target <= right; target++)
                    if (incoming[target - firstTarget] < 2 && !exits[source].Contains(target))
                        openings.Add((source, target));
            }
            if (openings.Count > 0)
            {
                var opening = openings[random.Next(openings.Count)];
                exits[opening.Source].Add(opening.Target);
                exits[opening.Source].Sort();
            }
        }
    }
}
