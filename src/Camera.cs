using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Follows a target like a critically damped spring: eases in, catches up and settles without overshoot.</summary>
public class Camera
{
    // Height of the visible part of the world, the same on every screen.
    private const float ViewHeight = 480f;

    // Higher values make the camera catch up faster.
    private const float FollowSpeed = 9f;

    private Vector2 _viewSize;
    private float _zoom;

    private Vector2 _position;
    private Vector2 _velocity;

    public Camera(Vector2 position)
    {
        _position = position;
    }

    private Vector2 TopLeft => _position - _viewSize / 2;

    public Matrix Transform => Matrix.CreateTranslation(new Vector3(-TopLeft, 0f)) * Matrix.CreateScale(_zoom, _zoom, 1f);

    /// <summary>Part of the world on screen, expanded to whole pixels.</summary>
    public Rectangle VisibleArea
    {
        get
        {
            var min = Vector2.Floor(TopLeft).ToPoint();
            var max = Vector2.Ceiling(TopLeft + _viewSize).ToPoint();

            return new Rectangle(min, max - min);
        }
    }

    /// <summary>Point of the world shown at the given point of the screen.</summary>
    public Vector2 ToWorld(Point screenPosition)
    {
        return TopLeft + screenPosition.ToVector2() / _zoom;
    }

    /// <summary>Point of the screen where the given point of the world is shown.</summary>
    public Vector2 ToScreen(Vector2 worldPosition)
    {
        return (worldPosition - TopLeft) * _zoom;
    }

    public void FitToScreen(Point screenSize)
    {
        _zoom = screenSize.Y / ViewHeight;
        _viewSize = screenSize.ToVector2() / _zoom;
    }

    /// <summary>Shows another place at once.</summary>
    public void JumpTo(Vector2 position)
    {
        _position = position;
        _velocity = Vector2.Zero;
    }

    public void Follow(Vector2 target, float elapsed)
    {
        // Exact solution of the spring equation, so the motion is the same at any frame rate.
        var offset = _position - target;
        var momentum = (_velocity + FollowSpeed * offset) * elapsed;
        var decay = MathF.Exp(-FollowSpeed * elapsed);

        _position = target + (offset + momentum) * decay;
        _velocity = (_velocity - FollowSpeed * momentum) * decay;
    }
}
