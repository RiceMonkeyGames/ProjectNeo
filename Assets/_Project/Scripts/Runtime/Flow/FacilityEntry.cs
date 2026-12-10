using System.Collections.Generic;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.Events;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 시설 팝업 타일 하나와 오른쪽 상세 영역에 표시할 데이터(<see cref="GameFacilities"/>용).
    /// 행동이 없으면 해당 단추를 숨긴다.
    /// </summary>
    internal sealed class FacilityEntry
    {
        public string Name, Sub, Tag, Price, Detail;
        public Sprite Icon;
        /// <summary>썸네일 옆 체력·공격력·방어력 줄에 보일 값(영웅·병사). null이면 줄을 숨긴다.</summary>
        public IReadOnlyList<StatValue> Stats;
        public bool Dim;
        public string Action;
        public UnityAction OnAction;
        public bool CanAct = true;
        public string Second;
        public UnityAction OnSecond;
    }
}
