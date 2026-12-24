#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Core;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Saves;
using Halt.Core.Serialization;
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
            Assert.Equal(1 + (4 * 2), session.ToSave().CommandCount);
        }

        [Fact]
        public void A_checkpoint_empties_the_command_list_and_keeps_the_state()
        {
            GameSession session = SessionAfter(2);
            ulong before = session.StateHash();
            session.Checkpoint();
            Assert.Equal(0, session.ToSave().CommandCount);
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
                Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => SaveCodec.Decode(bad)).Problem);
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
            storage.Files[Current] = FromNewerGame(storage.Files[Current]);

            var e = Assert.Throws<SaveException>(() => slot.Load(TestRules.Default()));
            Assert.Equal(SaveProblem.TooNew, e.Problem);
        }

        [Fact]
        public void New_numbers_or_rules_never_change_the_saved_run()
        {
            GameSession session = SessionAfter(3);
            GameSession resumed = GameSession.Resume(session.ToSave(), TestRules.With(20, 1, contentHash: 2));
            Assert.Equal(session.StateHash(), resumed.StateHash());
            Assert.Equal(38, resumed.Observe().Desk.Pressure);
        }

        [Fact]
        public void A_save_can_prove_that_its_commands_lead_to_its_state()
        {
            SaveData save = SessionAfter(3).ToSave();
            Assert.True(save.ReplayMatches(TestRules.Default()));

            // The same content hash with other numbers stands in for a rule that is not deterministic.
            Assert.False(save.ReplayMatches(TestRules.With(11, 1, contentHash: 1)));

            // After an update a different result is expected, so there is nothing to report.
            Assert.True(save.ReplayMatches(TestRules.With(11, 1, contentHash: 2)));
        }

        [Fact]
        public void Broken_command_bytes_are_a_mismatch_and_not_a_crash()
        {
            SaveData save = SessionAfter(2).ToSave();
            foreach (byte[] commands in new[] { save.Commands[..^1], save.Commands.Append((byte)0).ToArray() })
            {
                var changed = new SaveData(save.RulesVersion, save.ContentHash, save.Snapshot, save.Checkpoint, save.CommandCount, commands);
                Assert.False(changed.ReplayMatches(TestRules.Default()));
            }
        }

        /// <summary>Until Gate 2 a layout may change without a migration, but never without being noticed.</summary>
        [Fact]
        public void A_state_part_with_another_layout_is_refused()
        {
            byte[] snapshot = TestRules.AtTheDesk().TakeSnapshot();

            // Seed (8 bytes), number of the first part (2), its length (4), then its layout version.
            snapshot[14]++;
            Assert.Throws<DataFormatException>(() => Simulation.FromSnapshot(snapshot, TestRules.Default()));
        }

        [Fact]
        public void An_empty_slot_loads_nothing() =>
            Assert.Null(new SaveSlot(new MemoryStorage(), Slot).Load(TestRules.Default()));

        [Fact]
        public void Damaged_saves_fall_back_through_three_backups()
        {
            var storage = new MemoryStorage();
            var slot = new SaveSlot(storage, Slot);
            GameSession session = SessionAfter(0);
            slot.SaveCheckpoint(session);
            for (int i = 0; i < 4; i++)
            {
                Step(session);
                slot.SaveCheckpoint(session);
            }

            string[] newestFirst = { Current, "run.backup1.hsav", "run.backup2.hsav", "run.backup3.hsav" };
            Assert.Equal(newestFirst.Length, storage.Files.Count);
            for (int damaged = 0; damaged < newestFirst.Length; damaged++)
            {
                LoadedRun loaded = slot.Load(TestRules.Default())!;
                Assert.Equal(4 - damaged, loaded.Session.Observe().Desk.PassengersCalled);
                Assert.Equal(damaged, loaded.Backup);
                Assert.Equal(damaged > 0, loaded.Problem != null);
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
                GameSession session = SessionAfter(0);
                int done = -1;
                try
                {
                    slot.SaveCheckpoint(session);
                    done = 0;
                    for (int i = 1; i <= 4; i++)
                    {
                        Step(session);
                        slot.Save(session);
                        done = i;
                        slot.SaveCheckpoint(session);
                    }
                }
                catch (KilledException)
                {
                }

                GameSession? resumed = slot.Load(TestRules.Default())?.Session;
                Assert.Equal(done, resumed?.Observe().Desk.PassengersCalled ?? -1);
            }
        }

        [Fact]
        public void View_data_comes_back_only_with_its_own_state()
        {
            var storage = new MemoryStorage();
            var slot = new SaveSlot(storage, Slot);
            GameSession session = SessionAfter(1);
            slot.Save(session);
            Assert.Null(slot.Load(TestRules.Default())!.ViewData);

            byte[] papers = { 4, 5, 6 };
            slot.SaveViewData(session, papers);
            Assert.Equal(papers, slot.Load(TestRules.Default())!.ViewData);

            // The run moved on and the game was killed before the view was stored.
            session.Execute(new CallNextPassenger());
            slot.Save(session);
            Assert.Null(slot.Load(TestRules.Default())!.ViewData);
        }

        [Fact]
        public void Damaged_view_data_is_dropped_and_never_stops_a_load()
        {
            var storage = new MemoryStorage();
            var slot = new SaveSlot(storage, Slot);
            GameSession session = SessionAfter(1);
            slot.Save(session);
            slot.SaveViewData(session, new byte[] { 4, 5, 6 });
            byte[] whole = storage.Files["run.view"];
            for (int i = 0; i < whole.Length; i++)
            {
                var changed = (byte[])whole.Clone();
                changed[i] ^= 1;
                storage.Files["run.view"] = changed;
                Assert.Null(slot.Load(TestRules.Default())!.ViewData);
                storage.Files["run.view"] = whole[..i];
                Assert.Null(slot.Load(TestRules.Default())!.ViewData);
            }

            Assert.Throws<ArgumentException>(() => slot.SaveViewData(session, new byte[SaveSlot.MaxViewDataSize + 1]));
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
                Step(session);
                slot.Save(session);
                Assert.Equal(session.StateHash(), slot.Load(TestRules.Default())!.Session.StateHash());
                Assert.Equal(new[] { Current }, Array.ConvertAll(Directory.GetFiles(folder), f => Path.GetFileName(f)!));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        private static byte[] FromNewerGame(byte[] file)
        {
            // Magic (4 bytes), version (2), checksum (8), then the rest.
            const int versionAt = 4;
            const int checksumAt = 6;
            const int restAt = 14;
            var changed = (byte[])file.Clone();
            changed[versionAt] = SaveCodec.FormatVersion + 1;
            byte[] covered = changed[versionAt..checksumAt].Concat(changed[restAt..]).ToArray();
            BitConverter.GetBytes(Hash64.Of(covered)).CopyTo(changed, checksumAt);
            return changed;
        }

        private static GameSession SessionAfter(int commands)
        {
            GameSession session = GameSession.Start(9, TestRules.Default());
            session.Execute(new OpenPlatform());
            for (int i = 0; i < commands; i++)
            {
                Step(session);
            }

            return session;
        }

        /// <summary>Calls and stamps one passenger, which is refused once nobody is left.</summary>
        private static void Step(GameSession session)
        {
            session.Execute(new CallNextPassenger());
            session.Execute(new Stamp(Verdict.Pass));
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
