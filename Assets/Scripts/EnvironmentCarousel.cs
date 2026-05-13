using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EnvironmentCarousel : MonoBehaviour
{
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private int _visibleCount = 3;
    [SerializeField] private float _scrollDuration = 0.25f;

    private Coroutine _anim;

    public void ScrollLeft() => Scroll(-1);
    public void ScrollRight() => Scroll(1);

    private void Scroll(int direction)
    {
        int total = _scrollRect.content.childCount;
        if (total <= _visibleCount) return;

        float step = 1f / (total - _visibleCount);
        float target = Mathf.Clamp01(_scrollRect.horizontalNormalizedPosition + direction * step);

        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(AnimateTo(target));
    }

    private IEnumerator AnimateTo(float target)
    {
        float start = _scrollRect.horizontalNormalizedPosition;
        float elapsed = 0f;
        while (elapsed < _scrollDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / _scrollDuration);
            _scrollRect.horizontalNormalizedPosition = Mathf.Lerp(start, target, t);
            yield return null;
        }
        _scrollRect.horizontalNormalizedPosition = target;
        _anim = null;
    }
}
