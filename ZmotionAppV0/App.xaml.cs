using System;
using System.Configuration;
using System.Windows;
using ZmotionAppV0.Libraries.Motion;
using ZmotionAppV0.Libraries.Motion.Simulator;
using ZmotionAppV0.Libraries.Motion.Zmotion;
using ZmotionAppV0.Services;
using ZmotionAppV0.ViewModels;

namespace ZmotionAppV0
{
    /// <summary>
    /// Nơi duy nhất ghép các lớp với nhau: IMotion -> MotionService -> MainViewModel -> MainWindow
    /// </summary>
    public partial class App : Application
    {
        MotionService _service;
        MainViewModel _viewModel;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            string driverName;
            IMotion motion;
            try { motion = CreateMotion(out driverName); }
            catch (Exception ex)
            {
                MessageBox.Show("App.config sai: " + ex.Message, "Motion Control", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
                return;
            }
            _service = new MotionService(motion);
            _viewModel = new MainViewModel(_service, driverName);
            MainWindow = new MainWindow { DataContext = _viewModel };
            MainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Dừng trục rồi mới đóng card
            _service?.Dispose();
            _viewModel?.Dispose();
            base.OnExit(e);
        }

        static IMotion CreateMotion(out string name)
        {
            var s = ConfigurationManager.AppSettings;
            switch (s["MotionDriver"])
            {
                case "Zmotion":
                    name = "Zmotion";
                    return new ZM_Motion(int.Parse(s["ZmotionConnType"]), s["ZmotionConnString"]);
                case "Simulator":
                    name = "MÔ PHỎNG";
                    return new SIM_Motion();
                default:
                    throw new ConfigurationErrorsException("MotionDriver phải là Zmotion hoặc Simulator.");
            }
        }
    }
}
