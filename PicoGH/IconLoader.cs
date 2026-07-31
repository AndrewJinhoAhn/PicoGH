using System.Drawing;
using System.Linq;
using System.Reflection;

namespace PicoGH
{
    internal static class IconLoader
    {
        public static Bitmap Get(string fileName)
        {
            var asm = Assembly.GetExecutingAssembly();
            var name = asm.GetManifestResourceNames()
                          .FirstOrDefault(n => n.EndsWith("." + fileName, System.StringComparison.OrdinalIgnoreCase));
            if (name == null) return null;
            using (var s = asm.GetManifestResourceStream(name))
                return s == null ? null : new Bitmap(s);
        }
    }
}