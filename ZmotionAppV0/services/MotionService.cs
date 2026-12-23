using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ZmotionAppV0.Libraries.Motion;
using ZmotionAppV0.Models;

namespace ZmotionAppV0.Services
{
    /// <summary>
    /// Một luồng riêng sở hữu card: lần lượt chạy lệnh trong hàng đợi, xen kẽ quét trạng thái.
    /// Giao diện không bao giờ gọi thẳng vào card nên không bị treo, và card không bị hai luồng gọi cùng lúc.
    /// Các event được phát từ luồng này, nơi nhận phải tự chuyển về luồng giao diện.
    /// </summary>
    public class MotionService : IDisposable
    {
        const int POLL_MS = 50;
        const int MAX_POLL_ERRORS = 3;
        const int START_GRACE_MS = 200;   // sau khi ra lệnh, cờ IDLE cần một lúc mới cập nhật
        const int SERVO_ON_TIMEOUT_MS = 3000;

        /// <summary>Việc đang theo dõi trên một trục.</summary>
        class AxisJob
        {
            public AxisConfig Cfg;
            public bool Moving, Homing, Jogging;
            public bool JogHeld;            // chỉ JogStop mới xóa: nhả nút luôn phải dừng được trục
            public bool StopRequested;
            public int TimeoutMs;           // 0: không giới hạn
            public readonly Stopwatch Since = new Stopwatch();
            public readonly Stopwatch ServoOnSince = new Stopwatch();
            public void Clear() { Moving = Homing = Jogging = StopRequested = false; Since.Reset(); }
        }

        readonly IMotion _motion;
        readonly BlockingCollection<Action> _queue = new BlockingCollection<Action>();
        readonly Dictionary<int, AxisJob> _jobs = new Dictionary<int, AxisJob>();
        readonly Thread _thread;
        int _pollErrors;
        bool _connected;

        public event Action<IReadOnlyDictionary<int, AxisState>> StateUpdated;
        public event Action<bool> ConnectionChanged;
        /// <summary>Thông báo phát sinh ngoài lệnh. bool = true nếu là lỗi.</summary>
        public event Action<string, bool> Message;

        public MotionService(IMotion motion)
        {
            _motion = motion;
            _thread = new Thread(Loop) { IsBackground = true, Name = "Motion" };
            _thread.Start();
        }

        //================ Lệnh cho ViewModel ================
        public Task ConnectAsync(IEnumerable<AxisConfig> configs)
        {
            var list = configs.Select(c => c.Clone()).ToList();
            return Run(() =>
            {
                if (_connected) return;
                foreach (var c in list) Require(c.Validate(), c);
                _motion.Initialize();
                try
                {
                    foreach (var c in list)
                    {
                        if (!_motion.isCheckConnect(c.AxisNo)) throw new MotionException("Card không có trục số " + c.AxisNo + " (" + c.Name + ").");
                        // Card có thể vẫn đang chạy lệnh cũ: không đổi tham số giữa chừng
                        if (!_motion.isMotionDone(c.AxisNo)) throw new MotionException("Trục " + c.Name + " đang chạy, hãy dừng trục rồi kết nối lại.");
                        _motion.ApplyConfig(c);
                        _jobs[c.AxisNo] = new AxisJob { Cfg = c };
                    }
                }
                catch { CloseCard(); throw; }
                _pollErrors = 0;
                SetConnected(true);
            });
        }

        public Task DisconnectAsync() => Run(() =>
        {
            if (!_connected) return;
            StopAll();
            CloseCard();
            SetConnected(false);
        });

        public Task ServoAsync(AxisConfig cfg, bool on)
        {
            cfg = cfg.Clone();
            return Run(() =>
            {
                AxisJob job = Job(cfg);
                if (!on && !_motion.isMotionDone(cfg.AxisNo)) throw new MotionException("Trục đang chạy, hãy dừng trước khi tắt servo.");
                if (on && _motion.isAmpFault(cfg.AxisNo)) throw new MotionException("Trục đang có lỗi, hãy Reset trước.");
                _motion.ServoEnable(cfg.AxisNo, on);
                if (on) job.ServoOnSince.Restart(); else job.ServoOnSince.Reset();
            });
        }

        public Task ResetAsync(AxisConfig cfg)
        {
            cfg = cfg.Clone();
            return Run(() => { Job(cfg); _motion.AmpFaultReset(cfg.AxisNo); });
        }

