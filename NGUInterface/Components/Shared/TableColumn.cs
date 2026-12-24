namespace NGUInterface.Components.Shared
{
    /// <summary>
    /// A column of a <see cref="DataTable{TItem}"/>: its header, the text shown in each cell, and the value it sorts by
    /// (a number, or the text itself when <see cref="Number"/> is null). Numeric columns are right-aligned and sort with the
    /// largest first.
    /// </summary>
    public sealed class TableColumn<TItem>
    {
        public TableColumn(string header, Func<TItem, string?> text, Func<TItem, double?>? number = null, string? title = null)
        {
            Header = header;
            Text = text;
            Number = number;
            Title = title;
        }

        public string Header { get; }
        public Func<TItem, string?> Text { get; }
        public Func<TItem, double?>? Number { get; }
        /// <summary>Hover text for the header, explaining the column.</summary>
        public string? Title { get; }
        public bool IsNumeric => Number != null;
        /// <summary>Sort smallest first on the first click, e.g. for a rank; other numeric columns start with the largest.</summary>
        public bool SmallestFirst { get; init; }
        public bool StartsDescending => IsNumeric && !SmallestFirst;

        public static TableColumn<TItem> Num(string header, Func<TItem, double?> value, Func<double, string> format, string? title = null) =>
            new(header, item => value(item) is double v ? format(v) : "", value, title);
    }

    /// <summary>Number formats for table cells.</summary>
    public static class CellFormat
    {
        public static string Decimal(double v, int places = 2) => double.IsFinite(v) ? v.ToString("N" + places) : "";
        /// <summary>A fraction (0.0123) as a percentage (1.23%).</summary>
        public static string Percent(double fraction) => double.IsFinite(fraction) ? (fraction * 100).ToString("0.00") + "%" : "";
        /// <summary>Dollars, shortened: $3.40T, $911.7B, $12.3M.</summary>
        public static string Money(double v) => double.IsFinite(v) ? (Math.Abs(v) switch
        {
            >= 1e12 => $"${v / 1e12:0.00}T",
            >= 1e9 => $"${v / 1e9:0.0}B",
            >= 1e6 => $"${v / 1e6:0.0}M",
            _ => $"${v:N0}",
        }) : "";
        /// <summary>A count, shortened: 24.06B, 1.13B, 850.2M.</summary>
        public static string Count(double v) => double.IsFinite(v) ? (Math.Abs(v) switch
        {
            >= 1e9 => $"{v / 1e9:0.00}B",
            >= 1e6 => $"{v / 1e6:0.0}M",
            _ => v.ToString("N0"),
        }) : "";
        /// <summary>A UTC time from the database, shown in local time.</summary>
        public static string Time(DateTime? utc) => utc is DateTime t ? DateTime.SpecifyKind(t, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "";
    }
}
