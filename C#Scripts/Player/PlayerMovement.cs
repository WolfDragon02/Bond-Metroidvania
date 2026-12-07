using Godot;
using System;

public partial class PlayerMovement : Node
{
    [ExportGroup("Basic Movement")]
    [Export] public float Gravity = 980f;
    [Export] public float JumpVelocity = -350f;
    [Export] public float FallGravityMultiplier = 1.15f;
    [Export] public float MaxFallSpeed = 580f;
    [Export] public float AirAcceleration = 2300f;
    [Export] public float AirFriction = 300f;

    // Short taps make shorter jumps; holding jump reaches full height.
    [Export(PropertyHint.Range, "0.1,1.0,0.05")]
    public float JumpCutMultiplier = 0.60f;

    // Forgiveness for pressing jump shortly before landing/after a ledge.
    [Export] public float GroundCoyoteTime = 0.10f;
    [Export] public float JumpBufferTime = 0.12f;

    [ExportGroup("Dash")]
    [Export] public float DashSpeed = 650f;
    [Export] public float DashDuration = 0.15f;
    [Export] public float DashCooldown = 0.5f;

    [ExportGroup("Wall Movement")]
    [Export] public float WallSlideSpeed = 65f;
    [Export] public float WallJumpVelocity = -425f;
    [Export] public float WallJumpPushSpeed = 520f;

    // Prevents movement input from instantly canceling the kick away.
    [Export] public float WallJumpInputLock = 0.13f;

    // How long we preserve extra horizontal speed when moving away from a wall.
    [Export] public float WallJumpMomentumTime = 0.33f;
    [Export] public float WallJumpMomentumDamping = 450f;

    // Lets a jump pressed a fraction of a second after leaving a wall still work.
    [Export] public float WallCoyoteTime = 0.10f;

    private bool _isDashing;
    private float _dashTimeRemaining;
    private float _dashCooldownRemaining;
    private float _lastDirection = 1f;

    private float _groundCoyoteRemaining;
    private float _wallCoyoteRemaining;
    private float _jumpBufferRemaining;
    private float _wallJumpInputLockRemaining;
    private float _wallJumpMomentumRemaining;
    private float _wallJumpDirection;
    private Vector2 _lastWallNormal = Vector2.Zero;

    public bool IsDashing => _isDashing;
    public float DashDirection => _lastDirection;
    public bool IsWallSliding { get; private set; }

    // This is true for exactly one physics frame each time a wall jump begins.
    // PlayerAnimation uses it to restart Wall_Jump just once, not every frame.
    public bool WallJumpStarted { get; private set; }

    // +1 is jumping right; -1 is jumping left.
    public float WallJumpDirection => _wallJumpDirection;

    // +1 means the wall is on the RIGHT, -1 means LEFT, 0 means no wall.
    public int WallSide { get; private set; }

