using System;
using System.Collections.Generic;

namespace ProjectNeo.Controls
{
    /// <summary>
    /// 지금 쓰는 키 묶음과 바꾸기 규칙(UI-11). 같은 상황에서 겹치면 서로 바꾸고, 바꾼 뒤에 또 겹치면 거절한다.
    /// 다른 동작의 보조 기본 키(오른쪽 Shift 등)만 겹치면 그 동작은 대표 키만 남긴다.
    /// </summary>
    public sealed class KeyBindingSet
    {
        public const string ReservedPath = "<Keyboard>/escape";
        // 나중에 생긴 동작의 기본 키를 예전 저장이 이미 쓰고 있을 때 대신 주는 키(COMBAT-26).
        static readonly string[] SpareKeys = { "<Keyboard>/u", "<Keyboard>/j", "<Keyboard>/n", "<Keyboard>/m", "<Keyboard>/l", "<Keyboard>/r", "<Keyboard>/e" };
        static readonly string[] SidedKeys = { "alt", "ctrl", "shift" };
        readonly Dictionary<KeyActionId, string> custom = new Dictionary<KeyActionId, string>();

        public bool HasCustom => custom.Count > 0;
        public bool IsCustom(KeyActionId id) => custom.ContainsKey(id);

        /// <summary>이 동작의 대표 키.</summary>
        public string Path(KeyActionId id) =>
            custom.TryGetValue(id, out string path) ? path : KeyActionCatalog.Get(id).DefaultPath;

        /// <summary>이 동작이 지금 쓰는 키 전부. 바꿨으면 그 키 하나, 아니면 기본 키 전부.</summary>
        public IReadOnlyList<string> Paths(KeyActionId id) =>
            custom.TryGetValue(id, out string path) ? new[] { path } : KeyActionCatalog.Get(id).Defaults;

        /// <summary>같은 상황에서 이 키를 쓰는 다른 동작.</summary>
        public List<KeyActionDefinition> Conflicts(KeyActionId id, string path) => ConflictsOf(id, new[] { path });

        public KeyBindCheck Check(KeyActionId id, string path)
        {
            if (!IsValidPath(path)) return KeyBindCheck.Reserved;
            if (IsMouse(path) && !KeyActionCatalog.Get(id).AllowsMouse) return KeyBindCheck.MouseNotAllowed;
            if (Conflicts(id, path).Count == 0) return KeyBindCheck.Ok;
            return Swapped(id, path) != null ? KeyBindCheck.NeedsSwap : KeyBindCheck.SwapBlocked;
        }

        /// <summary>키를 바꾼다. 겹치면 allowSwap일 때만 서로 바꾼다. 바꿨으면 true.</summary>
        public bool Bind(KeyActionId id, string path, bool allowSwap)
        {
            KeyBindCheck check = Check(id, path);
            if (check == KeyBindCheck.Ok)
            {
                custom[id] = path;
                Tidy();
                return true;
            }
            if (check != KeyBindCheck.NeedsSwap || !allowSwap) return false;
            KeyBindingSet result = Swapped(id, path);
            custom.Clear();
            foreach (KeyValuePair<KeyActionId, string> pair in result.custom) custom.Add(pair.Key, pair.Value);
            Tidy();
            return true;
        }

        public void ResetAll() => custom.Clear();

        public KeyBindingData ToData()
        {
            var data = new KeyBindingData();
            foreach (KeyActionDefinition definition in KeyActionCatalog.All)
                if (custom.TryGetValue(definition.Id, out string path))
                    data.entries.Add(new KeyBindingEntry { action = (int)definition.Id, path = path });
            return data;
        }

        /// <summary>저장한 키를 읽는다. 모르는 동작과 쓸 수 없는 키는 버린다. 결과에 겹침이 있으면 모두 기본값으로 두고 false.</summary>
        public bool Load(KeyBindingData data)
        {
            custom.Clear();
            if (data == null || data.entries == null) return true;
            foreach (KeyBindingEntry entry in data.entries)
            {
                if (entry == null) continue;
                var id = (KeyActionId)entry.action;
                if (!KeyActionCatalog.Contains(id) || !IsValidPath(entry.path)) continue;
                if (IsMouse(entry.path) && !KeyActionCatalog.Get(id).AllowsMouse) continue;
                custom[id] = entry.path;
            }
            AvoidOldCustomKeys(KeyActionId.ToggleView);
            AvoidOldCustomKeys(KeyActionId.SwapWeapon);
            if (IsConsistent()) return true;
            custom.Clear();
            return false;
        }

