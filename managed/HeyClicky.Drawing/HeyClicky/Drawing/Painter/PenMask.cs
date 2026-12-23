using System.Numerics;
using Windows.UI.Composition;

namespace HeyClicky.Drawing.Painter;

internal sealed class PenMask
{
	public CompositionPathGeometry Geometry;

	public ShapeVisual MaskVisual;

	public ContainerVisual MaskHolder;

	public SpriteVisual Sprite;

	public CompositionVisualSurface MaskSurface;

	public CompositionSurfaceBrush Source;

	public CompositionDrawingSurface? Ink;

	public bool IsInkStale;

	public ContainerVisual? ContentHolder;

	public CompositionVisualSurface? ContentSurface;

	public CompositionMaskBrush Brush;

	public Vector2 PixelOrigin;

	public Vector2 PixelSize;

	public bool IsApplied;

	public double PenEndTime;

	public bool EditRunning;

	public double EditEndTime;

	public float ModelTrimEnd = 1f;
}
