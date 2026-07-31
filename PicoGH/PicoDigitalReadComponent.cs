using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace PicoGH
{
    public class PicoDigitalReadComponent : GH_Component
    {
        public PicoDigitalReadComponent()
          : base("Pico Digital Read", "DigitalRead",
              "Reads a digital GPIO. Returns true/false.",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Pico connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "GPIO number (GP0-GP28)", GH_ParamAccess.item, 14);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("State", "State", "Pin state (true = HIGH)", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 14;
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

            string reply = conn.SendCommand("DR," + pin);
            if (reply != null && reply.StartsWith("DR,"))
            {
                string[] parts = reply.Split(',');
                if (parts.Length >= 3 && int.TryParse(parts[2], out int v))
                {
                    DA.SetData(0, v != 0);
                    return;
                }
            }
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Bad reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("DigitalRead.png");
        public override Guid ComponentGuid => new Guid("2e1350b2-1160-41d4-8724-ed83d5627618");
    }
}