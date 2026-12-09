using System;
using UnityEngine;

namespace ProjectNeo.Stages
{
    /// <summary>같은 유닛 여러 명. 아군은 한 줄이 부대 하나, 적은 한 줄이 한 무리다.</summary>
    [Serializable]
    public struct SiegeUnitGroup
    {
        public GameObject unitPrefab;
        [Min(0)] public int count;
    }
}
