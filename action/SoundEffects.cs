using Godot;
using System;

public static class SoundEffects
{
	private static AudioStreamWav _swingSound;
	private static AudioStreamWav _hitSound;
	private static AudioStreamWav _hurtSound;
	private static AudioStreamWav _winSound;
	private static AudioStreamWav _pickupSound;
	private static AudioStreamWav _shootSound;

	public static void PlaySwing(Node owner) => Play(owner, _swingSound ??= CreateTone(320f, 140f, 0.08f, 0.25f, noiseMix: 0.35f));
	public static void PlayHit(Node owner) => Play(owner, _hitSound ??= CreateTone(210f, 90f, 0.11f, 0.4f, noiseMix: 0.45f));
	public static void PlayHurt(Node owner) => Play(owner, _hurtSound ??= CreateTone(160f, 70f, 0.18f, 0.45f, noiseMix: 0.2f));
	public static void PlayWin(Node owner) => Play(owner, _winSound ??= CreateArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.35f));
	public static void PlayPickup(Node owner) => Play(owner, _pickupSound ??= CreateArpeggio(new[] { 587.33f, 880.0f }, 0.07f, 0.35f));
	public static void PlayShoot(Node owner) => Play(owner, _shootSound ??= CreateTone(520f, 220f, 0.09f, 0.3f, noiseMix: 0.25f));

	private static void Play(Node owner, AudioStreamWav stream)
	{
		if (owner == null || !GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree())
			return;

		var player = new AudioStreamPlayer
		{
			Stream = stream,
			Bus = "Master"
		};
		owner.GetTree().Root.AddChild(player);
		player.Finished += player.QueueFree;
		player.Play();
	}

	private static AudioStreamWav CreateTone(float startFreq, float endFreq, float durationSec, float volume, float noiseMix)
	{
		const int sampleRate = 22050;
		int sampleCount = Mathf.Max(1, (int)(sampleRate * durationSec));
		byte[] data = new byte[sampleCount * 2];
		var rng = new Random(42);
		double phase = 0.0;

		for (int i = 0; i < sampleCount; i++)
		{
			float t = (float)i / sampleCount;
			float freq = Mathf.Lerp(startFreq, endFreq, t);
			float env = 1.0f - t;
			phase += (2.0 * Math.PI * freq) / sampleRate;

			float wave = (float)Math.Sin(phase);
			float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
			float sample = (wave * (1.0f - noiseMix) + noise * noiseMix) * env * volume;

			short pcm = (short)Mathf.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
			data[i * 2] = (byte)(pcm & 0xFF);
			data[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
		}

		return BuildWav(data, sampleRate);
	}

	private static AudioStreamWav CreateArpeggio(float[] notes, float noteDurationSec, float volume)
	{
		const int sampleRate = 22050;
		int samplesPerNote = Mathf.Max(1, (int)(sampleRate * noteDurationSec));
		int totalSamples = samplesPerNote * notes.Length;
		byte[] data = new byte[totalSamples * 2];
		double phase = 0.0;

		for (int n = 0; n < notes.Length; n++)
		{
			float freq = notes[n];
			for (int i = 0; i < samplesPerNote; i++)
			{
				float t = (float)i / samplesPerNote;
				float env = 1.0f - t * 0.6f;
				phase += (2.0 * Math.PI * freq) / sampleRate;
				float sample = (float)Math.Sin(phase) * env * volume;

				int idx = (n * samplesPerNote + i) * 2;
				short pcm = (short)Mathf.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
				data[idx] = (byte)(pcm & 0xFF);
				data[idx + 1] = (byte)((pcm >> 8) & 0xFF);
			}
		}

		return BuildWav(data, sampleRate);
	}

	private static AudioStreamWav BuildWav(byte[] data, int sampleRate)
	{
		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = sampleRate,
			Stereo = false,
			Data = data
		};
	}
}
