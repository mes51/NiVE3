using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Text;
using NiVE3.Image;
using NiVE3.Numerics;
using NiVE3.Plugin.Attributes;
using NiVE3.Plugin.Interfaces;
using NiVE3.Plugin.Property;
using NiVE3.Plugin.Property.Properties;
using NiVE3.Plugin.ValueObject;
using NiVE3.PresetPlugin.Effect.Util.Noise;
using NiVE3.PresetPlugin.Resource;

namespace NiVE3.PresetPlugin.Input
{
    [Export(typeof(IInput))]
    [InputMetadata(typeof(MemoryNoiseProceduralInput), LanguageResourceDictionary.Input_MemoryNoiseProceduralInput_Name, "mes51", LanguageResourceDictionary.Input_MemoryNoiseProceduralInput_Description, ID, "", LanguageResourceDictionaryType = typeof(LanguageResourceDictionary))]
    public sealed class MemoryNoiseProceduralInput : IProceduralInput
    {
        const string ID = "D2C3020A-604C-49C5-836B-889D4E02FE1A";

        public string FilePath => "Memory Noise";

        public void SetupAccelerator(IAcceleratorObject accelerator) { }

        ICustomizableFootageSource Footage { get; } = new MemoryNoiseProceduralFootageSource();

        public ICustomizableFootageSource GetFootage()
        {
            return Footage;
        }

        public FootageSourceGroup GetGroup()
        {
            throw new NotImplementedException();
        }

        public bool Load(string filePath)
        {
            throw new NotImplementedException();
        }

        public void Dispose() { }
    }

    file class MemoryNoiseProceduralFootageSource : ICustomizableFootageSource
    {
        const string PropertyImageSizeId = nameof(PropertyImageSizeId);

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

        const string PropertyAdvanceId = nameof(PropertyAdvanceId);

        public string SourceId => "Memory Noise";

        public string? Name => LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Input_MemoryNoiseProceduralInput_Name);

        public double FrameRate => 0.0;

        public int Width => 0;

        public int Height => 0;

        public Time Duration => Time.Zero;

        public SourceType SourceType => SourceType.Image;

        public SourceFootageRect CalcSize(Time time, int compositionWidth, int compositionHeight, bool withInvisible, IFootageSourceUsingLayerObject layer, PropertyValueGroup properties)
        {
            properties.TryGetValue(PropertyImageSizeId, out Vector3d size);
            var width = Math.Max((int)size.X, 1);
            var height = Math.Max((int)size.Y, 1);

            return new SourceFootageRect(new Vector2d(width, height) * 0.5, width, height);
        }

        public PropertyBase[] GetOptionProperties()
        {
            return
            [
                new Vector3dProperty(PropertyImageSizeId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Size, new Vector3d(1920.0, 1080.0, 0.0), new Vector3d(1.0, 1.0, 0.0), digit: 0, unitKey: LanguageResourceDictionary.ResourceKeys.Unit_Pixel, useLinkRatio: true),
                new DoubleProperty(PropertySeedId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Seed, 0.0, 0.0, int.MaxValue, digit: 0),
                new PropertyGroup(PropertyWeightGroupId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight,
                [
                    new DoubleProperty(PropertyWeightZeroId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Zero, 28.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightDebugId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Debug, 6.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightPointerId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Pointer, 12.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightIntId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Int, 9.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightFloatId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Float, 9.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightAsciiId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Ascii, 7.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightUnicodeId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Unicode, 4.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightStructId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Struct, 10.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightRandomId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Random, 5.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightImageId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Image, 5.0, 0.0, 100.0, digit: 2),
                    new DoubleProperty(PropertyWeightAssemblyId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Weight_Assembly, 5.0, 0.0, 100.0, digit: 2),
                ]),
                new DoubleProperty(PropertyAdvanceId, LanguageResourceDictionary.ResourceKeys.Input_MemoryNoiseProceduralInput_Advance, 0.0, 0.0, double.MaxValue, digit: 7)
            ];
        }

        public float[] ReadAudio(Time time, Time length)
        {
            throw new NotImplementedException();
        }

        public NImage ReadFrame(Time time, double downSamplingRate, int compositionWidth, int compositionHeight, IFootageSourceUsingLayerObject layer, PropertyValueGroup properties, ImageInterpolationQuality imageInterpolationQuality, bool toGpu)
        {
            var size = properties.GetValueOrDefault(PropertyImageSizeId, Vector3d.Zero) / downSamplingRate;
            var seed = (int)properties.GetValueOrDefault(PropertySeedId, 0.0);
            var weights = new double[]
            {
                properties.GetValueOrDefaultInTree(PropertyWeightZeroId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightDebugId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightPointerId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightIntId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightFloatId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightAsciiId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightUnicodeId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightStructId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightRandomId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightImageId, 0.0),
                properties.GetValueOrDefaultInTree(PropertyWeightAssemblyId, 0.0)
            };
            var advance = (Time)properties.GetValueOrDefault(PropertyAdvanceId, 0.0);

            var width = Math.Max((int)size.X, 1);
            var height = Math.Max((int)size.Y, 1);
            var origin = new Vector2d(width, height) * 0.5;
            var roi = new ROI(Int32Point.Zero, new Int32Size(width, height), 0, 0, width, height);

            var image = new NManagedImage(width, height) { Origin = origin };
            MemoryNoiseProcessor.ProcessCpu(image, roi, (Time)advance, seed, weights);

            return image;
        }

        public NImage ReadFrame(Time time, double downSamplingRate, bool toGpu)
        {
            return new NManagedImage(1, 1);
        }
    }
}
