using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNeo.Controls
{
    /// <summary>
    /// 바꾼 키를 게임 입력에 입히는 곳(UI-11). 입력 부품은 복제한 액션을 <see cref="Attach"/>로 맡기고, 키가 바뀌면
    /// 맡긴 액션이 바로 새 키를 쓴다. 공유 설정 에셋의 액션은 건드리지 않는다.
    /// </summary>
    public static class KeyBindings
    {
        static readonly List<AttachedKeyAction> attached = new List<AttachedKeyAction>();
        static readonly Dictionary<string, string> names = new Dictionary<string, string>();
        static KeyBindingSet current;
        static KeyBindingStore store;

        /// <summary>키가 바뀌었다.</summary>
        public static event Action Changed;

        public static string DefaultDirectory => System.IO.Path.Combine(Application.persistentDataPath, "Settings");
        public static KeyBindingStore Store => store ??= new KeyBindingStore(DefaultDirectory);

        public static KeyBindingSet Current
        {
            get
            {
                if (current != null) return current;
                current = new KeyBindingSet();
                KeyBindingData data = Store.Load();
                if (Store.LastError.Length > 0) Debug.LogWarning("Key settings could not be read, using defaults: " + Store.LastError);
                if (!current.Load(data)) Debug.LogWarning("Key settings conflict with each other, using defaults.");
                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            attached.Clear();
            names.Clear();
            current = null;
            store = null;
            Changed = null;
        }

        /// <summary>저장 위치를 바꾸고 다시 읽는다(테스트용). null이면 기본 위치.</summary>
        public static void UseStore(KeyBindingStore value)
        {
            store = value;
            current = null;
            Refresh();
        }

        /// <summary>키를 바꾸고 저장한다. 바꿨으면 true(저장 실패는 <see cref="KeyBindingStore.LastError"/>).</summary>
        public static bool Bind(KeyActionId id, string path, bool allowSwap)
        {
            if (!Current.Bind(id, path, allowSwap)) return false;
            Commit();
            return true;
        }

        public static void ResetAll()
        {
            Current.ResetAll();
            Commit();
        }

        /// <summary>복제한 액션에 지금 키를 입히고, 앞으로 바뀔 때도 따라가게 한다. 받은 액션을 그대로 돌려준다.</summary>
        public static InputAction Attach(InputAction action, KeyActionId id, string part = null)
        {
            if (action == null) return null;
            attached.RemoveAll(entry => !entry.IsAlive);
            var added = new AttachedKeyAction(action, id, part);
            attached.Add(added);
            added.Apply(Current);
            return action;
        }

        /// <summary>기본 키로 새 액션을 만들어 맡긴다.</summary>
        public static InputAction Create(KeyActionId id) =>
            Attach(new InputAction(id.ToString(), InputActionType.Button, KeyActionCatalog.Get(id).DefaultPath), id);

        /// <summary>화면에 적을 지금 키 이름.</summary>
        public static string Text(KeyActionId id) => NameOf(Current.Path(id));

        /// <summary>화면에 적을 키 이름. 바꾸지 않았으면 공유 에셋 액션의 키를 그대로 적는다.</summary>
        public static string Text(KeyActionId id, InputAction source) =>
            !Current.IsCustom(id) && source != null && source.bindings.Count > 0 ? source.GetBindingDisplayString() : Text(id);

        /// <summary>이동 키 묶음. 기본이면 "WASD".</summary>
        public static string MoveText
        {
            get
            {
                string w = Text(KeyActionId.MoveForward), a = Text(KeyActionId.MoveLeft);
                string s = Text(KeyActionId.MoveBack), d = Text(KeyActionId.MoveRight);
                return w.Length == 1 && a.Length == 1 && s.Length == 1 && d.Length == 1 ? w + a + s + d : $"{w}/{a}/{s}/{d}";
            }
        }

        /// <summary>입력 경로의 짧은 이름(F, LMB 등).</summary>
        public static string NameOf(string path)
        {
            if (names.TryGetValue(path, out string name)) return name;
            switch (path)
            {
                case "<Mouse>/leftButton": name = "LMB"; break;
                case "<Mouse>/rightButton": name = "RMB"; break;
                case "<Mouse>/middleButton": name = "MMB"; break;
                default:
                    using (var action = new InputAction("KeyName", InputActionType.Button, path)) name = action.GetBindingDisplayString();
                    break;
            }
            names[path] = name;
            return name;
        }

        static void Commit()
        {
            if (!Store.Save(Current.ToData())) Debug.LogWarning("Key settings could not be saved: " + Store.LastError);
            Refresh();
        }

        static void Refresh()
        {
            names.Clear();
            attached.RemoveAll(entry => !entry.IsAlive);
            foreach (AttachedKeyAction entry in attached) entry.Apply(Current);
            Changed?.Invoke();
        }
    }
}
