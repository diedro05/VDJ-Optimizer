using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace VirtualDJPerformanceOptimizer
{
    public sealed class HardwareInfo
    {
        public string CpuName { get; init; } = "Unknown Processor";
        public int LogicalThreads { get; init; } = Environment.ProcessorCount;
        public int PhysicalCores { get; init; } = Math.Max(1, Environment.ProcessorCount / 2);
        public string GpuName { get; init; } = "Standard GPU";
        public bool HasDedicatedGpu { get; init; }
        public bool IsLaptop { get; init; }
        public double TotalRamGb { get; init; }
        public double AvailableRamGb { get; init; }
        public string SystemDriveLetter { get; init; } = "C:";
        public double FreeSpaceGb { get; init; }
        public string Recommendation { get; init; } = "";
        public string RecommendedProfileName { get; init; } = "En Vivo / Cero Picos";
    }

    public static class HardwareProfiler
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_LOGICAL_PROCESSOR_INFORMATION
        {
            public UIntPtr ProcessorMask;
            public int Relationship;
            public ulong Reserved1;
            public ulong Reserved2;
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetLogicalProcessorInformation(IntPtr buffer, ref uint returnLength);

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        public static HardwareInfo Detect()
        {
            bool en = Localization.IsEnglish;
            string cpuName = GetCpuName();
            int threads = Environment.ProcessorCount;
            int cores = GetPhysicalCores(threads);
            bool isLaptop = DetectLaptop();

            (string gpuName, bool hasDedicated) = GetGpuInfo();
            (double totalRam, double availRam) = GetMemoryInfo();

            string sysDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";
            double freeGb = 0;
            try
            {
                var di = new DriveInfo(sysDrive);
                if (di.IsReady)
                    freeGb = di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            }
            catch { }

            int score = 0;
            if (threads >= 16) score += 3; else if (threads >= 8) score += 2; else if (threads >= 6) score += 1;
            if (totalRam >= 15.0) score += 2; else if (totalRam >= 7.5) score += 1;
            if (hasDedicated) score += 2;
            if (!isLaptop) score += 1;

            string recProfile;
            string rec;

            if (en)
            {
                string gpuTxt = hasDedicated ? "dedicated GPU" : "integrated GPU";
                string kindTxt = isLaptop ? "laptop" : "desktop PC";
                string specsLine = $"Your system: {threads} threads, {totalRam:0.#} GB RAM, {gpuTxt}, {kindTxt}.";

                if (score >= 7)
                {
                    recProfile = "Equilibrado / Stream";
                    rec = "Recommended profile for your PC: 'Balanced / Stream' (50% of threads).\n" +
                          specsLine + "\n" +
                          "You have plenty of headroom for on-demand Stems while mixing or streaming. For zero risks at an important live gig use 'Live / Zero Spikes' (25%); save 'Batch Preparation' (75%) and 'Maximum Quality' (100%) for before or after your set.";
                }
                else if (score >= 4)
                {
                    recProfile = "En Vivo / Cero Picos";
                    rec = "Recommended profile for your PC: 'Live / Zero Spikes' (25% of threads).\n" +
                          specsLine + "\n" +
                          "Your system has moderate headroom: keep Stems restricted to pre-prepared tracks. Use 'Batch Preparation' (75%) before your gig to pre-compute them." +
                          (isLaptop ? "\nOn a laptop, watch thermals and keep the charger plugged in during your set." : "");
                }
                else
                {
                    recProfile = "En Vivo / Cero Picos";
                    rec = "Recommended profile for your PC: 'Live / Zero Spikes' (25% of threads).\n" +
                          specsLine + "\n" +
                          "Your hardware is modest: avoid real-time Stems as well as 'Batch Preparation' (75%) and 'Maximum Quality' (100%) during live sets.";
                }

                if (availRam > 0 && availRam < 4.0)
                    rec += $"\nNote: only {availRam:0.#} GB of free RAM right now. Close background apps or lower the RAM preload limit.";
            }
            else
            {
                string gpuTxt = hasDedicated ? "GPU dedicada" : "GPU integrada";
                string kindTxt = isLaptop ? "laptop" : "PC de escritorio";
                string specsLine = $"Tu equipo: {threads} hilos, {totalRam:0.#} GB de RAM, {gpuTxt}, {kindTxt}.";

                if (score >= 7)
                {
                    recProfile = "Equilibrado / Stream";
                    rec = "Perfil recomendado para tu equipo: 'Equilibrado / Stream' (50% de los hilos).\n" +
                          specsLine + "\n" +
                          "Tienes margen de sobra para Stems bajo demanda mientras mezclas o transmites. Si prefieres cero riesgos en un evento importante usa 'En Vivo / Cero Picos' (25%); 'Preparación Batch' (75%) y 'Calidad Máxima' (100%) déjalos para antes o después de la sesión.";
                }
                else if (score >= 4)
                {
                    recProfile = "En Vivo / Cero Picos";
                    rec = "Perfil recomendado para tu equipo: 'En Vivo / Cero Picos' (25% de los hilos).\n" +
                          specsLine + "\n" +
                          "Tu equipo tiene margen medio: conviene dejar los Stems solo en pistas preparadas. Usa 'Preparación Batch' (75%) antes de tu sesión para precalcularlos." +
                          (isLaptop ? "\nEn laptop, cuida la temperatura y conecta el cargador durante la sesión." : "");
                }
                else
                {
                    recProfile = "En Vivo / Cero Picos";
                    rec = "Perfil recomendado para tu equipo: 'En Vivo / Cero Picos' (25% de los hilos).\n" +
                          specsLine + "\n" +
                          "Tu equipo es modesto: evita los Stems en tiempo real y los perfiles 'Preparación Batch' (75%) y 'Calidad Máxima' (100%) durante una sesión en vivo.";
                }

                if (availRam > 0 && availRam < 4.0)
                    rec += $"\nOjo: ahora mismo solo hay {availRam:0.#} GB de RAM libres. Cierra otras apps o baja el límite de precarga en RAM.";
            }

            return new HardwareInfo
            {
                CpuName = cpuName,
                LogicalThreads = threads,
                PhysicalCores = cores,
                GpuName = gpuName,
                HasDedicatedGpu = hasDedicated,
                IsLaptop = isLaptop,
                TotalRamGb = totalRam,
                AvailableRamGb = availRam,
                SystemDriveLetter = sysDrive.TrimEnd('\\'),
                FreeSpaceGb = freeGb,
                Recommendation = rec,
                RecommendedProfileName = recProfile
            };
        }

        private static int GetPhysicalCores(int logicalThreads)
        {
            int fallback = Math.Max(1, logicalThreads / 2);
            try
            {
                uint len = 0;
                GetLogicalProcessorInformation(IntPtr.Zero, ref len);
                if (len == 0) return fallback;

                IntPtr buf = Marshal.AllocHGlobal((int)len);
                try
                {
                    if (!GetLogicalProcessorInformation(buf, ref len)) return fallback;

                    int size = Marshal.SizeOf<SYSTEM_LOGICAL_PROCESSOR_INFORMATION>();
                    int count = (int)len / size;
                    int cores = 0;
                    for (int i = 0; i < count; i++)
                    {
                        var info = Marshal.PtrToStructure<SYSTEM_LOGICAL_PROCESSOR_INFORMATION>(IntPtr.Add(buf, i * size));
                        if (info.Relationship == 0) cores++;
                    }
                    return cores > 0 ? cores : fallback;
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
            catch { return fallback; }
        }

        private static bool DetectLaptop()
        {
            try
            {
                var st = System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus;
                return !st.HasFlag(System.Windows.Forms.BatteryChargeStatus.NoSystemBattery);
            }
            catch { return false; }
        }

        private static string GetCpuName()
        {
            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                string? name = key?.GetValue("ProcessorNameString")?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(name))
                    return name;
            }
            catch { }
            return Localization.IsEnglish
                ? $"Processor ({Environment.ProcessorCount} threads)"
                : $"Procesador ({Environment.ProcessorCount} hilos)";
        }

        private static (string Name, bool Dedicated) GetGpuInfo()
        {
            string fallback = Localization.IsEnglish ? "Integrated Graphics" : "Gráficos integrados";
            try
            {
                const string classPath = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
                using RegistryKey? baseKey = Registry.LocalMachine.OpenSubKey(classPath);
                if (baseKey != null)
                {
                    foreach (string subName in baseKey.GetSubKeyNames())
                    {
                        if (!int.TryParse(subName, out _))
                            continue;

                        using RegistryKey? sub = baseKey.OpenSubKey(subName);
                        string? desc = sub?.GetValue("DriverDesc")?.ToString()?.Trim();
                        if (string.IsNullOrWhiteSpace(desc))
                            continue;

                        if (desc.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                            desc.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
                            desc.Contains("Quadro", StringComparison.OrdinalIgnoreCase) ||
                            desc.Contains("Radeon RX", StringComparison.OrdinalIgnoreCase) ||
                            desc.Contains("Radeon Pro", StringComparison.OrdinalIgnoreCase) ||
                            desc.Contains("Arc ", StringComparison.OrdinalIgnoreCase))
                        {
                            return (desc, true);
                        }

                        fallback = desc;
                    }
                }
            }
            catch { }
            return (fallback, false);
        }

        private static (double TotalGb, double AvailGb) GetMemoryInfo()
        {
            try
            {
                var mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem))
                {
                    double total = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    double avail = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                    return (Math.Round(total, 1), Math.Round(avail, 1));
                }
            }
            catch { }
            return (16.0, 8.0);
        }
    }
}
