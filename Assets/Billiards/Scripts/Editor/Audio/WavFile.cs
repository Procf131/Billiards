using System.IO;
using System.Text;

namespace Billiards.EditorTools
{
    /// <summary>Packs samples between -1 and 1 into a mono 16-bit WAV file.</summary>
    internal static class WavFile
    {
        private const short PcmFormat = 1;
        private const short Channels = 1;
        private const short BytesPerSample = 2;
        private const int HeaderSize = 44;

        public static byte[] Encode(float[] samples, int sampleRate)
        {
            int dataSize = samples.Length * BytesPerSample;
            using (var stream = new MemoryStream(HeaderSize + dataSize))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(HeaderSize - 8 + dataSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));

                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16); // size of the format block that follows
                writer.Write(PcmFormat);
                writer.Write(Channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * Channels * BytesPerSample);
                writer.Write((short)(Channels * BytesPerSample));
                writer.Write((short)(BytesPerSample * 8));

                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);
                foreach (float sample in samples) writer.Write((short)(sample * short.MaxValue));

                writer.Flush();
                return stream.ToArray();
            }
        }
    }
}
