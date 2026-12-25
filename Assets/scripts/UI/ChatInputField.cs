using UnityEngine;
using UnityEngine.EventSystems;

namespace MikuAssistant.UI
{
    public sealed class ChatInputField : UnityEngine.UI.InputField
    {
        private readonly Event key = new Event();

        public override void OnUpdateSelected(BaseEventData data)
        {
            if (!isFocused) return;
            while (Event.PopEvent(key))
            {
                if (key.rawType == EventType.KeyDown)
                {
                    // Shift pode ter sido solto antes do próximo Update a 30 FPS.
                    if (key.keyCode == KeyCode.Return || key.keyCode == KeyCode.KeypadEnter)
                    {
                        if (!string.IsNullOrEmpty(Input.compositionString)) continue;
                        if (key.shift) Append('\n');
                        else SendOnSubmit();
                    }
                    else if (key.character != '\r' && key.character != '\n')
                    {
                        // Evita inserir outra quebra no evento de caractere do mesmo Enter.
                        if (KeyPressed(key) == EditState.Finish)
                        {
                            DeactivateInputField();
                            break;
                        }
                    }
                    UpdateLabel();
                }
                else if ((key.type == EventType.ValidateCommand || key.type == EventType.ExecuteCommand)
                    && key.commandName == "SelectAll")
                    SelectAll();
            }
            data.Use();
        }
    }
}
