using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

namespace ZmotionAppV0.Libraries.Motion
{
    public interface IMotion : IDisposable
    {
        //kết nối 
        void Initialize();
        bool isCheckConnect(int axis);

        //Đọc trạng thái
        bool isMotionDone(int axis);
        bool isOriginDone(int axis);
        bool servoOn(int axis);
        bool isLimitPos(int axis);
        bool isLimitNeg(int axis);
        bool isAmpFault(int axis);
        double GetPosition(int axis);


        //Điều khiển trục
        void ServoEnable(int axis);
        void AmpFaultReset(int axis);
        void Stop(int axis);
        void OriginStart(int axis);
        void JogPos(int axis, double vel, double acc);
        void JogNeg(int axis, double vel, double acc);
        void MoveAbs(int axis, double pos, double vel, double acc);
        void MoveRel(int axis, double pos, double vel, double acc);

    }
}
