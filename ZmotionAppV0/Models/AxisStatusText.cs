using System.Collections.Generic;

namespace ZmotionAppV0.Models
{
    /// <summary>Giải mã AXISSTATUS / AXIS_STOPREASON (PC Programming Manual V2.1.4, trang 90).</summary>
    public static class AxisStatusText
    {
        public const int LimitPosMask = 0x10 | 0x200;   // limit cứng + limit mềm chiều dương
        public const int LimitNegMask = 0x20 | 0x400;   // limit cứng + limit mềm chiều âm
        public const int FaultMask = 0x4 | 0x8 | 0x100 | 0x40000 | 0x100000 | 0x400000;

        static readonly KeyValuePair<int, string>[] Bits =
        {
            Bit(0x2, "Cảnh báo sai lệch bám"),
            Bit(0x4, "Mất truyền thông với trục"),
            Bit(0x8, "Driver báo lỗi"),
            Bit(0x10, "Chạm limit +"),
            Bit(0x20, "Chạm limit -"),
            Bit(0x40, "Đang về gốc"),
            Bit(0x80, "Tín hiệu giữ tốc độ"),
            Bit(0x100, "Sai lệch bám quá giới hạn"),
            Bit(0x200, "Quá limit mềm +"),
            Bit(0x400, "Quá limit mềm -"),
            Bit(0x800, "Đang dừng (CANCEL)"),
            Bit(0x1000, "Tần số xung quá MAX_SPEED"),
            Bit(0x4000, "Sai tọa độ robot"),
            Bit(0x40000, "Nguồn bất thường"),
            Bit(0x100000, "Bảo vệ quá tốc độ"),
            Bit(0x200000, "Lệnh đặc biệt không kích hoạt được"),
            Bit(0x400000, "Có tín hiệu alarm"),
            Bit(0x800000, "Đang tạm dừng"),
        };

        static KeyValuePair<int, string> Bit(int mask, string text) => new KeyValuePair<int, string>(mask, text);

        /// <summary>Trả về chuỗi rỗng khi value = 0.</summary>
        public static string Decode(int value)
        {
            var parts = new List<string>();
            foreach (var b in Bits)
                if ((value & b.Key) != 0) { parts.Add(b.Value); value &= ~b.Key; }
            if (value != 0) parts.Add("Mã " + value.ToString("X") + "h");
            return string.Join(", ", parts);
        }
    }
}
