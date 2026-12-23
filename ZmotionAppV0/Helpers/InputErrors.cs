using System;
using System.Windows;
using System.Windows.Controls;

namespace ZmotionAppV0.Helpers
{
    /// <summary>
    /// Báo cho ViewModel biết có ô nhập đang sai để khóa nút chạy.
    /// Nếu không, ô hiện giá trị sai (viền đỏ) nhưng lệnh vẫn chạy với giá trị cũ.
    /// Dùng: h:InputErrors.Track="True" h:InputErrors.HasErrors="{Binding HasInputError, Mode=OneWayToSource}"
    /// </summary>
    public static class InputErrors
    {
        public static readonly DependencyProperty HasErrorsProperty = DependencyProperty.RegisterAttached(
            "HasErrors", typeof(bool), typeof(InputErrors), new PropertyMetadata(false));
        public static void SetHasErrors(DependencyObject d, bool v) => d.SetValue(HasErrorsProperty, v);
        public static bool GetHasErrors(DependencyObject d) => (bool)d.GetValue(HasErrorsProperty);

        public static readonly DependencyProperty TrackProperty = DependencyProperty.RegisterAttached(
            "Track", typeof(bool), typeof(InputErrors), new PropertyMetadata(false, OnTrackChanged));
        public static void SetTrack(DependencyObject d, bool v) => d.SetValue(TrackProperty, v);
        public static bool GetTrack(DependencyObject d) => (bool)d.GetValue(TrackProperty);

        static void OnTrackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (!(bool)e.NewValue) return;
            int count = 0;
            EventHandler<ValidationErrorEventArgs> handler = (s, a) =>
            {
                count += a.Action == ValidationErrorEventAction.Added ? 1 : -1;
                d.SetCurrentValue(HasErrorsProperty, count > 0);
            };
            Validation.AddErrorHandler(d, handler);
        }
    }
}
