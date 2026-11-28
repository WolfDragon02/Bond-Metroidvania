using Godot;
using System;

public partial class EnemyDetection : Node2D
{
	[Export] public PackedScene FireballScene;
	
	[Export] public float AttacksPerSecond = .5f;
	
	private Area2D rangeFinder;
	private Timer attackTimer;
	
	
	public override void _Ready() 
	{
		rangeFinder = GetNode<Area2D>("RangeFinder");
		attackTimer = GetNode<Timer>("Timer");
		
		attackTimer.WaitTime = 1.0 / Mathf.Max(AttacksPerSecond, 0.01f);
		attackTimer.OneShot = false;
		
		attackTimer.Timeout += OnTimerTimeout;
		attackTimer.Start();
	}
	
	public void OnTimerTimeout()
	{
		var enemiesInRange = rangeFinder.GetOverlappingBodies();
		GD.Print("Enemies detected: ", enemiesInRange.Count);
		if (enemiesInRange.Count <= 0) 
		{
			return;
		}
		
		Node2D enemyTarget = null;
		float shortestDistance = float.PositiveInfinity;
		
		foreach (Node2D enemy in enemiesInRange) 
		{
			float distance = GlobalPosition.DistanceTo(enemy.GlobalPosition);
			
			if (distance < shortestDistance)
			{
				shortestDistance = distance;
				enemyTarget = enemy;
			}
		}
		
		if (enemyTarget != null) 
		{
			Shoot(enemyTarget);
		}
	}
	
	public void Shoot(Node2D Target) 
	{
		var newProjectile = FireballScene.Instantiate<FireBallBasic>();
		newProjectile.CollisionMask = rangeFinder.CollisionMask;
		var directionToTarget = GlobalPosition.DirectionTo(Target.GlobalPosition);
		newProjectile.direction = directionToTarget;
		
		GetTree().CurrentScene.AddChild(newProjectile);
		
		newProjectile.GlobalPosition = GlobalPosition;
		newProjectile.LookAt(Target.GlobalPosition);
		
	}
}
