using Godot;
using System.Collections.Generic;

public partial class PlayerCombat : Node
{
    // Damage for each attack.
    [Export] public int LightAttackDamage = 10;

    [Export] public int HeavyAttackDamage = 20;

    // References to the player's nodes.
    private AnimatedSprite2D _sprite = null!;
    private Area2D _attackHitbox = null!;
    private CollisionShape2D _attackShape = null!;

    // Tracks whether the player is attacking.
    private bool IsAttacking => _sprite.IsPlaying() &&
        (_sprite.Animation.ToString() == "Light_Attack" || _sprite.Animation.ToString() == "Heavy_Attack");

    // Damage for the current attack.
    private int _currentDamage;

    // Prevent hitting the same enemy twice per attack.
    private HashSet<Node2D> _hitEnemies = new();

    private float _hitboxDistance;

    public override void _Ready()
    {
        _sprite = GetParent().GetNode<AnimatedSprite2D>(
            "AnimatedSprite2D");

        _attackHitbox = GetParent().GetNode<Area2D>(
            "AttackHitbox");

        _attackShape = _attackHitbox.GetNode<CollisionShape2D>(
            "CollisionShape2D");

        _hitboxDistance = Mathf.Abs(_attackShape.Position.X);
    }

    public override void _Process(double delta)
    {
        string current = _sprite.Animation.ToString();

        //Prevent attacks while hurt, dead, or already attacking.
        if (current == "Death" || current == "Hurt"
            && _sprite.IsPlaying() || IsAttacking)
        {
            return;
        }

        // Heavy attack input.
        if (Input.IsActionJustPressed("heavy_attack"))
        {
            Attack("Heavy_Attack", HeavyAttackDamage);
        }
        // Light attack input.
        else if (Input.IsActionJustPressed("light_attack"))
        {
            Attack("Light_Attack", LightAttackDamage);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // Flip the offset child shape, not the Area2D at the player origin.
        Vector2 position = _attackShape.Position;

        float targetX = _sprite.FlipH
            ? -_hitboxDistance
            : _hitboxDistance;

        if (!Mathf.IsEqualApprox(position.X, targetX))
        {
            position.X = targetX;
            _attackShape.Position = position;

            // Wait until the next physics tick before reading overlaps.
            // The cached overlap list may still describe the previous side.
            return;
        }

        if (!IsAttacking)
            return;

        // Check for enemies inside the hitbox.
        foreach (Node2D body in _attackHitbox.GetOverlappingBodies())
        {
            // Do not hit the player.
            if (body == GetParent())
                continue;

            // Find the enemy's health component.
            HealthComponent? enemyHealth =
                body.GetNodeOrNull<HealthComponent>(
                    "HealthComponent");

            if (enemyHealth == null)
                continue;

            // Only damage each enemy once per attack.
            if (!_hitEnemies.Add(body))
                continue;

            enemyHealth.TakeDamage(_currentDamage);

            GD.Print($"Enemy took {_currentDamage} damage!");
        }
    }

    private void Attack(string animationName, int damage)
    {
        // Set damage based on the attack type.
        _currentDamage = damage;

        // Start a new attack.
        _hitEnemies.Clear();

        // Start the animation from the beginning.
        _sprite.Stop();
        _sprite.Play(animationName);

        GD.Print($"{animationName}! Damage: {damage}");
    }
}
