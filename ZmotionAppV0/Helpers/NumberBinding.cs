using System;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace ZmotionAppV0.Helpers
{
    /// <summary>Binding cho ô nhập số: {h:NumberBinding SelectedAxis.Unit} hoặc {h:NumberBinding SelectedAxis.Home.Mode, IsInteger=True}</summary>
    public class NumberBinding : Binding
    {
        readonly NumberRule _rule = new NumberRule();

        public NumberBinding() { Init(); }
        public NumberBinding(string path) : base(path) { Init(); }

        public bool IsInteger { get { return _rule.IsInteger; } set { _rule.IsInteger = value; } }

        void Init()
        {
            Mode = BindingMode.TwoWay;
            UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
            Converter = new NumberConverter();
            NotifyOnValidationError = true;
            ValidationRules.Add(_rule);
        }

        class NumberRule : ValidationRule
        {
            public bool IsInteger { get; set; }

            public override ValidationResult Validate(object value, CultureInfo cultureInfo)
            {
                double v;
                if (!NumberText.TryParse(value as string, out v)) return new ValidationResult(false, "Giá trị không phải là số.");
                if (IsInteger && (v != Math.Floor(v) || Math.Abs(v) > int.MaxValue)) return new ValidationResult(false, "Giá trị phải là số nguyên.");
                return ValidationResult.ValidResult;
            }
        }

        class NumberConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => NumberText.Format(value);

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                double v;
                if (!NumberText.TryParse(value as string, out v)) return Binding.DoNothing;
                return System.Convert.ChangeType(v, targetType, CultureInfo.InvariantCulture);
            }
        }
    }
}
