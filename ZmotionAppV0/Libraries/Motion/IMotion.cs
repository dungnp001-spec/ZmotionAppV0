using System;
using ZmotionAppV0.Models;

namespace ZmotionAppV0.Libraries.Motion
{
    /// <summary>
    /// Giao diện chung cho mọi loại card. Lệnh lỗi thì ném MotionException.
    /// Lớp cài đặt không cần tự khóa luồng: MotionService bảo đảm chỉ một luồng gọi vào card.
    /// </summary>
    public interface IMotion : IDisposable
    {
        //Kết nối
        void Initialize();
        bool isCheckConnect(int axis);
        /// <summary>Ghi unit, gia tốc, giảm tốc, S-curve của trục xuống card. Gọi trước mỗi lệnh chạy.</summary>
        void ApplyConfig(AxisConfig cfg);

        //Đọc trạng thái
        bool isMotionDone(int axis);
        bool isOriginDone(int axis);
        bool servoOn(int axis);
        bool isLimitPos(int axis);
        bool isLimitNeg(int axis);
        bool isAmpFault(int axis);
        double GetPosition(int axis);
        double GetSpeed(int axis);
        /// <summary>Từ trạng thái dạng bit, xem AxisStatusText.</summary>
        int GetStatus(int axis);
        int GetStopReason(int axis);

        //Điều khiển trục
        void ServoEnable(int axis, bool on);
        void AmpFaultReset(int axis);
        void Stop(int axis);
        void OriginStart(int axis);
        /// <summary>Gọi một lần khi home thành công (card bus cần xóa MPOS bằng tay).</summary>
        void OriginFinish(int axis);
        void JogPos(int axis, double vel, double acc);
        void JogNeg(int axis, double vel, double acc);
        void MoveAbs(int axis, double pos, double vel, double acc);
        void MoveRel(int axis, double distance, double vel, double acc);
    }

    public class MotionException : Exception
    {
        public int Code { get; }
        public MotionException(string message, int code = 0) : base(message) { Code = code; }
    }
}
