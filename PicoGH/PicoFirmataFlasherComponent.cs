using System;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Reflection;
using System.Threading;
using Grasshopper.Kernel;

namespace PicoGH
{
    /// <summary>
    /// Flashes the bundled AppendagePico firmware onto a Raspberry Pi Pico 2 / 2 W.
    /// The firmware .uf2 is embedded in this assembly. Flashing = reboot the board into
    /// BOOTSEL (1200bps touch), wait for the RPI-RP2 / RP2350 mass-storage drive to appear,
    /// then copy the .uf2 onto it (the ROM bootloader writes it to flash).
    /// </summary>
    public class PicoFirmataFlasherComponent : GH_Component
    {
        public PicoFirmataFlasherComponent()
          : base("Firmata Flasher", "Flasher",
              "Flashes the Appendage firmware onto a Raspberry Pi Pico 2 / 2 W (RP2350). " +
              "Reboots the board into BOOTSEL and copies the bundled .uf2 - no separate tool needed.",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Port", "Port",
                "Serial port of a running Pico (e.g. COM8) to auto-reboot into BOOTSEL. " +
                "Leave empty if the board is already in BOOTSEL (held BOOTSEL while plugging in).",
                GH_ParamAccess.item, "");
            pManager.AddBooleanParameter("Flash", "Flash",
                "Button: flash the firmware.", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the firmware was copied to the board.", GH_ParamAccess.item);
            pManager.AddTextParameter("Log", "Log", "Status / progress messages.", GH_ParamAccess.item);
        }

        // Flash runs on a background thread so the "Flashing..." status can render live.
        private bool _lastFlash;
        private volatile bool _flashing;
        private bool _hasResult;
        private bool _ok;
        private string _log = "";

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string port = "";
            bool flash = false;
            DA.GetData(0, ref port);
            DA.GetData(1, ref flash);

            bool rising = flash && !_lastFlash;   // works for button (pulse) and toggle (edge)
            _lastFlash = flash;

            if (_flashing) { Message = "Flashing..."; return; }

            if (rising)
            {
                _flashing = true;
                _hasResult = false;
                Message = "Flashing...";
                string p = port;
                var doc = OnPingDocument();
                System.Threading.Tasks.Task.Run(() =>
                {
                    bool ok; string log;
                    try { ok = Flash(p, out log); }
                    catch (Exception ex) { ok = false; log = "Error: " + ex.Message; }
                    _ok = ok; _log = log; _hasResult = true; _flashing = false;
                    if (doc != null) doc.ScheduleSolution(1, d => ExpireSolution(false));
                });
                return;
            }

            if (_hasResult)
            {
                Message = _ok ? "Done" : "Failed";
                DA.SetData(0, _ok);
                DA.SetData(1, _log);
                if (!_ok) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, _log);
            }
        }

        private bool Flash(string port, out string log)
        {
            // 1) Extract the embedded .uf2 to a temp file.
            string uf2Path;
            try { uf2Path = ExtractFirmware(); }
            catch (Exception ex) { log = "Failed to read bundled firmware: " + ex.Message; return false; }

            // 2) If a port is given, do a 1200bps touch to reboot the board into BOOTSEL.
            if (!string.IsNullOrWhiteSpace(port))
            {
                try
                {
                    using (var sp = new SerialPort(port.Trim(), 1200))
                    {
                        sp.Open();
                        sp.DtrEnable = false;
                        Thread.Sleep(100);
                        sp.Close();
                    }
                }
                catch { /* board may already be in BOOTSEL, or port busy - continue and look for the drive */ }
            }

            // 3) Wait for the BOOTSEL mass-storage drive (contains INFO_UF2.TXT).
            string drive = WaitForBootselDrive(10000);
            if (drive == null)
            {
                log = "BOOTSEL drive not found. Either give the board's COM port, " +
                      "or hold the BOOTSEL button while plugging the Pico in, then flash again.";
                return false;
            }

            // 4) Copy the .uf2 onto the drive; the bootloader flashes and reboots.
            try
            {
                string dest = Path.Combine(drive, "AppendagePico.uf2");
                File.Copy(uf2Path, dest, true);
            }
            catch (Exception ex)
            {
                log = "Found BOOTSEL drive " + drive + " but copy failed: " + ex.Message;
                return false;
            }

            log = "Flashed AppendagePico firmware via " + drive + ". The board reboots automatically.";
            return true;
        }

        private static string ExtractFirmware()
        {
            var asm = Assembly.GetExecutingAssembly();
            string name = asm.GetManifestResourceNames()
                             .FirstOrDefault(n => n.EndsWith(".AppendagePico.uf2", StringComparison.OrdinalIgnoreCase));
            if (name == null) throw new FileNotFoundException("Embedded AppendagePico.uf2 not found.");
            string path = Path.Combine(Path.GetTempPath(), "AppendagePico.uf2");
            using (var s = asm.GetManifestResourceStream(name))
            using (var f = File.Create(path))
                s.CopyTo(f);
            return path;
        }

        private static string WaitForBootselDrive(int timeoutMs)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (d.DriveType == DriveType.Removable && d.IsReady &&
                            File.Exists(Path.Combine(d.RootDirectory.FullName, "INFO_UF2.TXT")))
                            return d.RootDirectory.FullName;
                    }
                    catch { }
                }
                Thread.Sleep(300);
            }
            return null;
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("FlasherRpi.png");
        public override Guid ComponentGuid => new Guid("a8f0a26b-8b72-451a-bde4-80b70d0216cb");
    }
}
