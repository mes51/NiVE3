using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Text;
using NiVE3.Image;
using NiVE3.Plugin.Attributes;
using NiVE3.Plugin.Interfaces;
using NiVE3.Plugin.Property;
using NiVE3.Plugin.Property.Properties;
using NiVE3.Plugin.Resource;
using NiVE3.Plugin.ValueObject;
using NiVE3.PresetPlugin.Effect.Util.General;
using NiVE3.PresetPlugin.Effect.Util.Noise;
using NiVE3.PresetPlugin.Extension;
using NiVE3.PresetPlugin.Resource;
using NiVE3.Shared.Util;

namespace NiVE3.PresetPlugin.Effect.Noise
{
    [Export(typeof(IEffect))]
    [EffectMetadata(LanguageResourceDictionary.Noise_MemoryNoise_Name, "mes51", DefaultLanguageResourceNames.EffectCategory_Noise, LanguageResourceDictionary.Noise_MemoryNoise_Description, ID, LanguageResourceDictionaryType = typeof(LanguageResourceDictionary))]
    public sealed class MemoryNoise : IEffect
    {
        const string ID = "C179055E-A18D-4D48-9A26-2507570D6752";

        const string PropertySeedId = nameof(PropertySeedId);

        const string PropertyWeightGroupId = nameof(PropertyWeightGroupId);

        const string PropertyWeightZeroId = nameof(PropertyWeightZeroId);

        const string PropertyWeightDebugId = nameof(PropertyWeightDebugId);

        const string PropertyWeightPointerId = nameof(PropertyWeightPointerId);

        const string PropertyWeightIntId = nameof(PropertyWeightIntId);

        const string PropertyWeightFloatId = nameof(PropertyWeightFloatId);

        const string PropertyWeightAsciiId = nameof(PropertyWeightAsciiId);

        const string PropertyWeightUnicodeId = nameof(PropertyWeightUnicodeId);

        const string PropertyWeightStructId = nameof(PropertyWeightStructId);

        const string PropertyWeightRandomId = nameof(PropertyWeightRandomId);

        const string PropertyWeightImageId = nameof(PropertyWeightImageId);

        const string PropertyWeightAssemblyId = nameof(PropertyWeightAssemblyId);

        public void SetupAccelerator(IAcceleratorObject accelerator) { }

        public PropertyBase[] GetProperties(Int32Size sourceSize)
        {
            return
            [
                new DoubleProperty(PropertySeedId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Seed, 0.0, 0.0, int.MaxValue, digit: 0),
                new PropertyGroup(PropertyWeightGroupId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight,
                [
                    new DoubleProperty(PropertyWeightZeroId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Zero, 28.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightDebugId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Debug, 6.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightPointerId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Pointer, 12.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightIntId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Int, 9.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightFloatId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Float, 9.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightAsciiId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Ascii, 7.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightUnicodeId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Unicode, 4.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightStructId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Struct, 10.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightRandomId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Random, 5.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightImageId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Image, 5.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightAssemblyId, LanguageResourceDictionary.ResourceKeys.Noise_MemoryNoise_Weight_Assembly, 5.0, 0.0, 100.0, digit: 2),
                ])
            ];
        }

        public bool IsNeedRenderFrame(IPropertyObject[] properties, Time layerTime)
        {
            return true;
        }

        public NImage Process(NImage image, ROI roi, double downSamplingRateX, double downSamplingRateY, Time layerTime, IPropertyObject[] properties, ICompositionObject composition, ILayerObject layer, bool useGpu)
        {
            var seed = (int)properties.GetValue(PropertySeedId, layerTime, 0.0);
            var weightGroup = properties.First(p => p.Id == PropertyWeightGroupId)?.GetChildren() ?? [];
            var weights = new double[]
            {
                weightGroup.GetValue(PropertyWeightZeroId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightDebugId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightPointerId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightIntId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightFloatId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightAsciiId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightUnicodeId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightStructId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightRandomId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightImageId, layerTime, 0.0),
                weightGroup.GetValue(PropertyWeightAssemblyId, layerTime, 0.0)
            };

            return MemoryNoiseProcessor.ProcessCpu(image, roi, layerTime, seed, weights);
        }

        public float[] Process(float[] audio, Time startTime, IPropertyObject[] properties, ICompositionObject composition, ILayerObject layer)
        {
            throw new NotImplementedException();
        }

        public void Dispose() { }
    }
}
