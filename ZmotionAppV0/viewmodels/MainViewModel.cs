using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZmotionAppV0.Models;
using ZmotionAppV0.Services;

namespace ZmotionAppV0.ViewModels
{

    public class MainViewModel : ViewModelBase
    {
        public ObservableCollection<AxisConfig> Axes { get; } = new ObservableCollection<AxisConfig>();// ObservableCollection update UI when the collection changes

        AxisConfig _selectedAxis;
        public AxisConfig SelectedAxis { get => _selectedAxis; set => Set(ref _selectedAxis, value); }

        string _status;
        public string Status { get => _status; set => Set(ref _status, value); }

        public MainViewModel()
        {
            try
            {
                foreach (var a in AxisConfigLoader.Load().Axes) Axes.Add(a);
                SelectedAxis = Axes.Count > 0 ? Axes[0] : null;
                Status = "Đã nạp " + Axes.Count + " trục.";
            }
            catch (Exception ex) { Status = "Lỗi cấu hình: " + ex.Message; }
        }
    }

}
