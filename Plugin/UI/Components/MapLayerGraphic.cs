using System;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace DynamicMaps.UI.Components
{
    /// <summary>Draws a ready-made mesh in the UI; the base class takes care of the mask around the map.</summary>
    public class MapLayerGraphic : MaskableGraphic
    {
        private Mesh _mesh;

        public MapLayerGraphic(IntPtr pointer) : base(pointer) { }

        [HideFromIl2Cpp]
        internal void SetMesh(Mesh mesh)
        {
            _mesh = mesh;
            SetVerticesDirty();
        }

        public override void UpdateGeometry()
        {
            if (_mesh != null)
            {
                canvasRenderer.SetMesh(_mesh);
            }
        }
    }
}
