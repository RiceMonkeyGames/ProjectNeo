using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 안쪽에서 성벽 통로로 오르는 고정 계단(SIEGE-44, 사용자 결정 2026-11-30)의 자리와 모양 값.
    /// 격자 밖(성 안쪽) 성벽 바로 뒤 한 칸 자리에 계단 방과 같은 꺾인 나무 계단을 세운다. 자리는 성벽 줄의 칸 번호로 정한다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Walls/Wall Access Stairs")]
    public sealed class WallAccessStairSettings : ScriptableObject
    {
        [Tooltip("계단을 붙일 성벽 칸의 x(성벽 줄 위). 약 8칸(40m) 간격.")]
        [SerializeField] int[] columns = new int[0];
        [Tooltip("성벽이 선 줄(z).")]
        [SerializeField, Min(0)] int wallRow;
        [Tooltip("성벽에서 성 안쪽을 향한 면(0 북, 1 동, 2 남, 3 서). 계단은 그쪽 한 칸 자리에 선다.")]
        [SerializeField, Range(0, 3)] int inwardFace = 2;
        [Tooltip("꺾인 계단 한 벌이 오르는 높이 상한(m). 칸에 들어가는 높이(WallAccessStairRules.MaxTurnRise)가 더 작으면 그 값. 더 높으면 같은 짜임을 여러 벌 쌓는다.")]
        [SerializeField, Min(1f)] float maxRisePerTurn = 7.5f;
        [Tooltip("이보다 낮은 단차는 계단을 두지 않는다(m).")]
        [SerializeField, Min(0f)] float minRise = 1f;
        [Tooltip("칸 가장자리에서 계단·층참을 안으로 들이는 거리(m). 벽이 없으므로 얇다.")]
        [SerializeField, Min(0f)] float edgeInset = 0.1f;
        [Tooltip("꺾이는 곳 층참의 깊이(m). 넓을수록 돌아서기 쉽지만 한 벌이 오를 수 있는 높이가 줄어 더 여러 벌을 쌓는다.")]
        [SerializeField, Min(0.5f)] float landingDepth = 1.5f;
        [Tooltip("층참·마루 가장자리 난간 높이(m).")]
        [SerializeField, Min(0.3f)] float railHeight = 1.05f;
        [Tooltip("땅 높이를 찾는 광선을 통로 위 몇 m에서 쏠지.")]
        [SerializeField, Min(1f)] float groundProbeHeight = 20f;
        [Tooltip("땅을 찾는 광선 길이(m).")]
        [SerializeField, Min(1f)] float groundProbeDepth = 60f;

        public int[] Columns => columns;
        public int WallRow => wallRow;
        public int InwardFace => inwardFace;
        public float MaxRisePerTurn => maxRisePerTurn;
        public float MinRise => minRise;
        public float EdgeInset => edgeInset;
        public float LandingDepth => landingDepth;
        public float RailHeight => railHeight;
        public float GroundProbeHeight => groundProbeHeight;
        public float GroundProbeDepth => groundProbeDepth;

        public static WallAccessStairSettings Create(int[] columns, int wallRow = 0, int inwardFace = 2, float maxRisePerTurn = 7.5f,
            float minRise = 1f, float edgeInset = 0.1f)
        {
            var value = CreateInstance<WallAccessStairSettings>();
            value.columns = columns != null ? (int[])columns.Clone() : new int[0];
            value.wallRow = Mathf.Max(0, wallRow);
            value.inwardFace = Mathf.Clamp(inwardFace, 0, 3);
            value.maxRisePerTurn = Mathf.Max(1f, maxRisePerTurn);
            value.minRise = Mathf.Max(0f, minRise);
            value.edgeInset = Mathf.Max(0f, edgeInset);
            return value;
        }
    }
}
