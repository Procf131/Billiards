using System;
using System.IO;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Online
{
    internal enum MessageKind : byte
    {
        Hello,
        Aim,
        Decision,
        Goodbye,
        Ping,
        Pong
    }

    /// <summary>
    /// Turns what the games tell each other into bytes and back. Reading mirrors writing line by line. Numbers
    /// travel with all their digits, because the same shot needs exactly the same numbers.
    /// </summary>
    internal static class Message
    {
        /// <summary>Raise it with every change to a message, to the rules or to the physics.</summary>
        public const int Version = 7;

        private const int MaxListLength = 64;

        // --- Hello ---

        public static byte[] Hello()
        {
            return Write(MessageKind.Hello, writer => writer.Write(Version));
        }

        public static int ReadHello(BinaryReader reader) => reader.ReadInt32();

        // --- Small ones ---

        public static byte[] Goodbye() => Write(MessageKind.Goodbye, writer => { });

        /// <param name="kind">Ping asks, Pong sends the same time back.</param>
        public static byte[] Time(MessageKind kind, float sentAt) => Write(kind, writer => writer.Write(sentAt));

        public static float ReadTime(BinaryReader reader) => reader.ReadSingle();

        // --- Aim ---

        public static byte[] Aim(AimState aim)
        {
            return Write(MessageKind.Aim, writer =>
            {
                Write(writer, aim.CueBall);
                Write(writer, aim.Direction);
                Write(writer, aim.Tip);
                writer.Write(aim.Power);
                writer.Write(aim.RaisedBy);
                writer.Write((byte)aim.Bridge);
                Write(writer, aim.Call);
            });
        }

        public static AimState ReadAim(BinaryReader reader)
        {
            return new AimState
            {
                CueBall = ReadVector(reader),
                Direction = ReadVector(reader),
                Tip = ReadVector(reader),
                Power = reader.ReadSingle(),
                RaisedBy = reader.ReadSingle(),
                Bridge = ReadEnum<Bridge>(reader),
                Call = ReadCall(reader)
            };
        }

        // --- Decision ---

        /// <param name="match">Number of the match it belongs to, so that a late one cannot end up in the next match.</param>
        public static byte[] Decision(Decision decision, int match)
        {
            return Write(MessageKind.Decision, writer =>
            {
                writer.Write(match);
                writer.Write((byte)decision.Kind);
                switch (decision.Kind)
                {
                    case DecisionKind.StartMatch:
                        Write(writer, decision.Settings);
                        writer.Write(decision.FirstBreaker);
                        writer.Write(decision.Seed);
                        break;
                    case DecisionKind.NextRack:
                        writer.Write(decision.Seed);
                        break;
                    case DecisionKind.ChangeRules:
                        Write(writer, decision.Settings);
                        break;
                    case DecisionKind.PlaceCueBall:
                        Write(writer, decision.Position);
                        break;
                    case DecisionKind.MoveBall:
                        writer.Write((byte)decision.Ball);
                        Write(writer, decision.Position);
                        break;
                    case DecisionKind.BuyPerk:
                    case DecisionKind.RefundPerk:
                        writer.Write((byte)decision.Perk);
                        break;
                    case DecisionKind.Shoot:
                        Write(writer, decision.Shot);
                        break;
                    case DecisionKind.FinishShot:
                        Write(writer, decision.Outcome);
                        break;
                    case DecisionKind.Choose:
                        writer.Write((byte)decision.Choice);
                        writer.Write(decision.Seed);
                        break;
                }
            });
        }

        public static (Decision decision, int match) ReadDecision(BinaryReader reader)
        {
            int match = reader.ReadInt32();
            var decision = new Decision { Kind = ReadEnum<DecisionKind>(reader) };
            switch (decision.Kind)
            {
                case DecisionKind.StartMatch:
                    decision.Settings = ReadSettings(reader);
                    decision.FirstBreaker = reader.ReadInt32() & 1;
                    decision.Seed = reader.ReadInt32();
                    break;
                case DecisionKind.NextRack:
                    decision.Seed = reader.ReadInt32();
                    break;
                case DecisionKind.ChangeRules:
                    decision.Settings = ReadSettings(reader);
                    break;
                case DecisionKind.PlaceCueBall:
                    decision.Position = ReadVector(reader);
                    break;
                case DecisionKind.MoveBall:
                    decision.Ball = reader.ReadByte();
                    if (decision.Ball >= BallSet.Count) throw new InvalidDataException("No ball " + decision.Ball);
                    decision.Position = ReadVector(reader);
                    break;
                case DecisionKind.BuyPerk:
                case DecisionKind.RefundPerk:
                    decision.Perk = ReadEnum<Perk>(reader);
                    break;
                case DecisionKind.Shoot:
                    decision.Shot = ReadShot(reader);
                    break;
                case DecisionKind.FinishShot:
                    decision.Outcome = ReadOutcome(reader);
                    break;
                case DecisionKind.Choose:
                    decision.Choice = ReadEnum<TurnChoice>(reader);
                    decision.Seed = reader.ReadInt32();
                    break;
            }
            return (decision, match);
        }

        // --- Parts ---

        private static void Write(BinaryWriter writer, MatchSettings settings)
        {
            writer.Write((byte)settings.Mode);
            writer.Write((byte)settings.Calls);
            writer.Write((byte)settings.Views);
            writer.Write((byte)settings.AimAid);
            writer.Write(settings.RealisticCue);
            writer.Write(settings.TrickPoints);
            writer.Write(settings.WildBalls);
            writer.Write(settings.MoveBalls);
            writer.Write(settings.WalkToShots);
            writer.Write((byte)settings.Speed);
            writer.Write(settings.RaceTo);
            writer.Write(settings.BigTable);
            writer.Write(settings.IsCustom);
        }

        // Who the players are is not part of it: that looks different from every computer.
        private static MatchSettings ReadSettings(BinaryReader reader)
        {
            var mode = ReadEnum<GameMode>(reader);
            if (mode == GameMode.Challenge || mode == GameMode.Sandbox) throw new InvalidDataException(mode + " is for one player");

            return new MatchSettings
            {
                Mode = mode,
                Calls = ReadEnum<CallRule>(reader),
                Views = ReadEnum<ViewRule>(reader),
                AimAid = ReadEnum<AimAid>(reader),
                RealisticCue = reader.ReadBoolean(),
                TrickPoints = reader.ReadBoolean(),
                WildBalls = reader.ReadBoolean(),
                MoveBalls = reader.ReadBoolean(),
                WalkToShots = reader.ReadBoolean(),
                Speed = ReadEnum<GameSpeed>(reader),
                RaceTo = reader.ReadInt32(),
                BigTable = reader.ReadBoolean(),
                IsCustom = reader.ReadBoolean()
            };
        }

        private static void Write(BinaryWriter writer, PlayedShot shot)
        {
            Write(writer, shot.Strike.Direction);
            writer.Write(shot.Strike.Speed);
            Write(writer, shot.Strike.TipOffset);
            writer.Write(shot.Strike.Elevation);
            Write(writer, shot.Call);
            writer.Write(shot.Power01);
            writer.Write(shot.CueElevation);
        }

        private static PlayedShot ReadShot(BinaryReader reader)
        {
            return new PlayedShot
            {
                Strike = new CueStrike
                {
                    Direction = ReadVector(reader),
                    Speed = reader.ReadSingle(),
                    TipOffset = ReadVector(reader),
                    Elevation = reader.ReadSingle()
                },
                Call = ReadCall(reader),
                Power01 = reader.ReadSingle(),
                CueElevation = reader.ReadSingle()
            };
        }

        private static void Write(BinaryWriter writer, ShotCall call)
        {
            writer.Write(call.BallId);
            writer.Write(call.PocketIndex);
            writer.Write(call.Safety);
            writer.Write(call.PushOut);
        }

        private static ShotCall ReadCall(BinaryReader reader)
        {
            return new ShotCall
            {
                BallId = reader.ReadInt32(),
                PocketIndex = reader.ReadInt32(),
                Safety = reader.ReadBoolean(),
                PushOut = reader.ReadBoolean()
            };
        }

        private static void Write(BinaryWriter writer, ShotOutcome outcome)
        {
            ShotReport report = outcome.Report;
            Write(writer, report.Call);
            writer.Write(report.FirstContact);
            writer.Write(report.CushionAfterContact);
            writer.Write(report.ObjectBallsToCushion);
            writer.Write(report.ObjectBallsPastHeadString);
            writer.Write(report.ContactBehindHeadString);
            writer.Write(report.DoubleHit);
            writer.Write((int)report.Tricks);
            Write(writer, report.Pocketed);
            Write(writer, report.PocketedIn);
            Write(writer, report.OffTable);

            writer.Write(outcome.Positions.Length);
            for (int id = 0; id < outcome.Positions.Length; id++)
            {
                writer.Write(outcome.InPlay[id]);
                Write(writer, outcome.Positions[id]);
            }
        }

        private static ShotOutcome ReadOutcome(BinaryReader reader)
        {
            var report = new ShotReport
            {
                Call = ReadCall(reader),
                FirstContact = reader.ReadInt32(),
                CushionAfterContact = reader.ReadBoolean(),
                ObjectBallsToCushion = reader.ReadInt32(),
                ObjectBallsPastHeadString = reader.ReadInt32(),
                ContactBehindHeadString = reader.ReadBoolean(),
                DoubleHit = reader.ReadBoolean(),
                Tricks = (Trick)reader.ReadInt32()
            };
            Read(reader, report.Pocketed);
            Read(reader, report.PocketedIn);
            Read(reader, report.OffTable);

            if (reader.ReadInt32() != BallSet.Count) throw new InvalidDataException("Another number of balls");
            var outcome = new ShotOutcome { Report = report, InPlay = new bool[BallSet.Count], Positions = new Vector2[BallSet.Count] };
            for (int id = 0; id < BallSet.Count; id++)
            {
                outcome.InPlay[id] = reader.ReadBoolean();
                outcome.Positions[id] = ReadVector(reader);
            }
            report.RestPositions = outcome.Positions; // the same thing, so it travels once
            return outcome;
        }

        private static void Write(BinaryWriter writer, System.Collections.Generic.List<int> list)
        {
            writer.Write(list.Count);
            foreach (int item in list) writer.Write(item);
        }

        private static void Read(BinaryReader reader, System.Collections.Generic.List<int> list)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > MaxListLength) throw new InvalidDataException("List too long");
            for (int i = 0; i < count; i++) list.Add(reader.ReadInt32());
        }

        private static void Write(BinaryWriter writer, Vector2 vector)
        {
            writer.Write(vector.x);
            writer.Write(vector.y);
        }

        private static Vector2 ReadVector(BinaryReader reader)
        {
            return new Vector2(reader.ReadSingle(), reader.ReadSingle());
        }

        private static T ReadEnum<T>(BinaryReader reader) where T : struct, Enum
        {
            var value = (T)Enum.ToObject(typeof(T), reader.ReadByte());
            if (!Enum.IsDefined(typeof(T), value)) throw new InvalidDataException($"Unknown {typeof(T).Name}");
            return value;
        }

        private static byte[] Write(MessageKind kind, Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write((byte)kind);
            write(writer);
            writer.Flush();
            return stream.ToArray();
        }
    }
}
