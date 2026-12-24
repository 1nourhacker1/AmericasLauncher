// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using AmericasLauncher.Models;
using AmericasLauncher.Services;

using static StorageFixture;

internal static partial class StorageChecks
{
    internal static async Task DarnerMove()
    {
        using var f = new StorageFixture();
        var source = f.Config.DarnerFolder = f.Config.GameFolder;
        var game = Put(Path.Combine(source, "game.exe"));
        var exe = f.Config.LauncherInstalledDarnerExe = f.Paths.Executable(RunnerIds.Darner);
        var target = Directory.CreateDirectory(f.At("selected")).FullName;
        var existing = Put(Path.Combine(target, "darner.exe"));

        await Refused(MoveBlockReason.Changed, () => f.MoveAsync(RunnerIds.Darner, target, source),
            "Darner rejects stale source");
        Check(f.Config.DarnerFolder == source && f.Config.LauncherInstalledDarnerExe == exe && !File.Exists(exe),
            "stale Darner move keeps configuration");
        await f.MoveAsync(RunnerIds.Darner, source, target);
        Check(f.Config.DarnerFolder == target && f.Config.LauncherInstalledDarnerExe == ""
            && File.ReadAllText(existing) == "fixture" && File.Exists(game), "missing EXE selects folder without claiming its existing file");

        f.Config.LauncherInstalledDarnerExe = existing;
        await f.MoveAsync(RunnerIds.Darner, target, source);
        Check(f.Config.DarnerFolder == source && f.Config.LauncherInstalledDarnerExe == exe
            && File.Exists(exe) && !File.Exists(existing) && File.Exists(game), "Darner moves only the recorded EXE");
    }

    internal static async Task ExecutableMove()
    {
        using var f = new StorageFixture();
        var gameFile = Put(f.At("game", "game.exe"));
        f.Config.ReVIctoryFolder = f.Config.GameFolder;
        var victory = Put(f.Paths.Executable(RunnerIds.ReVictory));
        f.Config.LauncherInstalledReVIctoryExe = victory;
        var destination = Directory.CreateDirectory(f.At("new-game")).FullName;
        var conflict = Put(Path.Combine(destination, "victory.exe"));
        await Refused(MoveBlockReason.DestinationOccupied, () => f.MoveAsync(RunnerIds.ReVictory, f.Config.GameFolder, destination),
            "collision refuses EXE move");
        Check(File.Exists(victory) && f.Config.ReVIctoryFolder == f.Config.GameFolder, "collision preserves EXE location");
        File.Delete(conflict);
        await f.MoveAsync(RunnerIds.ReVictory, f.Config.GameFolder, destination);
        Check(File.Exists(gameFile) && File.Exists(conflict) && !File.Exists(victory)
            && f.Config.LauncherInstalledReVIctoryExe == conflict, "move recorded executable only");
        f.Storage.UsePlayerFolder(RunnerIds.ReVictory, destination);
        var adopted = Directory.CreateDirectory(f.At("adopted")).FullName;
        await f.MoveAsync(RunnerIds.ReVictory, destination, adopted);
        Check(f.Config.LauncherInstalledReVIctoryExe == "" && !f.Storage.PlanRemoval(new(RunnerIds.ReVictory, StorageTarget.Executable)).Allowed,
            "moving adopted executable preserves protection");
    }

    internal static async Task FoxHoundMove()
    {
        using var f = new StorageFixture();
        var foxExe = Put(f.Paths.Executable(RunnerIds.FoxHound));
        var foxTarget = Directory.CreateDirectory(f.At("fox")).FullName;
        var source = f.Paths.FoxHoundRoot;
        var data = Put(Path.Combine(source, "settings", "config"));
        var other = Put(Path.Combine(foxTarget, "unrelated"));
        var conflict = Directory.CreateDirectory(Path.Combine(foxTarget, "settings"));
        await Refused(MoveBlockReason.Changed, () => f.MoveAsync(RunnerIds.FoxHound, foxTarget, source),
            "FoxHound rejects stale source");
        await Refused(MoveBlockReason.NestedDestination, () => f.MoveAsync(RunnerIds.FoxHound, source, Path.Combine(source, "nested")),
            "FoxHound rejects nested folder");
        await Refused(MoveBlockReason.DestinationOccupied, () => f.MoveAsync(RunnerIds.FoxHound, source, foxTarget),
            "FoxHound refuses to merge directories");
        Check(File.Exists(foxExe) && File.Exists(data) && !File.Exists(Path.Combine(foxTarget, "Foxhound.exe"))
            && f.Paths.FoxHoundRoot == source, "FoxHound detects collisions before moving any entry");
        conflict.Delete();
        await f.MoveAsync(RunnerIds.FoxHound, source, foxTarget);
        Check(File.Exists(other) && File.Exists(Path.Combine(foxTarget, "settings", "config"))
            && !Directory.EnumerateFileSystemEntries(source).Any(), "FoxHound moves contents alongside unrelated files");
        Check(f.Paths.FoxHoundRoot == foxTarget && !File.Exists(foxExe) && File.Exists(f.Paths.Executable(RunnerIds.FoxHound)),
            "FoxHound uses the executable in the selected folder");
    }

