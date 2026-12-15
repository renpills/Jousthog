using Godot;

public partial class MusicPlayer : Node
{
	public static MusicPlayer Singleton { get; private set; } = null;

	[Export] private bool _playWhilePaused = false;

	private static AudioStreamPlayer _player = null;

	public static AudioStream CurrentTrack => _player?.Stream;
	public static bool IsPlaying => _player != null && _player.Playing;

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

		_player.Finished += OnFinished;
	}

	public override void _ExitTree()
	{
		if (Singleton != this)
			return;
		
		Singleton = null;
	}

	private void OnFinished()
	{
		if (_player.Stream != null)
			_player.Play();
	}

	public static void Play(AudioStream stream, bool looping = true, float volumeDb = 0f)
	{
		if (stream == null)
			return;
		
		if (_player.Stream == stream && _player.Playing)
			return;
		
		_player.Stop();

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
				ogg.Loop = true;
				break;
			case AudioStreamMP3 mp3:
				mp3.Loop = true;
				break;
			case AudioStreamWav wav:
				wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
				break;
		}
	}
}
