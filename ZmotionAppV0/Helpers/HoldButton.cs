using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ZmotionAppV0.Helpers
{
    /// <summary>
    /// Nút nhấn giữ (jog): nhấn thì chạy PressCommand, nhả thì chạy ReleaseCommand.
    /// Kéo chuột ra khỏi nút, mất focus chuột hoặc nút bị ẩn cũng tính là nhả.
    /// </summary>
    public static class HoldButton
    {
        public static readonly DependencyProperty PressCommandProperty = DependencyProperty.RegisterAttached(
            "PressCommand", typeof(ICommand), typeof(HoldButton), new PropertyMetadata(null, OnPressCommandChanged));
        public static void SetPressCommand(DependencyObject d, ICommand v) => d.SetValue(PressCommandProperty, v);
        public static ICommand GetPressCommand(DependencyObject d) => (ICommand)d.GetValue(PressCommandProperty);

        public static readonly DependencyProperty ReleaseCommandProperty = DependencyProperty.RegisterAttached(
            "ReleaseCommand", typeof(ICommand), typeof(HoldButton));
        public static void SetReleaseCommand(DependencyObject d, ICommand v) => d.SetValue(ReleaseCommandProperty, v);
        public static ICommand GetReleaseCommand(DependencyObject d) => (ICommand)d.GetValue(ReleaseCommandProperty);

        static readonly DependencyProperty IsHeldProperty = DependencyProperty.RegisterAttached(
            "IsHeld", typeof(bool), typeof(HoldButton), new PropertyMetadata(false));

        static void OnPressCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var button = d as ButtonBase;
            if (button == null || e.OldValue != null || e.NewValue == null) return;

            // Màn cảm ứng: tắt nhấn giữ = chuột phải, nếu không nút phản ứng chậm
            Stylus.SetIsPressAndHoldEnabled(button, false);

            EventHandler refresh = (s, a) =>
            {
                ICommand c = GetPressCommand(button);
                button.IsEnabled = c != null && c.CanExecute(null);
            };
            ICommand source = null;
            Action attach = () =>
            {
                if (source != null) return;
                source = GetPressCommand(button);
                if (source != null) source.CanExecuteChanged += refresh;
                refresh(null, null);
            };
            attach();
            button.Loaded += (s, a) => attach();
            button.Unloaded += (s, a) =>
            {
                Release(button);
                // Bỏ đăng ký để ViewModel không giữ lại các trang đã đóng
                if (source != null) source.CanExecuteChanged -= refresh;
                source = null;
            };

            button.PreviewMouseLeftButtonDown += (s, a) => Press(button);
            button.PreviewMouseLeftButtonUp += (s, a) => Release(button);
            button.LostMouseCapture += (s, a) => Release(button);
            button.IsEnabledChanged += (s, a) => { if (!button.IsEnabled) Release(button); };
            DependencyPropertyDescriptor.FromProperty(ButtonBase.IsPressedProperty, typeof(ButtonBase))
                .AddValueChanged(button, OnIsPressedChanged);
        }

        static void OnIsPressedChanged(object sender, EventArgs e)
        {
            var button = (ButtonBase)sender;
            if (!button.IsPressed) Release(button);
        }

        static void Press(ButtonBase button)
        {
            // Lấy focus trước để ô đang nhập kịp ghi giá trị (binding LostFocus)
            button.Focus();
            ICommand c = GetPressCommand(button);
            if (c == null || !c.CanExecute(null)) return;
            button.SetValue(IsHeldProperty, true);
            c.Execute(null);
        }

        static void Release(ButtonBase button)
        {
            if (!(bool)button.GetValue(IsHeldProperty)) return;
            button.SetValue(IsHeldProperty, false);
            ICommand c = GetReleaseCommand(button);
            if (c != null) c.Execute(null);
        }
    }
}
