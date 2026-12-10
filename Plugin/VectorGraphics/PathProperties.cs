#nullable disable
namespace DynamicMaps.VectorGraphics;

public struct PathProperties
{
	public Stroke Stroke { get; set; }

	public PathEnding Head { get; set; }

	public PathEnding Tail { get; set; }

	public PathCorner Corners { get; set; }
}
