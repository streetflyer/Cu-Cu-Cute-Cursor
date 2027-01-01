using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;

namespace MeowCursor
{
    /// <summary>Only in test builds (-p:Checks=true). check-tests: tests/Tests.cs with this version's drawing. check-window DIR: pictures of the settings window; needs no screen. check-desktop DIR: the real thing on a real Mac desktop.</summary>
    static class Checks
    {
        static int failed; static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) failed++; }
        public static int Run(string[] a)
        {
            var rest = new string[a.Length - 1]; Array.Copy(a, 1, rest, 0, rest.Length);
            if (a[0] == "check-tests") return (int)typeof(Tests).GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { rest });
            Directory.CreateDirectory(rest[0]); if (a[0] == "check-pointer") return Pointer.Try(rest[0]); if (a[0] == "check-desktop") return DesktopChecks.Run(rest[0]); if (a[0] == "check-window") Window(rest[0]); Console.WriteLine(failed + " failed"); return failed == 0 ? 0 : 1;
        }

        static void Window(string dir)
        {
            AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
            var s = new Settings { Thai = false, Shading = false };       // a computer without a graphics card needs half a minute for one shaded picture
            var cast = Body.LoadCast(); int changes = 0; var asked = new List<string>(); var w = new MainWindow(s, cast, delegate { changes++; }, asked.Add) { Still = true }; w.Show(); double clock = 0;
            Action<string, int> shot = delegate(string name, int ticks) { var took = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < ticks; i++) w.Tick(TimeSpan.FromSeconds(clock += .1)); Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); w.CaptureRenderedFrame().Save(Path.Combine(dir, name + ".png")); Console.WriteLine(name + " " + took.ElapsedMilliseconds + " ms"); };
            shot("buddies", 6); s.Character = "rera"; w.Sync(); w.Open("TabLook"); shot("customise-rera", 12); w.Open("TabHow"); shot("behaviour", 6); s.FadeOnText = true; w.Sync(); w.Open("TabText"); shot("options", 6); w.Open("TabPose"); shot("poses", 6);
            s.Character = "ciko"; s.SetLook("ciko", Look.Parse("costume=scarf;hair=mohawk;eye=star;eye%130;fur#88CCEE")); w.Sync(); w.Open("TabLook"); shot("customise-ciko", 12); s.Character = "ditto"; s.Thai = true; w.Sync(); w.Open("TabCat"); shot("thai-ditto", 6);
            foreach (var t in new[] { "Cat", "Look", "How", "Text", "Pose" }) { w.Open("Tab" + t); int open = 0; foreach (var p in new[] { "Cat", "Look", "How", "Text", "Pose" }) if (w.FindControl<StackPanel>("Page" + p).IsVisible) open++; Check(open == 1 && w.FindControl<StackPanel>("Page" + t).IsVisible, "only the open tab shows, " + t); }
            Check(changes == 0, "showing settings changes nothing"); int before = s.Size; w.FindControl<Slider>("Size").Value = 120; Check(changes == 1 && s.Size == 120, "the size slider works, " + before + " to " + s.Size); w.FindControl<CheckBox>("Sound").IsChecked = false; Check(!s.Sound, "the sound switch works");
            w.FindControl<CheckBox>("Cycle").IsChecked = true; w.FindControl<Slider>("CycleTime").Value = 25; Check(s.Cycle && s.CycleMinutes == 25, "taking turns can be switched on and timed");
            w.FindControl<RadioButton>("PtrPencil").IsChecked = true; Check(s.Pointing == PointerStyle.Pencil, "the pencil can be chosen");
        }
    }
}
