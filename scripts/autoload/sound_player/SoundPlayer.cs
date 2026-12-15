using System.Collections.Generic;
using Godot;

namespace Jousthog;

public partial class SoundPlayer : Node
{
	public static SoundPlayer Singleton { get; private set; } = null;

	[Export] private int _poolSize1D = 0;
	[Export] private int _poolSize2D = 0;
	[Export] private int _poolSize3D = 0;

	private static readonly Stack<AudioStreamPlayer> _pool1D = [];
	private static readonly Stack<AudioStreamPlayer2D> _pool2D = [];
	private static readonly Stack<AudioStreamPlayer3D> _pool3D = [];

	private static readonly List<(AudioStreamPlayer2D player, Node2D target)> _attached2D = [];
	private static readonly List<(AudioStreamPlayer3D player, Node3D target)> _attached3D = [];

	#region Godot lifecycle
	public override void _EnterTree()
	{
		if (Singleton != null)
		{
			QueueFree();
			return;
		}

		Singleton = this;
		ProcessMode = ProcessModeEnum.Always;
	}

	public override void _Ready()
	{
		if (Singleton != this)
			return;

		InitializePool1D();
		InitializePool2D();
		InitializePool3D();		
	}

	public override void _ExitTree()
	{
		if (Singleton != this)
			return;

		Singleton = null;
	}

    public override void _Process(double delta)
	{
		ProcessAttachedNode2D();
		ProcessAttachedNode3D();
	}

	#endregion

	#region Initialize pools
	private void InitializePool1D()
	{
		for (int i = 0; i < _poolSize1D; i++)
			_pool1D.Push(CreatePlayer1D());
	}

	private void InitializePool2D()
	{
		for (int i = 0; i < _poolSize2D; i++)
			_pool2D.Push(CreatePlayer2D());
	}

	private void InitializePool3D()
	{
		for (int i = 0; i < _poolSize3D; i++)
			_pool3D.Push(CreatePlayer3D());
	}
	#endregion

	#region Public playback
	public static AudioStreamPlayer Play(AudioStream stream, float pitchScale = 1f, float volumeDb = 0f)
	{
		if (stream == null)
			return null;
		
		var player = _pool1D.Count > 0 ? _pool1D.Pop() : CreatePlayer1D();
		player.Stream = stream;
		player.PitchScale = pitchScale;
		player.VolumeDb = volumeDb;
		player.Play();
		return player;
	}

	public static AudioStreamPlayer2D PlayAtPosition(AudioStream stream, Vector2 position, float pitchScale = 1f, float volumeDb = 0f)
	{
		if (stream == null)
			return null;
 
		var player = _pool2D.Count > 0 ? _pool2D.Pop() : CreatePlayer2D();
		player.Stream = stream;
		player.PitchScale = pitchScale;
		player.VolumeDb = volumeDb;
		player.GlobalPosition = position;
		player.Play();
		return player;
	}

	public static AudioStreamPlayer2D PlayOnNode(AudioStream stream, Node2D node, float pitchScale = 1f, float volumeDb = 0f)
	{
		if (stream == null || node == null || !IsInstanceValid(node) || !node.IsInsideTree())
			return null;
 
		var player = PlayAtPosition(stream, node.GlobalPosition, pitchScale, volumeDb);
		_attached2D.Add((player, node));
		return player;
	}

	public static AudioStreamPlayer3D PlayAtPosition(AudioStream stream, Vector3 position, float pitchScale = 1f, float volumeDb = 0f)
	{
		if (stream == null)
			return null;
 
		var player = _pool3D.Count > 0 ? _pool3D.Pop() : CreatePlayer3D();
		player.Stream = stream;
		player.PitchScale = pitchScale;
		player.VolumeDb = volumeDb;
		player.GlobalPosition = position;
		player.Play();
		return player;
	}

	public static AudioStreamPlayer3D PlayOnNode(AudioStream stream, Node3D node, float pitchScale = 1f, float volumeDb = 0f)
	{
		if (stream == null || node == null || !IsInstanceValid(node) || !node.IsInsideTree())
			return null;
 
		var player = PlayAtPosition(stream, node.GlobalPosition, pitchScale, volumeDb);
		_attached3D.Add((player, node));
		return player;
	}
	#endregion

	#region Attached players
	private static void ProcessAttachedNode2D()
	{
		for (int i = _attached2D.Count - 1; i >= 0; i--)
		{
			var (player, target) = _attached2D[i];

			if (!IsInstanceValid(target) || !target.IsInsideTree())
			{
				Release(player);
				continue;
			}

			player.GlobalPosition = target.GlobalPosition;
		}
	}

	private static void ProcessAttachedNode3D()
	{
		for (int i = _attached3D.Count - 1; i >= 0; i--)
		{
			var (player, target) = _attached2D[i];
			
			if (!IsInstanceValid(target) || !target.IsInsideTree())
			{
				Release(player);
				continue;
			}

			player.GlobalPosition = target.GlobalPosition;
		}
	}
	#endregion

	#region Pool management
	private static AudioStreamPlayer CreatePlayer1D()
	{
		AudioStreamPlayer player = new() { Bus = "Sound" };
		Singleton.AddChild(player);
		player.Finished += () => Release(player);
		return player;
	}

	private static AudioStreamPlayer2D CreatePlayer2D()
	{
		AudioStreamPlayer2D player = new() { Bus = "Sound" };
		Singleton.AddChild(player);
		player.Finished += () => Release(player);
		return player;
	}

	private static AudioStreamPlayer3D CreatePlayer3D()
	{
		AudioStreamPlayer3D player = new() { Bus = "Sound" };
		Singleton.AddChild(player);
		player.Finished += () => Release(player);
		return player;
	}

	private static void Release(AudioStreamPlayer player)
	{
		player.Stop();
		player.Stream = null;
		_pool1D.Push(player);
	}

	private static void Release(AudioStreamPlayer2D player)
	{
		player.Stop();
		player.Stream = null;
		_pool2D.Push(player);
		_attached2D.RemoveAll(a => a.player == player);
	}

	private static void Release(AudioStreamPlayer3D player)
	{
		player.Stop();
		player.Stream = null;
		_pool3D.Push(player);
		_attached3D.RemoveAll(a => a.player == player);
	}
	#endregion

}
