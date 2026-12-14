// 분기 (옛 가제 '초월'). 6층을 깨면 시간선이 갈라져 다음 분기가 열림. 슬더스 승천 같은 난이도 단계
// 사용자 결정 12-08: 단계는 누적 (분기 N = 1~N 제약 전부). 직업마다 따로 해금, 방장이 주점에서 고름
// 사용자 결정 12-09: 몬스터 제약은 대상(모든 몬스터 / 일반 / 가디언·보스)별로 묶음
//  1 모든 몬스터 체력 +20%      2 모든 몬스터 공격 +1     3 던전 재화 -20%      4 층 돌파 회복 80%
//  5 휴식 회복 15%              6 일반 방 최소 2마리 + 상점 구매가 +20%
//  7 가디언·보스 광폭화 (5사이클부터 2사이클마다 공격 +1) + 체력 +5% (+15% 는 -32% 라 12-09 완화)
//  8 모든 몬스터 공격 +1 (2 에 더함)      9·10 미정 (정해지면 MaxLevel 올리고 여기에 추가)
// 사용자 결정 12-11: 4·5 맞바꿈 (층 돌파 회복이 먼저 줄어야 휴식 회복 제약이 체감됨, 휴식 기본 30%)
// 보상: 정산 판매가 분기마다 +10% (설정: 던전의 힘이 진한 유물을 종교·마탑이 비싸게 삼. 수치는 임시)
using System;

namespace Terminus.Run
{
    public static class BranchRules
    {
        public const int MaxLevel = 8;

        public static int Clamp(int branch) => branch < 0 ? 0 : (branch > MaxLevel ? MaxLevel : branch);

        // 몬스터 체력 배율에 더할 값. 가디언·보스는 7부터 +5% 더
        public static float MonsterHealthBonus(int branch, bool bGuardianOrBoss) => (branch >= 1 ? 0.2f : 0f) + (branch >= 7 && bGuardianOrBoss ? 0.05f : 0f);

        // 몬스터 공격 (보스 포함)
        public static int MonsterAttackBonus(int branch) => (branch >= 2 ? 1 : 0) + (branch >= 8 ? 1 : 0);

        // 휴식터 회복 비율 (기본은 DungeonAreaSettings.RestHealRatio)
        public static float RestHealRatio(int branch, float baseRatio) => branch >= 5 ? Math.Min(baseRatio, 0.15f) : baseRatio;

        // 층을 넘어갈 때 최대 체력의 이 비율까지 채움 (더 많으면 그대로)
        public static float FloorClearHealRatio(int branch) => branch >= 4 ? 0.8f : 1f;

        // 얻는 던전 재화 (상점 판매 제외)
        public static int ScaleCurrencyIncome(int branch, int amount)
        {
            if (branch < 3 || amount <= 0) return amount;
            return Math.Max(1, (int)Math.Round(amount * 0.8, MidpointRounding.AwayFromZero));
        }

        // 일반 방 몬스터 최소 수 (0 = 제한 없음)
        public static int MinNormalMonsters(int branch) => branch >= 6 ? 2 : 0;

        // 상점 구매가 (유물·스킬·스킬 강화). 6부터 +20%
        public static int ShopPrice(int branch, int price) => branch >= 6 && price > 0 ? (int)Math.Round(price * 1.2, MidpointRounding.AwayFromZero) : price;

        // 가디언·보스 광폭화: 이 사이클 시작에 공격을 1 올리는지 (5, 7, 9, ...)
        public static bool EnrageThisCycle(int branch, int cycle) => branch >= 7 && cycle >= 5 && (cycle - 5) % 2 == 0;

        // 정산 판매가 배율
        public static float SellPriceScale(int branch) => 1f + 0.1f * Clamp(branch);

        // 고를 수 있는 가장 높은 분기 (깬 기록 기준). 파티면 가장 낮은 사람 기준
        public static int NextUnlock(int clearedBranch) => Clamp(clearedBranch + 1);
    }
}
