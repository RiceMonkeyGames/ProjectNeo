using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 안쪽에서 성벽 통로로 오르는 고정 계단(SIEGE-44, 사용자 결정 2026-11-30)의 자리와 모양 값.
    /// 격자 밖 성 안쪽에 원본 비율의 넓은 U자 계단을 세운다(SIEGE-41). 자리는 연결할 성벽 줄의 칸 번호다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Walls/Wall Access Stairs")]
    public sealed class WallAccessStairSettings : ScriptableObject
    {
        [Tooltip("계단을 붙일 성벽 칸의 x(성벽 줄 위). 약 8칸(40m) 간격.")]
        [SerializeField] int[] columns = new int[0];
        [Tooltip("성벽이 선 줄(z).")]
        [SerializeField, Min(0)] int wallRow;
        [Tooltip("성벽에서 성 안쪽을 향한 면(0 북, 1 동, 2 남, 3 서). 그쪽 자유 배치 영역에 넓은 계단을 세운다.")]
        [SerializeField, Range(0, 3)] int inwardFace = 2;
        [Tooltip("원본 계단 배율이 이 값보다 작아지면 높이 절반인 원본 계단을 쓴다. 폭만 따로 줄이지 않는다.")]
        [SerializeField, Range(0.5f, 1f)] float minFlightScale = 0.85f;
        [Tooltip("층참 깊이(원본 바닥 모듈 수). U자 양끝의 넓은 마루에 사용한다.")]
        [SerializeField, Min(1)] int landingModules = 1;
        [Tooltip("계단 두 줄을 놓는 전체 깊이(원본 바닥 모듈 수).")]
        [SerializeField, Min(2)] int depthModules = 2;
        [Tooltip("입구에서 비탈 아래까지 잇는 원본 완만 계단 조각 수. 땅 아래 조각은 지형에 묻힌다.")]
        [SerializeField, Min(1)] int approachModules = 2;
        [Tooltip("이보다 낮은 단차는 계단을 두지 않는다(m).")]
        [SerializeField, Min(0f)] float minRise = 1f;
        [Tooltip("층참·마루 가장자리 난간 높이(m).")]
        [SerializeField, Min(0.3f)] float railHeight = 1.05f;
        [SerializeField, Min(0f)] float railPostCap = 0.08f;
        [SerializeField, Min(0.1f)] float railSpan = 2.4f;
        [SerializeField, Min(0.01f)] float railColliderThickness = 0.08f;
        [SerializeField, Range(0.1f, 1f)] float railBarScale = 0.4f;
        [SerializeField, Min(0.01f)] float sharedPostDistance = 0.3f;
        [Tooltip("땅 높이를 찾는 광선을 통로 위 몇 m에서 쏠지.")]
        [SerializeField, Min(1f)] float groundProbeHeight = 20f;
        [Tooltip("땅을 찾는 광선 길이(m).")]
        [SerializeField, Min(1f)] float groundProbeDepth = 60f;

        public int[] Columns => columns;
        public int WallRow => wallRow;
        public int InwardFace => inwardFace;
        public float MinFlightScale => minFlightScale;
        public int LandingModules => Mathf.Max(1, landingModules);
        public int DepthModules => Mathf.Max(2, depthModules);
        public int ApproachModules => Mathf.Max(1, approachModules);
        public float MinRise => minRise;
        public float RailHeight => railHeight;
        public float RailPostCap => railPostCap;
        public float RailSpan => railSpan;
        public float RailColliderThickness => railColliderThickness;
        public float RailBarScale => railBarScale;
        public float SharedPostDistance => sharedPostDistance;
        public float GroundProbeHeight => groundProbeHeight;
        public float GroundProbeDepth => groundProbeDepth;

        public static WallAccessStairSettings Create(int[] columns, int wallRow = 0, int inwardFace = 2, float minRise = 1f,
            float minFlightScale = 0.85f, int landingModules = 1, int depthModules = 2)
        {
            var value = CreateInstance<WallAccessStairSettings>();
            value.columns = columns != null ? (int[])columns.Clone() : new int[0];
            value.wallRow = Mathf.Max(0, wallRow);
            value.inwardFace = Mathf.Clamp(inwardFace, 0, 3);
            value.minRise = Mathf.Max(0f, minRise);
            value.minFlightScale = Mathf.Clamp(minFlightScale, 0.5f, 1f);
            value.landingModules = Mathf.Max(1, landingModules);
            value.depthModules = Mathf.Max(2, depthModules);
            return value;
        }
    }
}
