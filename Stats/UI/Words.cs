using System.Collections.Generic;
using Localization = SA.GoogleDoc.Localization;
using Stats.Core;
using UnityEngine;

namespace Stats.UI
{
    /// <summary>English is the key; Korean when the game is in Korean, or it was chosen.</summary>
    internal static class Words
    {
#if DEBUG
        internal static readonly HashSet<string> Missing = new HashSet<string>();
#endif
        internal static bool Korean => Settings.Now.Korean(RDString.language == SystemLanguage.Korean);

        internal static string T(string english)
        {
            if (!Korean) return english;
            if (Table.TryGetValue(english, out string korean)) return korean;
#if DEBUG
            Missing.Add(english);
#endif
            return english;
        }

        internal static string F(string english, params object[] values) => string.Format(T(english), values);

        /// <summary>The game's own word in the language of the window; null when it has none.</summary>
        internal static string OfGame(string key)
        {
            foreach (SystemLanguage language in new[] { Korean ? SystemLanguage.Korean : SystemLanguage.English, SystemLanguage.English })
            {
                string text = Localization.ExistsLocalizedString(key, language) ? Localization.GetLocalizedString(key, language) : null;
                if (!string.IsNullOrEmpty(text) && text != Localization.EmptyCell) return Chart.Plain(text);
            }
            return null;
        }

        internal static string Deaths(long n) => F(n == 1 ? "{0} death" : "{0} deaths", Core.Format.Count(n));
        internal static string Attempts(long n) => F(n == 1 ? "{0} attempt" : "{0} attempts", Core.Format.Count(n));
        internal static string Clears(long n) => F(n == 1 ? "{0} clear" : "{0} clears", Core.Format.Count(n));

