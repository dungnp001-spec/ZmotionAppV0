using cszmcaux;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using ZmotionAppV0.Libraries.Motion.Zmotion;

namespace ZmotionAppV0.Libraries.Motion.Zmotion
{
    public class ZM_Motion : IMotion
    {
        IntPtr handle = IntPtr.Zero;
        public void Initialize()
        {
            int ret;
            try {
                ret = zmcaux.ZAux_FastOpen(5,"LOCAL1",1000, out handle);
            }
            catch (Exception ex)
            {
                handle = IntPtr.Zero;
                throw new Exception("Initialize Motion Error: " + ex.Message,ex);
            }
            if (ret != 0 || handle == IntPtr.Zero)
            {
                handle = IntPtr.Zero;
                throw new InvalidOperationException("Initialize Motion Error: card trả mã lỗi " + ret);
            }
        }
        public void AmpFaultReset(int axis)
        {
            throw new NotImplementedException();
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public double GetPosition(int axis)
        {
            throw new NotImplementedException();
        }

        public bool isAmpFault(int axis)
        {
            throw new NotImplementedException();
        }

        public bool isCheckConnect(int axis)
        {
            throw new NotImplementedException();
        }

        public bool isLimitNeg(int axis)
        {
            throw new NotImplementedException();
        }

        public bool isLimitPos(int axis)
        {
            throw new NotImplementedException();
        }

        public bool isMotionDone(int axis)
        {
            throw new NotImplementedException();
        }

        public bool isOriginDone(int axis)
        {
            throw new NotImplementedException();
        }

        public void JogNeg(int axis, double vel, double acc)
        {
            throw new NotImplementedException();
        }

        public void JogPos(int axis, double vel, double acc)
        {
            throw new NotImplementedException();
        }

        public void MoveAbs(int axis, double pos, double vel, double acc)
        {
            throw new NotImplementedException();
        }

        public void MoveRel(int axis, double pos, double vel, double acc)
        {
            throw new NotImplementedException();
        }

        public void OriginStart(int axis)
        {
            throw new NotImplementedException();
        }

        public void ServoEnable(int axis)
        {
            throw new NotImplementedException();
        }

        public bool servoOn(int axis)
        {
            throw new NotImplementedException();
        }

        public void Stop(int axis)
        {
            throw new NotImplementedException();
        }
    }
}
