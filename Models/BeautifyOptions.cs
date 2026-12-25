using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace WaveShot.Models;

public sealed record GradientPreset(string Id, string Name, Color[] Stops, double Angle = 135)
{
    public Brush CreateBrush()
    {
        if (Stops.Length == 0)
            return Brushes.Transparent;

        if (Stops.Length == 1)
        {
            var solid = new SolidColorBrush(Stops[0]);
            solid.Freeze();
            return solid;
        }

        double rad = Angle * System.Math.PI / 180.0;
        double dx = System.Math.Cos(rad) * 0.5;
        double dy = System.Math.Sin(rad) * 0.5;

        var collection = new GradientStopCollection();
        for (int i = 0; i < Stops.Length; i++)
        {
            double offset = (double)i / (Stops.Length - 1);
            collection.Add(new GradientStop(Stops[i], offset));
        }

        var brush = new LinearGradientBrush(collection, new Point(0.5 - dx, 0.5 - dy), new Point(0.5 + dx, 0.5 + dy));
        brush.Freeze();
        return brush;
    }

    public static IReadOnlyList<GradientPreset> Presets { get; } = new[]
    {
        new GradientPreset("aurora", "Aurora", new[] { Color.FromRgb(99, 102, 241), Color.FromRgb(168, 85, 247), Color.FromRgb(236, 72, 153) }, 135),
        new GradientPreset("ocean", "Okyanus", new[] { Color.FromRgb(29, 78, 216), Color.FromRgb(6, 182, 212) }, 135),
        new GradientPreset("sunset", "Gün Batımı", new[] { Color.FromRgb(249, 115, 22), Color.FromRgb(236, 72, 153) }, 135),
        new GradientPreset("midnight", "Gece", new[] { Color.FromRgb(15, 23, 42), Color.FromRgb(30, 41, 59), Color.FromRgb(51, 65, 85) }, 135),
        new GradientPreset("emerald", "Zümrüt", new[] { Color.FromRgb(5, 150, 105), Color.FromRgb(16, 185, 129), Color.FromRgb(45, 212, 191) }, 135),
        new GradientPreset("amber", "Kehribar", new[] { Color.FromRgb(245, 158, 11), Color.FromRgb(239, 68, 68) }, 135),
        new GradientPreset("graphite", "Grafit", new[] { Color.FromRgb(24, 24, 27), Color.FromRgb(63, 63, 70) }, 135),
        new GradientPreset("paper", "Açık", new[] { Color.FromRgb(226, 232, 240), Color.FromRgb(248, 250, 252) }, 135),
    };
}

public sealed class BeautifyOptions
{
    public bool Enabled { get; set; } = false;
    public GradientPreset Preset { get; set; } = GradientPreset.Presets[0];
    public double Padding { get; set; } = 48;
    public double CornerRadius { get; set; } = 14;
    public bool DropShadow { get; set; } = true;
}
