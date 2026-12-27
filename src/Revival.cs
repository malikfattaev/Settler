using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>What happens when the hero dies: it gets dark, then the hero wakes up by the nearest campfire, or where the story began.</summary>
public class Revival(Hero hero, Structures structures, Obstacles obstacles, Zombies zombies, Camera camera)
{
    // In seconds. First the player sees how the hero falls.
    private const float FallDuration = 1.2f;
    private const float FadeDuration = 0.9f;
    private const float DarkDuration = 1.8f;

    // How far to the side of the fire the hero wakes up.
    private const float FireGap = 20f;

    private readonly Vector2 _firstPlace = hero.Feet;

    private float _deadTime;

    /// <summary>How dark the screen is, from 0 to 1.</summary>
    public float Darkness { get; private set; }

    public void Update(float elapsed)
    {
        _deadTime = hero.IsDead ? _deadTime + elapsed : 0f;

        var change = elapsed / FadeDuration;

        Darkness = Math.Clamp(Darkness + (_deadTime > FallDuration ? change : -change), 0f, 1f);

        if (_deadTime > FallDuration + FadeDuration + DarkDuration)
            WakeUp();
    }

    private void WakeUp()
    {
        var place = structures.FindNearestFireplace(hero.Feet) is { } fireplace
            ? fireplace.Middle - new Vector2(fireplace.Kind.Footprint.X + FireGap, 0f)
            : _firstPlace;

        zombies.Clear();
        hero.WakeUp(obstacles.FindFreePlace(place, hero.Base.Radii));
        camera.JumpTo(hero.Center);
    }
}
