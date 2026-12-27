using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>Items lying in the world. They pop out, fall to the ground and fly to the hero who comes close.</summary>
public class Drops
{
    private const int SpriteSize = 20;

    // Items are drawn as if they lay this much closer to the viewer, so tall grass does not hide them.
    private const float DepthLead = 12f;

    // In pixels per second, and per second for gravity.
    private const float PopSpeed = 34f;
    private const float PopLift = 115f;
    private const float Gravity = 420f;
    private const float Bounce = 0.35f;
    private const float MinBounceSpeed = 30f;

    // An item can be seen for a moment before it flies to the hero.
    private const float PickupDelay = 0.45f;
    private const float PickupReach = 80f;
    private const float PickupAcceleration = 900f;
    private const float PickupDistance = 8f;

    private readonly Texture2D _sprites;
    private readonly Backpack _backpack;
    private readonly List<Drop> _drops = [];
    private readonly Random _random = new();

    public Drops(ContentManager content, Backpack backpack)
    {
        _sprites = content.Load<Texture2D>("Interface/Items");
        _backpack = backpack;
    }

    /// <summary>Throws the items out one by one around the point of the ground.</summary>
    /// <param name="spread">How far to the sides of the point they can appear.</param>
    public void Scatter(ItemStack stack, Vector2 ground, float spread = 0f)
    {
        for (var i = 0; i < stack.Count; i++)
        {
            var angle = _random.NextSingle() * MathHelper.TwoPi;

            _drops.Add(new Drop
            {
                Item = stack.Item,
                Ground = ground + new Vector2((_random.NextSingle() * 2f - 1f) * spread, 0f),
                Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.6f) * PopSpeed,
                Rise = PopLift * (_random.NextSingle() * 0.3f + 0.7f)
            });
        }
    }

    public void Update(float elapsed, Hero hero)
    {
        foreach (var drop in _drops)
        {
            drop.Age += elapsed;

            var isPulled = drop.Age > PickupDelay && _backpack.HasRoomFor(drop.Item)
                && (drop.PullSpeed > 0f || Vector2.Distance(drop.Ground, hero.Feet) < PickupReach);

            if (isPulled)
                Pull(drop, hero, elapsed);
            else
                Fall(drop, elapsed);
        }

        _drops.RemoveAll(drop => drop.IsTaken);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var drop in _drops)
            Draw(spriteBatch, drop, drop.Ground - new Vector2(0f, drop.Height), Color.White, DepthOrder.At(drop.Ground + new Vector2(0f, DepthLead), visibleArea));
    }

    public void DrawShadows(SpriteBatch spriteBatch, Shadows shadows)
    {
        foreach (var drop in _drops)
            Draw(spriteBatch, drop, shadows.GetSource(drop.Ground) - new Vector2(0f, drop.Height), Color.Black, 0f);
    }

    private static void Fall(Drop drop, float elapsed)
    {
        drop.PullSpeed = 0f;
        drop.Rise -= Gravity * elapsed;
        drop.Height += drop.Rise * elapsed;
        drop.Ground += drop.Velocity * elapsed;

        if (drop.Height > 0f)
            return;

        var isBouncing = -drop.Rise > MinBounceSpeed;

        drop.Height = 0f;
        drop.Rise = isBouncing ? -drop.Rise * Bounce : 0f;
        drop.Velocity = isBouncing ? drop.Velocity * Bounce : Vector2.Zero;

        // Lying on a whole pixel keeps the picture sharp.
        if (!isBouncing)
            drop.Ground = Vector2.Round(drop.Ground);
    }

    private void Pull(Drop drop, Hero hero, float elapsed)
    {
        drop.PullSpeed += PickupAcceleration * elapsed;

        var chest = hero.Feet - hero.Center;
        var target = new Vector3(hero.Feet, chest.Y);
        var position = new Vector3(drop.Ground, drop.Height);
        var way = target - position;
        var step = drop.PullSpeed * elapsed;

        if (way.Length() <= MathF.Max(step, PickupDistance))
        {
            drop.IsTaken = _backpack.TryPickUp(drop.Item);
            return;
        }

        position += Vector3.Normalize(way) * step;
        drop.Ground = new Vector2(position.X, position.Y);
        drop.Height = position.Z;
        drop.Rise = 0f;
        drop.Velocity = Vector2.Zero;
    }

    private void Draw(SpriteBatch spriteBatch, Drop drop, Vector2 bottom, Color color, float layerDepth)
    {
        var source = new Rectangle(drop.Item.SpriteIndex * SpriteSize, 0, SpriteSize, SpriteSize);

        spriteBatch.Draw(_sprites, bottom, source, color, 0f, new Vector2(SpriteSize / 2, SpriteSize - 2), 1f, SpriteEffects.None, layerDepth);
    }

    private class Drop
    {
        public Item Item { get; init; }
        public Vector2 Ground { get; set; }
        public float Height { get; set; }
        public Vector2 Velocity { get; set; }
        public float Rise { get; set; }
        public float Age { get; set; }
        public float PullSpeed { get; set; }
        public bool IsTaken { get; set; }
    }
}
