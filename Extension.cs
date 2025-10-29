using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SpotifyController
{
    public static class Extension
    {
        public static T Also<T>(this T control, Action<T> action)
        {
            action(control);
            return control;
        }
    }
}
