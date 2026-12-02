using Coffee.UISoftMask;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Tests
{
    public class SoftMaskRaycastTests
    {
        private GameObject _canvasRoot;
        private SoftMask _softMask;
        private Texture2D _alphaTexture;

        [SetUp]
        public void SetUp()
        {
            _canvasRoot = new GameObject("SoftMaskRaycastTests", typeof(RectTransform), typeof(Canvas));
            _canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var maskObject = new GameObject("SoftMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                typeof(MaskingShapeContainer), typeof(SoftMask));
            maskObject.transform.SetParent(_canvasRoot.transform, false);
            var maskRect = maskObject.GetComponent<RectTransform>();
            maskRect.anchorMin = Vector2.zero;
            maskRect.anchorMax = Vector2.one;
            maskRect.offsetMin = Vector2.zero;
            maskRect.offsetMax = Vector2.zero;
            _softMask = maskObject.GetComponent<SoftMask>();

            var shapeObject = new GameObject("SubtractHole", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(MaskingShape));
            shapeObject.transform.SetParent(_canvasRoot.transform, false);
            var shapeRect = shapeObject.GetComponent<RectTransform>();
            shapeRect.anchorMin = new Vector2(0.5f, 0.5f);
            shapeRect.anchorMax = new Vector2(0.5f, 0.5f);
            shapeRect.sizeDelta = new Vector2(20f, 20f);
            var shape = shapeObject.GetComponent<MaskingShape>();
            shape.maskingMethod = MaskingShape.MaskingMethod.Subtract;
            maskObject.GetComponent<MaskingShapeContainer>().Register(shape);

            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            if (_canvasRoot) Object.DestroyImmediate(_canvasRoot);
            if (_alphaTexture) Object.DestroyImmediate(_alphaTexture);
        }

        [Test]
        public void RaycastResultChangesWithScreenPointWithinSameFrame()
        {
            var insideHole = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var outsideHole = insideHole + new Vector2(50f, 0f);

            Assert.That(_softMask.IsRaycastLocationValid(outsideHole, null), Is.True);
            Assert.That(_softMask.IsRaycastLocationValid(insideHole, null), Is.False);
        }

        [Test]
        public void AlphaHitTestChangesWithScreenPointWithinSameFrame()
        {
            _alphaTexture = new Texture2D(4, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            _alphaTexture.SetPixels(new[]
            {
                Color.white,
                Color.white,
                new Color(1f, 1f, 1f, 0f),
                new Color(1f, 1f, 1f, 0f)
            });
            _alphaTexture.Apply();

            var targetObject = new GameObject("AlphaHitTestTarget", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage), typeof(AlphaHitTestTarget));
            targetObject.transform.SetParent(_canvasRoot.transform, false);
            var targetRect = targetObject.GetComponent<RectTransform>();
            targetRect.anchorMin = new Vector2(0.5f, 0.5f);
            targetRect.anchorMax = new Vector2(0.5f, 0.5f);
            targetRect.sizeDelta = new Vector2(100f, 100f);
            targetObject.GetComponent<RawImage>().texture = _alphaTexture;
            var filter = (ICanvasRaycastFilter)targetObject.GetComponent<AlphaHitTestTarget>();
            var opaquePoint =
                RectTransformUtility.WorldToScreenPoint(null, targetRect.TransformPoint(new Vector3(-37.5f, 0f)));
            var transparentPoint =
                RectTransformUtility.WorldToScreenPoint(null, targetRect.TransformPoint(new Vector3(37.5f, 0f)));

            Assert.That(_alphaTexture.GetPixelBilinear(0.125f, 0.5f).a, Is.EqualTo(1f));
            Assert.That(_alphaTexture.GetPixelBilinear(0.875f, 0.5f).a, Is.EqualTo(0f));
            Assert.That(filter.IsRaycastLocationValid(opaquePoint, null), Is.True);
            Assert.That(filter.IsRaycastLocationValid(transparentPoint, null), Is.False);
        }

        [Test]
        public void AlphaHitTestUsesThresholdWithinSameFrame()
        {
            _alphaTexture = new Texture2D(2, 1, TextureFormat.RGBA32, false);
            _alphaTexture.SetPixels(new[] { new Color(1f, 1f, 1f, 0.25f), new Color(1f, 1f, 1f, 0.25f) });
            _alphaTexture.Apply();

            var shape = CreateAlphaShape();
            var container = _softMask.GetComponent<MaskingShapeContainer>();
            container.Register(shape);
            var center = RectTransformUtility.WorldToScreenPoint(null, shape.transform.position);

            Assert.That(container.IsInside(center, null, false, 0.01f), Is.True);
            Assert.That(container.IsInside(center, null, false, 0.5f), Is.False);
        }

        private MaskingShape CreateAlphaShape()
        {
            var shapeObject = new GameObject("AlphaHitTestShape", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage), typeof(MaskingShape));
            shapeObject.transform.SetParent(_canvasRoot.transform, false);
            var shapeRect = shapeObject.GetComponent<RectTransform>();
            shapeRect.anchorMin = new Vector2(0.5f, 0.5f);
            shapeRect.anchorMax = new Vector2(0.5f, 0.5f);
            shapeRect.sizeDelta = new Vector2(100f, 100f);
            shapeObject.GetComponent<RawImage>().texture = _alphaTexture;
            var shape = shapeObject.GetComponent<MaskingShape>();
            shape.alphaHitTest = true;
            return shape;
        }

    }
}
