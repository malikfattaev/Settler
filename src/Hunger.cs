using System;

namespace Settler;

/// <summary>Spends food on living, running and work. A well-fed hero heals, a starving one loses health and can't run.</summary>
public class Hunger(Hero hero)
{
    // Food per second. A full stomach lasts for 20 minutes of calm life.
    private const float LivingCost = 100f / 1200f;
    private const float RunningCost = LivingCost * 1.5f;

    // Food per swing of a tool.
    private const float WorkCost = 0.15f;

    // Eaten food turns into strength gradually, in food per second.
    private const float DigestionSpeed = 45f;

    // Health per second.
    private const float HealingSpeed = 0.4f;
    private const float StarvingSpeed = 0.3f;

    private const float WellFedShare = 0.5f;

    // Hunger alone weakens the hero but does not kill.
    private const int StarvingHealth = 10;

    private float _undigested;

    public void Update(float elapsed)
    {
        if (hero.IsDead)
            return;

        var digested = MathF.Min(_undigested, DigestionSpeed * elapsed);

        _undigested -= digested;
        hero.Food.Change(digested - (hero.IsRunning ? LivingCost + RunningCost : LivingCost) * elapsed);

        if (hero.Food.Share > WellFedShare)
            hero.Health.Change(HealingSpeed * elapsed);
        else if (hero.Food.Value == 0 && hero.Health.Value > StarvingHealth)
            hero.Health.Change(-StarvingSpeed * elapsed);
    }

    public void Eat(int nutrition)
    {
        _undigested += nutrition;
    }

    public void Work()
    {
        hero.Food.Change(-WorkCost);
    }
}
