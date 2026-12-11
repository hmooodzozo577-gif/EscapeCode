using System;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>Localized Yes/No confirmation for destructive actions (quit, reset progress, leave level).</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        public UIPanel panel;
        public LocalizedText message;
        public Button yesButton;
        public Button noButton;

        Action onYes;
        Action onNo;

        void Awake()
        {
            if (yesButton != null) yesButton.onClick.AddListener(Confirm);
            if (noButton != null) noButton.onClick.AddListener(Cancel);
        }

        public bool IsOpen => panel != null && panel.IsOpen;

        public void Show(string messageKey, Action yes, Action no = null)
        {
            onYes = yes;
            onNo = no;
            if (message != null) message.SetKey(messageKey);
            panel.onCancel = Cancel;
            panel.Show();
        }

        public void Confirm()
        {
            var action = onYes;
            onYes = onNo = null;
            panel.Hide();
            action?.Invoke();
        }

        public void Cancel()
        {
            var action = onNo;
            onYes = onNo = null;
            panel.Hide();
            action?.Invoke();
        }
    }
}
