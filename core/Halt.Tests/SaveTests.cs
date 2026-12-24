#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Halt.Core.Commands;
using Halt.Core.Saves;
using Xunit;

namespace Halt.Tests
{
    public class SaveTests
    {
        private const string Slot = "run";
        private const string Current = "run.hsav";

        [Fact]
        public void A_save_resumes_after_any_number_of_commands()
        {
            for (int commands = 0; commands <= 4; commands++)
            {
                GameSession session = SessionAfter(commands);
                GameSession resumed = GameSession.Resume(
                    SaveCodec.Decode(SaveCodec.Encode(session.ToSave())), TestRules.Default());
                Assert.Equal(session.StateHash(), resumed.StateHash());
            }
        }

        [Fact]
        public void Refused_commands_are_not_saved()
        {
            GameSession session = SessionAfter(6);
            Assert.Equal(4, session.ToSave().Journal.Count);
        }

        [Fact]
        public void A_checkpoint_empties_the_journal_and_keeps_the_state()
        {
            GameSession session = SessionAfter(2);
            ulong before = session.StateHash();
            session.Checkpoint();
            Assert.Empty(session.ToSave().Journal);
            Assert.Equal(before, GameSession.Resume(session.ToSave(), TestRules.Default()).StateHash());
        }

        [Fact]
        public void Changing_any_byte_is_noticed()
        {
            byte[] good = SaveCodec.Encode(SessionAfter(2).ToSave());
            for (int i = 0; i < good.Length; i++)
            {
                var bad = (byte[])good.Clone();
                bad[i] ^= 0x01;
                Assert.Throws<SaveException>(() => SaveCodec.Decode(bad));
            }
        }

        [Fact]
        public void Cutting_a_save_short_is_noticed()
        {
            byte[] good = SaveCodec.Encode(SessionAfter(2).ToSave());
            for (int length = 0; length < good.Length; length++)
            {
                byte[] cut = good[..length];
                var e = Assert.Throws<SaveException>(() => SaveCodec.Decode(cut));
                Assert.Equal(SaveProblem.Damaged, e.Problem);
            }
        }

        [Fact]
        public void A_save_from_a_newer_game_is_refused_and_never_replaced_by_a_backup()
        {
            var storage = new MemoryStorage();
            var slot = new SaveSlot(storage, Slot);
            GameSession session = SessionAfter(1);
            slot.SaveCheckpoint(session);
            slot.SaveCheckpoint(session);
            storage.Files[Current][4] = SaveCodec.FormatVersion + 1;

            var e = Assert.Throws<SaveException>(() => slot.Load(TestRules.Default()));
            Assert.Equal(SaveProblem.TooNew, e.Problem);
        }

        [Fact]
        public void New_balance_numbers_do_not_lose_the_run()
        {
            SaveData save = SessionAfter(3).ToSave();
            GameSession cheaper = GameSession.Resume(save, TestRules.With(11, 1, contentHash: 2));
            Assert.Equal(3, cheaper.State.Train.PassengersCalled);
            Assert.Equal(41, cheaper.State.Train.Pressure);

            GameSession dearer = GameSession.Resume(save, TestRules.With(11, 20, contentHash: 3));
            Assert.Equal(2, dearer.State.Train.PassengersCalled);
        }

        [Fact]
        public void A_rule_change_without_a_content_change_is_reported()
        {
            SaveData save = SessionAfter(3).ToSave();
            var e = Assert.Throws<SaveException>(() => GameSession.Resume(save, TestRules.With(11, 1, contentHash: 1)));
            Assert.Equal(SaveProblem.ReplayMismatch, e.Problem);
        }

        [Fact]
        public void An_empty_slot_loads_nothing() =>
            Assert.Null(new SaveSlot(new MemoryStorage(), Slot).Load(TestRules.Default()));

        [Fact]
        public void Damaged_saves_fall_back_through_three_backups()
        {
            var storage = new MemoryStorage();
            var slot = new SaveSlot(storage, Slot);
            GameSession session = GameSession.Start(9, TestRules.Default());
            slot.SaveCheckpoint(session);
            for (int i = 0; i < 4; i++)
            {
                session.Execute(new CallNextPassenger());
                slot.SaveCheckpoint(session);
            }

            string[] newestFirst = { Current, "run.backup1.hsav", "run.backup2.hsav", "run.backup3.hsav" };
            Assert.Equal(newestFirst.Length, storage.Files.Count);
            for (int damaged = 0; damaged < newestFirst.Length; damaged++)
            {
                Assert.Equal(4 - damaged, slot.Load(TestRules.Default())!.State.Train.PassengersCalled);
                storage.Files[newestFirst[damaged]] = new byte[] { 1, 2, 3 };
            }

            Assert.Throws<SaveException>(() => slot.Load(TestRules.Default()));
        }

        [Fact]
        public void A_kill_at_any_write_loses_at_most_one_action()
        {
            for (int killAt = 0; killAt < 40; killAt++)
            {
                var storage = new MemoryStorage { WritesUntilKill = killAt };
                var slot = new SaveSlot(storage, Slot);
                GameSession session = GameSession.Start(9, TestRules.Default());
                int done = -1;
                try
                {
                    slot.SaveCheckpoint(session);
                    done = 0;
                    for (int i = 1; i <= 4; i++)
                    {
                        session.Execute(new CallNextPassenger());
                        slot.Save(session);
                        done = i;
                        slot.SaveCheckpoint(session);
                    }
                }
                catch (KilledException)
                {
                }

                GameSession? resumed = slot.Load(TestRules.Default());
                Assert.Equal(done, resumed?.State.Train.PassengersCalled ?? -1);
            }
        }

        [Fact]
        public void Files_on_disk_are_replaced_and_leave_nothing_behind()
        {
            string folder = Path.Combine(Path.GetTempPath(), "halt-" + Guid.NewGuid().ToString("n"));
            try
            {
                var slot = new SaveSlot(new DiskSaveStorage(folder), Slot);
                GameSession session = SessionAfter(1);
                slot.SaveCheckpoint(session);
                session.Execute(new CallNextPassenger());
                slot.Save(session);
                Assert.Equal(session.StateHash(), slot.Load(TestRules.Default())!.StateHash());
                Assert.Equal(new[] { Current }, Array.ConvertAll(Directory.GetFiles(folder), f => Path.GetFileName(f)!));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>
        /// A real save written by format version 1. When the format changes, keep this file,
        /// add a migration and add a new file for the new version.
        /// </summary>
        [Fact]
        public void A_version_1_save_still_loads()
        {
            byte[] file = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "saves", "v1.hsav"));
            GameSession session = GameSession.Resume(SaveCodec.Decode(file), TestRules.Default());
            Assert.Equal(9UL, session.State.Seed);
            Assert.Equal(2, session.State.Train.PassengersCalled);
            Assert.Equal(40, session.State.Train.Pressure);
        }

        private static GameSession SessionAfter(int commands)
        {
            GameSession session = GameSession.Start(9, TestRules.Default());
            for (int i = 0; i < commands; i++)
            {
                session.Execute(new CallNextPassenger());
            }

            return session;
        }

        private sealed class KilledException : Exception
        {
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>();

            public int WritesUntilKill { get; set; } = int.MaxValue;

            public byte[]? Read(string name) => Files.TryGetValue(name, out byte[]? data) ? data : null;

            public void Write(string name, byte[] data)
            {
                if (WritesUntilKill-- == 0)
                {
                    throw new KilledException();
                }

                Files[name] = data;
            }
        }
    }
}
