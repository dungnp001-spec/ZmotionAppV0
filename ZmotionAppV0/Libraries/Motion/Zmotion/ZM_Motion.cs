using cszmcaux;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using ZmotionAppV0.Models;

namespace ZmotionAppV0.Libraries.Motion.Zmotion
{
    /// <summary>Card Zmotion qua zauxdll.dll. Số trang trong ghi chú là của PC Programming Manual V2.1.4.</summary>
    public class ZM_Motion : IMotion
    {
        // Hàm có trong zauxdll.dll nhưng Zmcaux.cs chưa khai báo (trang 421)
        [DllImport("zauxdll.dll", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.StdCall)]
        static extern int ZAux_Direct_GetBusAxisEnable(IntPtr handle, int iaxis, ref int piValue);

        const int CANCEL_ALL = 2;           // hủy lệnh đang chạy và lệnh trong buffer
        const int WARN_NOTHING_TO_CLEAR = 6015; // DriveClear khi driver không có lỗi (trang 392)

        readonly int _connType;
        readonly string _connString;
        readonly Dictionary<int, AxisConfig> _configs = new Dictionary<int, AxisConfig>();
        readonly Dictionary<int, int> _atypes = new Dictionary<int, int>();
        IntPtr handle = IntPtr.Zero;

        /// <param name="connType">1-COM, 2-ETH, 4-PCI, 5-MotionRT (trang 275)</param>
        /// <param name="connString">COM1 / 192.168.0.11 / PCI1 / LOCAL1</param>
        public ZM_Motion(int connType = 5, string connString = "LOCAL1")
        {
            _connType = connType;
            _connString = connString;
        }

        //================ Kết nối ================
        public void Initialize()
        {
            Dispose();
            int ret;
            try
            {
                ret = zmcaux.ZAux_FastOpen(_connType, _connString, 1000, out handle);
            }
            catch (DllNotFoundException ex)
            {
                throw new MotionException("Không nạp được zauxdll.dll / zmotion.dll: " + ex.Message);
            }
            catch (BadImageFormatException)
            {
                throw new MotionException("DLL Zmotion là bản 64-bit, app phải build x64.");
            }
            if (ret != 0 || handle == IntPtr.Zero)
            {
                handle = IntPtr.Zero;
                throw new MotionException("Không kết nối được card (" + _connString + "), mã lỗi " + ret, ret);
            }
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero) zmcaux.ZAux_Close(handle);
            handle = IntPtr.Zero;
            _configs.Clear();
            _atypes.Clear();
        }

        public bool isCheckConnect(int axis)
        {
            int v = 0;
            return handle != IntPtr.Zero && zmcaux.ZAux_Direct_GetAtype(handle, axis, ref v) == 0;
        }

        public void ApplyConfig(AxisConfig cfg)
        {
            int a = cfg.AxisNo, atype = 0;
            Check(zmcaux.ZAux_Direct_GetAtype(handle, a, ref atype), "GetAtype");
            Check(zmcaux.ZAux_Direct_SetUnits(handle, a, (float)cfg.Unit), "SetUnits");
            Check(zmcaux.ZAux_Direct_SetAccel(handle, a, (float)cfg.Acc), "SetAccel");
            Check(zmcaux.ZAux_Direct_SetDecel(handle, a, (float)cfg.Dec), "SetDecel");
            // Không có FastDec thì trục có thể không dừng khi chạm limit (trang 211)
            Check(zmcaux.ZAux_Direct_SetFastDec(handle, a, (float)cfg.Dec), "SetFastDec");
            Check(zmcaux.ZAux_Direct_SetSramp(handle, a, cfg.SRampMs), "SetSramp");
            _configs[a] = cfg;
            _atypes[a] = atype;
        }

        //================ Đọc trạng thái ================
        public bool isMotionDone(int axis)
        {
            int v = 0;
            Check(zmcaux.ZAux_Direct_GetIfIdle(handle, axis, ref v), "GetIfIdle");
            return v != 0; // 0: đang chạy, -1: đã dừng
        }

        public bool isOriginDone(int axis)
        {
            uint v = 0;
            if (UseBusHome(axis))
                Check(zmcaux.ZAux_BusCmd_GetHomeStatus(handle, (uint)axis, ref v), "BusCmd_GetHomeStatus");
            else
                Check(zmcaux.ZAux_Direct_GetHomeStatus(handle, axis, ref v), "GetHomeStatus");
            return v == 1;
        }

        public bool servoOn(int axis)
        {
            int v = 0;
            // Trục bus: đọc trạng thái enable thật của driver, không phải giá trị đã ra lệnh
            if (IsBusAxis(axis))
                Check(ZAux_Direct_GetBusAxisEnable(handle, axis, ref v), "GetBusAxisEnable");
            else
                Check(zmcaux.ZAux_Direct_GetAxisEnable(handle, axis, ref v), "GetAxisEnable");
            return v != 0;
        }

        public bool isLimitPos(int axis) => (GetStatus(axis) & AxisStatusText.LimitPosMask) != 0;
        public bool isLimitNeg(int axis) => (GetStatus(axis) & AxisStatusText.LimitNegMask) != 0;
        public bool isAmpFault(int axis) => (GetStatus(axis) & AxisStatusText.FaultMask) != 0;

        public double GetPosition(int axis)
        {
            float v = 0;
            Check(zmcaux.ZAux_Direct_GetMpos(handle, axis, ref v), "GetMpos");
            return v;
        }

        public double GetSpeed(int axis)
        {
            float v = 0;
            Check(zmcaux.ZAux_Direct_GetMspeed(handle, axis, ref v), "GetMspeed");
            return v;
        }

