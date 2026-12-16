using System.IO;
using System.Text;
using UnityEngine;

namespace BlightedHorizon
{
	[RequireComponent(typeof(AudioListener))]
	public class AudioCapture : MonoBehaviour
	{
		public string path;

		private MemoryStream data = new MemoryStream();

		private int channels = 2;

		private int rate;

		private readonly object gate = new object();

		public long Bytes
		{
			get
			{
				lock (gate)
				{
					return data.Length;
				}
			}
		}

		private void Awake()
		{
			rate = AudioSettings.outputSampleRate;
		}

		private void OnAudioFilterRead(float[] buf, int ch)
		{
			channels = ch;
			lock (gate)
			{
				byte[] array = new byte[buf.Length * 2];
				for (int i = 0; i < buf.Length; i++)
				{
					short num = (short)(Mathf.Clamp(buf[i], -1f, 1f) * 32767f);
					array[i * 2] = (byte)num;
					array[i * 2 + 1] = (byte)(num >> 8);
				}
				data.Write(array, 0, array.Length);
			}
		}

		public void Save()
		{
			byte[] array;
			lock (gate)
			{
				array = data.ToArray();
			}
			using BinaryWriter binaryWriter = new BinaryWriter(File.Create(path));
			binaryWriter.Write(Encoding.ASCII.GetBytes("RIFF"));
			binaryWriter.Write(36 + array.Length);
			binaryWriter.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
			binaryWriter.Write(16);
			binaryWriter.Write((short)1);
			binaryWriter.Write((short)channels);
			binaryWriter.Write(rate);
			binaryWriter.Write(rate * channels * 2);
			binaryWriter.Write((short)(channels * 2));
			binaryWriter.Write((short)16);
			binaryWriter.Write(Encoding.ASCII.GetBytes("data"));
			binaryWriter.Write(array.Length);
			binaryWriter.Write(array);
		}
	}
}
