using System;
using ValheimSauna;

var cases = new (string Name, float Feet, float Ceiling, int Expected)[]
{
    ("low feet and distant ceiling", -0.15f, 1.5f, 10),
    ("compact ceiling alone", -0.15f, 1.1f, 13),
    ("feet at the stone line alone", 0f, 1.5f, 15),
    ("feet in the löyly with no local ceiling hit", 0.1f, float.PositiveInfinity, 15),
    ("ideal section", 0.1f, 1.1f, 18),
    ("100 cm boundary", 0.1f, 1f, 18),
    ("120 cm boundary", 0.1f, 1.2f, 18),
    ("ceiling too close", 0.1f, 0.99f, 15),
    ("ceiling too far", 0.1f, 1.21f, 15)
};

foreach (var trial in cases)
{
    int actual = SaunaRules.RestedMinutes(SaunaKind.Wood, trial.Feet, trial.Ceiling);
    if (actual != trial.Expected)
        throw new InvalidOperationException($"{trial.Name}: expected {trial.Expected}, got {actual}");
}

Console.WriteLine($"Passed {cases.Length} sauna quality cases.");

var tierCases = new (SaunaKind Kind, int Basic, int Best, int Window)[]
{
    (SaunaKind.Rough, 9, 12, 30),
    (SaunaKind.Wood, 10, 18, 45),
    (SaunaKind.Smoke, 11, 22, 45),
    (SaunaKind.Mist, 12, 20, 90)
};
foreach (var trial in tierCases)
{
    if (SaunaRules.RestedMinutes(trial.Kind, -0.15f, 1.5f) != trial.Basic ||
        SaunaRules.RestedMinutes(trial.Kind, 0.1f, 1.1f) != trial.Best ||
        SaunaRules.WindowSeconds(trial.Kind) != trial.Window)
        throw new InvalidOperationException($"Unexpected session balance for {trial.Kind}.");
}
Console.WriteLine($"Passed {tierCases.Length} tier balance cases.");

const long second = TimeSpan.TicksPerSecond;
const long started = 100 * second;
const long hotUntil = 320 * second;
const long airingUntil = 155 * second;
var phases = new (string Name, SaunaKind Kind, bool Burning, bool Fuel, long Now, long Started,
    long HotUntil, long AiredAt, StovePhase Expected)[]
{
    ("wood stove cold", SaunaKind.Wood, false, false, started, 0, 0, 0, StovePhase.Cold),
    ("wood stove warming", SaunaKind.Wood, true, true, started + 14 * second, started, 0, 0, StovePhase.Heating),
    ("wood stove ready", SaunaKind.Wood, true, true, started + 15 * second, started, 0, 0, StovePhase.Ready),
    ("mist stove ready", SaunaKind.Mist, true, true, started + 12 * second, started, 0, 0, StovePhase.Ready),
    ("smoke still firing", SaunaKind.Smoke, true, true, started + 30 * second, started, hotUntil, 0, StovePhase.Heating),
    ("smoke with blocked hearth", SaunaKind.Smoke, false, true, started + 35 * second, started, hotUntil, 0, StovePhase.Heating),
    ("smoke with too little fuel burned", SaunaKind.Smoke, false, false, started + 10 * second, started, 0, 0, StovePhase.Cold),
    ("smoke waiting to air", SaunaKind.Smoke, false, false, started + 42 * second, started, hotUntil, 0, StovePhase.NeedsAir),
    ("smoke airing", SaunaKind.Smoke, false, false, airingUntil - second, 0, hotUntil, airingUntil, StovePhase.Airing),
    ("smoke aired", SaunaKind.Smoke, false, false, airingUntil, 0, hotUntil, airingUntil, StovePhase.Ready),
    ("smoke heat expired", SaunaKind.Smoke, false, false, hotUntil, 0, hotUntil, airingUntil, StovePhase.Cold)
};
foreach (var trial in phases)
{
    StovePhase actual = SaunaRules.Phase(trial.Kind, trial.Burning, trial.Fuel, trial.Now,
        trial.Started, trial.HotUntil, trial.AiredAt);
    if (actual != trial.Expected)
        throw new InvalidOperationException($"{trial.Name}: expected {trial.Expected}, got {actual}");
}
Console.WriteLine($"Passed {phases.Length} stove phase cases.");
