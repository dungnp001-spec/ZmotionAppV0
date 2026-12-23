using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZmotionAppV0.Models;
namespace ZmotionAppV0.Services
{
    public class AxisConfigLoader
    {
        public static string DefaultPath =>Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "Axes.json");

        public static AxesFile Load(string path = null)
        {
            path = path ?? DefaultPath;//path là null thì gán DafaultPath vào path
            if (!File.Exists(path))
                throw new FileNotFoundException("Không tìm thấy file cấu hình trục: " + path);

            string text = File.ReadAllText(path);
            var file = JsonConvert.DeserializeObject<AxesFile>(text);
            if (file == null || file.Axes.Count == 0)
                throw new InvalidDataException("File cấu hình không có trục nào.");
            return file;
        }

    }
}
