using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 킷 조각 프리팹(SIEGE-14 시험). 배열 순서는 <see cref="CastleKitPiece"/> 값과 같다.
    /// 프리팹은 PolygonFantasyKingdom 성 조각의 충돌체 없는 복사본이며 모듈 크기(<see cref="ModuleSize"/>, 5m) 기준으로 만들어져 있다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Construction/Castle Kit Settings")]
    public sealed class CastleKitSettings : ScriptableObject
    {
        const int PieceCount = 41;

        [SerializeField] GameObject[] prefabs = new GameObject[PieceCount];
        // 킷 한 칸(벽판 폭·층 높이). 조각 높이·두께와 모듈 기준 m 값은 늘 이 크기 그대로다(층 높이 = 모듈).
        // 칸이 이보다 넓으면 면 방향으로만 늘리거나 반 모듈 조각으로 짠다(SIEGE-35, CastleKitLook).
        [SerializeField, Min(0.1f)] float moduleSize = 5f;
        // 바깥 면에서 장식 벽판(PanelAccent)을 넣는 간격(칸). 격자 번호 기준이라 성벽을 늘려도 무늬가 그대로다.
        [SerializeField, Min(1)] int accentSpacingCells = 2;
        // 성벽 위 계단 폭(모듈 기준 m). 계단 모델(Stairs_Wood_Straight_01)의 폭이다.
        [SerializeField, Min(0.1f)] float stairWidth = 2.16f;
        // 안쪽 면 돋을새김 띠의 기준점이 맨 윗층 꼭대기에서 내려간 거리(모듈 기준 m). 데모 성벽과 같은 값이다.
        [SerializeField, Min(0f)] float innerReliefDrop = 2.75f;

        public float ModuleSize => moduleSize;
        public int AccentSpacingCells => Mathf.Max(1, accentSpacingCells);
        public float StairWidth => stairWidth;
        public float InnerReliefDrop => innerReliefDrop;
        // 꺾임 계단은 원래 아래 칸 약 48.7°, 위 칸 약 45°라 유닛이 오를 수 있는 경사(46°)를 넘는 곳이 있다. 수평(로컬 x·z)만 늘려
        // 약 45.5°·41.8°로 맞춘다. x 0~4.08 × 1.12 = 4.57m는 칸 안에, z 끝(5.13 × 1.12 = 5.75m)은 높은 칸 바닥에 약 0.6m 걸친다.
        public float CornerStairStretch => cornerStairStretch;
        // 무너진 칸 V자 반쪽(부서진 벽판·단면)의 가로 비율. 1이면 반쪽이 칸 절반(2.5m)을 다 채워 바닥 틈이 거의 없다.
        // 0.7이면 반쪽이 1.75m라 가운데에 약 1.5m 바닥 통로가 남아 유닛이 잔해에 파묻혀 보이지 않는다.
        public float BreachHalfWidth => breachHalfWidth;
        [SerializeField, Range(0.3f, 1f)] float breachHalfWidth = 0.7f;
        [SerializeField, Min(1f)] float cornerStairStretch = 1.12f;
        // 망루 지붕(데모 탑과 같은 값, 모듈 기준 m): 받침·흉벽을 면에서 바깥으로 내민 거리, 모서리 흉벽 기둥의 대각 내밈과 배율.
        [SerializeField, Min(0f)] float towerOverhang = 0.5f;
        [SerializeField, Min(0f)] float towerCapOffset = 0.3f;
        [SerializeField, Min(0.1f)] float towerCapScale = 1.2f;
        // Lv1 흉벽 조각(Battlements_01·반쪽·모서리 머리)만 키우는 세로 배율. 벽판과 통로는 그대로다(SIEGE-20).
        [SerializeField, Min(0.1f)] float battlementHeightScale = 1f;
        // Lv1 흉벽(Battlements_01·반쪽)을 성벽 속으로 내리는 깊이(m, 배율 적용 뒤). Game은 1.6배 흉벽을 0.992m 묻어
        // 솟은 돌 꼭대기를 1.216m, 빈틈 받침을 0.224m로 둔다(사용자 결정 2026-11-27). 모서리 머리는 내리지 않는다.
        [SerializeField, Min(0f)] float battlementDrop;
        // Lv2 성가퀴 조각(Battlements_03·반쪽)의 세로 배율. Game은 약 1.4배로 받침 0.87m를 1.216m에 맞춘다(SIEGE-20).
        [SerializeField, Min(0.1f)] float crenellationHeightScale = 1f;
        public float BattlementHeightScale => battlementHeightScale;
        public float BattlementDrop => battlementDrop;
        public float CrenellationHeightScale => crenellationHeightScale;
        public float TowerOverhang => towerOverhang;
        public float TowerCapOffset => towerCapOffset;
        public float TowerCapScale => towerCapScale;
        // 망루 안 계단(SIEGE-29): 통로 쪽 벽에서 계단까지 띄우는 거리와, 그 벽에서 천장·지붕 구멍 안쪽 끝까지의 깊이(= 띄움 + 계단 폭).
        // 구멍이 칸 절반으로 고정이면 7.5m 칸에서 계단 옆에 1.3m 틈이 남아 꼭대기에서 바닥으로 건너갈 수 없다.
        // 0.3m는 안쪽 벽면(약 0.31m)과 같아 계단 옆이 벽에 붙고 화살 구멍과 겹쳤다(사용자 보고 2026-11-30, SIEGE-44). 벽면에서 약 0.35m 띄운다.
        public float TowerStairInset => 0.65f;
        public float TowerOpeningDepth => TowerStairInset + stairWidth;
        // 계단은 바깥벽 쪽 끝에서 문 칸 쪽으로 올라 꼭대기가 계단 칸 끝(문 칸과의 경계)에 닿는다(사용자 검토 2026-11-24: 바깥벽 쪽으로
        // 오르면 올라온 바로 앞이 벽이라 어색하다). 꼭대기 앞은 위층 문 칸 바닥이라 곧장 걸어 나가고, 발치와 바깥벽 사이에는
        // 7.5m 칸에서 약 2.2m가 남아 돌아 들어간다. 이 값은 꼭대기를 칸 끝에서 안쪽으로 띄우는 거리다.
        // 구멍은 계단 발치부터 꼭대기 끝까지만 뚫는다(그 밖은 바닥).
        // 5m 칸에서는 계단 길이(한 모듈)가 칸과 같아 발치가 바깥벽에 붙는다. 음수면 꼭대기를 문 칸 쪽으로 넘긴다: 1.4m 넘기면 꼭대기 기둥이
        // 문 칸 가운데 문틀 바로 앞에 서고 발치 앞에 약 1.1m가 남는다(사용자 결정 2026-11-30, SIEGE-44). 넘긴 만큼 문 칸 위층 바닥도 뚫는다.
        public float TowerStairBack => -1.4f;
        public float TowerHoleMargin => 0f;
        // 계단 칸 가운데에서 오르는 쪽으로 잰 거리: 계단 꼭대기 끝, 발치(모듈 길이만큼 아래), 구멍 끝.
        public float TowerStairTop(float cell) => cell * 0.5f - TowerStairBack;
        public float TowerHoleStart(float cell) => TowerStairTop(cell) - moduleSize;
        // 계단 칸 끝을 넘을 수 있다(넘긴 꼭대기 위 문 칸 바닥도 뚫는다).
        public float TowerHoleEnd(float cell) => TowerStairTop(cell) + TowerHoleMargin;

        // 3층 성벽 계단 방(SIEGE-27, 모듈 기준 m): 면에서 안쪽 벽면까지(Wall_01 두께 절반), 층참 깊이, 바닥·층참 판 두께, 경사 판 두께.
        // 층참 밑으로 걸어 들어오므로(맨 아래 방 층의 맞은편 문) 층참 아래 높이 = 반 층 − 판 두께가 유닛 키(2m)보다 커야 한다.
        [SerializeField, Min(0f)] float roomWallInset = 0.31f;
        [SerializeField, Min(0.5f)] float roomLandingDepth = 1f;
        [SerializeField, Min(0.02f)] float roomSlabThickness = 0.2f;
        [SerializeField, Min(0.02f)] float roomRampThickness = 0.15f;
        // 천장 구멍을 둘째 계단 발치에서 층참 쪽으로 더 넓히는 거리. 층참에서 둘째 계단을 오를 때 플레이어 머리(반경 0.4m 몸통)가
        // 천장 끝에 걸리지 않게 한다(0이면 반 층 오른 곳에서 걸린다).
        [SerializeField, Min(0f)] float roomHoleOverhang = 0.6f;
        public float RoomHoleOverhang => roomHoleOverhang;
        // 계단 한 줄의 폭(사용자 요청 2026-11-23: 맞붙던 2.19m의 약 2/3). 두 줄 사이가 발치에서 층참 밑까지 바닥 통로로 남는다.
        [SerializeField, Min(0.8f)] float roomFlightWidth = 1.46f;
        public float RoomFlightWidth => roomFlightWidth;
        // 계단 모델(Stairs_Wood_Straight_01) 기둥 두 개의 자리(모델 로컬 x, z). 둘째 계단 아래 나무 기둥을 여기에 맞춘다.
        [SerializeField] Vector2 stairPostNear = new Vector2(0.05f, 0.06f);
        [SerializeField] Vector2 stairPostFar = new Vector2(0.07f, -1.97f);
        [SerializeField] Vector2 wideStairPostFar = new Vector2(0.07f, -4.97f);
        public Vector2 WideStairPostFar => wideStairPostFar;
        // Straight_02/Wide_02는 완만한 경사가 아니다. 원본 x 0~2.5m는 위층 마루, x 2.5~5m만 2.5m 내려오는 계단이다.
        [SerializeField, Range(0.1f, 1f)] float shortStairSlopeFraction = 0.5f;
        public float ShortStairSlopeFraction => shortStairSlopeFraction;
        // 나무 기둥 모델(SM_Bld_House_WoodBeam_01) 높이(모듈 기준 m).
        [SerializeField, Min(0.1f)] float roomPostHeight = 2.5f;
        public Vector2 StairPostNear => stairPostNear;
        public Vector2 StairPostFar => stairPostFar;
        public float RoomPostHeight => roomPostHeight;
        // 나무 기둥 굵기 ÷ 계단 모델 기둥 굵기(0.32m ÷ 약 0.3m). 계단 배율을 곱해 두 기둥이 같은 굵기로 이어진다.
        [SerializeField, Min(0.1f)] float roomPostThickness = 0.95f;
        public float RoomPostThickness => roomPostThickness;

        // 일반 나무 계단의 디딤판은 기준 경사선보다 한 단(원본 0.25m) 위까지 솟는다.
        // 계단 방의 연속 경사 충돌이 디딤판 아래로 들어가지 않게 시각 배율만큼 보정한다(SIEGE-46).
        [SerializeField, Min(0f)] float roomStairTreadRise = 0.25f;
        public float RoomStairTreadRise => roomStairTreadRise;
        public float RoomWallInset => roomWallInset;
        public float RoomLandingDepth => roomLandingDepth;
        public float RoomSlabThickness => roomSlabThickness;
        public float RoomRampThickness => roomRampThickness;

        // 무너진 보루·망루 자리(SIEGE-30, 모듈 기준 m): 밑동 부서진 벽판의 기준 높이(면 끝마다 들쭉날쭉하게 0.6~1.3배)와
        // 밑동 충돌 상자 높이. 맞붙은 성벽 쪽 잔해는 무너진 성벽 V자 반쪽과 같은 모양이다(BreachHalfWidth).
        [SerializeField, Min(0.2f)] float stumpHeight = 1.6f;
        [SerializeField, Min(0.1f)] float stumpColliderHeight = 1f;
        public float StumpHeight => stumpHeight;
        public float StumpColliderHeight => stumpColliderHeight;

        // 바깥 깃발(ART-08, 사용자 결정 2026-11-30). 깃발 모델 기준점은 걸이 막대 가운데이고 두께는 ±0.17m다(모듈 기준 m).
        // 성벽: 맨 윗층 층 번호(0부터)가 이 값 이상인 칸(3층 성벽)의 바깥 장식 벽판 가운데에 단다.
        [SerializeField, Min(0)] int wallBannerMinLevel = 2;
        // 성벽 꼭대기에서 걸이 막대까지 내린 거리. 성가퀴(Battlements_03) 받침돌 아래(꼭대기 −0.57m)다.
        [SerializeField, Min(0f)] float wallBannerDrop = 0.8f;
        // 장식 벽판(Wall_04)은 양옆 버팀벽(위 0.53m, 아래 0.87m 돌출) 사이에 폭 약 2m의 홈(면 0.25m)이 있다. 깃발(폭 2.65m)을 고르게
        // 줄여(약 2.0m × 4.2m) 그 홈 안 벽면에 붙여 건다(사용자 결정 2026-11-30: 떨어져 떠 보이지 않게).
        [SerializeField, Range(0.3f, 1f)] float wallBannerScale = 0.75f;
        // 면에서 깃발 기준점까지 바깥으로 띄운 거리: 홈 벽면(0.25m) + 줄인 깃발 두께 절반(0.17 × 0.75) + 0.01m.
        [SerializeField, Min(0f)] float wallBannerOutset = 0.39f;
        // 망루: 지붕 꼭대기에서 걸이 막대까지 내린 거리. 지붕 둘레 받침(Wall_Corbels_01)이 1.97m 아래로 내려온다.
        [SerializeField, Min(0f)] float towerBannerDrop = 2.1f;
        // 망루 면(벽판 바깥 면 0.25m)에서 깃발 기준점까지 띄운 거리.
        [SerializeField, Min(0f)] float towerBannerOutset = 0.45f;
        // 망루 깃발(SM_Prop_Flag_08)이 기준점 아래로 늘어지는 길이. 이웃이 이보다 높으면 그 면에는 걸지 않는다.
        [SerializeField, Min(0.1f)] float towerBannerLength = 6.9f;
        public int WallBannerMinLevel => wallBannerMinLevel;
        public float WallBannerDrop => wallBannerDrop;
        public float WallBannerOutset => wallBannerOutset;
        public float WallBannerScale => wallBannerScale;
        public float TowerBannerDrop => towerBannerDrop;
        public float TowerBannerOutset => towerBannerOutset;
        public float TowerBannerLength => towerBannerLength;

        public GameObject Prefab(CastleKitPiece piece)
        {
            int index = (int)piece;
            return prefabs != null && index >= 0 && index < prefabs.Length ? prefabs[index] : null;
        }

        public static CastleKitSettings Create(float moduleSize = 5f, int accentSpacingCells = 2, float battlementHeightScale = 1f,
            float roomStairTreadRise = 0.25f)
        {
            var value = CreateInstance<CastleKitSettings>();
            value.moduleSize = Mathf.Max(0.1f, moduleSize);
            value.accentSpacingCells = Mathf.Max(1, accentSpacingCells);
            value.battlementHeightScale = Mathf.Max(0.1f, battlementHeightScale);
            value.roomStairTreadRise = Mathf.Max(0f, roomStairTreadRise);
            return value;
        }

        /// <summary>흉벽 세로 배율을 바꾼다(에디터 설정 메뉴, SIEGE-20).</summary>
        public void SetBattlementHeightScale(float value) => battlementHeightScale = Mathf.Max(0.1f, value);

        /// <summary>Lv1 흉벽 묻는 깊이와 Lv2 성가퀴 세로 배율을 바꾼다(에디터 설정 메뉴, SIEGE-20).</summary>
        public void SetBattlementLevels(float drop, float crenellationScale)
        {
            battlementDrop = Mathf.Max(0f, drop);
            crenellationHeightScale = Mathf.Max(0.1f, crenellationScale);
        }

        /// <summary>에디터 설정 메뉴가 조각 프리팹을 채운다.</summary>
        public void SetPrefab(CastleKitPiece piece, GameObject prefab)
        {
            if (prefabs == null || prefabs.Length < PieceCount) System.Array.Resize(ref prefabs, PieceCount);
            prefabs[(int)piece] = prefab;
        }
    }
}
