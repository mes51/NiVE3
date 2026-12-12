using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Text;
using NiVE3.Image;
using NiVE3.Plugin.ValueObject;
using NiVE3.PresetPlugin.Effect.Util.General;
using NiVE3.Shared.Util;

namespace NiVE3.PresetPlugin.Effect.Util.Noise
{
    static class MemoryNoiseProcessor
    {
        public static NManagedImage ProcessCpu(NImage image, ROI roi, Time layerTime, int seed, double[] weights)
        {
            if (weights.Length < 11)
            {
                throw new ArgumentException(null, nameof(weights));
            }

            var managedImage = image.ToManaged();
            if (weights.Sum() <= 0.0)
            {
                managedImage.GetDataSpan().Fill(Vector4.UnitW);
                return managedImage;
            }

            var totalWeights = weights.Sum();
            var pixelCount = managedImage.DataLength;
            var rand = new Xoroshiro(unchecked((uint)seed + (uint)layerTime.GetHashCode()));
            var segments = new List<(int type, int pos, int size, long seed)>();
            var pos = 0;
            while (pos < pixelCount)
            {
                var size = Math.Min(GenerateBlockSize(managedImage.Width, rand), pixelCount - pos);
                var type = 0;
                var r = rand.NextDouble() * totalWeights;
                for (var i = 0; i < weights.Length; i++)
                {
                    if (r < weights[i])
                    {
                        type = i;
                        break;
                    }
                    r -= weights[i];
                }

                segments.Add((type, pos, size, rand.NextInt64()));

                pos += size;
            }

            var buffer = ArrayPool<int>.Shared.Rent(pixelCount);
            buffer.AsSpan(0, pixelCount).Clear();
            Parallel.ForEach(segments, t =>
            {
                var segmentRand = new Xoroshiro(t.seed);
                var size = t.size;
                var segmentPos = t.pos;
                if (segmentRand.Chance(0.7) && size > 4)
                {
                    var headerSize = buffer.AsSpan(segmentPos, pixelCount - segmentPos).WriteHeader(segmentRand, size);
                    size -= headerSize;
                    segmentPos += headerSize;
                }

                var slice = buffer.AsSpan(segmentPos, size);
                switch (t.type)
                {
                    case 1:
                        slice.WriteDebug(segmentRand);
                        break;
                    case 2:
                        slice.WritePointer(segmentRand);
                        break;
                    case 3:
                        slice.WriteInt(segmentRand);
                        break;
                    case 4:
                        slice.WriteFloat(segmentRand);
                        break;
                    case 5:
                        slice.WriteAscii(segmentRand);
                        break;
                    case 6:
                        slice.WriteUnicode(segmentRand);
                        break;
                    case 7:
                        slice.WriteStruct(segmentRand);
                        break;
                    case 8:
                        slice.WriteRandom(segmentRand);
                        break;
                    case 9:
                        slice.WriteImage(segmentRand, managedImage.Width);
                        break;
                    case 10:
                        slice.WriteAssembly(segmentRand);
                        break;
                }
            });

            SwapChannelAndIgnoreAlpha(buffer, pixelCount);

            using var noiseImage = new NManagedImage(managedImage.Width, managedImage.Height);
            ImageConversion.ConvertToBGRA128(buffer, noiseImage.Data, noiseImage.DataLength);

            ImageBlendProcessor.TransferSameSizeCpu(managedImage, noiseImage, roi);

            ArrayPool<int>.Shared.Return(buffer);

            return managedImage;
        }

        static int GenerateBlockSize(int width, Xoroshiro rand)
        {
            var e = Math.Pow(rand.NextDouble(), 3.0);
            var size = 0;
            if (rand.Chance(0.15))
            {
                size = width * rand.Next(8, 1) + rand.Next(3, -2);
            }
            else
            {
                size = (int)(4.0 + e * width * 60.0);
            }

            return Math.Max(4, size);
        }

