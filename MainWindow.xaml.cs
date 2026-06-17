using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Management;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace IrqAnalyzer
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<IrqInfo> IrqItems { get; set; } = new();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            LoadIrqData();
        }

        private void LoadIrqData()
        {
            try
            {
                IrqItems.Clear();
                var tempList = new ObservableCollection<IrqInfo>();

               
                using (var searcher = new ManagementObjectSearcher("root\\cimv2",
                                                                   "SELECT * FROM Win32_IRQResource"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var irq = new IrqInfo
                        {
                            IRQNumber = Convert.ToUInt32(obj["IRQNumber"]),
                            DeviceDescription = obj["DeviceDescription"]?.ToString() ?? "Неизвестно",
                            Hardware = obj["Hardware"]?.ToString() ?? "",
                            Status = obj["Status"]?.ToString() ?? "",
                            Shareable = obj["Shareable"] != null && (bool)obj["Shareable"],
                            Vector = obj["Vector"] != null ? Convert.ToInt32(obj["Vector"]) : (int?)null,
                            Affinity = obj["Affinity"] != null ? Convert.ToInt32(obj["Affinity"]) : (int?)null
                        };
                        tempList.Add(irq);
                    }
                }

                
                var conflicts = tempList
                    .GroupBy(i => i.IRQNumber)
                    .Where(g => g.Count() > 1)
                    .SelectMany(g => g)
                    .ToList();

                foreach (var item in tempList)
                    item.IsConflict = conflicts.Contains(item);

                
                foreach (var item in tempList)
                    IrqItems.Add(item);

                UpdateStats();
            }
            catch (ManagementException mex)
            {
                MessageBox.Show($"Ошибка WMI: {mex.Message}\nКод: {mex.ErrorCode}\nПодробности: {mex.InnerException?.Message}",
                                "WMI Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Общая ошибка: {ex.Message}\n{ex.InnerException?.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        

        private void UpdateStats()
        {
            int total = IrqItems.Count;
            int conflictCount = IrqItems.Count(i => i.IsConflict);
            int apicCount = IrqItems.Count(i => i.InterruptType == "APIC");
            int legacyCount = total - apicCount;

            StatsText.Text = $"Всего IRQ: {total} | Конфликтов: {conflictCount} | " +
                             $"APIC: {apicCount} | Legacy PIC: {legacyCount}";
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e) => LoadIrqData();

        private void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IrqDataGrid == null) return;

            var selected = (FilterComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
            ICollectionView view = CollectionViewSource.GetDefaultView(IrqDataGrid.ItemsSource);

            if (view == null) return;

            view.Filter = item =>
            {
                var irq = item as IrqInfo;
                if (irq == null) return false;

                return selected switch
                {
                    "Все" => true,
                    "Только APIC" => irq.InterruptType == "APIC",
                    "Только Legacy PIC" => irq.InterruptType == "Legacy PIC",
                    "Только конфликты" => irq.IsConflict,
                    _ => true
                };
            };

            UpdateStats();
        }
    }
}