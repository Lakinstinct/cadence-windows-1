using System;
using System.IO;
using System.Media;

namespace Cadence.App;

/// <summary>
/// Sound cues — plays .wav files for key moments.
/// Matches macOS CadenceApp.SoundCues (.caf sounds converted to .wav).
/// </summary>
public static class SoundCues
{
    private static readonly string SoundsDir =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", "sounds");

    public static void Play(string name)
    {
        try
        {
            var path = Path.Combine(SoundsDir, $"{name}.wav");
            if (!File.Exists(path))
                return;

            using var player = new SoundPlayer(path);
            player.Play();
        }
        catch { /* best effort — sound is optional */ }
    }

    public static void DayStart() => Play("day.start");
    public static void PlanSet() => Play("plan.committed");
    public static void DaySeal() => Play("ring.closed");
    public static void StreakMilestone() => Play("streak.milestone");
    public static void AgentLogged() => Play("agent.logged");
    public static void CaptureSaved() => Play("capture.saved");
}