        static void SwapChannelAndIgnoreAlpha(int[] pixels, int pixelCount)
        {
            if (Avx2.IsSupported)
            {
                var shuffleMask = Vector256.Create((byte)2, 1, 0, 3, 6, 5, 4, 7, 10, 9, 8, 11, 14, 13, 12, 15, 2, 1, 0, 3, 6, 5, 4, 7, 10, 9, 8, 11, 14, 13, 12, 15);
                var alphaMask = Vector256.Create(0xFF000000U).AsByte();

                var vectorCount = pixelCount / Vector256<int>.Count;
                Parallel.For(0, vectorCount, i =>
                {
                    ref var target = ref pixels[i * Vector256<int>.Count];
                    var bgra = Avx2.Shuffle(Vector256.LoadUnsafe(ref target).AsByte(), shuffleMask) | alphaMask;
                    bgra.AsInt32().StoreUnsafe(ref target);
                });

                for (var i = vectorCount * Vector256<int>.Count; i < pixelCount; i++)
                {
                    var pixel = unchecked((uint)pixels[i]);
                    pixels[i] = unchecked((int)(0xFF000000U | ((pixel & 0xFFU) << 16) | (pixel & 0xFF00U) | ((pixel >> 16) & 0xFFU)));
                }
            }
            else
            {
                var shuffleMask = Vector128.Create((byte)2, 1, 0, 3, 6, 5, 4, 7, 10, 9, 8, 11, 14, 13, 12, 15);
                var alphaMask = Vector128.Create(0xFF000000U).AsByte();

                var vectorCount = pixelCount / Vector128<int>.Count;
                Parallel.For(0, vectorCount, i =>
                {
                    ref var target = ref pixels[i * Vector128<int>.Count];
                    var bgra = Ssse3.Shuffle(Vector128.LoadUnsafe(ref target).AsByte(), shuffleMask) | alphaMask;
                    bgra.AsInt32().StoreUnsafe(ref target);
                });

                for (var i = vectorCount * Vector128<int>.Count; i < pixelCount; i++)
                {
                    var pixel = unchecked((uint)pixels[i]);
                    pixels[i] = unchecked((int)(0xFF000000U | ((pixel & 0xFFU) << 16) | (pixel & 0xFF00U) | ((pixel >> 16) & 0xFFU)));
                }
            }
        }
    }

