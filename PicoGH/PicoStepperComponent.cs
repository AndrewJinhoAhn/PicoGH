using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace PicoGH
{
    public class PicoStepperComponent : GH_Component
    {
        public PicoStepperComponent()
          : base("Pico Stepper", "Stepper",
              "Drives one stepper (STEP/DIR/EN) to an absolute target with trapezoidal accel via the AppendagePico firmware.",
              "Appendage", "Raspberry Pi")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("EN Pin", "EnPin", "GPIO wired to driver EN", GH_ParamAccess.item);
            pManager.AddIntegerParameter("STEP Pin", "StepPin", "GPIO wired to driver STEP", GH_ParamAccess.item);
            pManager.AddIntegerParameter("DIR Pin", "DirPin", "GPIO wired to driver DIR", GH_ParamAccess.item);
            pManager.AddBooleanParameter("EN Value", "En", "Energize Motor (value may be flipped depending on the driver)", GH_ParamAccess.item, false);
            pManager.AddIntegerParameter("Target", "Target", "Absolute target position in steps", GH_ParamAccess.item, 0);
            pManager.AddBooleanParameter("DIR Value", "Dir", "Rotation direction", GH_ParamAccess.item, true);
            pManager.AddIntegerParameter("Speed", "Speed", "Max speed in steps/s", GH_ParamAccess.item, 1000);
            pManager.AddIntegerParameter("Accel", "Accel", "Acceleration in steps/s^2", GH_ParamAccess.item, 2000);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the board acknowledged", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int dirPin = 0, stepPin = 0, enPin = 0, target = 0, speed = 1000, accel = 2000;
            bool dirVal = true, enVal = false;

            if (!DA.GetData(0, ref obj)) return;
            if (!DA.GetData(1, ref enPin)) return;
            if (!DA.GetData(2, ref stepPin)) return;
            if (!DA.GetData(3, ref dirPin)) return;
            DA.GetData(4, ref enVal);
            DA.GetData(5, ref target);
            DA.GetData(6, ref dirVal);
            DA.GetData(7, ref speed);
            DA.GetData(8, ref accel);

            PicoConnection conn = obj as PicoConnection;
            if (conn == null && obj is GH_ObjectWrapper w) conn = w.Value as PicoConnection;
            if (conn == null || !conn.IsOpen)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No open Pico connection.");
                return;
            }
            if (conn.Mode != "STEP")
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Device is not in Stepper mode. Set the Device's \"Stepper Mode\" to true.");
                return;
            }

            string cmd = "MV," + dirPin + "," + stepPin + "," + enPin + "," +
                         (dirVal ? 1 : 0) + "," + target + "," + speed + "," + accel + "," + (enVal ? 1 : 0);
            string reply = conn.SendCommand(cmd);
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("Stepper.png");
        public override Guid ComponentGuid => new Guid("ba52df33-cb5c-4c7f-a277-6aca764c6b6d");
    }
}