using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Keyboard support next to the EventSystem: restores a selection when the player starts navigating
    /// with nothing selected, and makes Space act like Enter (submit) on the selected control.
    /// </summary>
    public class MenuNavigation : MonoBehaviour
    {
        void Update()
        {
            var es = EventSystem.current;
            var input = InputReader.Instance;
            if (es == null || input == null) return;
            var selected = es.currentSelectedGameObject;
            Selectable selectable = selected != null ? selected.GetComponent<Selectable>() : null;
            bool valid = selected != null && selected.activeInHierarchy && selectable != null && selectable.IsInteractable();
            if (!valid && input.NavigatePressed)
            {
                var top = UIPanel.Top;
                if (top != null) top.SelectDefault();
                return;
            }
            if (valid && input.SpacePressed)
                ExecuteEvents.Execute(selected, new BaseEventData(es), ExecuteEvents.submitHandler);
        }
    }
}
