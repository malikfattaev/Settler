using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Warm sun over the world: drifting cloud shade and beams that glide, flare up and fade.</summary>
public class Sunlight
{
    private const float CloudScale = 3f;

    // Beams stand in a grid turned along the light. Each one wanders around its own cell.
    private const float BeamSpacing = 46f;
    private const float BeamRowSpacing = 230f;
    private const float BeamLength = 420f;
    private const float MinBeamWidth = 18f;
    private const float MaxBeamWidth = 70f;
    private const float BeamSpeed = 16f;
    private const float MinBeamPeriod = 5f;
    private const float MaxBeamPeriod = 9f;

    // Shadow length relative to the height of the object, along each axis.
    private const float ShadowLengthX = 0.45f;
    private const float ShadowLengthY = 0.4f;

    private static readonly Vector2 CloudDrift = new(18f, 7f);

    // Light comes from the top left. Across is the axis perpendicular to it.
    private static readonly Vector2 Direction = Vector2.Normalize(new Vector2(0.5f, 1f));
    private static readonly Vector2 Across = new(Direction.Y, -Direction.X);

    private static readonly Color BeamColor = new(128, 102, 52);

    // Multiplies the picture by the texture at double strength, so it can both darken and brighten.
    private static readonly BlendState Modulate = new()
    {
        ColorSourceBlend = Blend.DestinationColor,
        ColorDestinationBlend = Blend.SourceColor,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One
    };

    // Adds light in proportion to the color it falls on, so the picture glows instead of fading to white.
    private static readonly BlendState Illuminate = new()
    {
        ColorSourceBlend = Blend.DestinationColor,
        ColorDestinationBlend = Blend.One,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One
    };

    private readonly Texture2D _clouds;
    private readonly Texture2D _beam;

    private float _time;

    public Sunlight(ContentManager content)
    {
        _clouds = content.Load<Texture2D>("Light/Clouds");
        _beam = content.Load<Texture2D>("Light/Beam");
    }

    private enum Seed
    {
        Offset = 200,
        Width,
        Period,
        Phase
    }

    /// <summary>Lays an upright object standing at the given point down on the ground, away from the sun.</summary>
    public static Matrix CastShadowFrom(Vector2 feet)
    {
        var projection = Matrix.Identity;
        projection.M21 = -ShadowLengthX;
        projection.M22 = -ShadowLengthY;

        return Matrix.CreateTranslation(-feet.X, -feet.Y, 0f) * projection * Matrix.CreateTranslation(feet.X, feet.Y, 0f);
    }

    public void Update(float elapsed)
    {
        _time += elapsed;
    }

    /// <summary>Strength of the beams falling on a point, from 0 to 1.</summary>
    public float GetBrightness(Vector2 position)
    {
        var brightness = 0f;
        var reach = new Vector2(MaxBeamWidth, BeamLength) / 2f;
        var point = ToBeamSpace(position);

        ForEachBeam(point - reach, point + reach, beam =>
        {
            var distance = (point - beam.Center) / (beam.Size / 2f);
            brightness += beam.Strength * Fade(distance.X) * Fade(distance.Y);
        });

        return MathHelper.Clamp(brightness, 0f, 1f);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle area, Matrix transform)
    {
        spriteBatch.Begin(blendState: Modulate, samplerState: SamplerState.LinearWrap, transformMatrix: transform);
        DrawClouds(spriteBatch, area);
        spriteBatch.End();

        spriteBatch.Begin(blendState: Illuminate, samplerState: SamplerState.LinearClamp, transformMatrix: transform);
        DrawBeams(spriteBatch, area);
        spriteBatch.End();
    }

    private static Vector2 ToBeamSpace(Vector2 position)
    {
        return new Vector2(Vector2.Dot(position, Across), Vector2.Dot(position, Direction));
    }

    /// <summary>Matches the falloff painted in the beam texture.</summary>
    private static float Fade(float distance)
    {
        var rest = MathF.Max(0f, 1f - distance * distance);

        return rest * rest;
    }

    private void DrawClouds(SpriteBatch spriteBatch, Rectangle area)
    {
        var tileSize = _clouds.Bounds.Size.ToVector2() * CloudScale;
        var offset = CloudDrift * _time;
        var start = Vector2.Floor((area.Location.ToVector2() - offset) / tileSize) * tileSize + offset;

        for (var y = start.Y; y < area.Bottom; y += tileSize.Y)
        {
            for (var x = start.X; x < area.Right; x += tileSize.X)
                spriteBatch.Draw(_clouds, new Vector2(x, y), null, Color.White, 0f, Vector2.Zero, CloudScale, SpriteEffects.None, 0f);
        }
    }

    private void DrawBeams(SpriteBatch spriteBatch, Rectangle area)
    {
        var center = ToBeamSpace(area.Center.ToVector2());
        var halfSize = area.Size.ToVector2() / 2f;
        var reach = new Vector2(
            halfSize.X * MathF.Abs(Across.X) + halfSize.Y * MathF.Abs(Across.Y) + MaxBeamWidth / 2f,
            halfSize.X * MathF.Abs(Direction.X) + halfSize.Y * MathF.Abs(Direction.Y) + BeamLength / 2f);

        var textureSize = _beam.Bounds.Size.ToVector2();
        var angle = MathF.Atan2(Across.Y, Across.X);

        ForEachBeam(center - reach, center + reach, beam =>
        {
            var position = Across * beam.Center.X + Direction * beam.Center.Y;
            var color = Color.Lerp(Color.Black, BeamColor, beam.Strength);

            spriteBatch.Draw(_beam, position, null, color, angle, textureSize / 2f, beam.Size / textureSize, SpriteEffects.None, 0f);
        });
    }

    /// <summary>Visits every beam whose center may lie between two points of beam space.</summary>
    private void ForEachBeam(Vector2 min, Vector2 max, Action<Beam> visit)
    {
        var drift = BeamSpeed * _time;
        var firstColumn = (int)MathF.Floor((min.X - drift) / BeamSpacing) - 1;
        var lastColumn = (int)MathF.Ceiling((max.X - drift) / BeamSpacing);
        var firstRow = (int)MathF.Floor(min.Y / BeamRowSpacing) - 1;
        var lastRow = (int)MathF.Ceiling(max.Y / BeamRowSpacing);

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
                visit(CreateBeam(column, row, drift));
        }
    }

    private Beam CreateBeam(int column, int row, float drift)
    {
        var offset = Noise.At(column, row, (int)Seed.Offset);
        var width = MathHelper.Lerp(MinBeamWidth, MaxBeamWidth, Noise.At(column, row, (int)Seed.Width));
        var period = MathHelper.Lerp(MinBeamPeriod, MaxBeamPeriod, Noise.At(column, row, (int)Seed.Period));
        var phase = Noise.At(column, row, (int)Seed.Phase);
        var pulse = 0.5f + 0.5f * MathF.Sin((_time / period + phase) * MathHelper.TwoPi);

        return new Beam(
            new Vector2((column + offset) * BeamSpacing + drift, (row + offset) * BeamRowSpacing),
            new Vector2(width, BeamLength),
            pulse * pulse);
    }

    /// <summary>Center and size are measured across and along the light.</summary>
    private readonly record struct Beam(Vector2 Center, Vector2 Size, float Strength);
}
