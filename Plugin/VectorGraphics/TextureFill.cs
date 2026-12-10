#nullable disable

namespace DynamicMaps.VectorGraphics;

public class TextureFill : IFill
{
	private float m_Opacity = 1f;

	/// <summary>Never set: embedded bitmaps are not drawn.</summary>
	public TextureSize Texture { get; set; }

	public FillMode Mode { get; set; }

	public float Opacity
	{
		get
		{
			return m_Opacity;
		}
		set
		{
			m_Opacity = value;
		}
	}

	public AddressMode Addressing { get; set; }
}

public class TextureSize
{
	public int width;

	public int height;
}
