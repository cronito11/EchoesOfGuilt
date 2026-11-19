/*
 * Program:        Echoes of Guilt
 * File:           ParticleFade.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    Fades a set of particle systems by scaling the alpha of new and live particles.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-19  Chiayi Lin     Fade attacks out on player death, boss death and phase change
 */
using UnityEngine;

/// <summary>
/// Fades particle systems while they keep playing. Most attack effects emit short-lived particles all the
/// time, so just stopping emission makes them vanish almost at once. Instead, this scales the start colour
/// of new particles (from the original, so it never compounds) and the colour of live ones (trails that
/// inherit the particle colour fade with them). Call <see cref="Restore"/> before the object is reused.
/// </summary>
public sealed class ParticleFade
{
    private readonly ParticleSystem[] systems;
    private readonly ParticleSystem.MinMaxGradient[] originals;
    private ParticleSystem.Particle[] buffer;
    private float lastFactor = 1f;

    /// <summary>Remembers each system's start colour.</summary>
    public ParticleFade(ParticleSystem[] systems)
    {
        this.systems = systems ?? new ParticleSystem[0];
        originals = new ParticleSystem.MinMaxGradient[this.systems.Length];
        for (var i = 0; i < this.systems.Length; i++)
            if (this.systems[i] != null)
                originals[i] = this.systems[i].main.startColor;
    }

    /// <summary>Sets the overall alpha: 1 = as authored, 0 = invisible.</summary>
    public void SetAlpha(float factor)
    {
        factor = Mathf.Clamp01(factor);
        // Live particles already carry the last factor, so scale them by the change only.
        var ratio = lastFactor > 0f ? factor / lastFactor : 0f;
        for (var i = 0; i < systems.Length; i++)
        {
            var system = systems[i];
            if (system == null)
                continue;
            var main = system.main;
            main.startColor = ScaleAlpha(originals[i], factor);
            if (ratio < 1f)
                ScaleLiveParticles(system, ratio);
        }
        lastFactor = factor;
    }

    /// <summary>Puts the authored start colours back.</summary>
    public void Restore()
    {
        if (lastFactor >= 1f)
            return;
        for (var i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null)
                continue;
            var main = systems[i].main;
            main.startColor = originals[i];
        }
        lastFactor = 1f;
    }

    /// <summary>Multiplies the alpha of every live particle.</summary>
    private void ScaleLiveParticles(ParticleSystem system, float ratio)
    {
        var count = system.particleCount;
        if (count == 0)
            return;
        if (buffer == null || buffer.Length < count)
            buffer = new ParticleSystem.Particle[Mathf.Max(count, system.main.maxParticles)];
        count = system.GetParticles(buffer, count);
        for (var i = 0; i < count; i++)
        {
            Color32 color = buffer[i].startColor;
            // Truncate so the alpha always goes down, even for small ratios near 1.
            color.a = (byte)(color.a * ratio);
            buffer[i].startColor = color;
        }
        system.SetParticles(buffer, count);
    }

    /// <summary>Returns a copy of the gradient with its alpha scaled, in whatever mode it uses.</summary>
    private static ParticleSystem.MinMaxGradient ScaleAlpha(ParticleSystem.MinMaxGradient source, float factor)
    {
        switch (source.mode)
        {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(Scale(source.color, factor));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(Scale(source.colorMin, factor), Scale(source.colorMax, factor));
            case ParticleSystemGradientMode.Gradient:
                return new ParticleSystem.MinMaxGradient(Scale(source.gradient, factor));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(Scale(source.gradientMin, factor),
                    Scale(source.gradientMax, factor));
            case ParticleSystemGradientMode.RandomColor:
                return new ParticleSystem.MinMaxGradient(Scale(source.gradient, factor))
                {
                    mode = ParticleSystemGradientMode.RandomColor
                };
            default:
                return source;
        }
    }

    /// <summary>A colour with its alpha scaled.</summary>
    private static Color Scale(Color color, float factor)
    {
        color.a *= factor;
        return color;
    }

    /// <summary>A copy of a gradient with every alpha key scaled.</summary>
    private static Gradient Scale(Gradient gradient, float factor)
    {
        if (gradient == null)
            return null;
        var alphaKeys = gradient.alphaKeys;
        for (var i = 0; i < alphaKeys.Length; i++)
            alphaKeys[i].alpha *= factor;
        var copy = new Gradient { mode = gradient.mode };
        copy.SetKeys(gradient.colorKeys, alphaKeys);
        return copy;
    }
}
