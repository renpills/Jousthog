using Godot;

namespace Jousthog;

public partial class BirdArea : Area2D
{
	[Export] private PackedScene _enemyBird = null;

	[ExportGroup("Random spawning")]
	[Export] private double _randomMinimum = 2.0;
	[Export] private double _randomMaximum = 8.0;

	[ExportGroup("Linger spawning")]
	[Export] private double _lingerDuration = 1.5;

	private double _randomTimer = 0.0;
	private double _lingerTimer = 0.0;

	private bool _canSpawn = true;

	private int _intensity = 0;

	#region Lifecycle
    public override void _Ready()
	{
		if (_enemyBird == null)
		{
			GD.PushError($"{Name}: _enemyBird is not assigned, cannot spawn enemy birds.");
			return;
		}

		ResetRandomTimer();
	}

    public override void _EnterTree()
	{
		ObjectPool.Create("bird", _enemyBird, 4, GetTree().CurrentScene);
		EventBus.Connect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
		EventBus.Connect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
	}


    public override void _ExitTree()
	{
		ObjectPool.Remove("bird");
		EventBus.Disconnect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
		EventBus.Disconnect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
	}

	private void On_Stage_Enter(int position)
	{
		_canSpawn = true;
		_intensity = Mathf.Abs(position);
	}

	private void On_Stage_Leave(int position)
	{
		_canSpawn = false;
	}

    public override void _PhysicsProcess(double delta)
	{
		if (!_canSpawn) return;

		_ProcessRandomTimer(delta);
		_ProcessLingerTimer(delta);
	}

	private void _ProcessRandomTimer(double delta)
	{
		_randomTimer -= delta * (_intensity + 1);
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

		_lingerTimer += delta * (_intensity + 1);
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

	private void ResetRandomTimer()
	{
		_randomTimer = GD.RandRange(_randomMinimum, _randomMaximum);
	}

	private static void SpawnEnemyBird(Vector2? target)
	{
		var bird = (EnemyBird)ObjectPool.Spawn("bird");
		
		bird.CalculatePath(target);
	}
}
