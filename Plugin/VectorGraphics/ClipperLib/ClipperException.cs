#nullable disable
using System;

namespace DynamicMaps.VectorGraphics.External.ClipperLib;

internal class ClipperException : Exception
{
	public ClipperException(string description)
		: base(description)
	{
	}
}