        private static readonly Dictionary<string, string> Table = new Dictionary<string, string>
        {
            { "STATS", "통계" },
            { "Open Stats ({0})", "통계 열기 ({0})" },
            { "played in levels", "레벨을 플레이한 시간" },
            { "Nothing here yet. Play a level, then open this again.", "아직 기록이 없습니다. 레벨을 플레이한 뒤 다시 열어 보세요." },
            { "Keypresses", "키 입력" },
            { "Favorite key", "가장 많이 누른 키" },
            { "Average KPS", "평균 KPS" },
            { "Keys used", "사용한 키" },
            { "Judgements", "판정" },
            { "Real attempts", "실전 전체" },
            { "Clears only", "클리어만" },
            { "No clears yet.", "아직 클리어 기록이 없습니다." },
            { "Deaths", "데스" },
            { "Deaths in real attempts", "실전 중 데스" },
            { "Closest call", "가장 아까운 데스" },
            { "Deadliest level", "가장 많이 죽은 레벨" },
            { "{0} deaths", "데스 {0}회" },
            { "{0} death", "데스 {0}회" },
            { "Not a single one", "한 번도 죽지 않았습니다" },
            { "Favorite level", "가장 많이 플레이한 레벨" },
            { "Time", "플레이 시간" },
            { "Runs", "플레이 횟수" },
            { "Practice runs", "연습 횟수" },
            { "Real attempt count", "실전 횟수" },
            { "Levels attempted", "도전한 레벨" },
            { "{0} attempts", "도전 {0}회" },
            { "{0} attempt", "도전 {0}회" },
            { "Best run", "최고 기록" },
            { "Clears", "클리어" },
            { "Pure perfects", "완벽한 플레이" },
            { "No-miss sections", "구간 노미스" },
            { "No-miss clears", "노미스 클리어" },
            { "Pure perfect sections", "구간 완벽한 플레이" },
            { "Level clear rate", "클리어 비율" },
            { "Most cleared level", "가장 많이 클리어한 레벨" },
            { "{0} clears", "클리어 {0}회" },
            { "{0} clear", "클리어 {0}회" },
            { "Average XAcc", "평균 X-정확도" },
            { "Tracking since {0}", "{0}부터 기록 중" },
            { "Level editor", "레벨 에디터" },
            { "Nothing made in the level editor yet.", "아직 레벨 에디터에서 만든 것이 없습니다." },
            { "Time editing", "편집 시간" },
            { "Levels edited", "편집한 레벨" },
            { "Tiles placed", "놓은 타일" },
            { "Tiles deleted", "지운 타일" },
            { "Events placed", "놓은 이벤트" },
            { "Events deleted", "지운 이벤트" },
            { "Decorations placed", "놓은 장식" },
            { "Favorite event", "가장 많이 쓴 이벤트" },
            { "Levels played", "플레이한 레벨" },
            { "Levels practiced", "연습한 레벨" },
            { "Untitled level", "제목 없는 레벨" },
            { "Extras", "그 밖의 기록" },
            { "Longest perfect combo", "최대 퍼펙트 콤보" },
            { "Longest session", "가장 길게 플레이한 시간" },
            { "Most days in a row", "최대 연속 플레이 일수" },
            { "Favorite hour", "가장 많이 플레이한 시간대" },
            { "Practice", "연습" },
            { "Speed trials", "배속" },
            { "No runs below 100% pitch or from partway yet.", "아직 피치 100% 미만이거나 중간부터 시작한 기록이 없습니다." },
            { "Nothing played above 100% pitch yet.", "아직 피치 100% 초과로 플레이한 기록이 없습니다." },
            { "Fastest clear", "가장 빠른 클리어" },
            { "Most played level", "가장 많이 플레이한 레벨" },
            { "None yet", "아직 없음" },
            { "Strict", "엄격" },
            { "Normal", "보통" },
            { "Lenient", "느슨" },
            { "Demo", "데모" },
            { "No clears yet", "아직 클리어 없음" },
            { "All time", "전체" },
            { "Pitch", "피치" },
            { "100 pitch, Strict", "100 피치 엄격" },
            { "Year", "연간" },
            { "Month", "월간" },
            { "Week", "주간" },
            { "Share", "공유" },
            { "This page", "이 페이지" },
            { "All pages", "모든 페이지" },
            { "Saved in the game's PrismStats/pictures folder", "게임 폴더의 PrismStats/pictures 폴더에 저장했습니다" },
            { "Could not save the pictures. Try again.", "사진을 저장하지 못했습니다. 다시 시도해 주세요." },
            { "Reset stats", "기록 초기화" },
            { "Click again to reset", "리셋하려면 한 번 더 클릭" },
            { "Your old stats are kept in the game's PrismStats folder", "이전 기록은 게임 폴더의 PrismStats 폴더에 남아 있습니다" },
            { "Could not reset the stats. Try again.", "기록을 초기화하지 못했습니다. 다시 시도해 주세요." },
            { "Could not save to PrismStats: new stats will be lost", "PrismStats 폴더에 저장하지 못해 새 기록이 사라집니다" },
            { "Nothing in this period.", "이 기간에는 기록이 없습니다." },
            { "Over time", "기간별 추이" },
            { "Time played", "플레이 시간" },
            { "When you play", "플레이 패턴" },
            { "Played on {0} days", "{0}일 플레이" },
            { "Played on {0} day", "{0}일 플레이" },
            { "in {0}", "{0}년에" },
            { "in 12 months", "12개월 동안" },
            { "not played", "플레이 안 함" },
            { "Less", "적음" },
            { "More", "많음" },
            { "Time played by hour of the day", "시간대별 플레이 시간" },
            { "By level", "레벨별" },
            { "Clear log", "클리어 기록" },
            { "Reload Stats", "Stats 다시 불러오기" },
            { "Reload", "다시 불러오기" },
            { "By key", "키별" },
            { "By kind", "종류별" },
            { "By pitch", "피치별" },
            { "By difficulty", "난이도별" },
            { "By judgement", "판정별" },
            { "By event", "이벤트별" },
            { "By weekday", "요일별" },
            { "100% pitch", "100 피치" },
            { "Best run on levels not cleared", "클리어하지 못한 레벨의 최고 기록" },
            { "Days played", "플레이한 날" },
            { "Longest streaks", "연속 플레이 기록" },
            { "{0} days", "{0}일" },
            { "{0} day", "{0}일" },
            { "Playtime by instance", "인스턴스별 플레이 시간" },
            { "{0} more", "그 외 {0}개" },
            { "Settings", "설정" },
            { "Counted run: progress", "기록 기준: 진행도" },
            { "Real attempt: X-Accuracy", "실전 기준: X-정확도" },
            { "over {0}%", "{0}% 초과" },
            { "For new runs", "새 플레이부터 적용" },
            { "Language", "언어" },
            { "Shortcut", "단축키" },
            { "Press a key with Ctrl, Alt or Cmd", "Ctrl, Alt, Cmd와 다른 키를 함께 누르십시오" },
            { "Same as the game", "게임과 같게" },
            { "Credits", "크레딧" },
            { "Stats {0}, made by PrismMods with PrismLib and Harmony. GPL-3.0.", "Stats {0} · 제작 PrismMods · PrismLib, Harmony 사용 · GPL-3.0" },
            { "A Dance of Fire and Ice is a game by 7th Beat Games.", "A Dance of Fire and Ice는 7th Beat Games의 게임입니다." },
            { "Notes", "참고 사항" },
            { "This mod is unofficial. It is not made by or affiliated with 7th Beat Games.", "비공식 모드입니다. 7th Beat Games가 만들지 않았으며, 제휴 관계도 없습니다." },
            { "Mods and mod loaders can crash the game or make it unstable.", "모드와 모드 로더는 게임을 튕기게 하거나 불안정하게 만들 수 있습니다." },
            { "After the game updates, delete your mod loader. Install it again once your mods support the new version.", "게임이 업데이트되면 모드 로더를 삭제하고, 사용하는 모드가 새 버전을 지원할 때 다시 설치하세요." },
        };
    }
}
