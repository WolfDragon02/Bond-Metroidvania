using Godot;
using System;

public partial class FireBallBasic : Area2D
{
	
	[Export] public float Speed = 600.0f;
	[Export] public int Damage = 10;
	public Vector2 direction = Vector2.Right;
	
	public float RangeTravelled = 0.0f;
	
	public override void _Ready() 
	{
		BodyEntered += _OnBodyEntered;
	}
	
	public override void _PhysicsProcess(double delta)
	{
		Vector2 movement = direction * Speed * (float)delta;
		Position += movement;
		
		RangeTravelled += movement.Length();
		if (RangeTravelled >= 1000) 
		{
			QueueFree();
		}
	}
	
	public void _OnBodyEntered(Node2D body) 
	{
		
		HealthComponent? enemyHealth = 
			body.GetNodeOrNull<HealthComponent>(
				"HealthComponent");
		if (enemyHealth == null) 
		{
			return;
		}
		
		enemyHealth.TakeDamage(Damage);
		
		GD.Print($"Fireball dealt {Damage} damage!");
		
		QueueFree();
	}
}
