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
            Func<int, int, long?> ordinaryTarget = null, Func<RouteStage, string> stageIntro = null,
            bool avoidAdjacentRepeats = false, bool avoidPathRepeats = false)
        {
            Rooms = Array.AsReadOnly((rooms ?? throw new ArgumentNullException(nameof(rooms))).ToArray());
            OrdinaryTarget = ordinaryTarget;
            StageIntro = stageIntro;
            AvoidPathRepeats = avoidPathRepeats;
            AvoidAdjacentRepeats = avoidAdjacentRepeats || avoidPathRepeats;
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
        internal bool AvoidAdjacentRepeats { get; }
        internal bool AvoidPathRepeats { get; }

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
                var candidatesByColumn = route.AvoidAdjacentRepeats
                    ? CandidatesForFloor(route, floor, kinds[index], firstIds[index],
                        index == 0 ? Array.Empty<MapRoom>() : layers[index - 1])
                    : null;
                var floorTitles = route.AvoidAdjacentRepeats ? new HashSet<string>(StringComparer.Ordinal) : null;

                for (int column = 0; column < rooms.Length; column++)
                {
                    var kind = kinds[index][column];
                    var candidates = candidatesByColumn == null ? route.Candidates(floor, kind)
                        : PreferDistinctFloorTitles(candidatesByColumn, column, floorTitles);
                    int LastUse(RunLevelDefinition item) => lastUsedFloor.TryGetValue(item, out int value) ? value : 0;
                    int oldest = candidates.Min(LastUse);
                    var choices = candidates.Where(item => LastUse(item) == oldest).ToArray();
                    var content = choices[random.Next(choices.Length)];
                    lastUsedFloor[content] = floor;
                    floorTitles?.Add(content.Name);
                    rooms[column] = new MapRoom(firstIds[index] + column, floor, column, kind, exits[column],
                        (column + 1f) / (rooms.Length + 1), content);
                }
                layers[index] = Array.AsReadOnly(rooms);
            }
            if (route.AvoidPathRepeats)
                SeparateRepeatedRooms(layers, route, new RunRandom(random.Seed ^ 0x52A71));
            return new RunMap(layers);
        }

        // 同层或同一路线上能遇到的节点尽量不同。互斥的岔路可以共用题材。
        private static Dictionary<int, HashSet<int>> BuildRoomConflicts(IReadOnlyList<MapRoom>[] layers,
            RunRouteDefinition route, Dictionary<int, MapRoom> rooms)
        {
            var stages = route.Rooms.GroupBy(entry => entry.Room.Name)
                .ToDictionary(group => group.Key, group => group.Aggregate((RouteStage)0, (mask, entry) => mask | entry.Stages));
            var conflicts = rooms.Keys.ToDictionary(id => id, _ => new HashSet<int>());
            var ancestors = rooms.Keys.ToDictionary(id => id, _ => new HashSet<int>());
            foreach (var layer in layers)
            {
                foreach (var room in layer)
                {
                    foreach (int next in room.NextRoomIds)
                    {
                        ancestors[next].UnionWith(ancestors[room.Id]);
                        ancestors[next].Add(room.Id);
                    }
                    if (room.Kind is not (MapRoomKind.Battle or MapRoomKind.Event))
                        continue;
                    var sharedStages = route.Candidates(room.Floor, room.Kind)
                        .Aggregate((RouteStage)0, (mask, item) => mask | stages[item.Name]);
                    foreach (int id in ancestors[room.Id].Concat(layer.Select(other => other.Id)))
                    {
                        if (id == room.Id || rooms[id].Kind != room.Kind)
                            continue;
                        if ((sharedStages & StageForFloor(rooms[id].Floor)) == 0)
                            continue;
                        conflicts[room.Id].Add(id);
                        conflicts[id].Add(room.Id);
                    }
                }
            }

            return conflicts;
        }

        // 先排可选题材最少的节点，避免几条支路把汇合点的候选用完。
        // 同等条件优先保留初抽结果，其余用独立随机序列抽取。
        private static void SeparateRepeatedRooms(IReadOnlyList<MapRoom>[] layers,
            RunRouteDefinition route, RunRandom tieBreaker)
        {
            var rooms = layers.SelectMany(layer => layer).ToDictionary(room => room.Id);
            var conflicts = BuildRoomConflicts(layers, route, rooms);
            var selected = new Dictionary<int, RunLevelDefinition>();
            var pending = layers.SelectMany(layer => layer)
                .Where(room => room.Kind is MapRoomKind.Battle or MapRoomKind.Event).ToList();
            var pools = pending.ToDictionary(room => room.Id, room => route.Candidates(room.Floor, room.Kind));
            var available = pending.ToDictionary(room => room.Id, room => new List<RunLevelDefinition>(pools[room.Id]));
            var uses = new Dictionary<RunLevelDefinition, int>();
            while (pending.Count > 0)
            {
                var room = pending.OrderBy(node => available[node.Id].Count)
                    .ThenByDescending(node => conflicts[node.Id].Count).First();
                pending.Remove(room);
                var choices = available[room.Id];
                if (choices.Count == 0)
                {
                    // 候选不足时优先保住同层和直接相连的节点，再尽量拉开间隔。
                    var fixedPeers = conflicts[room.Id].Where(selected.ContainsKey).ToArray();
                    int Gap(RunLevelDefinition item) => fixedPeers.Where(id => selected[id].Name == item.Name)
                        .Min(id => Math.Abs(rooms[id].Floor - room.Floor));
                    int best = pools[room.Id].Max(Gap);
                    choices = pools[room.Id].Where(item => Gap(item) == best).ToList();
                }
                int Count(RunLevelDefinition item) => uses.TryGetValue(item, out int n) ? n : 0;
                int leastUsed = choices.Min(Count);
                var bestChoices = choices.Where(item => Count(item) == leastUsed).ToArray();
                var chosen = bestChoices.Contains(room.Content) ? room.Content : bestChoices[tieBreaker.Next(bestChoices.Length)];
                selected[room.Id] = chosen;
                uses[chosen] = Count(chosen) + 1;
                foreach (int id in conflicts[room.Id])
                    available[id].RemoveAll(item => item.Name == chosen.Name);
            }
            MapRoom WithSelectedContent(MapRoom room)
            {
                if (!selected.TryGetValue(room.Id, out var item) || item == room.Content)
                    return room;
                return new MapRoom(room.Id, room.Floor, room.Column, room.Kind, room.NextRoomIds.ToList(),
                    room.HorizontalPosition, item);
            }
            for (int i = 0; i < layers.Length; i++)
                layers[i] = Array.AsReadOnly(layers[i].Select(WithSelectedContent).ToArray());
        }

        private static IReadOnlyList<RunLevelDefinition>[] CandidatesForFloor(RunRouteDefinition route,
            int floor, MapRoomKind[] kinds, int firstId, IReadOnlyList<MapRoom> previous)
        {
            var candidatesByColumn = new IReadOnlyList<RunLevelDefinition>[kinds.Length];
            for (int column = 0; column < kinds.Length; column++)
            {
                int roomId = firstId + column;
                var candidates = route.Candidates(floor, kinds[column]);
                var precedingTitles = previous.Where(room => room.NextRoomIds.Contains(roomId))
                    .Select(room => room.Content.Name).ToArray();
                var differentTitles = candidates.Where(room => !precedingTitles.Contains(room.Name)).ToArray();
                candidatesByColumn[column] = differentTitles.Length == 0 ? candidates : differentTitles;
            }
            return candidatesByColumn;
        }

        private static IReadOnlyList<RunLevelDefinition> PreferDistinctFloorTitles(
            IReadOnlyList<RunLevelDefinition>[] candidatesByColumn, int column, HashSet<string> floorTitles)
        {
            var preferred = new List<RunLevelDefinition>();
            int best = -1;
            foreach (var candidate in candidatesByColumn[column])
            {
                bool addsTitle = floorTitles.Add(candidate.Name);
                int distinct = CountNewTitles(column + 1);
                if (addsTitle)
                {
                    floorTitles.Remove(candidate.Name);
                    distinct++;
                }
                if (distinct < best)
                    continue;
                if (distinct > best)
                {
                    preferred.Clear();
                    best = distinct;
                }
                preferred.Add(candidate);
            }
            return preferred;

            // 一层最多四个房间。选择前先检查这一列会给剩余列留下多少不同标题。
            int CountNewTitles(int nextColumn)
            {
                if (nextColumn == candidatesByColumn.Length)
                    return 0;
                int most = 0;
                foreach (var candidate in candidatesByColumn[nextColumn])
                {
                    if (!floorTitles.Add(candidate.Name))
                        continue;
                    most = Math.Max(most, 1 + CountNewTitles(nextColumn + 1));
                    floorTitles.Remove(candidate.Name);
                    if (most == candidatesByColumn.Length - nextColumn)
                        return most;
                }
                return Math.Max(most, CountNewTitles(nextColumn + 1));
            }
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
