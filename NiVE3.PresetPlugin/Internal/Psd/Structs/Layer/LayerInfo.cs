using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NiVE3.Image;
using NiVE3.PresetPlugin.Internal.IO;
using NiVE3.PresetPlugin.Internal.Psd.Enums;
using NiVE3.PresetPlugin.Internal.Psd.Structs.Layer.Additional;
using NiVE3.PresetPlugin.Internal.Psd.Util;
using NiVE3.Shared.Extension;
using SharpGen.Runtime;

namespace NiVE3.PresetPlugin.Internal.Psd.Structs.Layer
{
    class LayerInfo
    {
        public short RawLayerCount { get; }

        public LayerRecord[] LayerRecords { get; }

        public ChannelImageData[] ChannelData { get; }

        IStructuredLayer[] StructuredLayers { get; }

        private LayerInfo(short rawLayerCount, LayerRecord[] layerRecords, ChannelImageData[] channelData)
        {
            RawLayerCount = rawLayerCount;
            LayerRecords = layerRecords;
            ChannelData = channelData;

            var reversedLayerRecords = LayerRecords.Reverse().ToArray();
            var reversedChannelData = ChannelData.Reverse().ToArray();

            var index = 0;
            StructuredLayers = ParseGroup(reversedLayerRecords, reversedChannelData, ref index);
        }

        public NManagedImage ReadCompositedImage(RandomAccessFileReader reader, in PsdFileHeader header)
        {
            var result = new NManagedImage(header.ImageWidth, header.ImageHeight);

            foreach (var l in StructuredLayers.Reverse().Where(l => l.IsDisplayable))
            {
                l.DrawImage(reader, header, 1.0F, result);
            }

            return result;
        }

        public NManagedImage RenderPsdToolImage(RandomAccessFileReader reader, in PsdFileHeader header, PsdToolLayer[] layers, FlipType flipType)
        {
            var result = new NManagedImage(header.ImageWidth, header.ImageHeight);

            var flipLayerGroup = new FlipLayerGroup(layers);

            foreach (var (p, l) in StructuredLayers.Reverse().Select(l => (layers.FirstOrDefault(c => c.LayerName == l.LayerRecord.UnicodeLayerName), l)).Where(t => t.Item1?.IsEnabled ?? t.l.IsDisplayable))
            {
                if (p == null || flipLayerGroup.IsRender(p, flipType))
                {
                    l.DrawPsdToolImage(reader, header, 1.0F, result, p?.Children ?? [], flipType);
                }
            }

            return result;
        }

        public PsdToolLayer[] GetPsdToolLayer()
        {
            return [..StructuredLayers.Select(l => new PsdToolLayer(l))];
        }

        public void DiscardCache()
        {
            foreach (var layer in StructuredLayers)
            {
                layer.DiscardCache();
            }
        }

        public static LayerInfo Parse(RandomAccessFileReader reader, in PsdFileHeader header)
        {
            var length = header.IsPsb ? reader.ReadInt64() : reader.ReadInt32();
            var start = reader.Position;
            var end = start + length;

            if (length < 1)
            {
                return new LayerInfo(0, [], []);
            }

            var rawLayerRecordCount = reader.ReadInt16();
            var layerRecordCount = Math.Abs(rawLayerRecordCount);
            var layerRecords = new LayerRecord[layerRecordCount];
            for (var i = 0; i < layerRecords.Length; i++)
            {
                layerRecords[i] = LayerRecord.Parse(reader, header);
            }

            var channelImageData = new ChannelImageData[layerRecordCount];
            for (var i = 0; i < channelImageData.Length; i++)
            {
                channelImageData[i] = ChannelImageData.Parse(reader, layerRecords[i], header);
            }

            reader.Position = end;

            return new LayerInfo(rawLayerRecordCount, layerRecords, channelImageData);
        }