        public int GetStatus(int axis)
        {
            int v = 0;
            Check(zmcaux.ZAux_Direct_GetAxisStatus(handle, axis, ref v), "GetAxisStatus");
            return v;
        }

        public int GetStopReason(int axis)
        {
            int v = 0;
            Check(zmcaux.ZAux_Direct_GetAxisStopReason(handle, axis, ref v), "GetAxisStopReason");
            return v;
        }

        //================ Điều khiển ================
        public void ServoEnable(int axis, bool on)
        {
            if (on) EnsureWatchdog(axis);
            Check(zmcaux.ZAux_Direct_SetAxisEnable(handle, axis, on ? 1 : 0), "SetAxisEnable");
        }

        public void AmpFaultReset(int axis)
        {
            if (IsBusAxis(axis))
            {
                int ret = zmcaux.ZAux_BusCmd_DriveClear(handle, (uint)axis, 0);
                if (ret != WARN_NOTHING_TO_CLEAR) Check(ret, "DriveClear");
            }
            // Mode 0 không phải home: chỉ xóa trạng thái lỗi của tất cả các trục (trang 317)
            Check(zmcaux.ZAux_Direct_Single_Datum(handle, axis, 0), "Datum(0)");
            // Xóa lịch sử lý do dừng (trang 90). Chỉ để hiển thị nên không coi là lỗi nếu card từ chối.
            zmcaux.ZAux_Direct_SetParam(handle, "AXIS_STOPREASON", axis, 0);
        }

        public void Stop(int axis)
        {
            Check(zmcaux.ZAux_Direct_Single_Cancel(handle, axis, CANCEL_ALL), "Single_Cancel");
        }

        public void OriginStart(int axis)
        {
            AxisConfig cfg;
            if (!_configs.TryGetValue(axis, out cfg)) throw new MotionException("Trục " + axis + " chưa có cấu hình.");
            HomeConfig h = cfg.Home;
            Check(zmcaux.ZAux_Direct_SetSpeed(handle, axis, (float)h.VelHome), "SetSpeed");
            Check(zmcaux.ZAux_Direct_SetCreep(handle, axis, (float)h.VelCreep), "SetCreep");
            Check(zmcaux.ZAux_Direct_SetAccel(handle, axis, (float)h.Acc), "SetAccel");
            Check(zmcaux.ZAux_Direct_SetDecel(handle, axis, (float)h.Acc), "SetDecel");
            if (h.Type == HomeType.Bus)
                Check(zmcaux.ZAux_BusCmd_Datum(handle, (uint)axis, (uint)h.Mode), "BusCmd_Datum");
            else
                Check(zmcaux.ZAux_Direct_Single_Datum(handle, axis, h.Mode), "Single_Datum");
        }

        public void OriginFinish(int axis)
        {
            // Home bằng driver xong phải xóa MPOS bằng tay (trang 138)
            if (UseBusHome(axis)) Check(zmcaux.ZAux_Direct_SetMpos(handle, axis, 0), "SetMpos");
        }

        public void JogPos(int axis, double vel, double acc) => Jog(axis, vel, acc, 1);
        public void JogNeg(int axis, double vel, double acc) => Jog(axis, vel, acc, -1);

        void Jog(int axis, double vel, double acc, int dir)
        {
            SetVelAcc(axis, vel, acc);
            Check(zmcaux.ZAux_Direct_Single_Vmove(handle, axis, dir), "Single_Vmove");
        }

        public void MoveAbs(int axis, double pos, double vel, double acc)
        {
            SetVelAcc(axis, vel, acc);
            Check(zmcaux.ZAux_Direct_Single_MoveAbs(handle, axis, (float)pos), "Single_MoveAbs");
        }

        public void MoveRel(int axis, double distance, double vel, double acc)
        {
            SetVelAcc(axis, vel, acc);
            Check(zmcaux.ZAux_Direct_Single_Move(handle, axis, (float)distance), "Single_Move");
        }

        //================ Hàm phụ ================
        void SetVelAcc(int axis, double vel, double acc)
        {
            Check(zmcaux.ZAux_Direct_SetSpeed(handle, axis, (float)vel), "SetSpeed");
            Check(zmcaux.ZAux_Direct_SetAccel(handle, axis, (float)acc), "SetAccel");
        }

        /// <summary>
        /// WDOG là enable tổng của card và tự tắt khi có alarm (trang 393), khi đó SetAxisEnable không có tác dụng.
        /// Bật lại WDOG sẽ cấp điện cho mọi trục đang có AXIS_ENABLE = 1, nên phải hạ các trục khác trước.
        /// </summary>
        void EnsureWatchdog(int axis)
        {
            var sb = new StringBuilder(64);
            Check(zmcaux.ZAux_DirectCommand(handle, "?WDOG", sb, (uint)sb.Capacity), "?WDOG");
            if (sb.ToString().Trim() != "0") return;
            foreach (int other in _configs.Keys)
                if (other != axis) Check(zmcaux.ZAux_Direct_SetAxisEnable(handle, other, 0), "SetAxisEnable");
            Check(zmcaux.ZAux_Execute(handle, "WDOG=1", sb, (uint)sb.Capacity), "WDOG=1");
        }

        // ATYPE 50-52: RTEX, 65-67: EtherCAT (trang 91)
        bool IsBusAxis(int axis)
        {
            int t;
            return _atypes.TryGetValue(axis, out t) && t >= 50 && t <= 67;
        }

        bool UseBusHome(int axis)
        {
            AxisConfig c;
            return _configs.TryGetValue(axis, out c) && c.Home.Type == HomeType.Bus;
        }

        static void Check(int ret, string cmd)
        {
            if (ret != 0) throw new MotionException("Lệnh " + cmd + " lỗi, mã " + ret, ret);
        }
    }
}