    file static class WriteNoiseExtensions
    {
        static readonly char[][] Words = [..new string[]
        {
            "Lorem", "ipsum", "dolor", "sit", "amet", "consectetur", "adipiscing", "elit", "Pellentesque", "porta",
            "ligula", "vitae", "sapien", "laoreet", "a", "rutrum", "quam", "tristique", "Vivamus", "accumsan",
            "at", "neque", "non", "hendrerit", "tempus", "mollis", "ullamcorper", "Praesent", "consequat", "nunc",
            "vel", "varius", "ornare", "Donec", "ut", "tempor", "felis", "vestibulum", "maximus", "metus",
            "id", "viverra", "Mauris", "mauris", "Sed", "odio", "in", "lectus", "scelerisque", "et",
            "vulputate", "feugiat", "nulla", "posuere", "gravida", "dui", "Suspendisse", "volutpat", "vehicula", "Nam",
            "est", "Vestibulum", "lorem", "quis", "placerat", "cursus", "facilisis", "eleifend", "Nullam", "porttitor", "aliquam"
        }.Select(w => w.ToCharArray())];

        static readonly byte[][] AsciiWords = [.. Words.Select(w => w.Select(c => (byte)c).ToArray())];

        public static int WriteHeader(this Span<int> buffer, Xoroshiro rand, int size)
        {
            Span<int> convertBuffer = stackalloc int[4];

            var length = Math.Min(convertBuffer.Length, buffer.Length);

            var sp = MemoryMarshal.Cast<int, ulong>(convertBuffer);
            sp[0] = (ulong)((long)(size - length) * sizeof(int)) | (rand.Chance(0.5) ? 1UL : 0UL);
            convertBuffer[2] = unchecked((int)(rand.NextUInt()));
            convertBuffer[3] = unchecked((int)(0xABCDEF00U | (uint)rand.Next(256)));

            convertBuffer[0..length].CopyTo(buffer);

            return length;
        }

        public static void WriteDebug(this Span<int> buffer, Xoroshiro rand)
        {
            ReadOnlySpan<byte> Codes = [0xCD, 0xDD, 0xFD, 0xFE, 0xEE, 0xAB, 0xBA, 0xAD, 0xFF, 0x00, 0xCC];

            var code = Codes[rand.Next(Codes.Length)];
            MemoryMarshal.Cast<int, byte>(buffer).Fill(code);
        }

        public static void WritePointer(this Span<int> buffer, Xoroshiro rand)
        {
            var baseHigh = (rand.Chance(0.6) ? (ulong)(0x00007FF0 + rand.Next(0xF)) : (ulong)(0x000001A0 + rand.Next(0x80))) << 32;
            var baseLow = (uint)(rand.Next(0x7FFFFFFF) & ~0xF);
            var stride = 16U << rand.Next(4);
            var nullRate = rand.NextDouble() * 0.4;

            var ulongBuffer = MemoryMarshal.Cast<int, ulong>(buffer);
            for (var i = 0; i < ulongBuffer.Length; i++)
            {
                if (!rand.Chance(nullRate))
                {
                    var low = 0U;
                    if (rand.Chance(0.15))
                    {
                        low = (uint)(rand.Next() & ~0x7);
                    }
                    else
                    {
                        low = unchecked(baseLow + (uint)rand.Next(64) * stride);
                    }
                    ulongBuffer[i] = baseHigh | low;
                }
            }
        }

        public static void WriteInt(this Span<int> buffer, Xoroshiro rand)
        {
            var mode = rand.Next(3);
            var max = 1 << rand.Next(20, 3);

            var value = rand.Next(max);

            switch (mode)
            {
                case 0:
                    for (var i = 0; i < buffer.Length; i++)
                    {
                        value = unchecked(value + 1);
                        buffer[i] = value;
                    }
                    break;
                case 1:
                    for (var i = 0; i < buffer.Length; i++)
                    {
                        buffer[i] = rand.Next(max);
                    }
                    break;
                default:
                    for (var i = 0; i < buffer.Length; i++)
                    {
                        value = unchecked(value + rand.Next(4, -3));
                        buffer[i] = value;
                    }
                    break;
            }
        }

        public static void WriteFloat(this Span<int> buffer, Xoroshiro rand)
        {
            var scale = Math.Exp(rand.NextDouble() * 12.0 - 4.0);
            var frequency = rand.NextDouble() * 0.5 + 0.01;
            var noise = rand.NextDouble() * 0.5;
            var phase = rand.NextDouble() * Math.PI * 2.0;

            if (rand.Chance(0.25))
            {
                var doubleBuffer = MemoryMarshal.Cast<int, double>(buffer);
                for (var i = 0; i < doubleBuffer.Length; i++)
                {
                    if (rand.Chance(0.98))
                    {
                        doubleBuffer[i] = (Math.Sin(i * frequency + phase) + (rand.NextDouble() - 0.5) * noise) * scale;
                    }
                }
            }
            else
            {
                var floatBuffer = MemoryMarshal.Cast<int, float>(buffer);
                for (var i = 0; i < floatBuffer.Length; i++)
                {
                    if (rand.Chance(0.98))
                    {
                        floatBuffer[i] = (float)((Math.Sin(i * frequency + phase) + (rand.NextDouble() - 0.5) * noise) * scale);
                    }
                }
            }
        }

        public static void WriteAscii(this Span<int> buffer, Xoroshiro rand)
        {
            var byteBuffer = MemoryMarshal.Cast<int, byte>(buffer);
            for (var i = 0; i < byteBuffer.Length;)
            {
                if (rand.Chance(0.15))
                {
                    var length = Math.Min(rand.Next(8, 1), byteBuffer.Length - i);
                    byteBuffer.Slice(i, length).Fill((byte)' ');
                    i += length;
                }
                else if (rand.Chance(0.3))
                {
                    var length = Math.Min(rand.Next(8, 1), byteBuffer.Length - i);
                    for (var n = 0; n < length && i < byteBuffer.Length; n++, i++)
                    {
                        byteBuffer[i] = (byte)rand.Next(0x3A, 0x30);
                    }
                }
                else
                {
                    var word = AsciiWords[rand.Next(AsciiWords.Length)];
                    var length = Math.Min(word.Length, byteBuffer.Length - i);
                    word[..length].CopyTo(byteBuffer[i..]);
                    i += length;
                }

                if (rand.Chance(0.05))
                {
                    i++;
                }
            }
        }

        public static void WriteUnicode(this Span<int> buffer, Xoroshiro rand)
        {
            var charBuffer = MemoryMarshal.Cast<int, char>(buffer);

            for (var i = 0; i < charBuffer.Length;)
            {
                var word = Words[rand.Next(Words.Length)];
                var length = Math.Min(word.Length, charBuffer.Length - i);
                word[..length].CopyTo(charBuffer[i..]);
                i += length + 1;
            }
        }

        public static void WriteStruct(this Span<int> buffer, Xoroshiro rand)
        {
            var fieldCount = rand.Next(24, 2);
            var kinds = new int[fieldCount];
            var consts = new uint[fieldCount];
            for (var i = 0; i < fieldCount; i++)
            {
                kinds[i] = rand.Next(5);
                consts[i] = rand.NextUInt();
            }

            var uintBuffer = MemoryMarshal.Cast<int, uint>(buffer);
            var record = 0U;
            for (var i = 0; i < uintBuffer.Length; record++)
            {
                for (var f = 0; f < fieldCount && i < uintBuffer.Length; f++, i++)
                {
                    switch (kinds[f])
                    {
                        case 0:
                            uintBuffer[i] = consts[f];
                            break;
                        case 1:
                            uintBuffer[i] = unchecked(record * (uint)rand.Next(3, 1));
                            break;
                        case 2:
                            uintBuffer[i] = rand.NextUInt();
                            break;
                        case 3:
                            uintBuffer[i] = unchecked(consts[f] + (record & 0xFF) * 0x10000U);
                            break;
                    }
                }
            }
        }

        public static void WriteRandom(this Span<int> buffer, Xoroshiro rand)
        {
            var uintBuffer = MemoryMarshal.Cast<int, uint>(buffer);
            for (var i = 0; i < uintBuffer.Length; i++)
            {
                uintBuffer[i] = rand.NextUInt();
            }
        }

        public static void WriteImage(this Span<int> buffer, Xoroshiro rand, int baseWidth)
        {
            Span<int> Color1 = stackalloc int[4];
            Span<int> ColorDiff = stackalloc int[4];

            var width = baseWidth * 2 > 16 ? rand.Next(baseWidth * 2, 16) : 16;
            var channels = rand.Chance(0.7) ? 4 : 3;
            for (var i = 0; i < Color1.Length; i++)
            {
                Color1[i] = rand.Next(256);
                ColorDiff[i] = rand.Next(256) - Color1[i];
            }

            var fx = rand.NextDouble() * 0.2;
            var fy = rand.NextDouble() * 0.2;
            var byteBuffer = MemoryMarshal.Cast<int, byte>(buffer);
            for (int i = 0, k = 0; i < byteBuffer.Length; k++)
            {
                var x = k % width;
                var y = k / width;
                var t = 0.5 + 0.5 * Math.Sin(x * fx + y * fy);

                for (var c = 0; c < channels && i < byteBuffer.Length; c++, i++)
                {
                    byteBuffer[i] = (byte)(Color1[c] + ColorDiff[c] * t);
                }
            }
        }

        public static void WriteAssembly(this Span<int> buffer, Xoroshiro rand)
        {
            ReadOnlySpan<byte> OpCodes = [0x88, 0x06, 0x9A, 0x80, 0xCC, 0x38, 0x8D, 0x07, 0x7F, 0x84, 0xE9, 0x70, 0x30, 0x20, 0x28, 0x40, 0xCA, 0x08, 0x48, 0xF7, 0x10, 0xC0, 0xE6, 0x90];

            var byteBuffer = MemoryMarshal.Cast<int, byte>(buffer);
            for (var i = 0; i < byteBuffer.Length;)
            {
                if (rand.Chance(0.2))
                {
                    byteBuffer[i] = (byte)rand.Next(256);
                }
                else
                {
                    byteBuffer[i] = OpCodes[rand.Next(OpCodes.Length)];
                }
                i++;

                if (rand.Chance(0.03))
                {
                    var pad = rand.Next(16, 2);
                    for (var n = 0; n < pad && i < byteBuffer.Length; n++, i++)
                    {
                        byteBuffer[i] = 0xCC;
                    }
                }
            }
        }
    }
}