        static IStructuredLayer[] ParseGroup(LayerRecord[] reversedLayerRecords, ChannelImageData[] reversedChannelImageData, ref int index)
        {
            var currentGroup = new List<IStructuredLayer>();

            for (; index < reversedLayerRecords.Length; index++)
            {
                var record = reversedLayerRecords[index];
                var divider = record.GetSectionDividerSetting();
                if (divider != null)
                {
                    if (divider.Type == SectionDividerType.BoundingSectionDivider)
                    {
                        break;
                    }
                    else
                    {
                        var currentIndex = index;
                        index++;
                        var group = new LayerGroup(ParseGroup(reversedLayerRecords, reversedChannelImageData, ref index), record);
                        currentGroup.Add(group);
                    }
                }
                else
                {
                    currentGroup.Add(new LayerItem(reversedChannelImageData[index], record));
                }
            }

            return [..currentGroup];
        }
    }

    partial class PsdToolLayer
    {
        [GeneratedRegex("(:flipx|:flipy|:flipxy)*$", RegexOptions.Compiled)]
        private static partial Regex FlipSuffixRegexGenerator();

        public string PlainName { get; }

        public string LayerName { get; }

        public int LayerId { get; }

        public bool IsEnabled { get; set; }

        public bool IsForceVisible { get; }

        public bool IsChoice { get; }

        public bool IsClippingLayer => StructuredLayer.LayerRecord.IsClippingLayer;

        public bool IsNotFlip { get; } = true;

        public FlipType[] FlipTypes { get; }

        public PsdToolLayer[] Children { get; }

        IStructuredLayer StructuredLayer { get; }

        public PsdToolLayer(IStructuredLayer structuredLayer)
        {
            StructuredLayer = structuredLayer;
            LayerName = structuredLayer.LayerRecord.UnicodeLayerName;
            LayerId = structuredLayer.LayerRecord.LayerId;
            IsEnabled = structuredLayer.IsEnabled;

            var plainName = LayerName.Trim();
            if (plainName.Length > 1)
            {
                IsForceVisible = plainName.StartsWith('!');
                IsChoice = plainName.StartsWith('*');
                FlipTypes = [..plainName.Split(":").Select(e => e switch
                {
                    "flipx" => FlipType.X,
                    "flipy" => FlipType.Y,
                    "flipxy" => FlipType.XY,
                    _ => FlipType.None
                }).TakeWhileLast(t => t != FlipType.None)];
                IsNotFlip = FlipTypes.Length < 1;

                if (IsForceVisible || IsChoice)
                {
                    plainName = plainName[1..];
                }
                PlainName = FlipSuffixRegexGenerator().Replace(plainName, "").Trim();
            }
            else
            {
                FlipTypes = [];
                PlainName = plainName;
            }

            if (structuredLayer is LayerGroup layerGroup)
            {
                Children = [.. layerGroup.Layers.Select(l => new PsdToolLayer(l))];
            }
            else
            {
                Children = [];
            }
        }
    }

    interface IStructuredLayer
    {
        LayerRecord LayerRecord { get; }

        bool IsEnabled { get; }

        bool IsDisplayable { get; }

        void DrawImage(RandomAccessFileReader reader, in PsdFileHeader header, float opacity, NManagedImage back);

        RectTLBR DrawPsdToolImage(RandomAccessFileReader reader, in PsdFileHeader header, float opacity, NManagedImage back, PsdToolLayer[] childrenLayers, FlipType flipType);

        RectTLBR GetBounds();

        void DiscardCache();
    }

