using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Contracts;

namespace Game.Core
{
    // 数值属于存档格式的一部分，已发布的动作编号不能重排。
    internal enum RunActionKind : byte
    {
        EnterRoom = 1,
        ChooseStarter = 2,
        CompleteEncounter = 3,
        ChooseReward = 4,
        SkipReward = 5,
        ChooseEvent = 6,
        PlaceCard = 7,
        ReturnCard = 8,
        EndTurn = 9,
        FinishChallenge = 10,
        RevealOption = 11,
        InspectDrawPile = 12,
        OfferBossReward = 13,
        BeginCardReward = 14,
        ChooseCardReward = 15,
        RemoveRewardCard = 16,
        SelectRewardPackage = 17,
        ResolveRewardItem = 18,
        FinishRewardPackage = 19,
        ChooseBattleCard = 20,
        ChooseEncounterDecision = 21
    }

    internal readonly struct RunAction
    {
        internal RunAction(RunActionKind kind, int value, int slotIndex)
        {
            Kind = kind;
            Value = value;
            SlotIndex = slotIndex;
        }

        internal RunActionKind Kind { get; }
        internal int Value { get; }
        internal int SlotIndex { get; }
    }

    /// <summary>一次房间进出时点的存档。后续操作不会改动已取得的存档。</summary>
    public sealed class RunSaveData
    {
        internal RunSaveData(string scenarioId, long seed, IEnumerable<RunAction> actions, int contentRevision = 0,
            IEnumerable<int> seenBriefings = null)
        {
            ScenarioId = scenarioId;
            Seed = seed;
            ContentRevision = contentRevision;
            Actions = new List<RunAction>(actions).AsReadOnly();
            SeenBriefings = seenBriefings == null ? Array.Empty<int>() : new List<int>(seenBriefings).AsReadOnly();
        }

        private RunSaveData(RunSaveData checkpoint, IEnumerable<int> seenBriefings)
        {
            ScenarioId = checkpoint.ScenarioId;
            Seed = checkpoint.Seed;
            ContentRevision = checkpoint.ContentRevision;
            Actions = checkpoint.Actions;
            SeenBriefings = new List<int>(seenBriefings).AsReadOnly();
        }

        public string ScenarioId { get; }
        public long Seed { get; }
        public int ContentRevision { get; }
        public int ActionCount => Actions.Count;

        internal IReadOnlyList<RunAction> Actions { get; }
        internal IReadOnlyList<int> SeenBriefings { get; }
        internal RunSaveData WithSeenBriefings(IEnumerable<int> seenBriefings) => new RunSaveData(this, seenBriefings);
    }

    /// <summary>读写单份房间检查点。流的生命周期由调用方管理。</summary>
    public static class RunSaveFile
    {
        private const uint Magic = 0x53323547; // G52S in little-endian byte order.
        private const ushort OriginalVersion = 1;
        private const ushort ContentRevisionVersion = 2;
        private const ushort SeenBriefingsVersion = 3;
        private const int MaxSeenBriefings = RunMap.PhasedFloorCount * 8;
        private static readonly Encoding FileEncoding = new UTF8Encoding(false, true);

        public static void Write(Stream stream, RunSaveData checkpoint)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (checkpoint == null)
            {
                throw new ArgumentNullException(nameof(checkpoint));
            }

            using var writer = new BinaryWriter(stream, FileEncoding, leaveOpen: true);
            writer.Write(Magic);
            ushort version = checkpoint.SeenBriefings.Count > 0 ? SeenBriefingsVersion
                : checkpoint.ContentRevision == 0 ? OriginalVersion : ContentRevisionVersion;
            writer.Write(version);
            writer.Write(checkpoint.ScenarioId);
            writer.Write(checkpoint.Seed);
            if (version >= ContentRevisionVersion)
            {
                writer.Write(checkpoint.ContentRevision);
            }
            writer.Write(checkpoint.ActionCount);
            foreach (var action in checkpoint.Actions)
            {
                writer.Write((byte)action.Kind);
                writer.Write(action.Value);
                writer.Write(action.SlotIndex);
            }
            if (version == SeenBriefingsVersion)
            {
                writer.Write(checkpoint.SeenBriefings.Count);
                foreach (int briefing in checkpoint.SeenBriefings)
                    writer.Write(briefing);
            }
        }