    internal static async Task MissingMiniXs()
    {
        using var f = new StorageFixture();
        var parent = f.At("future");
        var target = Path.Combine(parent, "minixs");
        var result = await f.MoveAsync(RunnerIds.MiniXs, MiniXsService.Dir, parent);
        Check(result.Destination == target && MiniXsService.Dir == target && f.Config.MiniXsFolder == parent
            && !Directory.Exists(target), "absent MiniXS changes only the selected parent");
    }

    internal static async Task MiniXsMove()
    {
        using var f = new StorageFixture();
        Put(MiniXsService.Exe);
        var mini = MiniXsService.Dir;
        Put(f.At("occupied", "minixs", "file"));
        await Refused(MoveBlockReason.DestinationOccupied, () => f.MoveAsync(RunnerIds.MiniXs, mini, f.At("occupied")),
            "MiniXS requires empty target");
        await Refused(MoveBlockReason.NestedDestination, () => f.MoveAsync(RunnerIds.MiniXs, mini, mini),
            "MiniXS refuses a nested target");
        await Refused(MoveBlockReason.Changed, () => f.MoveAsync(RunnerIds.MiniXs, f.At("stale"), f.At("new-mini")),
            "MiniXS rejects stale source");
        f.Storage.UsePlayerFolder(RunnerIds.MiniXs, mini);
        await Refused(MoveBlockReason.LinkedSource, () => f.MoveAsync(RunnerIds.MiniXs, mini, f.At("new-mini")),
            "MiniXS refuses a linked copy");
        f.Storage.UsePlayerFolder(RunnerIds.MiniXs, "");
        Check(MiniXsService.Dir == mini && File.Exists(MiniXsService.Exe) && f.Config.MiniXsFolder == f.At("mini"),
            "MiniXS refusal leaves files and base folder unchanged");
        Directory.CreateDirectory(f.At("new-mini", "minixs"));
        await f.MoveAsync(RunnerIds.MiniXs, mini, f.At("new-mini"));
        Check(!Directory.Exists(mini) && File.Exists(MiniXsService.Exe) && f.Config.MiniXsFolder == f.At("new-mini"), "MiniXS moves directory");
    }

    internal static async Task VodkaGuards()
    {
        using var f = new StorageFixture();
        var root = RunnerService.VodkaReleaseDir;
        var exe = Put(Path.Combine(root, "vodka.exe"));
        var picked = Directory.CreateDirectory(f.At("picked")).FullName;
        var occupied = Put(f.At("occupied", "other"));
        var progress = new Progress<(long Done, long Total)>();
        var published = false;
        Task Move(string source, string destination) =>
            f.MoveAsync(RunnerIds.Vodka, source, destination, progress, _ => published = true);

        var stale = Directory.CreateDirectory(f.At("stale")).FullName;
        Put(Path.Combine(stale, "old.exe"));
        await Refused(MoveBlockReason.Changed, () => Move(stale, picked), "Vodka rejects stale source");
        await Refused(MoveBlockReason.DestinationOccupied, () => Move(root, f.At("occupied")),
            "Vodka requires an empty destination");
        await Refused(MoveBlockReason.NestedDestination, () => Move(root, Path.Combine(root, "nested")),
            "Vodka rejects a nested destination");
        foreach (var location in new[] { root, picked })
        {
            var journal = Put(location + ".install.json");
            await Refused(MoveBlockReason.PendingUpdate, () => Move(root, picked),
                "pending Vodka update prevents a move");
            Check(File.Exists(journal), "move leaves pending update journal untouched");
            File.Delete(journal);
        }
        using (f.Shared.Lock())
            await Refused(IsSharingViolation, () => Move(root, picked), "Vodka requires the save lease");
        await Refused(IsSharedTarget, () => Move(root, f.At("shared")), "Vodka refuses the shared storage root");
        Check(!published && RunnerService.VodkaReleaseDir == root && f.Config.VodkaInstallDir == root
            && File.Exists(occupied) && File.Exists(exe) && !Directory.EnumerateFileSystemEntries(picked).Any(),
            "Vodka refusal leaves both locations and configuration unchanged");
    }