    file class LayerGroup : IStructuredLayer
    {
        public LayerRecord LayerRecord { get; }

        public bool IsEnabled => LayerRecord.IsEnabled;

        public bool IsDisplayable => Layers.Length > 0 && LayerRecord.IsDisplayable && Layers.Any(l => l.IsDisplayable);

        public IStructuredLayer[] Layers { get; }

        SectionDividerSetting? SectionDividerSetting { get; }

        public LayerGroup(IStructuredLayer[] layers, LayerRecord groupRecord)
        {
            Layers = layers;
            LayerRecord = groupRecord;
            SectionDividerSetting = groupRecord.GetSectionDividerSetting();
        }

        public void DrawImage(RandomAccessFileReader reader, in PsdFileHeader header, float opacity, NManagedImage back)
        {
            var bounds = GetBounds();
            var blendMode = (SectionDividerSetting?.Key ?? LayerRecord.BlendMode).BlendModeType;

            if (blendMode != BlendModeType.PassThrough)
            {
                using var temp = new NManagedImage(back.Width, back.Height);

                foreach (var l in Layers.Reverse().Where(l => l.IsDisplayable))
                {
                    l.DrawImage(reader, header, 1.0F, temp);
                }

                PsdImageCompositor.Blend(back, temp, bounds, LayerRecord.TotalOpacity * opacity, LayerRecord.BlendMode.BlendModeType);
            }
            else
            {
                // NOTE: どうもPSの通過モードでの合成結果は単純にグループの下までの合成結果に対して1レイヤーずつ合成するだけではないらしい
                //       一度グループ内で合成したものを下の画像と合成してそうだけども合成方法は不明(Compositeとも違う模様)
                // TODO: PSの通過モードの時の合成結果をちゃんと再現する
                var totalOpacity = LayerRecord.TotalOpacity * opacity;
                foreach (var l in Layers.Reverse().Where(l => l.IsDisplayable))
                {
                    l.DrawImage(reader, header, totalOpacity, back);
                }
            }
        }

        public RectTLBR DrawPsdToolImage(RandomAccessFileReader reader, in PsdFileHeader header, float opacity, NManagedImage back, PsdToolLayer[] childrenLayers, FlipType flipType)
        {
            var blendMode = (SectionDividerSetting?.Key ?? LayerRecord.BlendMode).BlendModeType;

            var flipLayerGroup = new FlipLayerGroup(childrenLayers);

            var left = int.MaxValue;
            var right = int.MinValue;
            var top = int.MaxValue;
            var bottom = int.MinValue;

            var bounds = new RectTLBR();
            if (blendMode != BlendModeType.PassThrough)
            {
                using var temp = new NManagedImage(back.Width, back.Height);

                foreach (var (t, l) in Layers.Reverse().Select(l => (childrenLayers.FirstOrDefault(c => c.LayerName == l.LayerRecord.UnicodeLayerName), l)).Where(t => t.Item1?.IsEnabled ?? t.l.IsDisplayable))
                {
                    if (t == null || flipLayerGroup.IsRender(t, flipType))
                    {
                        var newBounds = l.DrawPsdToolImage(reader, header, 1.0F, temp, t?.Children ?? [], flipType);
                        left = Math.Min(left, newBounds.Left);
                        right = Math.Max(right, newBounds.Right);
                        top = Math.Min(top, newBounds.Top);
                        bottom = Math.Max(bottom, newBounds.Bottom);
                    }
                }

                bounds = new RectTLBR(top, left, bottom, right);

                PsdImageCompositor.Blend(back, temp, bounds, LayerRecord.TotalOpacity * opacity, LayerRecord.BlendMode.BlendModeType);
            }
            else
            {
                // NOTE: どうもPSの通過モードでの合成結果は単純にグループの下までの合成結果に対して1レイヤーずつ合成するだけではないらしい
                //       一度グループ内で合成したものを下の画像と合成してそうだけども合成方法は不明(Compositeとも違う模様)
                // TODO: PSの通過モードの時の合成結果をちゃんと再現する
                var totalOpacity = LayerRecord.TotalOpacity * opacity;
                foreach (var (t, l) in Layers.Reverse().Select(l => (childrenLayers.FirstOrDefault(c => c.LayerName == l.LayerRecord.UnicodeLayerName), l)).Where(t => t.Item1?.IsEnabled ?? t.l.IsDisplayable))
                {
                    if (t == null || flipLayerGroup.IsRender(t, flipType))
                    {
                        var newBounds = l.DrawPsdToolImage(reader, header, totalOpacity, back, t?.Children ?? [], flipType);
                        left = Math.Min(left, newBounds.Left);
                        right = Math.Max(right, newBounds.Right);
                        top = Math.Min(top, newBounds.Top);
                        bottom = Math.Max(bottom, newBounds.Bottom);
                    }
                }

                bounds = new RectTLBR(top, left, bottom, right);
            }

            return bounds;
        }

        public RectTLBR GetBounds()
        {
            var top = int.MaxValue;
            var left = int.MaxValue;
            var right = int.MinValue;
            var bottom = int.MinValue;
            foreach (var l in Layers.Where(l => l.IsDisplayable))
            {
                var bounds = l.GetBounds();
                top = Math.Min(top, bounds.Top);
                left = Math.Min(left, bounds.Left);
                right = Math.Max(right, bounds.Right);
                bottom = Math.Max(bottom, bounds.Bottom);
            }

            return new RectTLBR(top, left, bottom, right);
        }

        public void DiscardCache()
        {
            foreach (var layer in Layers)
            {
                layer.DiscardCache();
            }
        }
    }

