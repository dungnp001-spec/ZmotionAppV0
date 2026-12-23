using System.Globalization;

namespace ZmotionAppV0.Helpers
{
    /// <summary>
    /// Đọc số người dùng gõ. Cả "1.5" và "1,5" đều là 1,5.
    /// Binding mặc định của WPF hiểu "1,5" là 15, rất nguy hiểm khi điều khiển trục.
    /// </summary>
    public static class NumberText
    {
        public static bool TryParse(string text, out double value)
        {
            value = 0;
            text = (text ?? "").Trim().Replace(',', '.');
            const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
            return double.TryParse(text, style, CultureInfo.InvariantCulture, out value)
                && !double.IsInfinity(value) && !double.IsNaN(value);
        }

        public static string Format(object value) =>
            value == null ? "" : System.Convert.ToDouble(value).ToString("0.#####", CultureInfo.InvariantCulture);
    }
}
