using System;
using System.Collections.Generic;
using System.Text;

namespace NiVE3.PresetPlugin.Internal.Psd.Enums
{
    enum FlipType
    {
        None = 0,
        X = 0b01,
        Y = 0b10,
        XY = X | Y
    }
}
