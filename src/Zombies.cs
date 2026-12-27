using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>All the zombies around the hero. They come out of the forest: a few by day, many at night.</summary>
public class Zombies(ContentManager content, Hero hero, Structures structures, Obstacles obstacles, Combat combat, Particles particles)
{
    // How many can be around at once in daylight and in the dark.
    private const float DayCrowd = 2f;
    private const float NightCrowd = 8f;

    // Average time between two of them, in seconds.
    private const float DayInterval = 70f;
    private const float NightInterval = 9f;

    // Real intervals are up to this share shorter or longer.
    private const float IntervalSpread = 0.5f;

    private const float MinSpeed = 32f;
    private const float MaxSpeed = 43f;

    // Those who are farther from the hero are lost for good.
    private const float LostDistance = 900f;

    // How far outside the screen the feet have to be so nothing of the body is seen. The body rises over the feet.
    private const int SideMargin = 30;
    private const int TopMargin = 12;
    private const int BottomMargin = 62;

    private readonly List<Zombie> _zombies = [];
    private readonly Random _random = new();

    // From 0 to 1 while the next one is on the way.
    private float _progress;
    private float _nextInterval = 1f;

    public IEnumerable<Walker> Walkers => _zombies.Where(zombie => !zombie.IsDead).Select(zombie => zombie.Walker);

    /// <summary>Those who follow the hero. The player has to see them.</summary>
    public IEnumerable<Silhouette> Threats => _zombies.Where(zombie => zombie.IsChasing).Select(zombie => zombie.Silhouette);

    /// <param name="darkness">From 0 in broad daylight to 1 at night.</param>
    public void Update(float elapsed, float darkness, Rectangle visibleArea)
    {
        var seenArea = visibleArea;

        seenArea.Inflate(SideMargin, 0);
        seenArea.Y -= TopMargin;
        seenArea.Height += TopMargin + BottomMargin;

        var fires = structures.Lights.ToArray();

        foreach (var zombie in _zombies)
            zombie.Update(elapsed, hero, fires, GetCrowdAround(zombie), obstacles);

        RemoveGone(MathHelper.Lerp(DayCrowd, NightCrowd, darkness), seenArea);
        Invite(elapsed, darkness, seenArea, fires);
    }

    /// <summary>Removes them all.</summary>
    public void Clear()
    {
        foreach (var zombie in _zombies)
            combat.Enemies.Remove(zombie);

        _zombies.Clear();
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var zombie in _zombies)
            zombie.Draw(spriteBatch, visibleArea);
    }

    /// <summary>Shows the ones who follow the hero through the leaves above them.</summary>
    public void DrawThroughLeaves(SpriteBatch spriteBatch, Forest forest)
    {
        foreach (var zombie in _zombies.Where(zombie => zombie.IsChasing))
            zombie.DrawThroughLeaves(spriteBatch, forest.GetCover(zombie.Silhouette));
    }

    public void DrawShadows(SpriteBatch spriteBatch, Shadows shadows)
    {
        foreach (var zombie in _zombies)
            zombie.DrawShadow(spriteBatch, shadows);
    }

    private IEnumerable<Oval> GetCrowdAround(Zombie zombie)
    {
        return _zombies.Where(other => other != zombie && !other.IsDead).Select(other => other.Base).Append(hero.Base);
    }

    /// <summary>Forgets the bodies that have faded and the ones the hero left far behind. When there are too many, those who are not seen leave.</summary>
    private void RemoveGone(float limit, Rectangle seenArea)
    {
        var aliveCount = 0;

        foreach (var zombie in _zombies.ToArray())
        {
            var feet = zombie.Base.Center;
            var isExtra = !zombie.IsDead && ++aliveCount > MathF.Ceiling(limit) && !seenArea.Contains(feet);
            var isLeaving = zombie.IsGone || isExtra || Vector2.Distance(feet, hero.Feet) > LostDistance;

            if (isLeaving)
                _zombies.Remove(zombie);

            // Nobody hits a dead body.
            if (isLeaving || zombie.IsDead)
                combat.Enemies.Remove(zombie);
        }
    }

    /// <summary>Brings the next one when its time comes, if there is room for one more.</summary>
    private void Invite(float elapsed, float darkness, Rectangle seenArea, Light[] fires)
    {
        if (_zombies.Count(zombie => !zombie.IsDead) + 1 > MathHelper.Lerp(DayCrowd, NightCrowd, darkness))
            return;

        _progress += elapsed * MathHelper.Lerp(1f / DayInterval, 1f / NightInterval, darkness);

        if (_progress < _nextInterval)
            return;

        var place = obstacles.FindFreePlace(PickPlaceAround(seenArea), Zombie.Footprint);

        // Another place is tried in the next frame.
        if (seenArea.Contains(place) || fires.Any(fire => Zombie.Fears(fire, place)))
            return;

        var zombie = new Zombie(content, particles, place, MathHelper.Lerp(MinSpeed, MaxSpeed, _random.NextSingle()));

        _zombies.Add(zombie);
        combat.Enemies.Add(zombie);
        _progress = 0f;
        _nextInterval = 1f + (_random.NextSingle() * 2f - 1f) * IntervalSpread;
    }

    /// <summary>A random point on the border of the area.</summary>
    private Vector2 PickPlaceAround(Rectangle area)
    {
        var angle = _random.NextSingle() * MathHelper.TwoPi;
        var way = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var distance = MathF.Min(area.Width / 2f / MathF.Abs(way.X), area.Height / 2f / MathF.Abs(way.Y));

        return area.Center.ToVector2() + way * (distance + 1f);
    }
}
