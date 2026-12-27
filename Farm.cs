using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

sealed class GrowTable
{
    public string Title { get; set; } = "";
    public bool[] Enabled { get; set; } = [true, true, true];
    public DateTime? End { get; set; }

    public int Left(DateTime now) => End is DateTime end
        ? Math.Max(0, (int)Math.Ceiling((end - now).TotalSeconds)) : -1;
}

sealed class Farm
{
    public bool English { get; set; }
    public int Minutes { get; set; } = 60;
    public int[] Rates { get; set; } = [12, 14, 24];
    public List<GrowTable> Tables { get; set; } = [new()];
    public bool Floating { get; set; } = true;
    public int? X { get; set; }
    public int? Y { get; set; }
    public bool ControlModifier { get; set; }
    public int Key { get; set; } = (int)Keys.G;
    public bool AutoUpdate { get; set; }

    public IEnumerable<GrowTable> Ordered() => Tables.OrderBy(t => t.End ?? DateTime.MaxValue);
    public int Bonus(GrowTable table) => Rates.Where((rate, i) => table.Enabled[i]).Sum();
    public int Duration(GrowTable table) => (int)Math.Ceiling(Minutes * 6000d / (100 + Bonus(table)));

    public void ToggleModule(GrowTable table, int index, DateTime now)
    {
        int previousDuration = Duration(table);
        table.Enabled[index] = !table.Enabled[index];
        RescaleRemaining(table, previousDuration, now);
    }

    public void SetGrowth(int minutes, int[] rates, DateTime now)
    {
        var previousDurations = Tables.Select(Duration).ToArray();
        Minutes = minutes;
        Rates = rates;
        for (int i = 0; i < Tables.Count; i++)
            RescaleRemaining(Tables[i], previousDurations[i], now);
    }

    private void RescaleRemaining(GrowTable table, int previousDuration, DateTime now)
    {
        if (table.End is not DateTime end || end <= now) return;
        int duration = Duration(table);
        if (duration == previousDuration) return;

        // Preserve the fraction of growth left, including sub-second precision.
        table.End = now.AddSeconds((end - now).TotalSeconds * duration / previousDuration);
    }

    public static Farm Load(string json)
    {
        using var document = JsonDocument.Parse(json);
        var farm = document.RootElement.Deserialize<Farm>();
        if (!document.RootElement.TryGetProperty("Tables", out _))
            farm.Tables = [document.RootElement.Deserialize<GrowTable>()];

        if (farm.Rates?.Length != 3 || farm.Tables is not { Count: >= 1 and <= 12 } ||
            farm.Tables.Any(t => t?.Enabled?.Length != 3 || t.Title == null))
            throw new JsonException("Invalid greenhouse settings.");
        return farm;
    }
}
