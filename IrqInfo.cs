using System;

namespace IrqAnalyzer
{
    public class IrqInfo
    {
        public uint IRQNumber { get; set; }
        public string DeviceDescription { get; set; } = "";
        public string Hardware { get; set; } = "";
        public string Status { get; set; } = "";
        public bool Shareable { get; set; }
        public int? Vector { get; set; }
        public int? Affinity { get; set; }

        // Вычисляемый тип прерывания
        public string InterruptType => IRQNumber < 16 ? "Legacy PIC" : "APIC";

        // Признак конфликта (заполняется после загрузки)
        public bool IsConflict { get; set; }

        // Для отображения в статусе
        public override string ToString() => $"IRQ {IRQNumber} – {DeviceDescription}";
    }
}