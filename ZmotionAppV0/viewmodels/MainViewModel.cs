using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ZmotionAppV0.Helpers;
using ZmotionAppV0.Models;
using ZmotionAppV0.Services;

namespace ZmotionAppV0.ViewModels
{
    /// <summary>Khung chính: điều hướng, kết nối card, cảnh báo, đồng hồ, thanh trạng thái.</summary>
    public class MainViewModel : ViewModelBase, IDisposable
    {
        const string NO_ALARM = "Không có lỗi";

        readonly MotionService _service;
        readonly SynchronizationContext _ui;
        readonly Dictionary<string, ViewModelBase> _pages;
        readonly Timer _clock;
        bool _busy;
        string _axisAlarm, _commandAlarm;

        public ManualViewModel Manual { get; }
         
        /// <summary>"Zmotion" hoặc "Mô phỏng", hiện trên header.</summary>
        public string DriverName { get; }

        ViewModelBase _currentPage;
        public ViewModelBase CurrentPage { get => _currentPage; private set => Set(ref _currentPage, value); }

        bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            private set { if (Set(ref _isConnected, value)) OnPropertyChanged(nameof(ConnectText)); }
        }
        public string ConnectText => IsConnected ? "Ngắt kết nối" : "Kết nối";

        string _status = "";
        public string Status { get => _status; private set => Set(ref _status, value); }

        string _alarmText = NO_ALARM;
        public string AlarmText
        {
            get => _alarmText;
            private set { if (Set(ref _alarmText, value)) OnPropertyChanged(nameof(HasAlarm)); }
        }
        public bool HasAlarm => AlarmText != NO_ALARM;

        string _clockText = "";
        public string ClockText { get => _clockText; private set => Set(ref _clockText, value); }

        public RelayCommand NavigateCommand { get; }
        public RelayCommand ConnectCommand { get; }

        public MainViewModel(MotionService service, string driverName)
        {
            _service = service;
            DriverName = driverName;
            _ui = SynchronizationContext.Current ?? new SynchronizationContext();

            Manual = new ManualViewModel(service, Report);
            _pages = new Dictionary<string, ViewModelBase>
            { 
                ["Home"] = new PlaceholderViewModel("Trang chủ"),
                ["Manual"] = Manual,
                ["Teach"] = new PlaceholderViewModel("Dạy điểm"),
                ["Settings"] = new PlaceholderViewModel("Cài đặt"),
                ["Monitor"] = new PlaceholderViewModel("Giám sát"),
                ["History"] = new PlaceholderViewModel("Lịch sử lỗi"),
            };
            CurrentPage = Manual;
            NavigateCommand = new RelayCommand(key => CurrentPage = _pages[(string)key]);
            ConnectCommand = new RelayCommand(ToggleConnection, () => !_busy && Manual.Axes.Count > 0);

            _service.StateUpdated += states => OnUi(() => OnStates(states));
            _service.ConnectionChanged += connected => OnUi(() => OnConnection(connected));
            _service.Message += (text, isError) => OnUi(() => Report(text, isError));

            _clock = new Timer(_ => OnUi(() => ClockText = DateTime.Now.ToString("HH:mm:ss")), null, 0, 1000);
            LoadConfig();
        }

        public void Dispose() => _clock.Dispose();

        void LoadConfig()
        {
            try
            {
                Manual.LoadAxes(AxisConfigLoader.Load().Axes);
                Report("Đã nạp " + Manual.Axes.Count + " trục.", false);
            }
            catch (Exception ex) { Report("Lỗi cấu hình: " + ex.Message, true); }
        }

        async void ToggleConnection()
        {
            _busy = true;
            ConnectCommand.RaiseCanExecuteChanged();
            try
            {
                if (IsConnected)
                {
                    await _service.DisconnectAsync();
                    Report("Đã ngắt kết nối.", false);
                }
                else
                {
                    Report("Đang kết nối...", false);
                    await _service.ConnectAsync(Manual.Axes);
                    Report("Đã kết nối card.", false);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Report(ex.Message, true); }
            finally
            {
                _busy = false;
                ConnectCommand.RaiseCanExecuteChanged();
            }
        }

        void OnConnection(bool connected)
        {
            IsConnected = connected;
            if (!connected) OnStates(new Dictionary<int, AxisState>());
        }

        void OnStates(IReadOnlyDictionary<int, AxisState> states)
        {
            Manual.UpdateState(states);
            // Cảnh báo của mọi trục, không chỉ trục đang chọn
            const int mask = AxisStatusText.FaultMask | AxisStatusText.LimitPosMask | AxisStatusText.LimitNegMask;
            var list = Manual.Axes
                .Where(a => states.ContainsKey(a.AxisNo) && (states[a.AxisNo].Status & mask) != 0)
                .Select(a => a.Name + ": " + AxisStatusText.Decode(states[a.AxisNo].Status & mask));
            _axisAlarm = string.Join("; ", list);
            UpdateAlarm();
        }

        /// <summary>Lỗi lệnh giữ trên header cho tới khi có một lệnh thành công.</summary>
        void Report(string text, bool isError)
        {
            Status = text;
            _commandAlarm = isError ? text : null;
            UpdateAlarm();
        }

        void UpdateAlarm()
        {
            AlarmText = !string.IsNullOrEmpty(_axisAlarm) ? _axisAlarm : _commandAlarm ?? NO_ALARM;
        }

        void OnUi(Action action) => _ui.Post(_ => action(), null);
    }
}
