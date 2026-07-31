using Grasshopper.Kernel;
using System;

namespace PicoGH
{
    public class PicoDeviceComponent : GH_Component
    {
        private PicoConnection _conn;

        public PicoDeviceComponent()
          : base("Pico Device", "Pico",
              "Opens a serial connection to a Raspberry Pi Pico and assigns its role (I/O or Stepper).",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddBooleanParameter("Connect", "On", "Open the connection", GH_ParamAccess.item, false);
            pManager.AddTextParameter("Port", "Port", "Serial port, e.g. COM8", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Baud", "Baud", "Baud rate (ignored by USB CDC, kept for compatibility)", GH_ParamAccess.item, 115200);
            pManager.AddBooleanParameter("Stepper Mode", "Stepper", "true = stepper board, false = I/O board", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Wire this into I/O or Stepper components", GH_ParamAccess.item);
            pManager.AddTextParameter("Status", "Status", "Connection status / device ID / mode", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string port = null;
            int baud = 115200;
            bool connect = false;
            bool stepperMode = false;

            DA.GetData(0, ref connect);
            if (!DA.GetData(1, ref port)) return;
            DA.GetData(2, ref baud);
            DA.GetData(3, ref stepperMode);

            if (!connect)
            {
                if (_conn != null) { _conn.Close(); _conn = null; }
                DA.SetData(0, null);
                DA.SetData(1, "Disconnected");
                return;
            }

            if (_conn != null && (!_conn.IsOpen || _conn.PortName != port))
            {
                _conn.Close();
                _conn = null;
            }

            if (_conn == null)
            {
                try
                {
                    _conn = new PicoConnection(port, baud);
                    _conn.Open();
                }
                catch (Exception ex)
                {
                    _conn = null;
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, ex.Message);
                    DA.SetData(0, null);
                    DA.SetData(1, "Error: " + ex.Message);
                    return;
                }
            }

            string desired = stepperMode ? "STEP" : "IO";
            if (_conn.Mode != desired)
                _conn.SetMode(desired);

            DA.SetData(0, _conn);
            DA.SetData(1, "Connected " + port + " : " + (_conn.DeviceId ?? "") + " [" + _conn.Mode + "]");
        }

        public override void RemovedFromDocument(GH_Document document)
        {
            if (_conn != null) { _conn.Close(); _conn = null; }
            base.RemovedFromDocument(document);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("Pico.png");
        public override Guid ComponentGuid => new Guid("5c9dc2a2-6fd2-4112-bb21-ddff966f888e");
    }
}