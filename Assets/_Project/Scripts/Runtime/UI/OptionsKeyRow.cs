using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.UI
{
    /// <summary>옵션 창 키 목록의 한 줄(UI-11).</summary>
    public sealed class OptionsKeyRow
    {
        public GameObject Root { get; }
        public TMP_Text Key { get; }
        public Image Cap { get; }
        /// <summary>이 줄만 기본 키로 되돌리는 단추. 바꾼 줄에만 보인다.</summary>
        public GameObject Reset { get; }

        public OptionsKeyRow(GameObject root, TMP_Text key, Image cap, GameObject reset)
        {
            Root = root; Key = key; Cap = cap; Reset = reset;
        }
    }
}
