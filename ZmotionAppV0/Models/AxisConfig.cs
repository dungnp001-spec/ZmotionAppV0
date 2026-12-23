using System.Collections.Generic;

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

        /// <summary>Bản sao để gửi sang luồng điều khiển, không bị giao diện sửa giữa chừng.</summary>
        public AxisConfig Clone()
        {
            var c = (AxisConfig)MemberwiseClone();
            c.Home = Home.Clone();
            return c;
        }

        /// <summary>Trả về mô tả lỗi, hoặc null nếu hợp lệ.</summary>
        public string Validate()
        {
            if (!(Unit > 0)) return "UNIT phải lớn hơn 0.";
            if (!(VelMax > 0)) return "velMax phải lớn hơn 0.";
            if (!(Acc > 0) || !(Dec > 0)) return "Gia tốc và giảm tốc phải lớn hơn 0.";
            if (SRampMs < 0) return "sRampMs không được âm.";
            if (!InRange(VelRun)) return "Tốc độ chạy phải lớn hơn 0 và không quá " + VelMax + ".";
            if (!InRange(VelJog)) return "Tốc độ Jog phải lớn hơn 0 và không quá " + VelMax + ".";
            return null;
        }

        /// <summary>Kiểm tra riêng phần home, chỉ cần khi về gốc.</summary>
        public string ValidateHome()
        {
            if (Home.Type == HomeType.None) return "Chưa khai báo home.type (Bus hoặc Controller) trong Axes.json.";
            if (Home.Mode < 1) return "Home Mode phải từ 1 trở lên.";
            if (!InRange(Home.VelHome) || !InRange(Home.VelCreep)) return "Tốc độ home phải lớn hơn 0 và không quá " + VelMax + ".";
            if (!(Home.Acc > 0)) return "Gia tốc home phải lớn hơn 0.";
            return null;
        }

        bool InRange(double v) => v > 0 && v <= VelMax;
    }

    public class AxesFile
    {
        public int Version { get; set; } // thuộc tính Version của tệp cấu hình trục
        public List<AxisConfig> Axes { get; set; } = new List<AxisConfig>(); // danh sách các cấu hình trục
    }

    public enum HomeType
    {
        None = 0,
        /// <summary>Driver tự về gốc (ZAux_BusCmd_Datum): cảm biến nối vào driver, Mode theo tài liệu driver.</summary>
        Bus,
        /// <summary>Card điều khiển về gốc (ZAux_Direct_Single_Datum): cảm biến nối vào card, Mode theo tài liệu Zmotion.</summary>
        Controller
    }

    public class HomeConfig
    {
        public HomeType Type { get; set; }
        public int Mode { get; set; }
        public double VelHome { get; set; }
        public double VelCreep { get; set; }
        public double Acc { get; set; }
        public HomeConfig Clone() => (HomeConfig)MemberwiseClone();
    }
}
