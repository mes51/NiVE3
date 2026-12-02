using System;
using System.Collections.Generic;
using System.Text;
using NiVE3.PresetPlugin.Input;
using NiVE3.PresetPlugin.Internal.Mvvm;
using NiVE3.SourceGenerator.ReactivePropertyGenerator;

namespace NiVE3.PresetPlugin.Internal.ViewModel
{
    [UseReactiveProperty]
    partial class PsdInputSettingViewModel : BindableBase
    {
        [ReactiveProperty]
        public partial PsdLoadType LoadType { get; set; }
    }
}
