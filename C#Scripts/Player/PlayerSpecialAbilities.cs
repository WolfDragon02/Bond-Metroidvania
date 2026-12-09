using Godot;
using System;

[GlobalClass]
public partial class PlayerSpecialAbilities : Resource
{
    [Export] public string AbilityName = "Spinning_Blade";
    [Export] public string AnimationName = "Spinning_Blade";
    [Export] public int SpecialCost = 25;
    [Export] public float Cooldown = 3f;
    [Export] public int Damage = 40;
    [Export] public bool StartsUnlocked = true;

    // Name/path of an Area2D relative to the Player node.
    [Export] public string HitboxPath = "SpecialAbilityHitbox";

    // Inclusive, zero-based sprite frame numbers.
    [Export] public int FirstDamageFrame = 3;
    [Export] public int LastDamageFrame = 11;
}
