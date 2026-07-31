using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace PicoGH
{
    public class PicoServoComponent : GH_Component
    {
        public PicoServoComponent()
          : base("Pico Servo", "Servo",
              "Drives a hobby servo on any GPIO. Angle 0-180.",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Pico connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "Servo signal GPIO (GP0-GP28)", GH_ParamAccess.item, 15);
            pManager.AddIntegerParameter("Angle", "Angle", "Angle 0-180", GH_ParamAccess.item, 90);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the Pico acknowledged", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 15;
            int angle = 90;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);
            DA.GetData(2, ref angle);
            angle = Math.Max(0, Math.Min(180, angle));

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

            string reply = conn.SendCommand("SV," + pin + "," + angle);
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("Servo.png");
        public override Guid ComponentGuid => new Guid("3829286b-ff8e-47da-a155-d391e34ba555");
    }
}