    // PlayerController already calls this once each physics frame.
    public void UpdateMovement(Entity player, double delta)
    {
        float dt = (float)delta;
        WallJumpStarted = false;
        IsWallSliding = false;
        WallSide = 0;

        _dashCooldownRemaining = Mathf.Max(0f, _dashCooldownRemaining - dt);
        _wallJumpInputLockRemaining = Mathf.Max(0f, _wallJumpInputLockRemaining - dt);
        _wallJumpMomentumRemaining = Mathf.Max(0f, _wallJumpMomentumRemaining - dt);
        _groundCoyoteRemaining = Mathf.Max(0f, _groundCoyoteRemaining - dt);
        _wallCoyoteRemaining = Mathf.Max(0f, _wallCoyoteRemaining - dt);
        _jumpBufferRemaining = Mathf.Max(0f, _jumpBufferRemaining - dt);

        float direction = Input.GetAxis("move_left", "move_right");
        if (Mathf.Abs(direction) > 0.01f)
            _lastDirection = Mathf.Sign(direction);

        if (Input.IsActionJustPressed("jump"))
            _jumpBufferRemaining = JumpBufferTime;

        // IsOnWall/IsOnFloor describe the previous MoveAndSlide collision result.
        bool onFloor = player.IsOnFloor();
        bool onWall = !onFloor && player.IsOnWall() &&
                      Mathf.Abs(player.GetWallNormal().X) > 0.65f;

        if (onFloor)
        {
            _groundCoyoteRemaining = GroundCoyoteTime;
            _wallCoyoteRemaining = 0f;
            _wallJumpInputLockRemaining = 0f;
            _wallJumpMomentumRemaining = 0f;
        }
        else if (onWall)
        {
            _lastWallNormal = player.GetWallNormal();
            _wallCoyoteRemaining = WallCoyoteTime;
        }

        if (Input.IsActionJustPressed("dash") &&
            !_isDashing && _dashCooldownRemaining <= 0f)
        {
            StartDash();
        }

        Vector2 velocity = player.Velocity;

        // Keep the existing dash behavior independent from wall movement.
        if (_isDashing)
        {
            velocity.X = _lastDirection * DashSpeed;
            velocity.Y = 0f;
            player.Velocity = velocity;
            player.MoveAndSlide();

            _dashTimeRemaining -= dt;
            if (_dashTimeRemaining <= 0f)
            {
                _isDashing = false;
                _dashCooldownRemaining = DashCooldown;
                player.Velocity = new Vector2(0f, player.Velocity.Y);
            }
            return;
        }

        if (!onFloor)
        {
            float gravityScale = velocity.Y > 0f ? FallGravityMultiplier : 1f;
            velocity.Y += Gravity * gravityScale * dt;
        }
        else if (velocity.Y > 0f)
        {
            velocity.Y = 0f;
        }

        bool jumpedThisFrame = false;
        if (_jumpBufferRemaining > 0f)
        {
            // Floor jumps take priority when standing or just walking off a ledge.
            if (_groundCoyoteRemaining > 0f)
            {
                velocity.Y = JumpVelocity;
                _groundCoyoteRemaining = 0f;
                _jumpBufferRemaining = 0f;
                _wallJumpInputLockRemaining = 0f;
                _wallJumpMomentumRemaining = 0f;
                jumpedThisFrame = true;
            }
            else if (_wallCoyoteRemaining > 0f &&
                     _wallJumpInputLockRemaining <= 0f)
            {
                // Normal points outward, so it is the direction of the kick.
                _wallJumpDirection = Mathf.Sign(_lastWallNormal.X);
                velocity.Y = WallJumpVelocity;
                velocity.X = _wallJumpDirection * WallJumpPushSpeed;

                _wallJumpInputLockRemaining = WallJumpInputLock;
                _wallJumpMomentumRemaining = WallJumpMomentumTime;
                _wallCoyoteRemaining = 0f;
                _groundCoyoteRemaining = 0f;
                _jumpBufferRemaining = 0f;
                WallJumpStarted = true;
                jumpedThisFrame = true;
            }
        }

        // Releasing jump during ascent cuts the jump short.
        if (!jumpedThisFrame && Input.IsActionJustReleased("jump") &&
            velocity.Y < 0f)
        {
            velocity.Y *= JumpCutMultiplier;
        }

        // A short guaranteed launch lets the player actually leave the wall.
        if (_wallJumpInputLockRemaining > 0f)
        {
            velocity.X = _wallJumpDirection * WallJumpPushSpeed;
        }
        else if (onFloor && !jumpedThisFrame)
        {
            velocity.X = direction * player.MovementSpeed;
        }
        else if (Mathf.Abs(direction) > 0.05f)
        {
            float acceleration = AirAcceleration;

            // Keep extra speed a little longer when holding AWAY from the wall.
            if (_wallJumpMomentumRemaining > 0f &&
                Mathf.Sign(direction) == _wallJumpDirection &&
                Mathf.Sign(velocity.X) == _wallJumpDirection &&
                Mathf.Abs(velocity.X) > player.MovementSpeed)
            {
                acceleration = WallJumpMomentumDamping;
            }

            velocity.X = Mathf.MoveToward(
                velocity.X, direction * player.MovementSpeed, acceleration * dt);
        }
        else
        {
            // In air, letting go gradually reduces speed instead of stopping instantly.
            velocity.X = Mathf.MoveToward(velocity.X, 0f, AirFriction * dt);
        }

        // Sliding requires falling while holding toward the wall.
        bool pressingIntoWall = onWall &&
            direction * _lastWallNormal.X < -0.1f;
        if (!onFloor && pressingIntoWall && velocity.Y > 0f &&
            _wallJumpInputLockRemaining <= 0f)
        {
            velocity.Y = Mathf.Min(velocity.Y, WallSlideSpeed);
        }

        velocity.Y = Mathf.Min(velocity.Y, MaxFallSpeed);
        player.Velocity = velocity;
        player.MoveAndSlide();

        // These checks use the collisions from THIS physics frame for animation.
        if (player.IsOnFloor())
        {
            _wallJumpInputLockRemaining = 0f;
            _wallJumpMomentumRemaining = 0f;
            return;
        }

        if (player.IsOnWall() &&
            Mathf.Abs(player.GetWallNormal().X) > 0.65f)
        {
            Vector2 currentNormal = player.GetWallNormal();
            WallSide = -(int)Mathf.Sign(currentNormal.X);
            IsWallSliding = player.Velocity.Y >= 0f &&
                direction * currentNormal.X < -0.1f &&
                _wallJumpInputLockRemaining <= 0f;
        }
    }

    private void StartDash()
    {
        _isDashing = true;
        _dashTimeRemaining = DashDuration;
        _wallJumpInputLockRemaining = 0f;
        _wallJumpMomentumRemaining = 0f;
        _wallCoyoteRemaining = 0f;
        _jumpBufferRemaining = 0f;
        IsWallSliding = false;
    }
}
