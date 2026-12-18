using Godot;

namespace Jousthog;

public partial class BirdArea : Area2D
{
	[Export] private PackedScene _enemyBird = null;

	[ExportGroup("Random spawning")]
	[Export] private double _randomMinimum = 4.0;
	[Export] private double _randomMaximum = 10.0;

	[ExportGroup("Linger spawning")]
	[Export] private double _lingerDuration = 3.0;

	private double _randomTimer = 0.0;
	private double _lingerTimer = 0.0;

	#region Lifecycle
    public override void _Ready()
	{
		if (_enemyBird == null)
		{
			GD.PushError($"{Name}: _enemyBird is not assigned, cannot spawn enemy birds.");
			return;
		}

		ObjectPool.Create("bird", _enemyBird, 4, GetTree().CurrentScene);

		ResetRandomTimer();
	}

    public override void _ExitTree()
	{
		ObjectPool.Remove("bird");
	}


    public override void _PhysicsProcess(double delta)
	{
		_ProcessRandomTimer(delta);
		_ProcessLingerTimer(delta);
	}

	private void _ProcessRandomTimer(double delta)
	{
		_randomTimer -= delta;
		if (_randomTimer <= 0.0)
		{
			SpawnEnemyBird(null);
			ResetRandomTimer();
		}
	}

	private void _ProcessLingerTimer(double delta)
	{
		Node2D player = FindPlayerInArea();
		if (player == null)
		{
			_lingerTimer = 0.0;
			return;
		}

		_lingerTimer += delta;
		if (_lingerTimer >= _lingerDuration)
		{
			SpawnEnemyBird(player.GlobalPosition);
			_lingerTimer = 0.0;
		}
	}
	#endregion

	private Node2D FindPlayerInArea()
	{
		foreach (Node2D body in GetOverlappingBodies())
			if (body.IsInGroup("Players"))
				return body;
		
		return null;
	}

	private void SpawnEnemyBird(Vector2? target)
	{
		var bird = (EnemyBird)ObjectPool.Spawn("bird");
		
		bird.CalculatePath(target);
	}

	private void ResetRandomTimer()
	{
		_randomTimer = GD.RandRange(_randomMinimum, _randomMaximum);
	}
}