        // 예전 저장에서 바꿔 둔 키가 새 동작의 기본 키와 겹치면 바꿔 둔 키를 모두 잃지 않도록 새 동작이 빈 키로 비켜 간다.
        void AvoidOldCustomKeys(KeyActionId id)
        {
            if (custom.ContainsKey(id) || ConflictsOf(id, Paths(id)).Count == 0) return;
            foreach (string spare in SpareKeys)
                if (Conflicts(id, spare).Count == 0) { custom[id] = spare; return; }
        }

        /// <summary>모든 동작이 같은 상황에서 서로 다른 키를 쓰는가.</summary>
        public bool IsConsistent()
        {
            foreach (KeyActionDefinition definition in KeyActionCatalog.All)
                if (ConflictsOf(definition.Id, Paths(definition.Id)).Count > 0) return false;
            return true;
        }

        public static bool IsMouse(string path) => path != null && path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase);

        static bool IsValidPath(string path) => !string.IsNullOrEmpty(path) && !Same(path, ReservedPath)
            && (IsMouse(path) || path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase));

        // 기본 대표 키로 돌아온 동작은 바꾼 목록에서 빼 보조 키를 되살린다. 그 보조 키를 다른 동작이 쓰고 있으면 대표 키만 둔다.
        void Tidy()
        {
            foreach (KeyActionDefinition definition in KeyActionCatalog.All)
                if (custom.TryGetValue(definition.Id, out string path) && Same(path, definition.DefaultPath)
                    && ConflictsOf(definition.Id, definition.Defaults).Count == 0) custom.Remove(definition.Id);
        }

        KeyBindingSet Swapped(KeyActionId id, string path)
        {
            string old = Path(id);
            var result = new KeyBindingSet();
            foreach (KeyValuePair<KeyActionId, string> pair in custom) result.custom.Add(pair.Key, pair.Value);
            result.custom[id] = path;
            foreach (KeyActionDefinition other in Conflicts(id, path))
            {
                // 보조 키만 겹치면 대표 키는 그대로 두고 보조 키만 뺀다.
                bool primary = Same(Path(other.Id), path);
                if (primary && IsMouse(old) && !other.AllowsMouse) return null;
                result.custom[other.Id] = primary ? old : Path(other.Id);
            }
            return result.IsConsistent() ? result : null;
        }

        List<KeyActionDefinition> ConflictsOf(KeyActionId id, IReadOnlyList<string> paths)
        {
            KeyActionDefinition self = KeyActionCatalog.Get(id);
            var found = new List<KeyActionDefinition>();
            foreach (KeyActionDefinition other in KeyActionCatalog.All)
                if (other.Id != id && (other.Context & self.Context) != 0 && Overlaps(paths, Paths(other.Id))) found.Add(other);
            return found;
        }

        static bool Overlaps(IReadOnlyList<string> left, IReadOnlyList<string> right)
        {
            for (int i = 0; i < left.Count; i++)
                for (int j = 0; j < right.Count; j++)
                    if (Same(left[i], right[j])) return true;
            return false;
        }

        // "alt"는 왼쪽과 오른쪽 Alt를 모두 뜻한다(Shift, Ctrl도 같다).
        static bool Same(string a, string b) =>
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase) || Covers(a, b) || Covers(b, a);

        static bool Covers(string general, string side)
        {
            foreach (string name in SidedKeys)
                if (string.Equals(general, "<Keyboard>/" + name, StringComparison.OrdinalIgnoreCase))
                    return string.Equals(side, "<Keyboard>/left" + name, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(side, "<Keyboard>/right" + name, StringComparison.OrdinalIgnoreCase);
            return false;
        }
    }
}
