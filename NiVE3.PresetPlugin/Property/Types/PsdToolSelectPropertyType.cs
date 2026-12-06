using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using NiVE3.Plugin.Property;
using NiVE3.Plugin.Property.Types;
using NiVE3.Plugin.ValueObject;
using NiVE3.Shared.Extension;

namespace NiVE3.PresetPlugin.Property.Types
{
    class PsdToolSelectPropertyType : IPropertyType
    {
        public static readonly PsdToolSelectPropertyType Instance = new PsdToolSelectPropertyType();

        public InterpolationType SupportedInterpolationTypes => InterpolationType.None;

        public bool IsSupportedExpression => false;

        public bool IsSupportedGraphEditor => false;

        private PsdToolSelectPropertyType() { }

        public object? ConvertToExpressionValue(object? value)
        {
            return (value as PsdToolLayerSelectParameter)?.ConvertToExpressionValue();
        }

        public Span<byte> ConvertToHashBase(object? value)
        {
            if (value is not PsdToolLayerSelectParameter parameters)
            {
                return [];
            }

            var result = new List<byte>();
            var nodes = new Queue<PsdLayerTree>();
            result.AddRange(parameters.IgnoreForceVisible ? (byte)1 : (byte)0);
            foreach (var l in parameters.Layers)
            {
                nodes.Enqueue(l);
            }
            while (nodes.Count > 0)
            {
                var l = nodes.Dequeue();

                var nameBytes = MemoryMarshal.Cast<char, byte>(l.LayerName.AsSpan());
                result.AddRange(nameBytes);
                result.Add(l.IsEnabled ? (byte)1 : (byte)0);
                foreach (var c in l.Children)
                {
                    nodes.Enqueue(c);
                }
            }

            return result.ToArray();
        }

        public object? DeserializeValue(object? serializedValue)
        {
            return PsdToolLayerSelectParameter.Deserialize(serializedValue);
        }

        public object? Interpolate(IReadOnlyList<KeyFrame> keyFrames, Time time)
        {
            var baseKeyFrameIndex = keyFrames.FindLastIndex(k => k.Time <= time);
            if (baseKeyFrameIndex < 0)
            {
                return keyFrames[0].Value;
            }
            else if (baseKeyFrameIndex >= keyFrames.Count - 1)
            {
                return keyFrames[baseKeyFrameIndex].Value;
            }
            return keyFrames[baseKeyFrameIndex].Value;
        }

        public object? SerializeValue(object? value)
        {
            return (value as PsdToolLayerSelectParameter)?.Serialize();
        }

        public bool TryConvertFromExpressionValue(object? expressionValue, object? rawValue, out object? value)
        {
            throw new NotImplementedException();
        }
    }
}
