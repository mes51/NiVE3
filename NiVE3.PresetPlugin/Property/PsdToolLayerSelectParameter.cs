using System;
using System.Collections.Generic;
using System.IO.Hashing;
using System.Runtime.InteropServices;
using System.Text;
using NiVE3.PresetPlugin.Internal.Mvvm;
using NiVE3.PresetPlugin.Internal.Psd;
using NiVE3.PresetPlugin.Internal.Psd.Structs.Layer;
using NiVE3.Shared.Extension;

namespace NiVE3.PresetPlugin.Property
{
    record PsdToolLayerSelectParameter(PsdLayerTree[] Layers, bool IgnoreForceVisible)
    {
        static readonly byte[] TrueHashValue = [1];

        static readonly byte[] FalseHashValue = [0];

        public object Serialize()
        {
            return new Dictionary<string, object?>
            {
                { nameof(Layers), Layers.Select(l => l.Serialize()).ToArray() },
                { nameof(IgnoreForceVisible), IgnoreForceVisible }
            };
        }

        public object ConvertToExpressionValue()
        {
            return new Dictionary<string, object?>
            {
                { "ignoreForceVisible", IgnoreForceVisible },
                { "layers", Layers.Select(l => l.ConvertToExpressionValue()).ToArray() }
            };
        }

        public void ApplyEnabledToLayers(PsdToolLayer[] layers)
        {
            foreach (var (t, l) in layers.Select(l => (Layers.FirstOrDefault(t => t.PlainName == l.PlainName), l)))
            {
                t?.ApplyEnabledToLayers(l);
            }
        }

        public void CalcHash(XxHash3 hash)
        {
            hash.Append(IgnoreForceVisible ? TrueHashValue : FalseHashValue);
            var nodes = new Queue<PsdLayerTree>();
            foreach (var l in Layers)
            {
                nodes.Enqueue(l);
            }
            while (nodes.Count > 0)
            {
                var l = nodes.Dequeue();

                var nameBytes = MemoryMarshal.Cast<char, byte>(l.LayerName.AsSpan());
                hash.Append(nameBytes);
                hash.Append(l.IsEnabled ?  TrueHashValue : FalseHashValue);
                foreach (var c in l.Children)
                {
                    nodes.Enqueue(c);
                }
            }
        }

        public static PsdToolLayerSelectParameter? Deserialize(object? serializedValue)
        {
            if (serializedValue is not IDictionary<string, object?> dictionary ||
                !dictionary.TryGetValue(nameof(Layers), out IDictionary<string, object?>[]? serializedLayers) ||
                !dictionary.TryGetValue(nameof(IgnoreForceVisible), out bool? ignoreForceVisible))
            {
                return null;
            }

            return new PsdToolLayerSelectParameter([..serializedLayers.Select(PsdLayerTree.Deserialize).NonNull()], ignoreForceVisible.Value);
        }

        public static PsdToolLayerSelectParameter FromPsdFile(PsdFile psdFile)
        {
            return new PsdToolLayerSelectParameter(PsdLayerTree.FromLayerInfos(psdFile.LayerAndMaskInformation.LayerInfo.GetPsdToolLayer()), false);
        }
    }

    record PsdLayerTree(string LayerName, string PlainName, bool IsEnabled, PsdLayerTree[] Children)
    {
        public object Serialize()
        {
            return new Dictionary<string, object?>
            {
                { nameof(LayerName), LayerName },
                { nameof(PlainName), PlainName },
                { nameof(IsEnabled), IsEnabled },
                { nameof(Children), Children.Length > 0 ? Children.Select(c => c.Serialize()).ToArray() : null },
            };
        }

        public object ConvertToExpressionValue()
        {
            return new Dictionary<string, object?>
            {
                { "layerName", LayerName },
                { "plainName", PlainName },
                { "isEnabled", IsEnabled },
                { "children", Children.Length > 0 ? Children.Select(c => c.ConvertToExpressionValue()).ToArray() : null },
            };
        }

        public void ApplyEnabledToLayers(PsdToolLayer layer)
        {
            layer.IsEnabled = IsEnabled;

            foreach (var (t, l) in layer.Children.Select(c => (Children.FirstOrDefault(t => t.PlainName == c.PlainName), c)))
            {
                t?.ApplyEnabledToLayers(l);
            }
        }

        public static PsdLayerTree? Deserialize(object? serializedValue)
        {
            if (serializedValue is not IDictionary<string, object> dictionary ||
                !dictionary.TryGetValue(nameof(LayerName), out string? layerName) ||
                !dictionary.TryGetValue(nameof(PlainName), out string? plainName) ||
                !dictionary.TryGetValue(nameof(IsEnabled), out bool? isEnabled))
            {
                return null;
            }

            dictionary.TryGetValue(nameof(Children), out IDictionary<string, object?>[]? children);

            return new PsdLayerTree(layerName, plainName, isEnabled.Value, children?.Select(Deserialize)?.NonNull()?.ToArray() ?? []);
        }

        public static PsdLayerTree[] FromLayerInfos(PsdToolLayer[] layers)
        {
            var groupedLayers = layers.ToLookup(l => l.PlainName);

            return [..groupedLayers.Select(g => g.FirstOrDefault(l => l.IsNotFlip) ?? g.First()).Select(FromLayerInfo)];
        }

        static PsdLayerTree FromLayerInfo(PsdToolLayer layer)
        {
            return new PsdLayerTree(layer.LayerName, layer.PlainName, layer.IsEnabled, FromLayerInfos(layer.Children));
        }
    }
}