    file class LayerItem : IStructuredLayer
    {
        public LayerRecord LayerRecord { get; }

        public bool IsEnabled => LayerRecord.IsEnabled;

        public bool IsDisplayable => LayerRecord.IsDisplayable;

        ChannelImageData ChannelImageData { get; }

        NManagedImage? Cache { get; set; }

        public LayerItem(ChannelImageData channelImageData, LayerRecord layerRecord)
        {
            ChannelImageData = channelImageData;
            LayerRecord = layerRecord;
        }

        public void DrawImage(RandomAccessFileReader reader, in PsdFileHeader header, float opacity, NManagedImage back)
        {
            if (Cache == null)
            {
                Cache = ChannelImageData.ReadImage(reader, [], -1);
            }
            if (Cache != null)
            {
                PsdImageCompositor.Blend(back, Cache, LayerRecord.Bounds, LayerRecord.TotalOpacity * opacity, LayerRecord.BlendMode.BlendModeType);
            }
        }

        public RectTLBR DrawPsdToolImage(RandomAccessFileReader reader, in PsdFileHeader header, float opacity, NManagedImage back, PsdToolLayer[] childrenLayers, FlipType flipType)
        {
            DrawImage(reader, header, opacity, back);

            return LayerRecord.Bounds;
        }

        public RectTLBR GetBounds()
        {
            return LayerRecord.Bounds;
        }

        public void DiscardCache()
        {
            Cache?.Dispose();
            Cache = null;
        }
    }

    file class FlipLayerGroup
    {
        Dictionary<string, bool> HasFlipX { get; } = [];

        Dictionary<string, bool> HasFlipY { get; } = [];

        Dictionary<string, bool> HasFlipXY { get; } = [];

        HashSet<string> KnownLayerName { get; } = [];

        public FlipLayerGroup(PsdToolLayer[] layers)
        {
            foreach (var layer in layers)
            {
                KnownLayerName.Add(layer.PlainName);

                HasFlipX.TryAdd(layer.PlainName, false);
                HasFlipX[layer.PlainName] |= !layer.IsNotFlip && layer.FlipTypes.Contains(FlipType.X);

                HasFlipY.TryAdd(layer.PlainName, false);
                HasFlipY[layer.PlainName] |= !layer.IsNotFlip && layer.FlipTypes.Contains(FlipType.Y);

                HasFlipXY.TryAdd(layer.PlainName, false);
                HasFlipXY[layer.PlainName] |= !layer.IsNotFlip && layer.FlipTypes.Contains(FlipType.XY);
            }
        }

        public bool IsRender(PsdToolLayer layer, FlipType flipType)
        {
            if (!KnownLayerName.Contains(layer.PlainName))
            {
                return true;
            }

            return flipType switch
            {
                FlipType.X => HasFlipX[layer.PlainName] ? layer.FlipTypes.Contains(FlipType.X) : layer.IsNotFlip,
                FlipType.Y => HasFlipY[layer.PlainName] ? layer.FlipTypes.Contains(FlipType.Y) : layer.IsNotFlip,
                FlipType.XY => HasFlipXY[layer.PlainName] ? layer.FlipTypes.Contains(FlipType.XY) : layer.IsNotFlip,
                _ => layer.IsNotFlip
            };
        }
    }
}
