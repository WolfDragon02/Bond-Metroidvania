using Godot;

public partial class Checkpoint : Area2D
{
	public static Vector2 CurrentSpawnPosition { get; private set; }
	public static bool HasActiveCheckpoint { get; private set; }

	private Marker2D _spawnPoint = null!;
	private Sprite2D _inactiveSprite = null!;
	private Sprite2D _activeSprite = null!;
	private bool _playerInside;

	public override void _Ready()
	{
		_spawnPoint = GetNode<Marker2D>("SpawnPoint");
		_inactiveSprite =
			GetNode<Sprite2D>("InactiveSprite");
		_activeSprite =
			GetNode<Sprite2D>("ActiveSprite");

		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;

		_inactiveSprite.Visible = true;
		_activeSprite.Visible = false;

		GD.Print("Checkpoint is ready.");
	}

	public override void _Process(double delta)
	{
		if (Input.IsActionJustPressed("interact"))
		{
			GD.Print("Interact key detected.");

			if (!_playerInside)
			{
				GD.Print(
					"Player is not inside the checkpoint.");
				return;
			}

			CurrentSpawnPosition =
				_spawnPoint.GlobalPosition;

			HasActiveCheckpoint = true;

			_inactiveSprite.Visible = false;
			_activeSprite.Visible = true;

			GD.Print("Checkpoint activated!");
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		GD.Print($"Entered checkpoint: {body.Name}");

		if (body is PlayerController)
		{
			_playerInside = true;
			GD.Print("Player is inside checkpoint.");
		}
	}

	private void OnBodyExited(Node2D body)
	{
		GD.Print($"Exited checkpoint: {body.Name}");

		if (body is PlayerController)
		{
			_playerInside = false;
			GD.Print("Player left the checkpoint.");
		}
	}
}
