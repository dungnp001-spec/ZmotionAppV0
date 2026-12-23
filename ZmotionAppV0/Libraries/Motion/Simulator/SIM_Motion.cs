using System;
using System.Collections.Generic;
using System.Diagnostics;
using ZmotionAppV0.Models;

namespace ZmotionAppV0.Libraries.Motion.Simulator
{
    /// <summary>Card giả lập để chạy thử app khi không có phần cứng. Hành trình giả lập: ±TravelLimit.</summary>
    public class SIM_Motion : IMotion
    {
        public const double TravelLimit = 300;
        const int LIMIT_POS = 0x10, LIMIT_NEG = 0x20, HOMING = 0x40;

        class Axis
        {
            public AxisConfig Cfg;
            public double Pos, Vel, SetVel, Acc = 100, Dec = 100, Target;
            public int Dir;          // khác 0: đang jog
            public bool Moving, Stopping, Homing, Homed, Enabled;
            public int Status, StopReason;
        }

        readonly Dictionary<int, Axis> _axes = new Dictionary<int, Axis>();
        readonly Stopwatch _clock = Stopwatch.StartNew();
        double _last;
        bool _connected;

        public void Initialize() { _axes.Clear(); _connected = true; }
        public void Dispose() { _connected = false; }
        public bool isCheckConnect(int axis) => _connected;

        public void ApplyConfig(AxisConfig cfg)
        {
            Axis a = Get(cfg.AxisNo);
            a.Cfg = cfg; a.Acc = cfg.Acc; a.Dec = cfg.Dec;
        }

        public bool isMotionDone(int axis) => !Get(axis).Moving;
        public bool isOriginDone(int axis) => Get(axis).Homed;
        public bool servoOn(int axis) => Get(axis).Enabled;
        public bool isLimitPos(int axis) => (Get(axis).Status & LIMIT_POS) != 0;
        public bool isLimitNeg(int axis) => (Get(axis).Status & LIMIT_NEG) != 0;
        public bool isAmpFault(int axis) => (Get(axis).Status & AxisStatusText.FaultMask) != 0;
        public double GetPosition(int axis) => Get(axis).Pos;
        public double GetSpeed(int axis) => Get(axis).Vel;
        public int GetStatus(int axis) { Axis a = Get(axis); return a.Status | (a.Homing ? HOMING : 0); }
        public int GetStopReason(int axis) => Get(axis).StopReason;

        public void ServoEnable(int axis, bool on) => Get(axis).Enabled = on;
        public void AmpFaultReset(int axis) { Axis a = Get(axis); a.StopReason = 0; }
        public void Stop(int axis) { Axis a = Get(axis); if (a.Moving) a.Stopping = true; }

        public void OriginStart(int axis)
        {
            Axis a = Get(axis);
            a.Homed = false; a.Homing = true;
            Start(a, 0, 0, a.Cfg.Home.VelHome, a.Cfg.Home.Acc);
        }
        public void OriginFinish(int axis) { }
        public void JogPos(int axis, double vel, double acc) => Start(Get(axis), 1, 0, vel, acc);
        public void JogNeg(int axis, double vel, double acc) => Start(Get(axis), -1, 0, vel, acc);
        public void MoveAbs(int axis, double pos, double vel, double acc) => Start(Get(axis), 0, pos, vel, acc);
        public void MoveRel(int axis, double distance, double vel, double acc)
        {
            Axis a = Get(axis);
            Start(a, 0, a.Pos + distance, vel, acc);
        }

        static void Start(Axis a, int dir, double target, double vel, double acc)
        {
            a.Dir = dir; a.Target = target; a.SetVel = vel; a.Acc = acc;
            a.Stopping = false; a.Moving = true;
        }

        Axis Get(int axis)
        {
            if (!_connected) throw new MotionException("Card giả lập chưa kết nối.");
            Axis a;
            if (!_axes.TryGetValue(axis, out a)) _axes[axis] = a = new Axis();
            double now = _clock.Elapsed.TotalSeconds, dt = now - _last;
            _last = now;
            // Bước 1 ms để kết quả không phụ thuộc chu kỳ quét
            for (; dt > 0; dt -= 0.001)
                foreach (Axis x in _axes.Values) Step(x, Math.Min(dt, 0.001));
            return a;
        }

        static void Step(Axis a, double dt)
        {
            if (!a.Moving) { a.Vel = 0; return; }
            double want;
            if (a.Stopping) want = 0;
            else if (a.Dir != 0) want = a.Dir * a.SetVel;
            else
            {
                double d = a.Target - a.Pos;
                want = Math.Sign(d) * Math.Min(a.SetVel, Math.Sqrt(2 * a.Dec * Math.Abs(d)));
                if (Math.Abs(d) <= 0.001 + Math.Abs(a.Vel) * dt)
                {
                    a.Pos = a.Target; End(a);
                    if (a.Homing) { a.Homing = false; a.Homed = true; }
                    return;
                }
            }
            double rate = (Math.Abs(want) < Math.Abs(a.Vel) ? a.Dec * 1.2 : a.Acc) * dt;
            a.Vel += Math.Max(-rate, Math.Min(rate, want - a.Vel));
            a.Pos += a.Vel * dt;

            if (a.Pos >= TravelLimit && a.Vel > 0) { a.Status |= LIMIT_POS; a.StopReason |= LIMIT_POS; a.Pos = TravelLimit; End(a); a.Homing = false; }
            else if (a.Pos <= -TravelLimit && a.Vel < 0) { a.Status |= LIMIT_NEG; a.StopReason |= LIMIT_NEG; a.Pos = -TravelLimit; End(a); a.Homing = false; }
            else if (a.Pos < TravelLimit && a.Pos > -TravelLimit) a.Status &= ~(LIMIT_POS | LIMIT_NEG);
            if (a.Stopping && a.Vel == 0) { End(a); a.Homing = false; }
        }

        static void End(Axis a) { a.Vel = 0; a.Moving = false; a.Stopping = false; a.Dir = 0; }
    }
}
