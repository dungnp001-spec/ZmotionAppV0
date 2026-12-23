using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using ZmotionAppV0.Helpers;
using ZmotionAppV0.Models;
using ZmotionAppV0.Services;

namespace ZmotionAppV0.ViewModels
{
    /// <summary>Trang "Thủ công": tham số, trạng thái và điều khiển một trục.</summary>
    public class ManualViewModel : ViewModelBase
    {
        readonly MotionService _service;
        readonly Action<string, bool> _report;
        readonly RelayCommand[] _commands;
        IReadOnlyDictionary<int, AxisState> _states = new Dictionary<int, AxisState>();
        int _joggingAxis = -1;

        public ObservableCollection<AxisConfig> Axes { get; } = new ObservableCollection<AxisConfig>();

        AxisConfig _selectedAxis;
        public AxisConfig SelectedAxis
        {
            get => _selectedAxis;
            set { if (Set(ref _selectedAxis, value)) UpdateState(_states); }
        }

        double _targetPosition;
        /// <summary>Move Abs: tọa độ đích. Move Rel: quãng đường.</summary>
        public double TargetPosition { get => _targetPosition; set => Set(ref _targetPosition, value); }

        AxisState _state;
        /// <summary>null khi chưa kết nối.</summary>
        public AxisState State { get => _state; private set => Set(ref _state, value); }

        string _statusText = "";
        public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }

        string _stopReasonText = "";
        public string StopReasonText { get => _stopReasonText; private set => Set(ref _stopReasonText, value); }

        string _servoText = "Servo On";
        public string ServoText { get => _servoText; private set => Set(ref _servoText, value); }

        bool _hasInputError;
        /// <summary>Có ô nhập đang sai: khóa mọi lệnh chạy.</summary>
        public bool HasInputError
        {
            get => _hasInputError;
            set { if (Set(ref _hasInputError, value)) RefreshCommands(); }
        }

        public RelayCommand ServoCommand { get; }
        public RelayCommand HomeCommand { get; }
        public RelayCommand MoveAbsCommand { get; }
        public RelayCommand MoveRelCommand { get; }
        public RelayCommand JogPosCommand { get; }
        public RelayCommand JogNegCommand { get; }
        public RelayCommand JogStopCommand { get; }
        public RelayCommand ResetCommand { get; }
        public RelayCommand StopCommand { get; }

        /// <param name="report">Nhận kết quả lệnh: nội dung, có phải lỗi không.</param>
        public ManualViewModel(MotionService service, Action<string, bool> report)
        {
            _service = service;
            _report = report;

            ServoCommand = new RelayCommand(() =>
            {
                bool on = !State.ServoOn;
                Send(_service.ServoAsync(SelectedAxis, on), on ? "Đã ra lệnh bật servo." : "Đã ra lệnh tắt servo.");
            }, () => State != null && State.Idle);
            HomeCommand = new RelayCommand(() => Send(_service.HomeAsync(SelectedAxis), "Đang về gốc..."), CanMove);
            MoveAbsCommand = new RelayCommand(() => Send(_service.MoveAbsAsync(SelectedAxis, TargetPosition), "Đang chạy tới vị trí..."), () => CanMove() && State.Homed);
            MoveRelCommand = new RelayCommand(() => Send(_service.MoveRelAsync(SelectedAxis, TargetPosition), "Đang chạy tương đối..."), CanMove);
            JogPosCommand = new RelayCommand(() => Jog(1), CanJog);
            JogNegCommand = new RelayCommand(() => Jog(-1), CanJog);
            JogStopCommand = new RelayCommand(() =>
            {
                if (_joggingAxis >= 0) Send(_service.JogStopAsync(_joggingAxis), null);
                _joggingAxis = -1;
            });
            ResetCommand = new RelayCommand(() => Send(_service.ResetAsync(SelectedAxis), "Đã xóa lỗi."), () => State != null && State.Idle);
            StopCommand = new RelayCommand(() => Send(_service.StopAllAsync(), "Đã ra lệnh dừng."), () => State != null);

            _commands = new[] { ServoCommand, HomeCommand, MoveAbsCommand, MoveRelCommand, JogPosCommand, JogNegCommand, ResetCommand, StopCommand };
        }

        public void LoadAxes(IEnumerable<AxisConfig> axes)
        {
            Axes.Clear();
            foreach (var a in axes) Axes.Add(a);
            SelectedAxis = Axes.FirstOrDefault();
        }

        /// <summary>Gọi trên luồng giao diện mỗi lần quét xong, hoặc với từ điển rỗng khi mất kết nối.</summary>
        public void UpdateState(IReadOnlyDictionary<int, AxisState> states)
        {
            _states = states;
            AxisState s = null;
            if (SelectedAxis != null) states.TryGetValue(SelectedAxis.AxisNo, out s);
            State = s;
            StatusText = s == null ? "" : Describe(s);
            StopReasonText = s == null ? "" : AxisStatusText.Decode(s.StopReason);
            ServoText = s != null && s.ServoOn ? "Servo Off" : "Servo On";
            RefreshCommands();
        }

        static string Describe(AxisState s)
        {
            string detail = AxisStatusText.Decode(s.Status);
            if (detail != "") return detail;
            return s.Idle ? "Sẵn sàng" : "Đang chạy";
        }

        // Chỉ để bật/tắt nút. Khóa liên động thật nằm trong MotionService.
        bool CanMove() => CanJog() && State.Idle;
        bool CanJog() => State != null && State.ServoOn && !State.Fault && !HasInputError && (State.Idle || State.Jogging);

        void Jog(int dir)
        {
            _joggingAxis = SelectedAxis.AxisNo;
            Send(_service.JogStartAsync(SelectedAxis, dir), null);
        }

        void RefreshCommands()
        {
            foreach (var c in _commands) c.RaiseCanExecuteChanged();
        }

        async void Send(Task task, string okMessage)
        {
            try
            {
                await task;
                if (okMessage != null) _report(okMessage, false);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { _report(ex.Message, true); }
        }
    }
}
