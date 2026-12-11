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
    int actual = SaunaRules.RestedMinutes(trial.Feet, trial.Ceiling);
    if (actual != trial.Expected)
        throw new InvalidOperationException($"{trial.Name}: expected {trial.Expected}, got {actual}");
}

Console.WriteLine($"Passed {cases.Length} sauna quality cases.");
