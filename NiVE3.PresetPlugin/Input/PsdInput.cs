using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.IO.Hashing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using NiVE3.Image;
using NiVE3.Image.Drawing;
using NiVE3.Numerics;
using NiVE3.Plugin.Attributes;
using NiVE3.Plugin.Interfaces;
using NiVE3.Plugin.Property;
using NiVE3.Plugin.Property.Properties;
using NiVE3.Plugin.ValueObject;
using NiVE3.PresetPlugin.Extension;
using NiVE3.PresetPlugin.Internal.Drawing;
using NiVE3.PresetPlugin.Internal.Psd;
using NiVE3.PresetPlugin.Internal.Psd.Enums;
using NiVE3.PresetPlugin.Internal.View;
using NiVE3.PresetPlugin.Internal.ViewModel;
using NiVE3.PresetPlugin.Property;
using NiVE3.PresetPlugin.Property.Properties;
using NiVE3.PresetPlugin.Resource;
using NiVE3.Shared.Extension;
using NiVE3.Shared.Util;

namespace NiVE3.PresetPlugin.Input
{
    [Export(typeof(IInput))]
    [InputMetadata(typeof(PsdInput), "PsdInput", "", "mes51", ID, "*.psd,*.psb", true, IsSupportLoadToGpu = false)]
    public sealed class PsdInput : IInput
    {
        const string ID = "BEFBFF5B-734D-49C7-8283-D09E028DCEA2";

        public string FilePath { get; private set; } = "";

        PsdFile? PsdFile { get; set; }

        PsdLoadType LoadType { get; set; } = PsdLoadType.Composited;

        NManagedImage? CompositedImage { get; set; }

        public void SetupAccelerator(IAcceleratorObject accelerator) { }

        public FootageSourceGroup GetGroup()
        {
            if (PsdFile != null && CompositedImage != null)
            {
                if (LoadType == PsdLoadType.PsdTool)
                {
                    return new FootageSourceGroup([new PsdToolImageFootageSource(PsdFile, CompositedImage)]);
                }
                else
                {
                    PsdFile.DiscardCache();
                    return new FootageSourceGroup([new SingleImageFootageSource(CompositedImage)]);
                }
            }
            else
            {
                throw new InvalidOperationException();
            }
        }

        public bool Load(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return false;
            }
            FilePath = filePath;

            try
            {
                PsdFile = PsdFile.Parse(filePath);
            }
            catch
            {
                return false;
            }

            CompositedImage = PsdFile.ReadCompositedImage() ?? PsdFile.ReadImageData();
            if (CompositedImage == null)
            {
                return false;
            }

            return true;
        }

        public object? SaveSetting()
        {
            return new PsdInputData
            {
                LoadType = LoadType
            };
        }

        public bool LoadSetting(object? data)
        {
            if (data is IDictionary<string, object> dictionary && dictionary.TryGetValue(nameof(PsdInputData.LoadType), out int? loadType))
            {
                LoadType = (PsdLoadType)loadType.Value;
            }
            else if (data is PsdInputData inputData)
            {
                LoadType = inputData.LoadType;
            }

            return true;
        }

        public FrameworkElement? GetLoadSetting(Int32Size? compositionSize)
        {
            return new PsdInputSettingView
            {
                DataContext = new PsdInputSettingViewModel { LoadType = PsdLoadType.Composited }
            };
        }

        public bool ApplySetting(object? setting)
        {
            if (setting is PsdInputSettingViewModel viewModel)
            {
                LoadType = viewModel.LoadType;
            }

            return true;
        }

