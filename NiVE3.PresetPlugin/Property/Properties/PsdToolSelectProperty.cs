using System;
using System.Collections.Generic;
using System.Text;
using NiVE3.Plugin.Interfaces;
using NiVE3.Plugin.Property;
using NiVE3.Plugin.Property.Control;
using NiVE3.Plugin.Property.Types;
using NiVE3.Plugin.Resource;
using NiVE3.PresetPlugin.Internal.Psd;
using NiVE3.PresetPlugin.Property.Control;
using NiVE3.PresetPlugin.Property.Types;

namespace NiVE3.PresetPlugin.Property.Properties
{
    class PsdToolSelectProperty : PropertyBase
    {
        PsdFile PsdFile { get; }

        public PsdToolSelectProperty(string id, string displayName, PsdFile psdFile) : base(id, displayName, PsdToolSelectPropertyType.Instance, PsdToolLayerSelectParameter.FromPsdFile(psdFile), true)
        {
            PsdFile = psdFile;
        }

        public PsdToolSelectProperty(string id, LanguageResourceKey displayNameKey, PsdFile psdFile) : base(id, displayNameKey, PsdToolSelectPropertyType.Instance, PsdToolLayerSelectParameter.FromPsdFile(psdFile), true)
        {
            PsdFile = psdFile;
        }

        public override object? CoerceValue(object? value)
        {
            return value as PsdToolLayerSelectParameter;
        }

        public override PropertyControlBase CreateControl(ICompositionViewModel composition, ILayerViewModel? layer, IEffectViewModel? effect, IPropertyViewModel viewModel)
        {
            return new PsdToolSelectPropertyControl(PsdFile)
            {
                DataContext = viewModel
            };
        }
    }
}
