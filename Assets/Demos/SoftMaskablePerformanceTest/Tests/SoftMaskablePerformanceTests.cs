using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Coffee.UISoftMask;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class SoftMaskablePerformanceTests
{
    private const int k_EmptyContainerCount = 608;
    private GameObject _canvasRoot;
    private SoftMask _softMask;
    private bool _previousAutomaticSetting;

    [SetUp]
    public void SetUp()
    {
        _previousAutomaticSetting = UISoftMaskProjectSettings.addSoftMaskableAutomatically;
        UISoftMaskProjectSettings.addSoftMaskableAutomatically = true;

        _canvasRoot = new GameObject("SoftMaskablePerformanceTests", typeof(RectTransform), typeof(Canvas));
        _canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var maskObject = new GameObject("SoftMask", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(SoftMask));
        maskObject.transform.SetParent(_canvasRoot.transform, false);
        _softMask = maskObject.GetComponent<SoftMask>();
        Canvas.ForceUpdateCanvases();
    }

    [TearDown]
    public void TearDown()
    {
        if (_canvasRoot)
        {
            Object.DestroyImmediate(_canvasRoot);
        }

        UISoftMaskProjectSettings.addSoftMaskableAutomatically = _previousAutomaticSetting;
        Canvas.ForceUpdateCanvases();
    }

    [UnityTest]
    public IEnumerator EmptyContainersDoNotSubscribeToCanvasRebuild()
    {
        var subscriberCountBefore = BeforeCanvasRebuildSubscriberCount();
        var containers = new List<GameObject>(k_EmptyContainerCount);
        for (var i = 0; i < k_EmptyContainerCount; i++)
        {
            var container = new GameObject($"Container{i}", typeof(RectTransform));
            container.transform.SetParent(_softMask.transform, false);
            containers.Add(container);
        }

        yield return RebuildCanvas();

        foreach (var container in containers)
        {
            Assert.That(container.GetComponent<SoftMaskable>(), Is.Not.Null,
                "SoftMaskable is automatically added to children of SoftMask.");
        }

        Assert.That(BeforeCanvasRebuildSubscriberCount() - subscriberCountBefore, Is.Zero,
            "A SoftMaskable without a Graphic must not subscribe to the Canvas rebuild callback.");
    }

    [UnityTest]
    public IEnumerator GraphicAddedLaterIsMaskedAndOrderedAfterGraphic()
    {
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(_softMask.transform, false);
        yield return RebuildCanvas();
        Assert.That(container.GetComponent<SoftMaskable>(), Is.Not.Null);

        var image = container.AddComponent<Image>();
        yield return RebuildCanvas();

        Assert.That(image.materialForRendering, Is.Not.EqualTo(image.material),
            "An Image added later must receive a SoftMask material.");

        var components = new List<Component>();
        container.GetComponents(components);
        var softMaskables = container.GetComponents<SoftMaskable>();
        Assert.That(softMaskables.Length, Is.EqualTo(1));
        Assert.That(components.IndexOf(softMaskables[0]), Is.GreaterThan(components.IndexOf(image)),
            "SoftMaskable must be ordered after the Graphic.");

        var subscriberCountAfterOrderCheck = BeforeCanvasRebuildSubscriberCount();
        yield return RebuildCanvas();
        Assert.That(BeforeCanvasRebuildSubscriberCount(), Is.EqualTo(subscriberCountAfterOrderCheck),
            "The one-shot Graphic order check must be unsubscribed after one Canvas update.");
    }

    private static int BeforeCanvasRebuildSubscriberCount()
    {
        var callbacks = typeof(SoftMask).Assembly.GetType("Coffee.UISoftMaskInternal.UIExtraCallbacks");
        Assert.That(callbacks, Is.Not.Null);
        var action = callbacks.GetField("s_BeforeCanvasRebuildAction", BindingFlags.Static | BindingFlags.NonPublic)
            ?.GetValue(null);
        Assert.That(action, Is.Not.Null);
        var delegates = action.GetType().BaseType
            ?.GetField("_delegates", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(action) as ICollection;
        Assert.That(delegates, Is.Not.Null);
        return delegates.Count;
    }

    private static IEnumerator RebuildCanvas()
    {
        Canvas.ForceUpdateCanvases();
        yield return null;
        Canvas.ForceUpdateCanvases();
    }
}
