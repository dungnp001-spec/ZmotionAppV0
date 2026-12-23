namespace ZmotionAppV0.Models
{
    /// <summary>Ảnh chụp trạng thái một trục tại một lần quét.</summary>
    public class AxisState
    {
        public double Position { get; set; }
        public double Speed { get; set; }
        public int Status { get; set; }
        public int StopReason { get; set; }
        public bool Idle { get; set; }
        public bool ServoOn { get; set; }
        public bool Homed { get; set; }
        public bool LimitPos { get; set; }
        public bool LimitNeg { get; set; }
        public bool Fault { get; set; }
        public bool Jogging { get; set; }
    }
}
