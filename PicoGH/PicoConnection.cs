using System;
using System.IO.Ports;
using System.Threading;

namespace PicoGH
{
    public class PicoConnection
    {
        private readonly SerialPort _port;
        private readonly object _lock = new object();

        public string PortName { get; }
        public string DeviceId { get; private set; }
        public string Mode { get; set; }
        public bool IsOpen => _port != null && _port.IsOpen;

        public PicoConnection(string portName, int baud)
        {
            PortName = portName;
            _port = new SerialPort(portName, baud)
            {
                NewLine = "\n",
                ReadTimeout = 500,
                WriteTimeout = 500,
                DtrEnable = true   // Pico USB CDC needs DTR asserted to send/receive
            };
        }

        public void Open()
        {
            _port.Open();
            Thread.Sleep(2000);       // USB CDC enumerate / boot settle
            _port.DiscardInBuffer();
            DeviceId = SendCommand("ID?");
        }

        public string SendCommand(string cmd)
        {
            lock (_lock)
            {
                if (!IsOpen) return null;
                try
                {
                    _port.DiscardInBuffer();
                    _port.WriteLine(cmd);
                    return _port.ReadLine().Trim();
                }
                catch (TimeoutException)
                {
                    return null;
                }
            }
        }

        public bool SetMode(string mode)   // "IO" or "STEP"
        {
            string r = SendCommand("MODE," + mode);
            Mode = mode;
            return r == "OK";
        }

        public void Close()
        {
            try { if (_port.IsOpen) _port.Close(); } catch { }
            _port.Dispose();
        }
    }
}