    internal static async Task VodkaMove()
    {
        using var f = new StorageFixture();
        var vodkaData = Put(f.At("vodka-data", "data", "save"));
        var root = RunnerService.VodkaReleaseDir;
        Put(Path.Combine(root, "first.dll"));
        Put(Path.Combine(root, "second.dll"));
        var files = Directory.GetFiles(root);
        var picked = f.At("new-vodka");
        f.Options.Set(f.Vodka.Id, new RunnerLaunchOptions
        {
            ExtraArgs = "--test",
            Env = new()
            {
                ["LARP_DLL"] = files[0], ["LARP_DATA_DIR"] = f.At("vodka-data", "data"),
                ["ROOT"] = root.ToUpperInvariant(), ["SIBLING"] = root + "-backup"
            }
        });
        var publications = new List<bool>();
        void Publish(bool changed)
        {
            publications.Add(changed);
            try { using var unexpected = f.Shared.Lock(); }
            catch (IOException ex) when (IsSharingViolation(ex)) { Check(true, "Vodka holds the lease through publication"); return; }
            throw new Exception("Vodka released the lease before publication");
        }
        // A file reports bytes only after File.Move succeeds. Lock each file in turn so
        // the first entry can move in at least one attempt regardless of enumeration order.
        var movedFile = new TaskCompletionSource();
        var rollbackProgress = new Progress<(long Done, long Total)>(p =>
        {
            if (p.Done > 0) movedFile.TrySetResult();
        });
        foreach (var locked in files)
        {
            using (File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None))
                await Refused(IsSharingViolation, () => f.MoveAsync(RunnerIds.Vodka, root, picked, rollbackProgress, Publish),
                    "Vodka fails on locked " + Path.GetFileName(locked));
            Check(publications.Count == 0 && files.All(File.Exists) && RunnerService.VodkaReleaseDir == root
                && f.Config.VodkaInstallDir == root && !Directory.EnumerateFileSystemEntries(picked).Any(),
                "Vodka restores both files and keeps the original location");
        }
        await movedFile.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var settings = Put(Path.Combine(root, "settings", "config"));
        var size = FolderTransfer.Measure(root);
        var finished = new TaskCompletionSource();
        var reports = new Progress<(long Done, long Total)>(p =>
        {
            if (p.Done == size && p.Total == size) finished.TrySetResult();
        });
        var result = await f.MoveAsync(RunnerIds.Vodka, root, picked, reports, Publish);
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Check(!File.Exists(settings) && File.Exists(Path.Combine(picked, "settings", "config")),
            "Vodka moves directories and reports total bytes");
        var updated = f.Options.Get(f.Vodka.Id)!;
        Check(updated.ExtraArgs == "--test" && updated.Env["ROOT"] == picked && updated.Env["SIBLING"] == root + "-backup",
            "Vodka repoints exact roots and preserves sibling prefixes and arguments");
        Check(result.Destination == picked && result.Warnings.Count == 0, "Vodka reports its completed destination");
        Check(files.All(file => File.Exists(Path.Combine(picked, Path.GetFileName(file)))) && f.Config.VodkaInstallDir == picked
            && File.Exists(vodkaData), "Vodka moves release leaving redirected data alone");
        Check(publications.SequenceEqual([true]) && f.Options.Get(f.Vodka.Id)!.Env["LARP_DLL"] == Path.Combine(picked, Path.GetFileName(files[0]))
            && f.Options.Get(f.Vodka.Id)!.Env["LARP_DATA_DIR"] == f.At("vodka-data", "data"), "Vodka repoints only release paths");
    }

    internal static void OriginalCnfRename()
    {
        using (var protectedTarget = new StorageFixture(sharedFolder: "CNF-Larp"))
        {
            var imported = Directory.CreateDirectory(protectedTarget.At("import")).FullName;
            var rename = protectedTarget.Storage.PlanOriginalCnfRename(imported)!;
            Refused(IsSharedTarget, () => protectedTarget.Storage.RenameOriginalCnf(rename),
                "CNF import checks its destination");
        }

        using var f = new StorageFixture();
        var source = f.At("import");
        var file = Put(Path.Combine(source, "series-x.cmd"));
        var target = f.At("CNF-Larp");
        var selected = f.Paths.CnfFolder(CnfRunner.Original);
        var sharedSource = Directory.CreateDirectory(f.At("shared", "import")).FullName;
        var plan = f.Storage.PlanOriginalCnfRename(source)!;
        Check(plan.Destination == target && File.Exists(file) && !Directory.Exists(target), "CNF rename planning only derives the sibling");
        Refused(MoveBlockReason.SharedSaves, () => f.Storage.RenameOriginalCnf(f.Storage.PlanOriginalCnfRename(sharedSource)!),
            "CNF import checks its source");
        using (f.Shared.Lock())
            Refused(IsSharingViolation, () => f.Storage.RenameOriginalCnf(plan),
                "CNF import rename requires the save lease");
        var conflict = Put(Path.Combine(target, "series-x.cmd"));
        File.WriteAllText(conflict, "other installation");
        Refused(MoveBlockReason.DestinationOccupied, () => f.Storage.RenameOriginalCnf(plan),
            "CNF import destination became occupied");
        Check(File.ReadAllText(file) == "fixture" && File.ReadAllText(conflict) == "other installation",
            "blocked CNF rename preserves both launch scripts");
        File.Delete(conflict);
        Directory.Delete(target);
        var result = f.Storage.RenameOriginalCnf(plan);
        Check(result.Destination == target && File.Exists(Path.Combine(target, "series-x.cmd"))
            && f.Paths.CnfFolder(CnfRunner.Original) == selected && f.Config.PlayerRunnerFolders.Count == 0,
            "original CNF rename precedes adoption without changing the selection");
    }

    internal static async Task CnfGuards()
    {
        using var f = new StorageFixture();
        var source = f.Paths.CnfFolder(CnfRunner.Amd);
        var exe = Put(Path.Combine(source, "bin", "larp.exe"));
        var picked = Directory.CreateDirectory(f.At("picked")).FullName;
        var target = Path.Combine(picked, Path.GetFileName(f.Paths.CnfDefault(CnfRunner.Amd)));
        var progress = new Progress<(long Done, long Total)>();
        Task Move(string from, string to) => f.MoveAsync(RunnerIds.CnfAmd, from, to, progress);

        var stale = Directory.CreateDirectory(f.At("stale")).FullName;
        Put(Path.Combine(stale, "old.exe"));
        await Refused(MoveBlockReason.Changed, () => Move(stale, picked), "CNF rejects stale source");
        await Refused(MoveBlockReason.DestinationOccupied, () => Move(source, f.At("home")),
            "CNF refuses its existing folder");
        var nestedSource = Directory.CreateDirectory(Path.Combine(source, "nested")).FullName;
        f.Config.CnfAmdFolder = nestedSource;
        await Refused(MoveBlockReason.DestinationOccupied, () => Move(nestedSource, f.At("home")),
            "CNF rejects an ancestor destination");
        f.Config.CnfAmdFolder = "";
        using (f.Shared.Lock())
            await Refused(IsSharingViolation, () => Move(source, picked), "CNF requires the save lease");
        Directory.CreateDirectory(f.At("shared"));
        await Refused(IsSharedTarget, () => Move(source, f.At("shared")),
            "CNF protects shared storage at the destination");
        Directory.CreateDirectory(target);
        await Refused(MoveBlockReason.DestinationOccupied, () => Move(source, picked),
            "CNF refuses even an empty destination");
        Check(File.Exists(exe) && f.Config.CnfAmdFolder == "" && !Directory.EnumerateFileSystemEntries(target).Any(),
            "refused AMD moves keep the active installation");

        var fixedRoot = f.Paths.CnfFolder(CnfRunner.Gimzzy);
        var script = Put(Path.Combine(fixedRoot, "play.cmd"));
        await Refused(MoveBlockReason.Unsupported, () => f.MoveAsync(RunnerIds.CnfGimzzy, fixedRoot, f.At("other"), progress),
            "Gimzzy has a fixed location");
        Check(File.Exists(script), "Gimzzy stays at the fixed location");
    }

    internal static async Task CnfMove()
    {
        using var f = new StorageFixture();
        var cnf = f.Paths.CnfFolder(CnfRunner.Community);
        Put(Path.Combine(cnf, "bin", "larp.exe"));
        Put(Path.Combine(cnf, "series-x.cmd"));
        var progress = new Progress<(long Done, long Total)>();
        var moved = f.At("new-parent", "CNF-Larp-Community");
        Directory.CreateDirectory(f.At("new-parent"));
        await Refused(MoveBlockReason.NestedDestination, () => f.MoveAsync(RunnerIds.CnfCommunity, cnf, Path.Combine(cnf, "nested"), progress),
            "nested move refused");
        Check(f.Config.CnfCommunityFolder == "", "failed CNF move does not change configuration");
        var result = await f.MoveAsync(RunnerIds.CnfCommunity, cnf, f.At("new-parent"), progress);
        Check(result.Destination == moved && result.Warnings.Count == 0 && f.Config.CnfCommunityFolder == moved,
            "CNF publishes a complete move without a separate selection");
        Check(f.Paths.CnfFolder(CnfRunner.Community) == moved && !Directory.Exists(cnf)
            && File.Exists(Path.Combine(moved, "bin", "larp.exe")) && File.Exists(Path.Combine(moved, "series-x.cmd")),
            "CNF uses the moved installation and its launch files");
        f.Storage.UseCnfFolder(CnfRunner.Community, cnf);
        Check(f.Config.CnfCommunityFolder == "" && Directory.Exists(moved), "reset selection keeps the previous copy");
    }
}