        public void Dispose()
        {
            CompositedImage?.Dispose();
            PsdFile?.DiscardCache();
        }
    }

    enum PsdLoadType
    {
        Composited,
        PsdTool
    }

    file class PsdInputData
    {
        public PsdLoadType LoadType { get; set; }
    }

    file class PsdToolImageFootageSource : ICustomizableFootageSource
    {
        static readonly byte[] TrueHashValue = [1];

        static readonly byte[] FalseHashValue = [0];

        static readonly Dictionary<FlipType, byte[]> FlipTypeHashValue = new Dictionary<FlipType, byte[]>
        {
            { FlipType.None, [0] },
            { FlipType.X, [1] },
            { FlipType.Y, [2] },
            { FlipType.XY, [3] },
        };

        const string PropertySelctLayerId = nameof(PropertySelctLayerId);

        const string PropertyFlipTypeId = nameof(PropertyFlipTypeId);

        const string PropertyFlipOnlyId = nameof(PropertyFlipOnlyId);

        public string SourceId => "0";

        public string? Name => null;

        public double FrameRate => 0.0;

        public int Width => PsdFile.Width;

        public int Height => PsdFile.Height;

        public Time Duration => Time.Zero;

        public SourceType SourceType => SourceType.Image;

        PsdFile PsdFile { get; }

        NManagedImage Thumbnail { get; }

        LruCache<Int128, NManagedImage> RenderedCache { get; } = new LruCache<Int128, NManagedImage>(5, true);

        public PsdToolImageFootageSource(PsdFile psdFile, NManagedImage thumbnail)
        {
            PsdFile = psdFile;
            Thumbnail = thumbnail;
        }

        public SourceFootageRect CalcSize(Time time, int compositionWidth, int compositionHeight, bool withInvisible, IFootageSourceUsingLayerObject layer, PropertyValueGroup properties)
        {
            return new SourceFootageRect(Vector2d.Zero, Width, Height);
        }

        public PropertyBase[] GetOptionProperties()
        {
            return
            [
                new PsdToolSelectProperty(PropertySelctLayerId, LanguageResourceDictionary.ResourceKeys.Input_PsdLayerInput_SelectLayer, PsdFile),
                new EnumProperty(PropertyFlipTypeId, LanguageResourceDictionary.ResourceKeys.Input_PsdLayerInput_FlipType, typeof(FlipType), typeof(LanguageResourceDictionary), FlipType.None, selectBoxWidth: 90.0),
                new CheckBoxProperty(PropertyFlipOnlyId, LanguageResourceDictionary.ResourceKeys.Input_PsdLayerInput_FlipOnly, false)
            ];
        }

        public float[] ReadAudio(Time time, Time length)
        {
            throw new NotImplementedException();
        }

        public NImage ReadFrame(Time time, double downSamplingRate, int compositionWidth, int compositionHeight, IFootageSourceUsingLayerObject layer, PropertyValueGroup properties, ImageInterpolationQuality imageInterpolationQuality, bool toGpu)
        {
            var parameter = properties[PropertySelctLayerId] as PsdToolLayerSelectParameter;
            if (parameter == null)
            {
                return Thumbnail.Copy();
            }
            var flipType = (FlipType)(properties[PropertyFlipTypeId] ?? FlipType.None);
            var flipOnly = (bool)(properties[PropertyFlipOnlyId] ?? false);

            var hash = new XxHash3();
            parameter.CalcHash(hash);
            hash.Append(FlipTypeHashValue[flipType]);
            hash.Append(flipOnly ? TrueHashValue : FalseHashValue);
            var key = hash.ToInt128();
            if (RenderedCache.TryGetValue(key, out var image))
            {
                image = (NManagedImage)image.Copy();
            }
            else
            {
                var layers = PsdFile.LayerAndMaskInformation.LayerInfo.GetPsdToolLayer();
                parameter.ApplyEnabledToLayers(layers);
                image = (NManagedImage)(PsdFile.RenderImage(layers, flipType) ?? Thumbnail.Copy());

                if (!flipOnly)
                {
                    var imageData = image.Data;
                    var imageWidth = image.Width;
                    var imageHeight = image.Height;
                    if ((flipType & FlipType.X) != 0)
                    {
                        Parallel.For(0, imageHeight, y =>
                        {
                            var imageDataSpan = imageData.AsSpan(y * imageWidth, imageWidth);
                            for (int x = 0, last = imageWidth - 1, limit = imageWidth / 2; x < limit; x++, last--)
                            {
                                (imageDataSpan[x], imageDataSpan[last]) = (imageDataSpan[last], imageDataSpan[x]);
                            }
                        });
                    }
                    if ((flipType & FlipType.Y) != 0)
                    {
                        var lastLine = (imageHeight - 1) * imageWidth;
                        Parallel.For(0, imageWidth, x =>
                        {
                            for (int y = 0, pos = 0, lastPos = lastLine, limit = imageHeight / 2; y < limit; y++, pos += imageWidth, lastPos -= imageWidth)
                            {
                                (imageData[pos + x], imageData[lastPos + x]) = (imageData[lastPos + x], imageData[pos + x]);
                            }
                        });
                    }
                }

                RenderedCache.Add(key, (NManagedImage)image.Copy());
            }

            return image;
        }

        public NImage ReadFrame(Time time, double downSamplingRate, bool toGpu)
        {
            return Thumbnail.Copy();
        }
    }
}
