using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace PicoGH
{
    public class PicoDigitalWriteComponent : GH_Component
    {
        public PicoDigitalWriteComponent()
          : base("Pico Digital Write", "DigitalWrite",
              "Sets a digital GPIO HIGH or LOW. Note: on Pico W / Pico 2 W the onboard LED is not a GPIO.",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Pico connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "GPIO number (GP0-GP28)", GH_ParamAccess.item, 15);
            pManager.AddBooleanParameter("State", "State", "true = HIGH, false = LOW", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the Pico acknowledged", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 15;
            bool state = false;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);
            DA.GetData(2, ref state);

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

            string reply = conn.SendCommand("DW," + pin + "," + (state ? 1 : 0));
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("DigitalWrite.png");
        public override Guid ComponentGuid => new Guid("da991fca-1150-47a8-887f-e2b15f47da6b");
    }
}