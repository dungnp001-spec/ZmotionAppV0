using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZmotionAppV0.Models
{
    public class AxisConfig
    {
        public string Name { get; set; }
        public int AxisNo { get; set; }
        public int Node { get; set; }
        public double Unit { get; set; }
        public double VelMax { get; set; }
        public double VelRun { get; set; }
        public double Acc { get; set; }
        public double Dec { get; set; }
        public int SRampMs { get; set; }
        public double VelJog { get; set; }
        public HomeConfig Home { get; set; } = new HomeConfig();
        public int MoveTimeoutMs { get; set; }
    }
    public class AxesFile
    {
        public int Version { get; set; } // thuộc tính Version của tệp cấu hình trục
        public List<AxisConfig> Axes { get; set; } = new List<AxisConfig>(); // danh sách các cấu hình trục
    }
    public class HomeConfig
    {
        public int Mode { get; set; }
        public double VelHome { get; set; }
        public double VelCreep { get; set; }
        public double Acc { get; set; }
    }
}
