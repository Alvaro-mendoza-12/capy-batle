using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    /// <summary>Opaque pages cover earlier siblings. Translucent dialogs keep their live backdrop.</summary>
    internal sealed class PortraitPageStack : MonoBehaviour
    {
        private readonly List<PortraitPageLayer> _layers = new();
        private RectTransform _front;
        private bool _dirty = true;

        internal void Track(RectTransform page)
        {
            var layer = page.gameObject.AddComponent<PortraitPageLayer>();
            layer.Stack = this;
            _layers.Add(layer);
            MarkDirty();
        }

        internal bool IsVisible(RectTransform page)
        {
            if (page == null || !page.gameObject.activeInHierarchy) return false;
            Apply();
            return _front == page;
        }

        internal void MarkDirty() => _dirty = true;

        private void OnTransformChildrenChanged() => MarkDirty();
        private void OnEnable() { MarkDirty(); Canvas.preWillRenderCanvases += Apply; }
        private void OnDisable() => Canvas.preWillRenderCanvases -= Apply;

        private void Apply()
        {
            if (!_dirty) return;
            _dirty = false;
            int highest = -1;
            _front = null;
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                var layer = _layers[i];
                if (layer == null) { _layers.RemoveAt(i); continue; }
                if (!layer.isActiveAndEnabled) continue;
                int order = layer.transform.GetSiblingIndex();
                if (order <= highest) continue;
                highest = order;
                _front = (RectTransform)layer.transform;
            }
            foreach (var layer in _layers)
                if (layer.isActiveAndEnabled) layer.SetCovered(layer.transform != _front);
        }
    }

    internal sealed class PortraitPageLayer : MonoBehaviour
    {
        internal PortraitPageStack Stack { private get; set; }
        private CanvasGroup _group;

        private void OnEnable() { if (Stack != null) Stack.MarkDirty(); }
        private void OnDisable() { if (Stack != null) Stack.MarkDirty(); }

        internal void SetCovered(bool covered)
        {
            // The visibility group belongs to this layer. Other fades live inside the page.
            if (_group == null)
            {
                if (!covered) return;
                _group = gameObject.AddComponent<CanvasGroup>();
            }
            float alpha = covered ? 0f : 1f;
            if (_group.alpha == alpha) return;
            _group.alpha = alpha;
            _group.blocksRaycasts = !covered;
            _group.interactable = !covered;
        }
    }
}
