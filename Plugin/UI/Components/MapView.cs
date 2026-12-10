using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using DynamicMaps.Config;
using DynamicMaps.Data;
using DynamicMaps.Utils;
using EFT;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace DynamicMaps.UI.Components
{
    public class MapView : MonoBehaviour
    {
        public MapView(IntPtr pointer) : base(pointer) { }

        private static Vector2 _markerSize = new Vector2(30, 30);
        private static float _zoomMaxScaler = 10f;  // multiplier against zoomMin
        private static float _zoomMinScaler = 1.1f; // divider against ratio of a provided rect

        [HideFromIl2Cpp]
        public event Action<int> OnLevelSelected;

        private RectTransform _rectTransform;
        [HideFromIl2Cpp]
        public RectTransform RectTransform => _rectTransform ??= gameObject.GetRectTransform();
        private RectTransform _maskTransform;
        [HideFromIl2Cpp]
        public MapDef CurrentMapDef { get; private set; }
        [HideFromIl2Cpp]
        public float CoordinateRotation { get; private set; }
        [HideFromIl2Cpp]
        public int SelectedLevel { get; private set; }

        [HideFromIl2Cpp]
        public GameObject MapMarkerContainer { get; private set; }
        [HideFromIl2Cpp]
        public GameObject MapLabelsContainer { get; private set; }
        [HideFromIl2Cpp]
        public GameObject MapLayerContainer { get; private set; }

        // Zoom holders
        [HideFromIl2Cpp]
        public float ZoomMin { get; private set; }      // set when map loaded
        [HideFromIl2Cpp]
        public float ZoomOpen => Mathf.Clamp(ZoomMin * (CurrentMapDef?.OpenZoom ?? 1f), ZoomMin, ZoomMax);
        [HideFromIl2Cpp]
        public float ZoomMax { get; private set; }      // set when map loaded
        [HideFromIl2Cpp]
        public float ZoomMain { get; private set; }
        [HideFromIl2Cpp]
        public float ZoomMini { get; private set; }
        [HideFromIl2Cpp]
        public bool IsMiniMapActive { get; set; }
        [HideFromIl2Cpp]
        private float ZoomCurrent => IsMiniMapActive ? ZoomMini : ZoomMain;
        
        [HideFromIl2Cpp]
        public Vector2 MainMapPos { get; private set; } = Vector2.zero;
        
        private Vector2 _immediateMapAnchor = Vector2.zero;

        private List<MapMarker> _markers = new List<MapMarker>();
        private List<MapLayer> _layers = new List<MapLayer>();
        private List<MapLabel> _labels = new List<MapLabel>();

        public static MapView Create(GameObject parent, string name)
        {
            var go = UIUtils.CreateUIGameObject(parent, name);
            go.AddComponent<Canvas>();
            go.AddComponent<GraphicRaycaster>();

            var view = go.AddComponent<MapView>();
            return view;
        }

        private void Awake()
        {
            MapLayerContainer = UIUtils.CreateUIGameObject(gameObject, "Layers");
            MapMarkerContainer = UIUtils.CreateUIGameObject(gameObject, "Markers");
            MapLabelsContainer = UIUtils.CreateUIGameObject(gameObject, "Labels");

            // zzap: markers move every frame; in their own canvas a move only rebatches the markers,
            // not the tessellated map layers (hundreds of thousands of vertices on some maps)
            MapMarkerContainer.AddComponent<Canvas>();
            MapMarkerContainer.AddComponent<GraphicRaycaster>();
            MapLabelsContainer.AddComponent<Canvas>();

            // for some reason these don't follow creation order in some cases
            MapLayerContainer.transform.SetAsFirstSibling();
            MapMarkerContainer.transform.SetAsLastSibling();
        }

        private void OnEnable()
        {
            Settings.OnZoomMainMapChanged += HandleZoomMainChanged;
            Settings.OnZoomMiniMapChanged += HandleZoomMiniChanged;
        }

        private void OnDisable()
        {
            Settings.OnZoomMainMapChanged -= HandleZoomMainChanged;
            Settings.OnZoomMiniMapChanged -= HandleZoomMiniChanged;
        }

        [HideFromIl2Cpp]
        public void AddMapMarker(MapMarker marker)
        {
            if (_markers.Contains(marker))
            {
                return;
            }

            // hook marker position changed event up, so that when markers change position, they get notified
            // about layer status
            marker.OnPositionChanged += UpdateLayerBound;
            UpdateLayerBound(marker);  // call immediately;

            marker.ContainingMapView = this;

            _markers.Add(marker);
        }

        [HideFromIl2Cpp]
        public MapMarker AddMapMarker(MapMarkerDef markerDef)
        {
            var marker = MapMarker.Create(MapMarkerContainer, markerDef, _markerSize, -CoordinateRotation, 1f/ZoomCurrent);
            AddMapMarker(marker);
            return marker;
        }

        [HideFromIl2Cpp]
        public TransformMapMarker AddTransformMarker(Transform followingTransform, string name, string category, Color color,
                                                     string imagePath, Vector2 size)
        {
            var marker = TransformMapMarker.Create(followingTransform, MapMarkerContainer, imagePath, color, name, category,
                                                   size, -CoordinateRotation, 1f/ZoomCurrent);
            AddMapMarker(marker);
            return marker;
        }

        [HideFromIl2Cpp]
        public PlayerMapMarker AddPlayerMarker(IPlayer player, string category, Color color, string imagePath)
        {
            var marker = PlayerMapMarker.Create(player, MapMarkerContainer, imagePath, color, category,
                                                _markerSize, -CoordinateRotation, 1f/ZoomCurrent);
            AddMapMarker(marker);
            return marker;
        }

        [HideFromIl2Cpp]
        public IEnumerable<MapMarker> GetMapMarkersByCategory(string category)
        {
            return _markers.Where(m => m.Category == category);
        }

        [HideFromIl2Cpp]
        public void ChangeMarkerCategoryStatus(string category, bool status)
        {
            foreach (var marker in _markers)
            {
                if (marker.Category != category)
                {
                    continue;
                }

                marker.gameObject.SetActive(status);
            }
        }

        [HideFromIl2Cpp]
        public void ChangeMarkerPartialCategoryStatus(string partial, bool status)
        {
            foreach (var marker in _markers)
            {
                if (!marker.Category.Contains(partial))
                {
                    continue;
                }

                marker.gameObject.SetActive(status);
            }
        }

        [HideFromIl2Cpp]
        public void RemoveMapMarker(MapMarker marker)
        {
            if (!_markers.Contains(marker))
            {
                return;
            }

            _markers.Remove(marker);
            marker.OnPositionChanged -= UpdateLayerBound;
            DOTween.Kill(marker.transform);
            marker.gameObject.SetActive(false);  // destroy not guaranteed to be called immediately
            GameObject.Destroy(marker.gameObject);
        }

        [HideFromIl2Cpp]
        public void AddMapLabel(MapLabelDef labelDef)
        {
            var label = MapLabel.Create(MapLabelsContainer, labelDef, -CoordinateRotation, 1f/ZoomCurrent);

            UpdateLayerBound(label);

            _labels.Add(label);
        }

        [HideFromIl2Cpp]
        public void RemoveMapLabel(MapLabel label)
        {
            if (!_labels.Contains(label))
            {
                return;
            }

            _labels.Remove(label);
            DOTween.Kill(label.transform);
            label.gameObject.SetActive(false);  // destroy not guaranteed to be called immediately
            GameObject.Destroy(label.gameObject);
        }

        [HideFromIl2Cpp]
        public void LoadMap(MapDef mapDef, RectTransform maskTransform, bool force = false)
        {
            _maskTransform = maskTransform;
            // zzap: force rebuilds the same map, labels and markers take their text on creation (language change)
            if (mapDef == null || (CurrentMapDef == mapDef && !force))
            {
                return;
            }

            if (CurrentMapDef != null)
            {
                UnloadMap();
            }

            CurrentMapDef = mapDef;
            CoordinateRotation = mapDef.CoordinateRotation;

            // set width and height for top level
            var size = mapDef.Bounds.Max - mapDef.Bounds.Min;
            var rotatedSize = MathUtils.GetRotatedRectangle(size, CoordinateRotation);
            RectTransform.sizeDelta = rotatedSize;

            // rotate all of the map content
            RectTransform.localRotation = Quaternion.Euler(0, 0, CoordinateRotation);

            // set min/max zoom based on parent's rect transform
            SetMinMaxZoom(maskTransform);

            // load all layers in the order of level
            // BSG has extension method deconstruct for KVP, so have to do this
            foreach (var pair in mapDef.Layers.OrderBy(pair => pair.Value.Level))
            {
                var layerName = pair.Key;
                var layerDef = pair.Value;
                var layer = MapLayer.Create(MapLayerContainer, layerName, layerDef, -CoordinateRotation);
                if (layer == null)
                {
                    // zzap: an image too detailed for Unity used to stop the whole map here, skip just that layer
                    Plugin.Log.LogError($"Map {mapDef.DisplayName}: layer {layerName} image could not be built, skipped");
                    continue;
                }

                layer.IsOnDefaultLevel = layerDef.Level == mapDef.DefaultLevel;

                _layers.Add(layer);
            }

            // select layer by the default level
            SelectTopLevel(mapDef.DefaultLevel);

            // load all static map markers
            foreach (var markerDef in mapDef.StaticMarkers)
            {
                AddMapMarker(markerDef);
            }

            // load all static labels
            foreach (var labelDef in mapDef.Labels)
            {
                AddMapLabel(labelDef);
            }
        }

        [HideFromIl2Cpp]
        public void UnloadMap()
        {
            if (CurrentMapDef == null)
            {
                return;
            }

            // remove all markers and reset to empty
            var markersCopy = _markers.ToList();
            foreach (var marker in markersCopy)
            {
                RemoveMapMarker(marker);
            }
            markersCopy.Clear();
            _markers.Clear();

            // remove all markers and reset to empty
            var labelsCopy = _labels.ToList();
            foreach (var label in labelsCopy)
            {
                RemoveMapLabel(label);
            }
            labelsCopy.Clear();
            _labels.Clear();

            // clear layers and reset to empty
            foreach (var layer in _layers)
            {
                GameObject.Destroy(layer.gameObject);
            }
            _layers.Clear();

            _immediateMapAnchor = Vector2.zero;
            CurrentMapDef = null;
        }

        [HideFromIl2Cpp]
        public void SelectTopLevel(int level)
        {
            // go through each layer and change top level
            foreach (var layer in _layers)
            {
                layer.OnTopLevelSelected(level);
            }

            SelectedLevel = level;

            UpdateLayerStatus();

            OnLevelSelected?.Invoke(level);
        }

        [HideFromIl2Cpp]
        public void SelectLevelByCoords(Vector3 coords)
        {
            var matchingLayer = FindMatchingLayerByCoordinate(coords);
            if (matchingLayer == null || matchingLayer.Level == SelectedLevel)
            {
                // zzap: same level as before, nothing to recolor (the mini-map asks this 30 times a second)
                return;
            }

            SelectTopLevel(matchingLayer.Level);
        }

        [HideFromIl2Cpp]
        private float NormalizedToActual(float normalized)
        {
            return Mathf.Lerp(ZoomMin, ZoomMax, normalized);
        }

        [HideFromIl2Cpp]
        private float ActualToNormalized(float actual)
        {
            return Mathf.InverseLerp(ZoomMin, ZoomMax, actual);
        }
        
        [HideFromIl2Cpp]
        public void ClampToMapBounds()
        {
            if (CurrentMapDef == null || _maskTransform == null) return;

            var mapSize = CurrentMapDef.Bounds.Max - CurrentMapDef.Bounds.Min;
            var rotatedSize = MathUtils.GetRotatedRectangle(mapSize, CoordinateRotation);
            var scaledMapSize = rotatedSize * ZoomCurrent;
            var maskSize = _maskTransform.rect.size;

            var boundsCenter = MathUtils.GetMidpoint(CurrentMapDef.Bounds.Min, CurrentMapDef.Bounds.Max);
            var rotatedCenter = MathUtils.GetRotatedVector2(boundsCenter, CoordinateRotation);
            var scaledCenter = rotatedCenter * ZoomCurrent;

            var paddingX = maskSize.x * 0.5f;
            var paddingY = maskSize.y * 0.5f;

            var halfMap = scaledMapSize * 0.5f;
            var halfMask = maskSize * 0.5f;

            var sizeDiff = halfMap - halfMask;

            var rangeX = sizeDiff.x + paddingX;
            var rangeY = sizeDiff.y + paddingY;

            const float epsilon = 0.05f;

            if (Mathf.Abs(rangeX) < epsilon)
                rangeX = 0f;

            if (Mathf.Abs(rangeY) < epsilon)
                rangeY = 0f;

            rangeX = Mathf.Max(0f, rangeX);
            rangeY = Mathf.Max(0f, rangeY);

            var maxX = rangeX;
            var maxY = rangeY;

            var clamped = new Vector2(
                Mathf.Clamp(RectTransform.anchoredPosition.x, -scaledCenter.x - maxX, -scaledCenter.x + maxX),
                Mathf.Clamp(RectTransform.anchoredPosition.y, -scaledCenter.y - maxY, -scaledCenter.y + maxY));

            if (clamped != RectTransform.anchoredPosition)
            {
                RectTransform.anchoredPosition = clamped;
                _immediateMapAnchor = clamped;
                MainMapPos = clamped;
            }
        }
        
        [HideFromIl2Cpp]
        public void SetMinMaxZoom(RectTransform parentTransform)
        {
            // set zoom min and max based on size of map and size of mask
            var mapSize = RectTransform.sizeDelta;
            ZoomMin = Mathf.Min(parentTransform.sizeDelta.x / mapSize.x, parentTransform.sizeDelta.y / mapSize.y) / _zoomMinScaler;
            ZoomMax = _zoomMaxScaler * ZoomMin;

            // this will set everything up for initial zoom - mini comes from the settings on load, main needs to be minimum so the user can change it
            ZoomMain = ZoomOpen;
            ZoomMini = NormalizedToActual(Settings.ZoomMiniMap.Value);
            
            ApplyZoom(ZoomCurrent, 0f);

            // shift map to center it
            // FIXME: this doesn't center in the parent
            RectTransform.anchoredPosition = Vector2.zero;

            var midpoint = MathUtils.GetMidpoint(CurrentMapDef.Bounds.Min, CurrentMapDef.Bounds.Max);
            ShiftMapToCoordinate(midpoint, 0, false);
        }

        [HideFromIl2Cpp]
        public void SetMapZoom(float zoomNew, float tweenTime, bool updateMainZoom = true, bool updateMiniZoom = false)
        {
            zoomNew = Mathf.Clamp(zoomNew, ZoomMin, ZoomMax);

            if (updateMainZoom)
            {
                if (Mathf.Approximately(zoomNew, ZoomMain)) 
                    return;
                
                ZoomMain = zoomNew;
                MarkZoomDirty();
            }

            if (updateMiniZoom)
            {
                if (Mathf.Approximately(zoomNew, ZoomMini)) 
                    return;
                
                ZoomMini = zoomNew;
                MarkZoomDirty();
            }

            ApplyZoom(ZoomCurrent, tweenTime);
        }
        
        // zzap: writing a ConfigEntry saves the whole .cfg to disk, so zoom is saved once it settles
        private bool _zoomDirty;
        private float _zoomChangedAt;

        [HideFromIl2Cpp]
        private void MarkZoomDirty()
        {
            _zoomDirty = true;
            _zoomChangedAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (_zoomDirty && Time.unscaledTime - _zoomChangedAt > 0.5f)
            {
                FlushZoom();
            }
        }

        [HideFromIl2Cpp]
        public void FlushZoom()
        {
            if (!_zoomDirty)
            {
                return;
            }

            _zoomDirty = false;
            Settings.ZoomMainMap.Value = ActualToNormalized(ZoomMain);
            Settings.ZoomMiniMap.Value = ActualToNormalized(ZoomMini);
        }

        [HideFromIl2Cpp]
        public void ApplyMainMapZoom()
        {
            ApplyZoom(ZoomMain, 0f);
        }
        
        [HideFromIl2Cpp]
        public void ApplyMiniMapZoom()
        {
            ApplyZoom(ZoomMini, 0f);
        }
        
        [HideFromIl2Cpp]
        private void ApplyZoom(float zoom, float tweenTime)
        {
            zoom = Mathf.Clamp(zoom, ZoomMin, ZoomMax);

            var mapScale = zoom * Vector3.one;
            var childScale = 1 / zoom * Vector3.one;

            // zzap: an instant zoom (every frame while a zoom key is held) sets the scale directly
            // instead of starting one tween per marker and label
            if (tweenTime <= 0f)
            {
                RectTransform.localScale = mapScale;
                foreach (var marker in _markers)
                    marker.RectTransform.localScale = childScale;
                foreach (var label in _labels)
                    label.GetRectTransform().localScale = childScale;
                return;
            }

            RectTransform.DOScale(mapScale, tweenTime);

            foreach (var marker in _markers)
                marker.RectTransform.DOScale(childScale, tweenTime);
            foreach (var label in _labels)
                label.GetRectTransform().DOScale(childScale, tweenTime);
        }
        
        [HideFromIl2Cpp]
        private void HandleZoomMainChanged(float normalized)
        {
            var actual = NormalizedToActual(normalized);
            ZoomMain = actual;

            if (!IsMiniMapActive)
            {
                ApplyZoom(actual, 0);
            }
        }

        [HideFromIl2Cpp]
        private void HandleZoomMiniChanged(float normalized)
        {
            var actual = NormalizedToActual(normalized);
            ZoomMini = actual;
            
            if (IsMiniMapActive)
            {
                ApplyZoom(actual, 0);
            }
        }

        [HideFromIl2Cpp]
        public void IncrementalZoomInto(float zoomDelta, Vector2 rectPoint, float zoomTweenTime)
        {
            CancelPositionTween();
            
            var zoomNew = Mathf.Clamp(ZoomMain + zoomDelta, ZoomMin, ZoomMax);
            var actualDelta = zoomNew - ZoomMain;
            var rotatedPoint = MathUtils.GetRotatedVector2(rectPoint, CoordinateRotation);

            // have to shift first, so that the tween is started in the shift first
            ShiftMap(-rotatedPoint * actualDelta, zoomTweenTime, false);
            SetMapZoom(zoomNew, zoomTweenTime);
        }
        
        [HideFromIl2Cpp]
        public void IncrementalZoomIntoMiniMap(float zoomDelta, Vector2 rectPoint, float zoomTweenTime)
        {
            CancelPositionTween();
            
            var zoomNew = Mathf.Clamp(ZoomMini + zoomDelta, ZoomMin, ZoomMax);
            var actualDelta = zoomNew - ZoomMini;
            var rotatedPoint = MathUtils.GetRotatedVector2(rectPoint, CoordinateRotation);

            // have to shift first, so that the tween is started in the shift first
            ShiftMap(-rotatedPoint * actualDelta, zoomTweenTime, true);
            SetMapZoom(zoomNew, zoomTweenTime, false, true);
        }
        
        [HideFromIl2Cpp]
        public void CancelPositionTween()
        {
            DOTween.Kill(RectTransform, true);
            _immediateMapAnchor = RectTransform.anchoredPosition;
        }

        [HideFromIl2Cpp]
        public void ShiftMap(Vector2 shift, float tweenTime, bool isMini)
        {
            if (shift == Vector2.zero)
            {
                return;
            }

            // check if tweening to update _immediateMapAnchor, since the scroll rect might have moved the anchor
            if (!DOTween.IsTweening(RectTransform, true) || tweenTime == 0)
            {
                _immediateMapAnchor = RectTransform.anchoredPosition;
            }

            _immediateMapAnchor += shift;

            if (!isMini)
            {
                MainMapPos = _immediateMapAnchor;
            }

            // zzap: instant moves (mini-map follows the player 30 times a second) skip the tween allocation
            if (tweenTime <= 0f && !DOTween.IsTweening(RectTransform, true))
            {
                RectTransform.anchoredPosition = _immediateMapAnchor;
                return;
            }

            RectTransform.DOAnchorPos(_immediateMapAnchor, tweenTime);
        }

        [HideFromIl2Cpp]
        public void SetMapPos(Vector2 pos, float tweenTime)
        {
            MainMapPos = pos;
            RectTransform.DOAnchorPos(pos, tweenTime);
        }
        
        [HideFromIl2Cpp]
        public void ShiftMapToCoordinate(Vector2 coord, float tweenTime, bool isMini)
        {
            var rotatedCoord = MathUtils.GetRotatedVector2(coord, CoordinateRotation);
            var currentCenter = RectTransform.anchoredPosition / ZoomCurrent;
            ShiftMap((-rotatedCoord - currentCenter) * ZoomCurrent, tweenTime, isMini);
        }

        [HideFromIl2Cpp]
        public void ShiftMapToPlayer(Vector2 coord, float tweenTime, bool isMini)
        {
            var rotatedCoord = MathUtils.GetRotatedVector2(coord, CoordinateRotation);
            var currentCenter = RectTransform.anchoredPosition / ZoomMain;
            ShiftMap((-rotatedCoord - currentCenter) * ZoomMain, tweenTime, isMini);
        }

        [HideFromIl2Cpp]
        public void ScaledShiftMap(Vector2 shiftIncrements, float incrementScale, bool isMini)
        {
            var smallestDimension = Mathf.Min(CurrentMapDef.Bounds.Max.x - CurrentMapDef.Bounds.Min.x,
                                              CurrentMapDef.Bounds.Max.y - CurrentMapDef.Bounds.Min.y);
            
            var incrementSize = smallestDimension * ZoomCurrent * incrementScale;
            ShiftMap(shiftIncrements * incrementSize, 0, isMini);
        }

        [HideFromIl2Cpp]
        private MapLayer FindMatchingLayerByCoordinate(Vector3 coordinate)
        {
            // if multiple matching, use the one with the lowest bound volume
            // zzap: plain loop, the LINQ version allocated on every marker move
            MapLayer best = null;
            var bestVolume = float.MaxValue;
            foreach (var layer in _layers)
            {
                if (!layer.IsCoordinateInLayer(coordinate))
                {
                    continue;
                }

                var volume = layer.GetMatchingBoundVolume(coordinate);
                if (best == null || volume < bestVolume)
                {
                    best = layer;
                    bestVolume = volume;
                }
            }

            return best;
        }

        [HideFromIl2Cpp]
        private void UpdateLayerBound(ILayerBound bound)
        {
            var layer = FindMatchingLayerByCoordinate(bound.Position);
            
            if (layer is null) return;
            
            bound.HandleNewLayerStatus(layer.Status);
        }

        [HideFromIl2Cpp]
        private void UpdateLayerStatus()
        {
            foreach (var marker in _markers)
            {
                UpdateLayerBound(marker);
            }

            foreach (var label in _labels)
            {
                UpdateLayerBound(label);
            }
        }
    }
}
