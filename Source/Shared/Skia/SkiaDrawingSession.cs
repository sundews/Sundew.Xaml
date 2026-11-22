// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SkiaDrawingSession.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Backends;

using System;
using SkiaSharp;

/// <summary>
/// Draws a border with Skia, which is the path used on every Uno target other than Windows.
/// </summary>
public sealed class SkiaDrawingSession : IBorderDrawingSession
{
    private readonly SKCanvas canvas;

    /// <summary>
    /// The figure and the paint are built once and reset for each fill rather than made again. A border is drawn in
    /// hundreds of fills, almost all of them slices of a corner, and a native object apiece for every one of them
    /// was the greater part of what drawing a sheet allocated.
    /// </summary>
    private readonly Figure figure = new Figure();

    private readonly SKPaint paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };

    /// <summary>
    /// The ends of a two stop gradient, which is what every slice of a corner is.
    /// </summary>
    private readonly SKColor[] pairColors = new SKColor[2];

    private readonly float[] pairOffsets = new float[2];

    /// <summary>
    /// Initializes a new instance of the <see cref="SkiaDrawingSession"/> class.
    /// </summary>
    /// <param name="canvas">The Skia canvas to draw on.</param>
    public SkiaDrawingSession(SKCanvas canvas)
    {
        this.canvas = canvas;
    }

    /// <inheritdoc/>
    public void Fill(SideQuad sideQuad, Paint paint)
    {
        this.figure.Reset();
        this.figure.MoveTo(ToPoint(sideQuad.Outer.Start));
        this.figure.LineTo(ToPoint(sideQuad.Outer.End));
        this.figure.LineTo(ToPoint(sideQuad.Inner.End));
        this.figure.LineTo(ToPoint(sideQuad.Inner.Start));
        this.figure.Close();
        this.Fill(paint);
    }

    /// <inheritdoc/>
    public void Fill(CornerWedge cornerWedge, Paint paint)
    {
        this.figure.Reset();
        this.figure.MoveTo(ToPoint(cornerWedge.Outer.Start));
        AddArc(this.figure, cornerWedge.Outer);
        this.figure.LineTo(ToPoint(cornerWedge.Inner.Start));
        AddArc(this.figure, cornerWedge.Inner);
        this.figure.Close();
        this.Fill(paint);

        static void AddArc(Figure figure, CornerArc arc)
        {
            // A square corner turns through its control point rather than bending towards it.
            if (arc.IsSharp)
            {
                figure.LineTo(ToPoint(arc.Control));
                figure.LineTo(ToPoint(arc.End));
                return;
            }

            figure.QuadTo(ToPoint(arc.Control), ToPoint(arc.End));
        }
    }

    /// <inheritdoc/>
    public void Fill(RoundedFigure figure, Paint paint)
    {
        this.figure.Reset();
        this.figure.MoveTo(ToPoint(figure.Start));
        this.figure.LineTo(ToPoint(figure.Edges.Left.End));
        this.figure.QuadTo(ToPoint(figure.Controls.TopLeft), ToPoint(figure.Edges.Top.Start));
        this.figure.LineTo(ToPoint(figure.Edges.Top.End));
        this.figure.QuadTo(ToPoint(figure.Controls.TopRight), ToPoint(figure.Edges.Right.Start));
        this.figure.LineTo(ToPoint(figure.Edges.Right.End));
        this.figure.QuadTo(ToPoint(figure.Controls.BottomRight), ToPoint(figure.Edges.Bottom.Start));
        this.figure.LineTo(ToPoint(figure.Edges.Bottom.End));
        this.figure.QuadTo(ToPoint(figure.Controls.BottomLeft), ToPoint(figure.Edges.Left.Start));
        this.figure.Close();
        this.Fill(paint);
    }

    /// <inheritdoc/>
    public IDisposable CreateOpacityLayer(double opacity)
    {
        var alpha = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(opacity * 255)));
        using var layerPaint = new SKPaint { Color = new SKColor(0, 0, 0, alpha) };
        var count = this.canvas.SaveLayer(layerPaint);
        return new Layer(this.canvas, count);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The canvas belongs to the element, which hands it over for the duration of the draw only. The figure and
        // the paint are this session's own and go with it.
        this.figure.Dispose();
        this.paint.Dispose();
    }

    private static SKPoint ToPoint(Position position)
    {
        return new SKPoint((float)position.X, (float)position.Y);
    }

    private static SKColor ToColor(PaintColor color)
    {
        return new SKColor(color.R, color.G, color.B, color.A);
    }

    private void Fill(Paint paint)
    {
        var path = this.figure.Path;
        if (!paint.IsGradient)
        {
            this.paint.Color = ToColor(paint.Color);
            this.canvas.DrawPath(path, this.paint);
            return;
        }

        var count = paint.Stops.Count;
        var colors = count == 2 ? this.pairColors : new SKColor[count];
        var offsets = count == 2 ? this.pairOffsets : new float[count];
        for (var index = 0; index < count; index++)
        {
            colors[index] = ToColor(paint.Stops[index].Color);
            offsets[index] = (float)paint.Stops[index].Offset;
        }

        var bounds = path.Bounds;
        paint.ResolveEnds(
            new Bounds(bounds.Left, bounds.Top, bounds.Width, bounds.Height),
            out var start,
            out var end);
        var shader = SKShader.CreateLinearGradient(
            ToPoint(start),
            ToPoint(end),
            colors,
            offsets,
            SKShaderTileMode.Clamp);
        this.paint.Shader = shader;
        this.canvas.DrawPath(path, this.paint);

        // Taken off again so that the next fill, which may be a plain colour, does not inherit it.
        this.paint.Shader = null;
        shader.Dispose();
    }

    private sealed class Layer : IDisposable
    {
        private readonly SKCanvas canvas;
        private readonly int count;

        public Layer(SKCanvas canvas, int count)
        {
            this.canvas = canvas;
            this.count = count;
        }

        public void Dispose()
        {
            this.canvas.RestoreToCount(this.count);
        }
    }

    /// <summary>
    /// The shape every fill is drawn from. SkiaSharp builds a path through an <see cref="SKPathBuilder"/> rather
    /// than by filling an <see cref="SKPath"/> in place, and a builder hands over a finished path rather than
    /// lending the one it is filling, so the handing over and the disposing of what came before are kept here
    /// rather than repeated in each fill.
    /// </summary>
    private sealed class Figure : IDisposable
    {
        private readonly SKPathBuilder builder = new SKPathBuilder();

        /// <summary>
        /// The path of the previous fill, held on to until the next one replaces it, which is what disposes it.
        /// </summary>
        private SKPath? path;

        public SKPath Path => this.path ?? throw new InvalidOperationException("The figure is only a path once it is closed.");

        public void Reset()
        {
            this.builder.Reset();
        }

        public void MoveTo(SKPoint point)
        {
            this.builder.MoveTo(point);
        }

        public void LineTo(SKPoint point)
        {
            this.builder.LineTo(point);
        }

        public void QuadTo(SKPoint control, SKPoint end)
        {
            this.builder.QuadTo(control, end);
        }

        public void Close()
        {
            this.builder.Close();
            this.path?.Dispose();

            // Detach hands the path over and leaves the builder empty, so the next fill starts from nothing.
            this.path = this.builder.Detach();
        }

        public void Dispose()
        {
            this.builder.Dispose();
            this.path?.Dispose();
            this.path = null;
        }
    }
}
