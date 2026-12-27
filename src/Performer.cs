using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Plays motions of somebody's hands and makes them take effect at the right moment.</summary>
public class Performer
{
    private static readonly Point FrameSize = new(96, 96);
    private static readonly Vector2 FeetOrigin = new(48, 80);

    private readonly Dictionary<Motion, Animation> _animations;

    // The body without legs: what is behind them and what is over them.
    private readonly Dictionary<Motion, Animation> _behindLegs;
    private readonly Dictionary<Motion, Animation> _overLegs;

    private Motion _motion;
    private Action _effect;
    private float _time;

    private bool _canMove;

    // How long the hero still can't start a new motion after leaving the last one early.
    private float _rest;

    /// <param name="folder">Where the sprite sheets are.</param>
    public Performer(ContentManager content, string folder, Motion[] motions)
    {
        var layered = motions.Where(motion => motion.HasLayers).ToArray();

        _animations = Load(motions);
        _behindLegs = Load(layered, "Behind");
        _overLegs = Load(layered, "Over");

        Dictionary<Motion, Animation> Load(Motion[] loaded, string layer = "") => loaded.ToDictionary(
            motion => motion,
            motion => new Animation(content.Load<Texture2D>($"{folder}/{motion.Sheet}{layer}"), FrameSize, FeetOrigin, motion.FrameDuration));
    }

    public bool IsActive => _motion is not null;

    /// <summary>Whether the legs are free to walk while the hands are busy.</summary>
    public bool CanMove => IsActive && _canMove;

    public bool IsReady => IsActive ? _time >= _motion.ReadyFrame * _motion.FrameDuration : _rest <= 0f;

    /// <param name="effect">Called when the motion reaches its effect frame.</param>
    /// <param name="canMove">Whether the legs can walk meanwhile. Only for motions with layers.</param>
    public void Start(Motion motion, Action effect, bool canMove = false)
    {
        _canMove = canMove;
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

    /// <summary>Drops the motion, whether it has taken effect or not.</summary>
    public void Stop()
    {
        _motion = null;
        _effect = null;
    }

    public void Draw(SpriteBatch spriteBatch, Vector2 feet, Direction direction, Color color, float layerDepth)
    {
        Draw(_animations, spriteBatch, feet, direction, color, layerDepth);
    }

    public void DrawBehindLegs(SpriteBatch spriteBatch, Vector2 feet, Direction direction, Color color, float layerDepth)
    {
        Draw(_behindLegs, spriteBatch, feet, direction, color, layerDepth);
    }

    public void DrawOverLegs(SpriteBatch spriteBatch, Vector2 feet, Direction direction, Color color, float layerDepth)
    {
        Draw(_overLegs, spriteBatch, feet, direction, color, layerDepth);
    }

    private void Draw(Dictionary<Motion, Animation> animations, SpriteBatch spriteBatch, Vector2 feet, Direction direction, Color color, float layerDepth)
    {
        var animation = animations[_motion];

        animation.Draw(spriteBatch, feet, direction, _time / animation.Length, color, layerDepth);
    }
}