        public static RunSaveData Read(Stream stream)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            using var reader = new BinaryReader(stream, FileEncoding, leaveOpen: true);
            try
            {
                return ReadCheckpoint(reader);
            }
            catch (EndOfStreamException error)
            {
                throw new InvalidDataException("The run save is incomplete.", error);
            }
            catch (DecoderFallbackException error)
            {
                throw new InvalidDataException("The run save has an invalid scenario ID.", error);
            }
            catch (FormatException error)
            {
                throw new InvalidDataException("The run save has an invalid scenario ID.", error);
            }
        }

        private static RunSaveData ReadCheckpoint(BinaryReader reader)
        {
            if (reader.ReadUInt32() != Magic)
            {
                throw new InvalidDataException("This file is not a run save.");
            }

            ushort version = reader.ReadUInt16();
            if (version is not (OriginalVersion or ContentRevisionVersion or SeenBriefingsVersion))
            {
                throw new InvalidDataException("The run save version is unsupported.");
            }

            string scenarioId = reader.ReadString();
            long seed = reader.ReadInt64();
            int contentRevision = version >= ContentRevisionVersion ? reader.ReadInt32() : 0;
            int count = reader.ReadInt32();
            if (string.IsNullOrWhiteSpace(scenarioId) || count <= 0 || contentRevision < 0)
            {
                throw new InvalidDataException("The run save is missing its scenario or room checkpoint.");
            }

            var actions = new List<RunAction>();
            for (int index = 0; index < count; index++)
            {
                var kind = (RunActionKind)reader.ReadByte();
                if (!Enum.IsDefined(typeof(RunActionKind), kind))
                {
                    throw new InvalidDataException("The run save contains an unknown action.");
                }

                actions.Add(new RunAction(kind, reader.ReadInt32(), reader.ReadInt32()));
            }

            var seenBriefings = version == SeenBriefingsVersion ? ReadSeenBriefings(reader) : null;
            if (reader.BaseStream.ReadByte() != -1)
            {
                throw new InvalidDataException("Unexpected data follows the run save.");
            }

            return new RunSaveData(scenarioId, seed, actions, contentRevision, seenBriefings);
        }

        private static HashSet<int> ReadSeenBriefings(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count <= 0 || count > MaxSeenBriefings)
                throw new InvalidDataException("The run save has an invalid seen briefing count.");

            var briefings = new HashSet<int>();
            for (int index = 0; index < count; index++)
            {
                int briefing = reader.ReadInt32();
                if (briefing < 2 || !briefings.Add(briefing))
                    throw new InvalidDataException("The run save contains an invalid seen briefing.");
            }
            return briefings;
        }
    }

    public sealed partial class RunSession
    {
        // EnterRoom 的第三个字段标记该战斗是否使用手牌上限。旧存档的值为 0。
        private const int HandLimitRoomRule = 1;
        // 起点的入房记录标记地图生成规则。旧记录的起点标记为 0。
        private const int CompactRouteRoomRule = 2;
        private readonly List<RunAction> _journal = new List<RunAction>();
        private readonly HashSet<int> _seenBriefings = new HashSet<int>();
        private bool _isRestoring;
        private int _lastCheckpointActionCount;
        private RunSaveData _phaseStartCheckpoint;

        /// <summary>最近一次进出房间或选定卡牌奖励方案的检查点。首次进入房间前为空。</summary>
        public RunSaveData Checkpoint { get; private set; }

        /// <summary>失败时回到本区域前的存档。单局的种子和已完成区域仍可回放。</summary>
        public RunSaveData PhaseRetryCheckpoint { get; private set; }

        public RunSession RetryCurrentPhase() => PhaseRetryCheckpoint is RunSaveData checkpoint
            ? Restore(_definition, checkpoint) : null;

        /// <summary>检查点或已读剧情更新后通知调用方写盘。</summary>
        public event Action<RunSaveData> CheckpointCreated;

        public bool HasSeenCurrentBriefing => CurrentBriefingId is int briefing && _seenBriefings.Contains(briefing);

        public void MarkCurrentBriefingSeen()
        {
            if (Checkpoint == null || CurrentBriefingId is not int briefing || !_seenBriefings.Add(briefing))
                return;

            // 阅读进度独立于行动日志，写盘时保留原有的游戏检查点。
            Checkpoint = Checkpoint.WithSeenBriefings(_seenBriefings);
            CheckpointCreated?.Invoke(Checkpoint);
        }

        // 同一战斗节点的简报和胜利回执分别记录。偶数为入房，奇数为战后。
        private int? CurrentBriefingId => !HasGradedEnding || CurrentRoom == null ? null : Phase switch
        {
            RunPhase.Encounter or RunPhase.ChooseStarter or RunPhase.ChooseEvent => CurrentRoom.Id * 2,
            RunPhase.ChooseReward => CurrentRoom.Id * 2 + (CurrentRoom.Kind is MapRoomKind.Battle or MapRoomKind.Boss ? 1 : 0),
            _ => null
        };

        partial void Record(RunActionKind kind, int value, int slotIndex)
        {
            if (!IsPractice)
                _journal.Add(new RunAction(kind, value, slotIndex));
        }

        private void MarkCheckpoint()
        {
            if (IsPractice)
                return;

            _lastCheckpointActionCount = _journal.Count;
            bool startsPhase = HasGradedEnding && (Phase == RunPhase.ChooseStarter && _journal.Count == 1
                || Phase == RunPhase.Map && Map.HasStages
                    && RunMap.StageForFloor(State.Floor) != RunMap.StageForFloor(State.Floor + 1));
            if (startsPhase)
            {
                _phaseStartCheckpoint = new RunSaveData(Scenario.Id, Seed, _journal, _definition.ContentRevision);
            }
            if (Phase == RunPhase.Lost && _phaseStartCheckpoint != null)
            {
                PhaseRetryCheckpoint = _phaseStartCheckpoint.WithSeenBriefings(_seenBriefings);
            }
            if (!_isRestoring)
            {
                Checkpoint = new RunSaveData(Scenario.Id, Seed, _journal, _definition.ContentRevision, _seenBriefings);
                CheckpointCreated?.Invoke(Checkpoint);
            }
        }

        private IBattleSession TrackBattle(IBattleSession battle) => new TrackedBattle(this, battle);

        /// <summary>从开局种子逐条回放存档操作，恢复到实际的房间检查点。</summary>
        public static RunSession Restore(RunDefinition definition, RunSaveData checkpoint)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (checkpoint == null)
            {
                throw new ArgumentNullException(nameof(checkpoint));
            }

            if (!string.Equals(definition.Scenario.Id, checkpoint.ScenarioId, StringComparison.Ordinal))
            {
                throw new InvalidDataException("The run save belongs to a different scenario.");
            }
            if (definition.ContentRevision != checkpoint.ContentRevision)
            {
                throw new InvalidDataException("The saved scenario content revision does not match.");
            }

            bool compactRoutes = checkpoint.ActionCount > 0 && checkpoint.Actions[0].Kind == RunActionKind.EnterRoom
                && checkpoint.Actions[0].SlotIndex == CompactRouteRoomRule;
            var session = new RunSession(definition, new RunRandom(checkpoint.Seed), compactRoutes)
            {
                _isRestoring = true
            };
            session._seenBriefings.UnionWith(checkpoint.SeenBriefings);
            for (int index = 0; index < checkpoint.Actions.Count; index++)
            {
                if (!session.Replay(checkpoint.Actions[index], index == checkpoint.Actions.Count - 1))
                {
                    throw new InvalidDataException($"Run save action {index + 1} cannot be replayed.");
                }
            }

            if (checkpoint.ActionCount == 0 || session._lastCheckpointActionCount != checkpoint.ActionCount)
            {
                throw new InvalidDataException("The saved progress does not end at a room checkpoint.");
            }

            session._isRestoring = false;
            session.Checkpoint = checkpoint;
            return session;
        }

        private bool Replay(RunAction action, bool isCheckpointEnd) => action.Kind switch
        {
            // 入房检查点会重开该战斗，此时可直接使用新规则。已完成的战斗沿用原本规则回放。
            RunActionKind.EnterRoom => EnterRoom(action.Value, useHandLimit: isCheckpointEnd || action.SlotIndex == HandLimitRoomRule),
            RunActionKind.ChooseStarter => ChooseStarter(action.Value),
            RunActionKind.CompleteEncounter => CompleteEncounter(offerBossReward: false),
            RunActionKind.OfferBossReward => CurrentRoom?.Kind == MapRoomKind.Boss
                && Battle?.Snapshot.Phase == BattlePhase.Won && CompleteEncounter(),
            RunActionKind.ChooseReward => ChooseReward(action.Value),
            RunActionKind.BeginCardReward => BeginCardReward(action.Value),
            RunActionKind.ChooseCardReward => ChooseCardReward(action.Value, out _),
            RunActionKind.RemoveRewardCard => RemoveRewardCard(action.Value, out _),
            RunActionKind.SelectRewardPackage => SelectRewardPackage(action.Value, out _),
            RunActionKind.ResolveRewardItem => ResolveRewardItem(action.SlotIndex, action.Value),
            RunActionKind.FinishRewardPackage => FinishRewardPackage(),
            RunActionKind.SkipReward => SkipReward(),
            RunActionKind.ChooseEvent => ChooseEvent(action.Value),
            RunActionKind.ChooseEncounterDecision => ChooseEncounterDecision(action.Value),
            RunActionKind.RevealOption => RevealOption(action.Value),
            RunActionKind.InspectDrawPile => TryInspectDrawPile(out _),
            RunActionKind.PlaceCard => ReplayBattle(new PlaceCard(action.Value, action.SlotIndex)),
            RunActionKind.ReturnCard => ReplayBattle(new ReturnCard(action.Value)),
            RunActionKind.EndTurn => ReplayBattle(new EndTurn()),
            RunActionKind.FinishChallenge => ReplayBattle(new FinishChallenge()),
            RunActionKind.ChooseBattleCard => ReplayBattle(new ChooseBattleCard(action.Value)),
            _ => false
        };

        private bool ReplayBattle(BattleCommand command)
        {
            var battle = Battle;
            return battle != null && battle.Execute(command, battle.Snapshot.Revision).Accepted;
        }

        private sealed class TrackedBattle : IBattleSession
        {
            private readonly RunSession _run;
            private readonly IBattleSession _battle;

            internal TrackedBattle(RunSession run, IBattleSession battle)
            {
                _run = run;
                _battle = battle;
            }

            public BattleSnapshot Snapshot => _battle.Snapshot;

            public BattleResult Execute(BattleCommand command, int expectedRevision)
            {
                var result = _battle.Execute(command, expectedRevision);
                if (!result.Accepted)
                {
                    return result;
                }

                // 战斗内只积累已接受的操作，等离开房间时与其他状态一起写入检查点。
                switch (command)
                {
                    case PlaceCard place:
                        _run.Record(RunActionKind.PlaceCard, place.InstanceId, place.SlotIndex);
                        break;
                    case ReturnCard takeBack:
                        _run.Record(RunActionKind.ReturnCard, takeBack.InstanceId, 0);
                        break;
                    case EndTurn _:
                        _run.Record(RunActionKind.EndTurn, 0, 0);
                        break;
                    case FinishChallenge _:
                        _run.Record(RunActionKind.FinishChallenge, 0, 0);
                        break;
                    case ChooseBattleCard choose:
                        _run.Record(RunActionKind.ChooseBattleCard, choose.InstanceId, 0);
                        break;
                }

                return result;
            }
        }
    }
}
