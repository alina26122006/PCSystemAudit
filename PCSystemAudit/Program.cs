using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Text;
using System.IO;
using System.Text.Json;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace PCSystemAudit
{
    // Классы для JSON сериализации
    public class SystemAuditReport
    {
        public DateTime ScanTime { get; set; }
        public string ComputerName { get; set; }
        public string DomainUser { get; set; }
        public string WindowsVersion { get; set; }
        public SystemIdentifiers SystemIds { get; set; }
        public List<NetworkAdapterInfo> NetworkAdapters { get; set; }
        public List<PhysicalDiskInfo> PhysicalDisks { get; set; }
        public MotherboardInfo Motherboard { get; set; }
        public CPUInfo CPU { get; set; }
        public RAMInfo RAM { get; set; }
        public List<GPUInfo> GPUs { get; set; }
        public List<MonitorInfo> Monitors { get; set; }
        public List<PrinterInfo> Printers { get; set; }
    }

    public class SystemIdentifiers
    {
        public string ComputerName { get; set; }
        public string SystemUUID { get; set; }
        public string BIOSSerial { get; set; }
    }

    public class NetworkAdapterInfo
    {
        public string Name { get; set; }
        public string MACAddress { get; set; }
        public string IPv4Address { get; set; }
        public string Status { get; set; }
    }

    public class PhysicalDiskInfo
    {
        public string Model { get; set; }
        public double SizeGB { get; set; }
        public string SerialNumber { get; set; }
    }

    public class MotherboardInfo
    {
        public string Manufacturer { get; set; }
        public string Product { get; set; }
        public string Serial { get; set; }
    }

    public class CPUInfo
    {
        public string Name { get; set; }
        public string ProcessorId { get; set; }
        public int Cores { get; set; }
        public int Threads { get; set; }
    }

    public class RAMInfo
    {
        public int TotalSlots { get; set; }
        public int UsedSlots { get; set; }
        public double TotalRAMGB { get; set; }
        public List<RAMModule> Modules { get; set; }
    }

    public class RAMModule
    {
        public double CapacityGB { get; set; }
        public string SpeedMHz { get; set; }
        public string PartNumber { get; set; }
    }

    public class GPUInfo
    {
        public string Name { get; set; }
        public double AdapterRAMGB { get; set; }
        public string DriverVersion { get; set; }
        public string DriverDate { get; set; }
        public string Resolution { get; set; }
        public string RefreshRate { get; set; }
        public string VideoMode { get; set; }
        public string PNDeviceID { get; set; }
    }

    public class MonitorInfo
    {
        public int Number { get; set; }
        public string ManufacturerCode { get; set; }
        public string ModelName { get; set; }
        public string SerialNumber { get; set; }
        public string InstanceName { get; set; }
        public int? HorizontalSizeCm { get; set; }
        public int? VerticalSizeCm { get; set; }
        public double? DiagonalInches { get; set; }
        public string ConnectionPort { get; set; }
        public int? WeekOfManufacture { get; set; }
        public int? YearOfManufacture { get; set; }
        public string EDIDHex { get; set; }
    }

    public class PrinterInfo
    {
        public string Name { get; set; }
        public string Status { get; set; }
        public DateTime? LastPrintTime { get; set; }
        public string PortName { get; set; }
        public string ConnectionType { get; set; }
        public string IPAddress { get; set; }
        public string MACAddress { get; set; }
        public string LinkStatus { get; set; }
    }

    class Program
    {
        private static readonly string serverUrl = "https://lukewarm-handsfree-puppet.ngrok-free.dev/api/ComputerAudit/audit";

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("========== SYSTEM AUDIT REPORT ==========\n");
            Console.WriteLine("Сбор информации о системе...");

            try
            {
                // Собираем данные
                var report = new SystemAuditReport
                {
                    ScanTime = DateTime.Now,
                    ComputerName = Environment.MachineName,
                    SystemIds = GetSystemIdentifiers(),
                    NetworkAdapters = GetNetworkAdapters(),
                    PhysicalDisks = GetPhysicalDisks(),
                    Motherboard = GetMotherboardInfo(),
                    CPU = GetCPUInfo(),
                    RAM = GetRAMInfo(),
                    GPUs = GetGPUInfo(),
                    Monitors = GetMonitorInfo(),
                    Printers = GetPrintersInfo(),
                    DomainUser = System.Security.Principal.WindowsIdentity.GetCurrent().Name,
                    WindowsVersion = GetWindowsVersion()
                };

                // Сохраняем локально для истории
                string jsonFileName = $"SystemAudit_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.json";
                SaveToJson(report, jsonFileName);

                // Отправляем на сервер
                await SendToServer(report);

                // Выводим информацию в консоль
                DisplayReport(report);

                Console.WriteLine($"\n\nОтчет сохранен локально в: {jsonFileName}");
                Console.WriteLine("========== END OF AUDIT REPORT ==========");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        static async Task SendToServer(SystemAuditReport report)
        {
            Console.WriteLine($"\nОтправка данных на сервер: {serverUrl}");

            try
            {
                using (var handler = new HttpClientHandler())
                {
                    // Отключаем проверку сертификата (только для тестирования с ngrok!)
                    handler.ServerCertificateCustomValidationCallback =
                        (message, cert, chain, errors) => true;

                    using (var client = new HttpClient(handler))
                    {
                        var options = new JsonSerializerOptions
                        {
                            WriteIndented = false,
                            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                        };

                        string jsonString = JsonSerializer.Serialize(report, options);
                        var content = new StringContent(jsonString, Encoding.UTF8, "application/json");

                        HttpResponseMessage response = await client.PostAsync(serverUrl, content);

                        if (response.IsSuccessStatusCode)
                        {
                            string responseBody = await response.Content.ReadAsStringAsync();
                            Console.WriteLine($"✅ Данные успешно отправлены!");
                            Console.WriteLine($"Ответ сервера: {responseBody}");
                        }
                        else
                        {
                            Console.WriteLine($"❌ Ошибка при отправке: {response.StatusCode}");
                            string errorBody = await response.Content.ReadAsStringAsync();
                            Console.WriteLine($"Детали: {errorBody}");
                        }
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"❌ Не удалось подключиться к серверу: {ex.Message}");
                Console.WriteLine("Проверьте доступность сервера и интернет-соединение.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка при отправке: {ex.Message}");
            }
        }
        static string GetWindowsVersion()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem"))
                {
                    foreach (ManagementObject os in searcher.Get())
                    {
                        return $"{os["Caption"]} {os["Version"]}";
                    }
                }
            }
            catch { }
            return "Unknown";
        }

        static void SaveToJson(SystemAuditReport report, string fileName)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                string jsonString = JsonSerializer.Serialize(report, options);
                File.WriteAllText(fileName, jsonString, Encoding.UTF8);
                Console.WriteLine($"JSON файл успешно создан: {fileName}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при сохранении JSON: {ex.Message}");
            }
        }

        static void DisplayReport(SystemAuditReport report)
        {
            // Системные идентификаторы
            Console.WriteLine("\n--- System Identifiers ---");
            Console.WriteLine($"Computer Name:       {report.ComputerName}");
            Console.WriteLine($"Domain User:         {report.DomainUser}");
            Console.WriteLine($"Windows Version:     {report.WindowsVersion}");
            Console.WriteLine($"System UUID:         {report.SystemIds?.SystemUUID}");
            Console.WriteLine($"BIOS Serial:         {report.SystemIds?.BIOSSerial}");

            // Сетевые адаптеры
            Console.WriteLine("\n--- Network Adapters (MAC & IP) ---");
            if (report.NetworkAdapters != null)
            {
                foreach (var adapter in report.NetworkAdapters)
                {
                    Console.WriteLine($"Adapter: {adapter.Name}");
                    Console.WriteLine($"  MAC Address:       {adapter.MACAddress}");
                    Console.WriteLine($"  IPv4 Address:      {adapter.IPv4Address}");
                    Console.WriteLine($"  Status:            {adapter.Status}");
                    Console.WriteLine();
                }
            }

            // Физические диски
            Console.WriteLine("--- Physical Disks ---");
            if (report.PhysicalDisks != null)
            {
                foreach (var disk in report.PhysicalDisks)
                {
                    Console.WriteLine($"Model: {disk.Model} | Size: {disk.SizeGB:F2} GB | Serial: {disk.SerialNumber}");
                }
            }

            // Материнская плата
            if (report.Motherboard != null)
            {
                Console.WriteLine("\n--- Motherboard ---");
                Console.WriteLine($"Manufacturer:        {report.Motherboard.Manufacturer}");
                Console.WriteLine($"Product:             {report.Motherboard.Product}");
                Console.WriteLine($"Serial:              {report.Motherboard.Serial}");
            }

            // Процессор
            if (report.CPU != null)
            {
                Console.WriteLine("\n--- Processor (CPU) ---");
                Console.WriteLine($"Name:                {report.CPU.Name}");
                Console.WriteLine($"ProcessorId:         {report.CPU.ProcessorId}");
                Console.WriteLine($"Cores/Threads:       {report.CPU.Cores}/{report.CPU.Threads}");
            }

            // Оперативная память
            if (report.RAM != null)
            {
                Console.WriteLine("\n--- Memory (RAM) ---");
                Console.WriteLine($"Slots Total/Used:    {report.RAM.TotalSlots} / {report.RAM.UsedSlots}");
                if (report.RAM.Modules != null)
                {
                    foreach (var module in report.RAM.Modules)
                    {
                        Console.WriteLine($"  -> {module.CapacityGB}GB {module.SpeedMHz}MHz | Part: {module.PartNumber}");
                    }
                }
                Console.WriteLine($"Total RAM:           {report.RAM.TotalRAMGB} GB");
            }

            // Видеокарты и мониторы
            Console.WriteLine("\n========== VIDEO & MONITORS (Extended) ==========");
            if (report.GPUs != null)
            {
                foreach (var gpu in report.GPUs)
                {
                    Console.WriteLine($"\nGPU:                 {gpu.Name}");
                    Console.WriteLine($"  Adapter RAM:       {gpu.AdapterRAMGB} GB");
                    Console.WriteLine($"  Driver Version:    {gpu.DriverVersion}");
                    Console.WriteLine($"  Driver Date:       {gpu.DriverDate}");
                    Console.WriteLine($"  Resolution:        {gpu.Resolution}");
                    Console.WriteLine($"  Refresh Rate:      {gpu.RefreshRate} Hz");
                    Console.WriteLine($"  Video Mode:        {gpu.VideoMode}");
                    Console.WriteLine($"  PNP Device ID:     {gpu.PNDeviceID}");
                }
            }

            Console.WriteLine($"\nОбнаружено мониторов: {report.Monitors?.Count ?? 0}");
            if (report.Monitors != null)
            {
                foreach (var monitor in report.Monitors)
                {
                    Console.WriteLine($"\n╔══════════════════════════════════════════════╗");
                    Console.WriteLine($"║  MONITOR #{monitor.Number}: {monitor.ModelName}");
                    Console.WriteLine($"╚══════════════════════════════════════════════╝");
                    Console.WriteLine($"Manufacturer Code:   {monitor.ManufacturerCode}");
                    Console.WriteLine($"Model Name (EDID):   {monitor.ModelName}");
                    Console.WriteLine($"Serial Number:       {monitor.SerialNumber}");
                    Console.WriteLine($"Instance Name:       {monitor.InstanceName}");
                    if (monitor.HorizontalSizeCm.HasValue && monitor.VerticalSizeCm.HasValue)
                    {
                        Console.WriteLine($"Panel Size:          {monitor.HorizontalSizeCm} x {monitor.VerticalSizeCm} cm");
                        Console.WriteLine($"Diagonal:            ~{monitor.DiagonalInches:F0} inches");
                    }
                    Console.WriteLine($"Connection Port:     {monitor.ConnectionPort}");
                    if (monitor.WeekOfManufacture.HasValue && monitor.YearOfManufacture.HasValue)
                    {
                        Console.WriteLine($"Manufacture Date:    Week {monitor.WeekOfManufacture}, {monitor.YearOfManufacture}");
                    }
                }
            }

            // Принтеры
            Console.WriteLine("\n========== PRINT HISTORY & NETWORK AUDIT ==========");
            if (report.Printers != null)
            {
                foreach (var printer in report.Printers)
                {
                    Console.WriteLine("------------------------------------------------------------");
                    Console.WriteLine($"ПРИНТЕР:             {printer.Name}");
                    Console.WriteLine($"Статус очереди:      {printer.Status}");
                    Console.WriteLine($"Последняя печать:    {printer.LastPrintTime?.ToString("dd/MM/yyyy HH:mm:ss") ?? "Неизвестно"}");
                    Console.WriteLine($"Порт системы:        {printer.PortName}");
                    Console.WriteLine($"Тип подключения:     {printer.ConnectionType}");
                    if (!string.IsNullOrEmpty(printer.IPAddress))
                        Console.WriteLine($"Сетевой IP-адрес:    {printer.IPAddress}");
                    if (!string.IsNullOrEmpty(printer.MACAddress))
                        Console.WriteLine($"MAC-адрес:           {printer.MACAddress}");
                    if (!string.IsNullOrEmpty(printer.LinkStatus))
                        Console.WriteLine($"Состояние линка:     {printer.LinkStatus}");
                }
            }
        }

        static SystemIdentifiers GetSystemIdentifiers()
        {
            var ids = new SystemIdentifiers();

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        ids.ComputerName = obj["Name"]?.ToString();
                    }
                }

                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystemProduct"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        ids.SystemUUID = obj["UUID"]?.ToString();
                    }
                }

                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BIOS"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        ids.BIOSSerial = obj["SerialNumber"]?.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting system identifiers: {ex.Message}");
            }

            return ids;
        }

        static List<NetworkAdapterInfo> GetNetworkAdapters()
        {
            var adapters = new List<NetworkAdapterInfo>();

            try
            {
                var netAdapters = NetworkInterface.GetAllNetworkInterfaces();
                foreach (var adapter in netAdapters)
                {
                    if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    var adapterInfo = new NetworkAdapterInfo
                    {
                        Name = adapter.Name,
                        MACAddress = FormatMAC(adapter.GetPhysicalAddress()),
                        Status = adapter.OperationalStatus == OperationalStatus.Up ? "Up" : "Disconnected"
                    };

                    var ipProps = adapter.GetIPProperties();
                    var ipv4 = ipProps.UnicastAddresses.FirstOrDefault(ip => ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                    adapterInfo.IPv4Address = ipv4?.Address.ToString() ?? "N/A";

                    adapters.Add(adapterInfo);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting network adapters: {ex.Message}");
            }

            return adapters;
        }

        static string FormatMAC(PhysicalAddress mac)
        {
            if (mac == null || mac.ToString() == "")
                return "No MAC";

            string macStr = mac.ToString();
            if (macStr.Length >= 12)
            {
                return string.Join("-", Enumerable.Range(0, 6).Select(i => macStr.Substring(i * 2, 2)));
            }
            return macStr;
        }

        static List<PhysicalDiskInfo> GetPhysicalDisks()
        {
            var disks = new List<PhysicalDiskInfo>();

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive"))
                {
                    foreach (ManagementObject disk in searcher.Get())
                    {
                        disks.Add(new PhysicalDiskInfo
                        {
                            Model = disk["Model"]?.ToString() ?? "Unknown",
                            SizeGB = Convert.ToInt64(disk["Size"]) / (1024.0 * 1024 * 1024),
                            SerialNumber = disk["SerialNumber"]?.ToString() ?? "N/A"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting physical disks: {ex.Message}");
            }

            return disks;
        }

        static MotherboardInfo GetMotherboardInfo()
        {
            var motherboard = new MotherboardInfo();

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard"))
                {
                    foreach (ManagementObject board in searcher.Get())
                    {
                        motherboard.Manufacturer = board["Manufacturer"]?.ToString();
                        motherboard.Product = board["Product"]?.ToString();
                        motherboard.Serial = board["SerialNumber"]?.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting motherboard info: {ex.Message}");
            }

            return motherboard;
        }

        static CPUInfo GetCPUInfo()
        {
            var cpu = new CPUInfo();

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                {
                    foreach (ManagementObject cpuObj in searcher.Get())
                    {
                        cpu.Name = cpuObj["Name"]?.ToString();
                        cpu.ProcessorId = cpuObj["ProcessorId"]?.ToString();
                        cpu.Cores = Convert.ToInt32(cpuObj["NumberOfCores"] ?? 0);
                        cpu.Threads = Convert.ToInt32(cpuObj["NumberOfLogicalProcessors"] ?? 0);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting CPU info: {ex.Message}");
            }

            return cpu;
        }

        static RAMInfo GetRAMInfo()
        {
            var ram = new RAMInfo { Modules = new List<RAMModule>() };

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject cs in searcher.Get())
                    {
                        ram.TotalRAMGB = Convert.ToInt64(cs["TotalPhysicalMemory"]) / (1024.0 * 1024 * 1024);
                    }
                }

                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject mem in searcher.Get())
                    {
                        ram.TotalSlots++;
                        ram.UsedSlots++;
                        ram.Modules.Add(new RAMModule
                        {
                            CapacityGB = Convert.ToInt64(mem["Capacity"]) / (1024.0 * 1024 * 1024),
                            SpeedMHz = mem["Speed"]?.ToString() ?? "Unknown",
                            PartNumber = mem["PartNumber"]?.ToString() ?? "Unknown"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting RAM info: {ex.Message}");
            }

            return ram;
        }

        static List<GPUInfo> GetGPUInfo()
        {
            var gpus = new List<GPUInfo>();

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController"))
                {
                    foreach (ManagementObject gpu in searcher.Get())
                    {
                        double ram = 0;
                        if (gpu["AdapterRAM"] != null && gpu["AdapterRAM"].ToString() != "")
                        {
                            ram = Convert.ToInt64(gpu["AdapterRAM"]) / (1024.0 * 1024 * 1024);
                        }

                        gpus.Add(new GPUInfo
                        {
                            Name = gpu["Name"]?.ToString(),
                            AdapterRAMGB = ram,
                            DriverVersion = gpu["DriverVersion"]?.ToString(),
                            DriverDate = gpu["DriverDate"]?.ToString(),
                            Resolution = $"{gpu["CurrentHorizontalResolution"]}x{gpu["CurrentVerticalResolution"]}",
                            RefreshRate = gpu["CurrentRefreshRate"]?.ToString() ?? "N/A",
                            VideoMode = gpu["VideoModeDescription"]?.ToString(),
                            PNDeviceID = gpu["PNPDeviceID"]?.ToString()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting GPU info: {ex.Message}");
            }

            return gpus;
        }

        static List<MonitorInfo> GetMonitorInfo()
        {
            var monitors = new List<MonitorInfo>();

            try
            {
                ManagementScope scope = new ManagementScope(@"\\.\ROOT\wmi");
                scope.Connect();

                int monitorCount = 0;
                using (var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM WmiMonitorID WHERE Active=TRUE")))
                {
                    foreach (ManagementObject monitor in searcher.Get())
                    {
                        monitorCount++;
                        var monitorInfo = new MonitorInfo
                        {
                            Number = monitorCount,
                            ManufacturerCode = GetString(monitor["ManufacturerName"]),
                            ModelName = GetString(monitor["UserFriendlyName"]),
                            SerialNumber = GetString(monitor["SerialNumberID"]),
                            InstanceName = GetString(monitor["InstanceName"]),
                            WeekOfManufacture = monitor["WeekOfManufacture"] != null ? Convert.ToInt32(monitor["WeekOfManufacture"]) : (int?)null,
                            YearOfManufacture = monitor["YearOfManufacture"] != null ? Convert.ToInt32(monitor["YearOfManufacture"]) : (int?)null
                        };

                        if (monitor["MaxHorizontalImageSize"] != null && monitor["MaxVerticalImageSize"] != null)
                        {
                            int horSize = Convert.ToInt32(monitor["MaxHorizontalImageSize"]);
                            int verSize = Convert.ToInt32(monitor["MaxVerticalImageSize"]);
                            if (horSize > 0 && verSize > 0)
                            {
                                monitorInfo.HorizontalSizeCm = horSize;
                                monitorInfo.VerticalSizeCm = verSize;
                                monitorInfo.DiagonalInches = Math.Sqrt(horSize * horSize + verSize * verSize) / 2.54;
                            }
                        }

                        monitors.Add(monitorInfo);
                    }
                }

                // Получаем EDID и порт подключения
                GetEDIDAndPortInfo(scope, monitors);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting monitor info: {ex.Message}");
            }

            return monitors;
        }

        static void GetEDIDAndPortInfo(ManagementScope scope, List<MonitorInfo> monitors)
        {
            try
            {
                int monitorIndex = 0;
                using (var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM WmiMonitorDescriptor")))
                {
                    foreach (ManagementObject descriptor in searcher.Get())
                    {
                        if (monitorIndex < monitors.Count)
                        {
                            byte[] edid = descriptor["Content"] as byte[];
                            if (edid != null && edid.Length > 0)
                            {
                                StringBuilder hexBuilder = new StringBuilder();
                                for (int i = 0; i < Math.Min(edid.Length, 128); i++)
                                {
                                    hexBuilder.Append($"{edid[i]:X2} ");
                                    if ((i + 1) % 16 == 0 && i < 127)
                                        hexBuilder.Append("\n  ");
                                }
                                monitors[monitorIndex].EDIDHex = hexBuilder.ToString();
                                monitors[monitorIndex].ConnectionPort = DetermineConnectionPort(edid);
                            }
                        }
                        monitorIndex++;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting EDID: {ex.Message}");
            }
        }

        static string DetermineConnectionPort(byte[] edid)
        {
            // Упрощенное определение порта по EDID
            if (edid != null && edid.Length > 0x14)
            {
                return "Unknown";
            }
            return "Unknown";
        }

        static List<PrinterInfo> GetPrintersInfo()
        {
            var printers = new List<PrinterInfo>();

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Printer"))
                {
                    foreach (ManagementObject printer in searcher.Get())
                    {
                        string printerName = printer["Name"]?.ToString() ?? "";
                        string portName = printer["PortName"]?.ToString() ?? "";
                        string connectionType = "Unknown";
                        string ipAddress = "";

                        if (portName.Contains("."))
                        {
                            connectionType = "Standard TCP/IP";
                            ipAddress = portName;
                        }
                        else if (portName.Contains("WSD"))
                        {
                            connectionType = "WSD (Web Services for Devices)";
                        }
                        else if (portName.Contains("USB"))
                        {
                            connectionType = "USB";
                        }
                        else
                        {
                            connectionType = portName;
                        }

                        DateTime? lastPrintTime = null;
                        if (printer["LastPrintTime"] != null)
                        {
                            DateTime.TryParse(printer["LastPrintTime"].ToString(), out DateTime dt);
                            if (dt > DateTime.MinValue)
                                lastPrintTime = dt;
                        }

                        printers.Add(new PrinterInfo
                        {
                            Name = printerName,
                            Status = printer["WorkOffline"]?.ToString() == "True" ? "Автономно" : "Установлен",
                            LastPrintTime = lastPrintTime,
                            PortName = portName,
                            ConnectionType = connectionType,
                            IPAddress = ipAddress,
                            MACAddress = GetMACFromIP(ipAddress),
                            LinkStatus = !string.IsNullOrEmpty(ipAddress) ? GetLinkStatus(ipAddress) : null
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting printers: {ex.Message}");
            }

            return printers;
        }

        static string GetMACFromIP(string ipAddress)
        {
            // Упрощенная функция получения MAC по IP
            return null;
        }

        static string GetLinkStatus(string ipAddress)
        {
            try
            {
                System.Net.NetworkInformation.Ping ping = new System.Net.NetworkInformation.Ping();
                var reply = ping.Send(ipAddress, 1000);
                return reply.Status == System.Net.NetworkInformation.IPStatus.Success ? "Reachable" : "Stale";
            }
            catch
            {
                return "Stale";
            }
        }

        static string GetString(object obj)
        {
            if (obj == null)
                return "N/A";

            byte[] bytes = obj as byte[];
            if (bytes != null)
            {
                string result = Encoding.ASCII.GetString(bytes).TrimEnd('\0', ' ');
                return string.IsNullOrEmpty(result) ? "N/A" : result;
            }

            return obj.ToString() ?? "N/A";
        }
    }
}