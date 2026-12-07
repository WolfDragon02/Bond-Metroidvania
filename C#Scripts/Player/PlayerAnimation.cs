
using Godot;
using System.Threading.Tasks; 

public partial class PlayerAnimation : Node
{
    private AnimatedSprite2D _sprite = null!;
    private PlayerMovement _movement = null!;
    private bool _facingRight = true;

    // The unflipped Wall_Slide art reaches toward
    // a wall on the LEFT. Toggle this in the Inspector if it looks backward.
    [Export] public bool WallSlideArtTouchesLeft = true;

    public override void _Ready()
    {
        _sprite = GetParent().GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _movement = GetParent().GetNode<PlayerMovement>("PlayerMovement");
        _facingRight = !_sprite.FlipH;
    }
    public bool IsHurt =>
    _sprite.Animation.ToString() == "Hurt" && _sprite.IsPlaying();

    public void PlayHurt()
    {
        if (_sprite.Animation.ToString() == "Death")
            return;

        _sprite.Stop();
        _sprite.Play("Hurt");
    }
    public async Task PlayDeathAsync()
    {
        _sprite.Stop();
        _sprite.Play("Death");

        await ToSignal(_sprite,
            AnimatedSprite2D.SignalName.AnimationFinished);
    }

    public void UpdateAnimation(CharacterBody2D player)
    {
        string current = _sprite.Animation.ToString();

        // Hurt and death take priority over normal animations.
        if (current == "Death" || IsHurt)
            return;

        // Keep active attack animations from being interrupted.
        if ((current == "Light_Attack" || current == "Heavy_Attack") &&
            _sprite.IsPlaying())
        {
            return;
        }

        // Dash takes priority over normal movement animations.
        if (_movement.IsDashing)
        {
            _facingRight = _movement.DashDirection > 0f;
            _sprite.FlipH = !_facingRight;

            PlayIfNeeded("Dash", loopLikeAnimation: false);
            return;
        }

        // Start Wall_Jump ONCE for each actual jump, and always face AWAY.
        // Stop() resets the frame if a second wall jump starts mid-animation.
        if (_movement.WallJumpStarted)
        {
            _facingRight = _movement.WallJumpDirection > 0f;
            _sprite.FlipH = !_facingRight;
            _sprite.Stop();
            _sprite.Play("Wall_Jump");
            return;
        }

        // While sliding, choose the direction from the wall normal, NOT
        // horizontal velocity (which is usually zero against a wall).
        if (_movement.IsWallSliding)
        {
            bool wallOnRight = _movement.WallSide > 0;
            _sprite.FlipH = WallSlideArtTouchesLeft
                ? wallOnRight
                : !wallOnRight;

            PlayIfNeeded("Wall_Slide", loopLikeAnimation: true);
            return;
        }

        // Allow the ONE-SHOT wall jump animation to finish naturally.
        // Landing or catching another wall interrupts it immediately.
        if (!_movement.IsDashing && !player.IsOnFloor() &&
            current == "Wall_Jump" && _sprite.IsPlaying())
        {
            return;
        }

        // Handle normal facing only outside active wall movement.
        float input = Input.GetAxis("move_left", "move_right");
        if (Mathf.Abs(input) > 0.05f)
            _facingRight = input > 0f;

        _sprite.FlipH = !_facingRight;

        if (!player.IsOnFloor())
        {
            // Do not restart Jump when its final frame is reached.
            PlayIfNeeded("Jump", loopLikeAnimation: false);
            return;
        }

        if (Mathf.Abs(player.Velocity.X) > 0.1f)
            PlayIfNeeded("Walk", loopLikeAnimation: true);
        else
            PlayIfNeeded("Idle", loopLikeAnimation: true);
    }
    private void PlayIfNeeded(string animationName, bool loopLikeAnimation)
    {
        if (_sprite.Animation.ToString() != animationName ||
            (loopLikeAnimation && !_sprite.IsPlaying()))
        {
            _sprite.Play(animationName);
        }
    }
}
