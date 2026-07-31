using Grasshopper.Kernel;
using System;
using System.Drawing;

namespace PicoGH
{
    public class PicoInfo : GH_AssemblyInfo
    {
        public override string Name => "Pico";
        public override Bitmap Icon => null;
        public override string Description => "Raspberry Pi Pico integration for Grasshopper.";
        public override Guid Id => new Guid("bd9dd0fc-8cc2-48d3-8d2c-350edb6561f9");
        public override string AuthorName => "Andrew Jinho Ahn";
        public override string AuthorContact => "";
        public override string AssemblyVersion => GetType().Assembly.GetName().Version.ToString();
    }
}