using PolarFocus;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

long now = 0;
var timer = new FocusTimer(() => now, 1);
Check(timer.State == TimerState.Ready && timer.RemainingMilliseconds == 60_000, "Initial time");
timer.Resume();
now += 15_375;
timer.Pause();
now += 100_000;
Check(timer.State == TimerState.Paused && timer.RemainingMilliseconds == 44_625, "Pause freezes time");
timer.Resume();
now += 44_624;
Check(!timer.TryComplete() && timer.RemainingMilliseconds == 1, "No early completion");
now += 1;
timer.Pause();
Check(timer.TryComplete() && !timer.TryComplete(), "Completion fires once after a pause at the deadline");
Check(timer.State == TimerState.Completed && timer.RemainingMilliseconds == 0, "Completion state");
timer.Reset(180);
Check(timer.State == TimerState.Ready && timer.RemainingMilliseconds == 10_800_000, "Reset and max duration");
timer.Resume();
now += 12_000_000;
Check(timer.TryComplete(), "A late tick still completes the timer");
Check(!FocusTimer.IsValidDuration(0) && !FocusTimer.IsValidDuration(181), "Duration bounds");
Check(FocusTimer.ParseDuration("1") == 1 && FocusTimer.ParseDuration("180") == 180
    && FocusTimer.ParseDuration("0") is null && FocusTimer.ParseDuration("1.5") is null, "Duration input validation");

var folder = Directory.CreateTempSubdirectory("PolarFocus-checks-");
try
{
    var file = Path.Combine(folder.FullName, "settings.json");
    var store = new SettingsStore(file);
    Check(store.Load() == new Settings(), "Missing settings use defaults");
    File.WriteAllText(file, "{\"Minutes\":32,\"Pin\":false,\"Sound\":false}");
    Check(store.Load() == new Settings(32, false, false), "1.0 retains saved options and uses new defaults");
    var changed = new Settings(32, false, false, false, 8, 10, 20, 40, 90);
    Check(store.Save(changed) && store.Load() == changed, "Expanded settings round trip");
    Check(!Settings.AreValidPresets([10, 25, 10, 60]), "Duplicate presets rejected");
    Check(store.Save(changed with { Preset4 = 40, BreakMinutes = 0 }), "Load fixture written");
    Check(store.Load() == new Settings(32, false, false, false), "Bad presets and break reset without losing other preferences");
    File.WriteAllText(file, "{\"Minutes\": 0, \"Pin\": false}");
    Check(store.Load() == new Settings(25, false, true), "Invalid duration preserves other preferences");
    File.WriteAllText(file, "{");
    Check(store.Load() == new Settings(), "Unreadable JSON uses defaults");
    Check(store.Save(new(45)) && store.Load() == new Settings(45), "Settings recover after bad JSON");
}
finally { folder.Delete(recursive: true); }

Console.WriteLine("ASTAHOV FOCUS timer and settings checks passed.");
