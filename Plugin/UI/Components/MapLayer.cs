using System;
using DynamicMaps.Data;
using DynamicMaps.Utils;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace DynamicMaps.UI.Components
{
    public enum LayerStatus
    {
        Hidden,
        Underneath,
        OnTop,
        FullReveal
    }

    public interface ILayerBound
    {
        Vector3 Position { get; set; }
        void HandleNewLayerStatus(LayerStatus status);
    }

    public class MapLayer : MonoBehaviour
    {
        public MapLayer(IntPtr pointer) : base(pointer) { }

        private static float _fadeMultiplierPerLayer = 0.5f;
        private static float _defaultLevelFallbackAlpha = 0.1f;

        [HideFromIl2Cpp]
        private string Name { get; set; }
        [HideFromIl2Cpp]
        private MapLayerGraphic Image { get; set; }
        [HideFromIl2Cpp]
        public RectTransform RectTransform => gameObject.GetRectTransform();

        [HideFromIl2Cpp]
        public int Level => _def.Level;
        [HideFromIl2Cpp]
        public LayerStatus Status { get; private set; }
        [HideFromIl2Cpp]
        public bool IsOnDefaultLevel { get; set; }

        private MapLayerDef _def = new MapLayerDef();

        public static MapLayer Create(GameObject parent, string name, MapLayerDef def, float degreesRotation)
        {
            var size = def.ImageBounds.Max - def.ImageBounds.Min;
            var rotatedSize = MathUtils.GetRotatedRectangle(size, degreesRotation);

            var mesh = SvgUtils.GetMesh(def, rotatedSize);
            if (mesh == null) return null;

            var go = UIUtils.CreateUIGameObject(parent, name);
            go.AddComponent<CanvasRenderer>();

            var rectTransform = go.GetRectTransform();
            var layer = go.AddComponent<MapLayer>();

            // set layer size
            rectTransform.sizeDelta = rotatedSize;

            // set layer offset
            var offset = MathUtils.GetMidpoint(def.ImageBounds.Min, def.ImageBounds.Max);
            rectTransform.anchoredPosition = offset;

            // set rotation to combat when we rotate the whole map content
            rectTransform.localRotation = Quaternion.Euler(0, 0, degreesRotation);

            layer.Name = name;
            layer._def = def;

            // load image
            layer.Image = go.AddComponent<MapLayerGraphic>();
            layer.Image.raycastTarget = false;
            layer.Image.SetMesh(mesh);

            return layer;
        }

        [HideFromIl2Cpp]
        public bool IsCoordinateInLayer(Vector3 coordinate)
        {
            foreach (var gameBound in _def.GameBounds)
            {
                if (coordinate.x > gameBound.Min.x && coordinate.x < gameBound.Max.x
                 && coordinate.y > gameBound.Min.y && coordinate.y < gameBound.Max.y
                 && coordinate.z > gameBound.Min.z && coordinate.z < gameBound.Max.z)
                {
                    return true;
                }
            }

            return false;
        }

        [HideFromIl2Cpp]
        public float GetMatchingBoundVolume(Vector3 coordinate)
        {
            // a bit scuffed formatting
            // this assumes that a layer wouldn't have multiple overlapping game bounds
            foreach (var gameBound in _def.GameBounds)
            {
                if (coordinate.x > gameBound.Min.x && coordinate.x < gameBound.Max.x
                 && coordinate.y > gameBound.Min.y && coordinate.y < gameBound.Max.y
                 && coordinate.z > gameBound.Min.z && coordinate.z < gameBound.Max.z)
                {
                    return (gameBound.Max.x - gameBound.Min.x) *
                           (gameBound.Max.y - gameBound.Min.y) *
                           (gameBound.Max.z - gameBound.Min.z);
                }
            }

            return float.MinValue;
        }

        [HideFromIl2Cpp]
        public void OnTopLevelSelected(int newLevel)
        {
            Status = LayerStatus.Hidden;
            if (Level == newLevel)
            {
                Status = LayerStatus.OnTop;
            }
            else if (Level < newLevel)
            {
                Status = LayerStatus.Underneath;
            }

            var isActive = true;
            var levelDelta = newLevel - Level;
            var c = Mathf.Clamp01(Mathf.Pow(_fadeMultiplierPerLayer, levelDelta));
            var a = 1f;

            if (Status == LayerStatus.Hidden)
            {
                isActive = false;

                if (IsOnDefaultLevel)
                {
                    a = _defaultLevelFallbackAlpha;
                    isActive = true;
                }
            }

            gameObject.SetActive(isActive);
            Image.canvasRenderer.SetColor(new Color(c, c, c, a)); // keeps the mesh as it is
        }
    }
}
