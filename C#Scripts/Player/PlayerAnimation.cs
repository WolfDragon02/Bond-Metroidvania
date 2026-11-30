
using Godot;
using System;

public partial class PlayerAnimation : Node
{
	private AnimatedSprite2D _sprite = null!;
	private PlayerMovement _movement = null!;

	public override void _Ready()
	{
		_sprite = GetParent().GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		_movement = GetParent().GetNode<PlayerMovement>("PlayerMovement");
    }

    public void UpdateAnimation(CharacterBody2D player)
    {
        // Do not interrupt light or heavy attacks.
        string currentAnimation = _sprite.Animation.ToString();

        if ((currentAnimation == "Light_Attack" ||
             currentAnimation == "Heavy_Attack")
            && _sprite.IsPlaying())
        {
            return;
        }

		//Face in the direction of horizontal movement.
		float direction = player.Velocity.X;
		if (Mathf.Abs(direction) > 0.1f)
		{
			_sprite.FlipH = direction < 0f;
		}
		//Wall jumping takes priority over sliding and normal movement.
		if (_movement.IsWallJumping)
		{ 
			PlayAnimation("Wall_Jump");
			return;
        }
		if (_movement.IsWallSliding)
        {
            PlayAnimation("Wall_Slide");
            return;
        }
		if (!player.IsOnFloor())
        {
            PlayAnimation("Jump");
            return;
        }

        if (Mathf.Abs(direction) > 0.1f)
		{
			// Flip sprite based on movement direction.
			_sprite.FlipH = direction < 0;

			PlayAnimation("Walk");
		}
		else
		{
			PlayAnimation("Idle");
		}
	}

	private void PlayAnimation(string animationName)
	{
		if (_sprite.Animation.ToString() != animationName
			|| !_sprite.IsPlaying())
		{
			_sprite.Play(animationName);
		}
	}
}
