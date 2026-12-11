using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Hover / select / click feedback shared by every menu control: mouse hover selects the control (so
    /// mouse and keyboard share one highlight), selection scales it up with a sound, clicks punch the scale.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler,
        IPointerDownHandler, ISubmitHandler, IPointerClickHandler
    {
        public float selectedScale = 1.04f;
        public bool clickSound = true;
        public bool backSound;
        [Tooltip("Optional graphic shown only while selected (accent bar).")]
        public Graphic accent;

        public static bool SuppressSound;

        Selectable selectable;
        Vector3 baseScale = Vector3.one;
        float current = 1f;
        float target = 1f;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        void OnEnable()
        {
            current = target = 1f;
            transform.localScale = baseScale;
            if (accent != null) accent.enabled = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectable != null && selectable.IsInteractable() && EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            target = selectedScale;
            if (accent != null) accent.enabled = true;
            if (!SuppressSound && AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UIHover, 0.6f);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            target = 1f;
            if (accent != null) accent.enabled = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && selectable.IsInteractable()) current = 0.93f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Clicked();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            current = 0.93f;
            Clicked();
        }

        void Clicked()
        {
            if (!clickSound || selectable == null || !selectable.IsInteractable()) return;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(backSound ? Sfx.UIBack : Sfx.UIClick);
        }

        void Update()
        {
            current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            transform.localScale = baseScale * current;
        }
    }
}
