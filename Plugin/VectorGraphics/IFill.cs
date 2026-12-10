#nullable disable
namespace DynamicMaps.VectorGraphics;

public interface IFill
{
	FillMode Mode { get; set; }

	float Opacity { get; set; }
}
