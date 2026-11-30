using System;
using UnityEngine.InputSystem;

namespace ProjectNeo.Controls
{
    /// <summary>
    /// 키 설정을 따라가는 액션 하나(UI-11). 키보드·마우스 바인딩만 바꾸고 게임패드는 그대로 둔다. 바꾼 키는 첫 바인딩에 넣고
    /// 나머지 키보드·마우스 바인딩은 비운다. 액션을 붙잡아 두지 않으려고 약한 참조로 든다.
    /// </summary>
    public sealed class AttachedKeyAction
    {
        readonly WeakReference<InputAction> reference;
        readonly KeyActionId id;
        readonly string part;

        public AttachedKeyAction(InputAction action, KeyActionId actionId, string compositePart)
        {
            reference = new WeakReference<InputAction>(action);
            id = actionId;
            part = compositePart;
        }

        public bool IsAlive => reference.TryGetTarget(out _);

        public void Apply(KeyBindingSet set)
        {
            if (!reference.TryGetTarget(out InputAction action)) return;
            bool custom = set.IsCustom(id), used = false;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || !IsDesktop(binding.path)) continue;
                if (part != null && !string.Equals(binding.name, part, StringComparison.OrdinalIgnoreCase)) continue;
                string wanted = !custom ? null : used ? string.Empty : set.Path(id);
                used = true;
                if (binding.overridePath == wanted) continue;
                if (wanted == null) action.RemoveBindingOverride(i);
                else action.ApplyBindingOverride(i, wanted);
            }
        }

        static bool IsDesktop(string path) => path != null
            && (path.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase) || path.StartsWith("<Mouse>", StringComparison.OrdinalIgnoreCase));
    }
}
