namespace MysteryHunt.Core
{
    /// <summary>
    /// Comprime la voz a la cuarta parte (IMA ADPCM, 4 bits por muestra). Cada paquete se entiende solo:
    /// si uno se pierde, el siguiente suena bien.
    /// </summary>
    public static class VoiceCodec
    {
        public const int SampleRate = 16000;
        /// <summary>Muestras por paquete: una décima de segundo.</summary>
        public const int FrameSamples = 1600;
        public const int HeaderBytes = 4;
        public const int FrameBytes = VoiceCodec.HeaderBytes + VoiceCodec.FrameSamples / 2;

        private static readonly int[] IndexTable = { -1, -1, -1, -1, 2, 4, 6, 8 };
        private static readonly int[] StepTable =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143,
            157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552,
            1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487,
            12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
        };

        /// <summary>Convierte FrameSamples muestras de -1 a 1 en un paquete. index conserva el ajuste entre paquetes.</summary>
        public static byte[] Encode(float[] samples, ref int index)
        {
            byte[] data = new byte[FrameBytes];
            int predicted = ToShort(samples[0]);
            data[0] = (byte)(predicted & 255);
            data[1] = (byte)((predicted >> 8) & 255);
            data[2] = (byte)index;
            for (int i = 0; i < FrameSamples; i++)
            {
                int code = Step(ToShort(samples[i]), ref predicted, ref index);
                data[HeaderBytes + i / 2] |= (byte)(i % 2 == 0 ? code : code << 4);
            }
            return data;
        }

        /// <summary>Llena output con el paquete que empieza en offset. Devuelve falso si no es un paquete válido.</summary>
        public static bool Decode(byte[] data, int offset, float[] output)
        {
            if (data.Length - offset != FrameBytes || output.Length < FrameSamples) return false;
            int predicted = (short)(data[offset] | (data[offset + 1] << 8));
            int index = data[offset + 2];
            if (index >= StepTable.Length) return false;
            for (int i = 0; i < FrameSamples; i++)
            {
                int packed = data[offset + HeaderBytes + i / 2];
                Apply(i % 2 == 0 ? packed & 15 : packed >> 4, ref predicted, ref index);
                output[i] = predicted / 32768f;
            }
            return true;
        }

        private static int ToShort(float value)
        {
            return (int)(Mathx.Clamp(value, -1f, 1f) * 32767f);
        }

        private static int Step(int sample, ref int predicted, ref int index)
        {
            int step = StepTable[index];
            int diff = sample - predicted;
            int code = 0;
            if (diff < 0)
            {
                code = 8;
                diff = -diff;
            }
            if (diff >= step) { code |= 4; diff -= step; }
            if (diff >= step >> 1) { code |= 2; diff -= step >> 1; }
            if (diff >= step >> 2) code |= 1;
            Apply(code, ref predicted, ref index);
            return code;
        }

        private static void Apply(int code, ref int predicted, ref int index)
        {
            int step = StepTable[index];
            int delta = step >> 3;
            if ((code & 4) != 0) delta += step;
            if ((code & 2) != 0) delta += step >> 1;
            if ((code & 1) != 0) delta += step >> 2;
            predicted += (code & 8) != 0 ? -delta : delta;
            predicted = predicted > 32767 ? 32767 : (predicted < -32768 ? -32768 : predicted);
            index += IndexTable[code & 7];
            index = index < 0 ? 0 : (index > 88 ? 88 : index);
        }
    }
}