        public Task HomeAsync(AxisConfig cfg)
        {
            cfg = cfg.Clone();
            return Run(() =>
            {
                Require(cfg.ValidateHome(), cfg);
                AxisJob job = Prepare(cfg, false);
                _motion.OriginStart(cfg.AxisNo);
                job.Homing = true;
                Begin(job, 0);
            });
        }

        public Task MoveAbsAsync(AxisConfig cfg, double pos)
        {
            cfg = cfg.Clone();
            return Run(() =>
            {
                AxisJob job = Prepare(cfg, false);
                if (!_motion.isOriginDone(cfg.AxisNo)) throw new MotionException("Trục chưa về gốc, chưa thể chạy tuyệt đối.");
                _motion.MoveAbs(cfg.AxisNo, pos, cfg.VelRun, cfg.Acc);
                job.Moving = true;
                Begin(job, cfg.MoveTimeoutMs);
            });
        }

        public Task MoveRelAsync(AxisConfig cfg, double distance)
        {
            cfg = cfg.Clone();
            return Run(() =>
            {
                AxisJob job = Prepare(cfg, false);
                _motion.MoveRel(cfg.AxisNo, distance, cfg.VelRun, cfg.Acc);
                job.Moving = true;
                Begin(job, cfg.MoveTimeoutMs);
            });
        }

        /// <param name="dir">1: chiều dương, -1: chiều âm</param>
        public Task JogStartAsync(AxisConfig cfg, int dir)
        {
            cfg = cfg.Clone();
            return Run(() =>
            {
                AxisJob job = Prepare(cfg, true);
                if (dir > 0) _motion.JogPos(cfg.AxisNo, cfg.VelJog, cfg.Acc);
                else _motion.JogNeg(cfg.AxisNo, cfg.VelJog, cfg.Acc);
                job.Jogging = job.JogHeld = true;
                Begin(job, 0);
            });
        }

        /// <summary>Nhả nút jog. Không làm gì nếu trục không jog (ví dụ lệnh jog đã bị từ chối).</summary>
        public Task JogStopAsync(int axisNo) => Run(() =>
        {
            AxisJob job;
            if (!_connected || !_jobs.TryGetValue(axisNo, out job) || !job.JogHeld) return;
            _motion.Stop(axisNo);
            job.JogHeld = false;
        });

        /// <summary>Dừng có giảm tốc tất cả các trục.</summary>
        public Task StopAllAsync() => Run(() =>
        {
            if (!_connected) throw new MotionException("Chưa kết nối card.");
            StopAll();
        });

        public void Dispose()
        {
            if (_queue.IsAddingCompleted) return;
            DisconnectAsync();
            _queue.CompleteAdding();
            _thread.Join(3000);
        }

        //================ Luồng điều khiển ================
        void Loop()
        {
            while (!_queue.IsCompleted)
            {
                Action job;
                if (_queue.TryTake(out job, POLL_MS)) job();
                if (_connected) Poll();
            }
        }

        Task Run(Action action)
        {
            // RunContinuationsAsynchronously: code sau await không được chạy trên luồng điều khiển
            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                _queue.Add(() =>
                {
                    try { action(); tcs.SetResult(true); }
                    catch (Exception ex) { tcs.SetException(ex); }
                });
            }
            catch (InvalidOperationException) { tcs.SetCanceled(); } // app đang đóng
            return tcs.Task;
        }

        void Poll()
        {
            var states = new Dictionary<int, AxisState>();
            try
            {
                foreach (var kv in _jobs)
                {
                    AxisState s = Read(kv.Key);
                    Supervise(kv.Key, kv.Value, s);
                    s.Jogging = kv.Value.Jogging;
                    s.Idle = s.Idle && !kv.Value.Since.IsRunning; // lệnh chưa được xử lý xong thì chưa coi là rảnh
                    states[kv.Key] = s;
                }
                _pollErrors = 0;
            }
            catch (Exception ex)
            {
                if (++_pollErrors < MAX_POLL_ERRORS) return;
                try { StopAll(); } catch (Exception) { /* đã mất liên lạc, chỉ thử được một lần */ }
                CloseCard();
                SetConnected(false);
                Message?.Invoke("Mất kết nối card, trục có thể vẫn đang chạy: " + ex.Message, true);
                return;
            }
            StateUpdated?.Invoke(states);
        }

