using TMPro;
using UnityEngine.EventSystems;

/// <summary>
/// Tells keyboard controls whether the operator is typing, so they can ignore keys meant for a text box.
/// </summary>
public static class UiFocus
{
    /// <summary>True while a TMP input field is selected and accepting text.</summary>
    public static bool IsTyping()
    {
        var eventSystem = EventSystem.current;
        var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
        return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
    }
}
