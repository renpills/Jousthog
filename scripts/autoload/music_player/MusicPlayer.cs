using Godot;

namespace Jousthog;

public partial class MusicPlayer : Node
{
	[Export] private bool _playWhilePaused = false;

	private static AudioStreamPlayer _player = null;

	public static MusicPlayer Singleton { get; private set; } = null;

	public override void _EnterTree()
	{
		if (Singleton != null)
		{
			QueueFree();
			return;
		}

		Singleton = this;

		if (_playWhilePaused)
			ProcessMode = ProcessModeEnum.Always;
	}

	public override void _Ready()
	{
		if (Singleton != this)
			return;

		_player = new() { Bus = "Music" };
		AddChild(_player);
	}

	public override void _ExitTree()
	{
		if (Singleton != this)
			return;
		
		Singleton = null;
	}

	public static void Play(AudioStream stream, bool looping = true, float volumeDb = 0f)
	{
		if (stream == null)
		{
			GD.PushError("Stream is null");
			return;
		}
		
		if (_player.Stream == stream && _player.Playing)
			return;

		if (looping) ToggleLooping(stream, true);
		else ToggleLooping(stream, false);

		_player.Stream = stream;
		_player.VolumeDb = volumeDb;
		_player.Play();
	}

	public static void Stop()
	{
		_player.Stop();
		_player.Stream = null;
	}

	private static void ToggleLooping(AudioStream stream, bool toggled)
	{
		switch (stream)
		{
			case AudioStreamOggVorbis ogg:
				ogg.Loop = toggled;
				break;
			case AudioStreamMP3 mp3:
				mp3.Loop = toggled;
				break;
			case AudioStreamWav wav:
				wav.LoopMode = toggled ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled;
				break;
		}
	}
}