        AxisState Read(int axis)
        {
            int status = _motion.GetStatus(axis);
            return new AxisState
            {
                Status = status,
                Position = _motion.GetPosition(axis),
                Speed = _motion.GetSpeed(axis),
                StopReason = _motion.GetStopReason(axis),
                Idle = _motion.isMotionDone(axis),
                ServoOn = _motion.servoOn(axis),
                Homed = _motion.isOriginDone(axis),
                LimitPos = (status & AxisStatusText.LimitPosMask) != 0,
                LimitNeg = (status & AxisStatusText.LimitNegMask) != 0,
                Fault = (status & AxisStatusText.FaultMask) != 0,
            };
        }

        /// <summary>Theo dõi lệnh đang chạy: kết thúc, quá thời gian, servo không lên.</summary>
        void Supervise(int axis, AxisJob job, AxisState s)
        {
            string name = "Trục " + job.Cfg.Name + ": ";

            if (job.ServoOnSince.IsRunning)
            {
                if (s.ServoOn) job.ServoOnSince.Reset();
                else if (job.ServoOnSince.ElapsedMilliseconds > SERVO_ON_TIMEOUT_MS)
                {
                    job.ServoOnSince.Reset();
                    Message?.Invoke(name + "driver không lên servo. Kiểm tra khởi tạo bus EtherCAT, alarm và STO.", true);
                }
            }

            if (!job.Since.IsRunning || job.Since.ElapsedMilliseconds < START_GRACE_MS) return;

            if (s.Idle)
            {
                bool homing = job.Homing, moving = job.Moving, stopped = job.StopRequested;
                if (homing && s.Homed) _motion.OriginFinish(axis);
                job.Clear();
                if (homing && s.Homed) Message?.Invoke(name + "đã về gốc xong.", false);
                else if (homing && !stopped) Message?.Invoke(name + "về gốc không thành công.", true);
                else if (homing || moving) Message?.Invoke(name + "đã dừng.", false);
            }
            else if (job.TimeoutMs > 0 && job.Since.ElapsedMilliseconds > job.TimeoutMs)
            {
                _motion.Stop(axis);
                job.TimeoutMs = 0;
                job.Moving = false; // giữ thông báo lỗi, không ghi đè bằng "đã dừng"
                Message?.Invoke(name + "chạy quá thời gian cho phép, đã ra lệnh dừng.", true);
            }
        }

        //================ Hàm phụ (chỉ gọi trên luồng điều khiển) ================
        AxisJob Job(AxisConfig cfg)
        {
            if (!_connected) throw new MotionException("Chưa kết nối card.");
            return _jobs[cfg.AxisNo];
        }

        /// <summary>Khóa liên động: đọc trực tiếp từ card, không tin trạng thái đang hiện trên màn hình.</summary>
        AxisJob Prepare(AxisConfig cfg, bool jog)
        {
            AxisJob job = Job(cfg);
            int a = cfg.AxisNo;
            Require(cfg.Validate(), cfg);
            if (_motion.isAmpFault(a)) throw new MotionException("Trục đang có lỗi, hãy Reset trước.");
            if (!_motion.servoOn(a)) throw new MotionException("Servo chưa bật.");
            if (job.Since.IsRunning || !_motion.isMotionDone(a))
            {
                // Đổi chiều jog khi trục còn đang giảm tốc: card tự thay lệnh cũ, nhưng không được đổi tham số
                if (jog && job.Jogging) return job;
                throw new MotionException("Trục đang chạy.");
            }
            _motion.ApplyConfig(cfg);
            job.Cfg = cfg;
            return job;
        }

        static void Begin(AxisJob job, int timeoutMs)
        {
            job.TimeoutMs = timeoutMs;
            job.StopRequested = false;
            job.Since.Restart();
        }

        static void Require(string error, AxisConfig cfg)
        {
            if (error != null) throw new MotionException("Trục " + cfg.Name + ": " + error);
        }

        /// <summary>Một trục lỗi không được làm các trục còn lại không được dừng.</summary>
        void StopAll()
        {
            Exception first = null;
            foreach (var kv in _jobs)
                try { kv.Value.StopRequested = true; _motion.Stop(kv.Key); }
                catch (Exception ex) { first = first ?? ex; }
            if (first != null) throw first;
        }

        void CloseCard()
        {
            _jobs.Clear();
            _motion.Dispose();
        }

        void SetConnected(bool value)
        {
            _connected = value;
            ConnectionChanged?.Invoke(value);
        }
    }
}
