using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace PicoGH
{
    public class PicoAnalogReadComponent : GH_Component
    {
        public PicoAnalogReadComponent()
          : base("Pico Analog Read", "AnalogRead",
              "Reads an analog pin. On the Pico only GP26, GP27, GP28 (ADC0-2) are analog. Returns 0-1023.",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Pico connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "Analog GPIO: 26, 27 or 28 only", GH_ParamAccess.item, 26);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Value", "Value", "Analog reading (0-1023)", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 26;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);

            PicoConnection conn = obj as PicoConnection;
            if (conn == null && obj is GH_ObjectWrapper w) conn = w.Value as PicoConnection;
            if (conn == null || !conn.IsOpen)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No open Pico connection.");
                return;
            }
            if (conn.Mode != "IO")
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Device is not in IO mode. Set the Device's \"Stepper Mode\" to false.");
                return;
            }

            string reply = conn.SendCommand("AR," + pin);
            if (reply != null && reply.StartsWith("AR,"))
            {
                string[] parts = reply.Split(',');
                if (parts.Length >= 3 && int.TryParse(parts[2], out int value))
                {
                    DA.SetData(0, value);
                    return;
                }
            }
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Bad reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("AnalogRead.png");
        public override Guid ComponentGuid => new Guid("8fac4b3a-348d-4646-9ad3-6f886ab3f511");
    }
}