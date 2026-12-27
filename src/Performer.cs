using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Plays the motions of the hero and makes them take effect at the right moment.</summary>
public class Performer
{
    private static readonly Point FrameSize = new(96, 96);
    private static readonly Vector2 FeetOrigin = new(48, 80);

    private readonly Dictionary<Motion, Animation> _animations;

    private Motion _motion;
    private Action _effect;
    private float _time;

    // How long the hero still can't start a new motion after leaving the last one early.
    private float _rest;

    public Performer(ContentManager content)
    {
        _animations = Motion.All.ToDictionary(
            motion => motion,
            motion => new Animation(content.Load<Texture2D>($"Hero/{motion.Sheet}"), FrameSize, FeetOrigin, motion.FrameDuration));
    }

    public bool IsActive => _motion is not null;

    public bool IsReady => IsActive ? _time >= _motion.ReadyFrame * _motion.FrameDuration : _rest <= 0f;

    /// <param name="effect">Called when the motion reaches its effect frame.</param>
    public void Start(Motion motion, Action effect)
    {
        _motion = motion;
        _effect = effect;
        _time = 0f;
    }

    public void Update(float elapsed)
    {
        _rest -= elapsed;

        if (!IsActive)
            return;

        _time += elapsed;

        if (_effect is { } effect && _time >= _motion.EffectFrame * _motion.FrameDuration)
        {
            _effect = null;
            effect();
        }

        if (_time >= _animations[_motion].Length)
            _motion = null;
    }

    /// <summary>Stops the motion to walk away. A blow can only be left after it has landed.</summary>
    /// <returns>False if the motion has to go on.</returns>
    public bool TryLeave()
    {
        if (!IsActive)
            return true;

        if (_effect is not null && !_motion.CanWalkAway)
            return false;

        // Otherwise walking would make the next blow come sooner.
        _rest = _motion.ReadyFrame * _motion.FrameDuration - _time;
        _motion = null;
        _effect = null;

        return true;
    }

    public void Draw(SpriteBatch spriteBatch, Vector2 feet, Direction direction, Color color, float layerDepth)
    {
        var animation = _animations[_motion];

        animation.Draw(spriteBatch, feet, direction, _time / animation.Length, color, layerDepth);
    }
}
