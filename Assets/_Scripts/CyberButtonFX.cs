using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Purely visual & audio UI button feedback:
/// smooth hover/press scale animation + button click SFX.
/// </summary>
public class CyberButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 targetScale = Vector3.one;
    private Button btn;

    private void Awake()
    {
        btn = GetComponent<Button>();
        if (btn != null)
            btn.onClick.AddListener(() => AudioManager.Instance?.PlayButton());
    }

    private void OnEnable()
    {
        targetScale = Vector3.one;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if ((transform.localScale - targetScale).sqrMagnitude > 0.0001f)
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 18f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (btn == null || btn.interactable)
            targetScale = new Vector3(1.035f, 1.035f, 1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (btn == null || btn.interactable)
            targetScale = new Vector3(0.95f, 0.95f, 1f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (btn == null || btn.interactable)
            targetScale = Vector3.one;
    }
}
