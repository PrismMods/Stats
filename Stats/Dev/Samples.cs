// For the self test, the bench, and a build with a demo button: Demo=true CONFIG=Release ./deploy.sh. No release has it.
#if DEBUG || DEMO || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Stats.Core;

namespace Stats.Dev
{
    /// <summary>A record made up of some years of a lot of play. Its clears are the public ones of a very strong player; everything else is made up.</summary>
    internal static class Samples
    {
        internal const string Player = "Jipper";
        private const int Trials = 300;
        private static int Maps => Levels.Length;
        // How much less often than below it is played; the least of an hour that went into its level; one in so many hours was no practice.
        private const double Often = 0.262, Filled = 0.7;
        private const int Tried = 7;
        // How many maps are tried in one of those hours.
        private const int Visits = 3;
        // Hours in runs to clear the most played map, and the part of the practice that was in it.
        private const double Hall = 18, Hard = 0.016;
        // Nothing shorter than this is played over and over.
        private const double Short = 100;
        // The most perfects in a row in the longest clear, and in practice.
        private const int Streak = 12408, Drilled = 9871;
        private static readonly DateTime First = new DateTime(2024, 1, 1);
        // How likely an hour is played, from eleven in the morning until after one at night.
        private const int Morning = 11;
        private static readonly double[] School = { 0, 0, 0, 0, 0, 0, 0.36, 0.52, 0.70, 0.84, 0.94, 0.98, 0.90, 0.48, 0.10 },
            Free = { 0.16, 0.46, 0.68, 0.76, 0.82, 0.86, 0.86, 0.80, 0.88, 0.93, 0.96, 0.98, 0.94, 0.74, 0.38 };
        private static readonly string[] Holidays = { "0301", "0505", "0606", "1003", "1009", "1225" };
        private static bool Off(DateTime day) => day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday || day.Month < 3 ||
            Array.IndexOf(Holidays, day.ToString("MMdd")) >= 0 || day.Month == 12 && day.Day > 27 || day.Month == 7 && day.Day > 19 || day.Month == 8 && day.Day < 17;
        private static double _open;
        /// <summary>How long the game was open, by instance.</summary>
        internal static List<(string Name, double Seconds)> Instances(bool korean) => new List<(string, double)>
        {
            (korean ? "연습" : "Practice", _open * 0.76), (korean ? "실전" : "Attempts", _open * 0.15), (korean ? "베타" : "Beta", _open * 0.06), (korean ? "대회" : "Tournament", _open * 0.03),
        };
        // The keys, and how often each was used on a counter of about a million.
        private static readonly (string Name, int Count)[] Keys =
        {
            ("E", 181853), ("P", 161943), ("2", 151043), ("=", 125216), ("1", 110296), ("Backspace", 83541), ("Tab", 67819), ("\\", 47385),
            ("Space", 41212), ("RAlt", 32343), (".", 11322), ("C", 9958), ("Caps", 3340), ("LShift", 3284), ("Enter", 3216), ("RShift", 2983),
        };
        /// <summary>The judgements of the clears together, which any other run is shared out by.</summary>
        internal static readonly (string Margin, long Count)[] Judged =
        {
            ("TooEarly", 1149), ("VeryEarly", 2817), ("EarlyPerfect", 5421), ("PerfectMinus", 14210), ("XPerfect", 1406930), ("PerfectPlus", 21246), ("LatePerfect", 3715), ("VeryLate", 1166),
        };
        /* What was cleared, as https://tuforums.com/profile/25 has it: the most played first, then the hardest, last the one most played sped up and the longest;
           with what there is to hit in each, how long it is, and its clears: the hour (of Korea) each was put up in, the speed in percent and the judgements, from
           too early to very late, for a few those just before and after the perfect ones too. */
        internal static readonly (string Title, string Artist, int Tiles, double Seconds, string Clears)[] Levels =
        {
            ("HALL", "Frums", 7951, 369.2, "25062819 100 7 0 7 7923 13 1"),
            ("QuomodocunquizE 『CROWN』", "Camellia (かめりあ)", 6450, 205.1, "26050518 100 9 36 40 6275 50 40"),
            ("Hello (BPM) 2025", "Camellia (かめりあ)", 8603, 222.1, "26073123 100 0 6 49 8532 14 2"),
            ("Mare Tranquillitatis (\"Tenebras Lunae\" Long Ver.)", "Cinamoro", 6393, 200.9, "26051623 100 2 10 17 6347 12 5"),
            ("Atohs", "Ice", 4216, 170.2, "25121122 100 1 5 17 4146 12 1"),
            ("Once Forgotten, Nothing Remains ~Chronos~", "Raphiiel", 13337, 590.6, "26031600 100 12 15 60 13226 15 9"),
            ("Lost Requiem", "Ludicin", 14164, 542.3, "26010722 100 4 46 85 13806 68 16"),
            ("Hello (BPM) 2024", "Camellia (かめりあ)", 5730, 166.9, "24080812 100 8 60 71 5538 41 12"),
            ("Jipper EX", "zsry", 8392, 265.4, "26121417 100 1 3 31 7707 19 3 277 351"),
            ("Singularity Breaker -Moment of Finality-", "trung-nova", 10155, 457.1, "24122918 100 2 8 30 10061 44 10"),
            ("Hello (BPM) 2025", "Camellia (かめりあ)", 10782, 219.4, "25021217 100 27 72 133 10421 107 22"),
            ("The Yandere's Puppet Show (renewal & not normal hold)", "acid-Notation", 5464, 319, "25081117 100 0 13 22 5411 13 5"),
            ("777 (Camellia's \"7,777cc\" Remix) (Nerfed | Judgement Limit)", "RoughSketch & Camellia (かめりあ)", 6554, 244.8, "25121301 100 1 14 18 5545 15 1"),
            ("ΩΩPARTS 『101%pure』", "Camellia (かめりあ)", 9408, 395.8, "25110621 100 7 7 24 9296 29 13"),
            ("Fractal Vertex", "Aoi & kanemiko & Kyutatsuki", 10512, 441.3, "26122015 100 0 1 5 10247 5 2 101 151"),
            ("1KXYZ∅", "Silentroom", 7360, 372, "26121115 100 2 3 10 7095 11 2 237 0"),
            ("goTe EX", "Frums", 3874, 249.3, "25050520 100 0 2 23 3829 12 8"),
            ("Little Rabbit and Deliverance", "Cinamoro", 4714, 183.5, "25040608 100 0 2 10 4631 5 0"),
            ("Parallel Universe Shifter", "Camellia (かめりあ)", 9186, 423.2, "24021720 100 0 1 16 9143 22 4"),
            ("swallow SMOKE", "Frums", 2961, 133.5, "25070719 100 0 1 5 2949 5 1"),
            ("Little Rabbit and Deliverance (10K) (Judgement Limit)", "Cinamoro", 4567, 187.7, "25012809 100 0 1 5 4476 14 4"),
            ("After the Demise", "KreScent & zsry", 5984, 196.5, "25102016 100 0 11 18 5933 18 4"),
            ("Rules of the Chaos Dilemma (trung-nova's Inverse Singularity Remix)", "takehirotei & trung-nova", 8736, 403, "25071721 100 1 4 19 8695 13 4"),
            ("REFLECTION»«REFRACTION", "trung-nova", 6194, 175.9, "25091617 100 1 9 16 6152 12 4"),
            ("Grabinschrift der Götter 「Transcendence」", "ikaruga_nex & 影虎。", 11012, 305.1, "25100921 100 2 19 47 10894 39 11"),
            ("MAXIMUM BURST (feat. QURELESS)", "HyuN", 4501, 120.2, "26092712 100 0 0 5 4493 3 0"),
            ("MEGALOVANIA (Camellia Remix) (ex)", "Toby Fox & Camellia (かめりあ)", 7859, 357.2, "24010317 100 17 32 38 7712 47 13, 26041018 100 0 1 7 7828 5 1"),
            ("Startail", "Arch.moe & Arch", 5500, 153.7, "24121218 100 12 34 79 5312 53 10"),
            ("Onus Rēgulus", "Ludicin", 5047, 195.5, "24012114 100 12 28 42 4924 31 10"),
            ("Fallen Symphony", "Ludicin", 10556, 551.5, "23120917 100 16 44 47 10356 68 25"),
            ("Qyoh (Nine Stars) [REMAKE]", "Camellia (かめりあ)", 7704, 415, "24060815 100 5 17 57 7577 27 21"),
            ("Executioner", "Laur", 6665, 233.8, "25030315 100 8 23 32 6547 40 15"),
            ("REX", "Camellia (かめりあ)", 7053, 327.6, "25011618 100 1 4 17 7021 8 2, 26110317 100 0 0 0 7052 0 0"),
            ("Rafflesia", "Gardens", 8277, 335.8, "24112517 100 0 6 21 8216 29 5"),
            ("Operation: Zenithfall", "Camellia (かめりあ)", 8282, 349.1, "25071822 100 0 5 14 8246 14 3"),
            ("Echoes of Memoria", "Ludicin", 8047, 366.9, "25070221 100 2 4 24 8009 7 1"),
            ("GRIMORE (Fixed.ver)", "CCMJV Sound Team", 12444, 651.9, "25080423 100 1 2 17 12417 6 1"),
            ("Apollyon (remake)", "Sydosys", 10903, 827.9, "25101901 100 2 3 16 10860 17 5"),
            ("Chimera Dragons (Nerfed)", "Camellia (かめりあ)", 10175, 285, "25112216 100 0 3 27 10075 21 5"),
            ("[ns]", "Camellia (かめりあ)", 5549, 277.4, "23022610 100 10 26 34 5432 28 12, 23050422 120 17 22 39 5444 17 10"),
            ("We Want To Run", "Frums", 5084, 237.3, "23060610 100 27 70 134 4801 37 15"),
            ("Hello (BPM) 2022", "Camellia (かめりあ)", 3810, 134.9, "24063015 100 4 19 34 3731 18 4"),
            ("Fallen symphony", "Ludicin", 9882, 551.5, "23010721 100 6 26 78 9681 66 25"),
            ("UMBRA, RADIOLOGOS.", "Frums", 4523, 348.2, "25080121 100 0 3 9 4504 7 0"),
            ("《/nttld.:beings》 ~Truth in Uncertainty~", "GTS Sound Team", 7616, 413.1, "23021319 100 18 35 73 7423 55 12"),
            ("Hello (BPM) 2023", "Camellia (かめりあ)", 6054, 152.3, "23092217 120 25 80 96 5786 42 25, 24060812 100 8 28 53 5887 43 18, 25041317 130 0 2 13 5995 19 0"),
            ("TremENDouS 『TheEND』", "Camellia (かめりあ)", 7620, 429.5, "23110718 100 5 11 20 7534 35 15"),
            ("Parodia Sonatina -Grande- (ex)", "Ice", 5827, 364.1, "23081920 100 0 0 0 1 0 0"),
            ("ANTINEUTRINO WITCHCRAFT", "Camellia (かめりあ)", 7602, 373.6, "24052722 100 5 14 47 7509 25 2"),
            ("Parallel Universe Shifter", "Camellia (かめりあ)", 10200, 416.7, "24061611 100 0 2 17 10144 30 7"),
            ("Fledgling", "Sot-C", 2823, 278.1, "26091923 100 0 0 0 2823 0 0"),
            ("Blackmagik Blazing", "Camellia (かめりあ)", 5113, 260.6, "25072018 100 1 8 18 5077 6 3"),
            ("XNOR XNOR XNOR", "Frums", 6375, 541.5, "23030722 100 7 39 61 6223 29 16"),
            ("Purple Palace", "SUPER MWC KART", 6313, 415.8, "24012617 100 4 4 16 6270 16 3"),
            ("Rave Girls", "The Quick Brown Fox", 2752, 130.9, "23102209 100 20 64 70 2568 25 5, 24122208 100 0 3 14 2694 14 7"),
            ("CICADA3302 (EX) (Fix)", "Camellia (かめりあ)", 7225, 433.7, "24011013 100 0 4 20 7184 11 6"),
            ("(\"pnfrlenm\")", "Tanger", 3759, 201.7, "23123113 100 0 8 24 3705 15 7"),
            ("WYSI (When You See It) (EX)", "かめりあ (Camellia)", 5448, 194.5, "23051019 100 16 34 47 5313 28 10, 23102407 100 7 28 30 5352 19 3, 24101914 100 0 0 4 5422 5 1, 25073010 100 0 2 7 5406 12 5"),
            ("ΩΩPARTS [Remake]", "かめりあ(Camellia)", 7364, 395.8, "24042118 100 4 6 14 7314 23 3"),
            ("A8C32J4HNVU8EWHDZA@8AHC9WJANCWJ", "Seedbean", 7435, 184.7, "24120516 100 9 40 56 7221 81 28"),
            ("ultra-blazures (No Judgement Limit)", "Frums", 5154, 259, "24092822 100 1 6 9 5115 17 6"),
            ("FINAL BLENDERMAN APPEARED. (feat. RichaadEB)", "Camellia (かめりあ)", 6225, 273.1, "25120621 100 0 0 3 6219 2 1"),
            ("舞台と深淵の狭間にて", "TAKIO", 3257, 149.9, "26101001 100 0 0 0 3257 0 0"),
            ("One One (low-detail)", "TWC Sound Team \"Zeroth Powers\"", 5738, 427.7, "24091115 100 1 1 4 5720 11 1"),
            ("Vivid Spectrum", "BernardFrey & Xyris", 12317, 795.9, "25080318 100 0 2 7 12303 3 2"),
            ("命日", "LeaF", 3275, 139.6, "23082119 100 19 38 47 3151 13 7"),
            ("Eternal SubconsciencƎ", "JinoBeats & XH", 7494, 326, "23091614 100 8 37 55 7371 17 6"),
            ("Bismuth", "Ludicin", 3868, 285.2, "24032517 100 3 8 11 3843 3 0"),
            ("Icyxis ~True Ending~", "Raimukun", 6972, 260, "24012521 100 7 3 39 6903 16 4, 25112422 100 1 0 1 6963 1 0, 25112617 100 0 0 0 6965 0 0"),
            ("大地の閾を探して [Looking for Edge of Ground]", "かめりあ (Camellia)", 5786, 488.1, "23122015 100 4 13 9 5737 14 9"),
            ("Serrate (ex)", "Sydosys", 2060, 156.7, "25051118 100 0 2 10 2043 5 0"),
            ("LΛ8YRИTH", "AWC Sound Team", 7509, 433.7, "24030914 100 3 3 13 7397 10 2, 24040921 100 0 0 1 7419 4 1"),
            ("R4incarnation", "Ice", 5496, 354.6, "24043020 100 2 5 18 5454 11 6"),
            ("Stained Satin", "BilliumMoto", 2130, 146.9, "24070516 100 0 2 9 2096 19 4"),
            ("Chaos-Rybdis", "Se-U-Ra", 3765, 207.1, "25022321 100 2 1 5 3747 10 0, 25022616 100 0 2 9 3746 5 1, 25040918 100 0 0 0 3763 0 0"),
            ("Phantigma", "打打だいず", 4652, 163.1, "26021714 100 0 0 0 4652 0 0"),
            ("Encore.", "打打だいず", 3767, 140.6, "26092318 100 0 0 0 3767 0 0"),
            ("1KARUGA", "BilliumMoto & Dictate", 3259, 344.9, "24052007 100 1 8 35 3179 26 10, 25121900 100 0 0 0 3256 2 0, 25122721 100 0 0 0 3258 0 0"),
            ("Sight, Noise, Life and the Earth", "kikuo", 14391, 2294.4, "24012411 100 9 9 22 14334 13 4"),
            ("Hello (BPM) 2022 (old)", "Camellia (かめりあ)", 3719, 134.9, "23021720 100 12 27 34 3571 62 13"),
            ("ΩΩPARTS", "かめりあ (Camellia)", 5891, 395.8, "23102416 100 6 14 26 5829 14 2"),
            ("Attractor Dimension", "Laur", 3364, 150, "23060917 100 9 24 36 3258 26 11"),
            ("Get Dat (old)", "Righten", 4600, 196.5, "23041221 130 24 23 54 4467 28 4, 24122514 130 0 0 8 4526 2 0, 24122621 100 0 6 26 4495 9 0"),
            ("The Metaphysical Android", "Connexio & ぴれんどらー", 3118, 236.6, "23040121 100 11 19 21 3037 26 4"),
            ("64-bit integer limit (no VFX)", "Kou! & ｻﾒｽｷ( ´ ᵕ `)ノ☆", 5040, 321.2, "25120223 100 0 0 0 5040 0 0"),
            ("LORELEI EX of EX", "かめりあ (Camellia)", 4313, 200.9, "23040214 100 3 5 23 4231 45 6"),
            ("seatrus SuperMix", "PLORALD & seatrus", 8421, 548.8, "24091802 100 0 2 13 8399 7 0"),
            ("Inferno EX EX", "MegaSphere", 5926, 354.8, "23051521 100 3 11 8 5900 1 1, 23051521 100 5 9 20 5881 8 3"),
            ("Attractor Dimension (Unnerfed)", "Laur", 4167, 150, "23100121 100 8 30 50 4044 28 7"),
            ("Mare Tranquillitatis (\"Tenebras Lunae\" Long Ver.)", "Cinamoro", 4694, 200.9, "24012009 100 4 8 28 4635 12 7"),
            ("Roars of V.E.N.G.E.A.N.C.E -Take Back Everything-", "trung-nova", 6491, 442, "24051421 100 0 5 9 6455 15 7"),
            ("ENOUGH", "XH", 8653, 290.3, "24112721 100 0 1 6 8637 9 0"),
            ("SHIRO", "DJ Raisei", 2918, 161.4, "25101618 100 0 0 4 2908 6 0"),
            ("偽物", "Frums", 5542, 366.3, "22120115 100 13 18 24 5460 19 8"),
            ("///Under Construxion///", "Camellia (かめりあ)", 3933, 277.5, "22121015 100 14 28 38 3835 8 3, 23011108 100 18 38 45 3812 13 4, 23031906 100 21 40 41 3826 2 3"),
            ("Purple Palace", "SUPER MWC KART", 6220, 408.1, "23012721 100 6 21 54 6125 12 2"),
            ("国士無双", "Laur", 4091, 187.2, "23071618 100 6 8 23 4040 10 4, 23071618 100 5 17 33 4027 7 1, 24042023 100 1 1 1 4076 6 1, 26071321 100 0 0 0 4085 0 0"),
            ("A Timeline Chaser", "Dafikun", 4426, 209.2, "23100617 100 3 7 31 4349 29 7"),
            ("Comet Casting Capsule (Catching Celestial Clusters long version)", "kanemiko", 4899, 298.6, "23111113 100 4 7 12 4864 9 3"),
            ("SUPER S** DELIVERY 2 - ENTER THE C** ZONE", "ReeK", 5654, 410, "24051208 100 0 2 8 5631 10 3"),
            ("100 Carat Smoke Point", "BilliumMoto", 1916, 159.4, "24080514 100 0 5 19 1875 15 2"),
            ("VOCAT1ON (feat. sonniet)", "BilliumMoto & sonniet", 3297, 170.1, "25012714 100 0 0 1 3295 1 0"),
            ("偽物(Nisemono)", "Frums", 5581, 366.6, "22113021 120 14 28 88 5424 21 6"),
            ("We Want To Run (Nerfed)", "Frums", 4304, 237.3, "22120516 150 25 89 127 4016 27 20, 23012420 100 12 38 77 4125 36 3, 25072220 100 0 2 2 4270 5 0"),
            ("Dystopian Warriors", "Kurokotei / 黒皇帝", 6805, 271.2, "23052812 100 13 34 52 6635 50 21"),
            ("Saviour Of Speedcore", "XH", 4937, 153.3, "23052709 100 2 5 19 4896 14 1, 24112221 100 0 0 0 4921 0 0"),
            (":α: (No Key Limit)", "JinoBeats", 3845, 216.8, "23100121 120 0 1 13 3823 4 1, 23100620 100 1 10 11 3798 21 2, 24011220 100 3 11 12 3800 18 1"),
            ("The Cat Evolved Into The Microwave-proof Cat!", "Camellia (かめりあ)", 3396, 224.2, "23090519 100 4 10 19 3344 13 6"),
            ("ASGORE (zsry Remix)", "Toby Fox & zsry", 5231, 341.4, "25011917 100 0 1 10 5204 14 2, 26071620 100 0 0 0 5231 0 0"),
            ("Gears of Fate", "Laur", 4102, 192, "25022320 100 0 1 9 4088 4 0, 25042718 150 0 0 0 4102 0 0"),
            ("Where Dreams Take Flight", "黒魔 (Chroma)", 3263, 239.8, "25082317 100 0 2 5 3252 3 1"),
            ("multi_arm", "Frums", 4861, 282, "22120318 100 31 20 32 4759 14 5, 23080319 100 8 15 11 4789 13 2, 25113020 100 0 0 0 4830 0 0"),
            ("Qyoh (Nine Stars)", "Camellia (かめりあ)", 4552, 415.3, "26092818 100 0 0 0 4552 0 0"),
            ("Fallen Symphony", "Ludicin", 7131, 551.5, "22120313 140 26 37 27 7009 27 5, 23010815 150 8 17 23 7028 29 8, 24050500 100 1 6 18 7065 14 2, 26072021 100 0 0 0 7105 0 0"),
            ("MEGALOVANIA (Camellia Remix)", "Toby Fox & Camellia (かめりあ)", 6052, 357.2, "25110223 100 12 7 26 5966 24 17, 26040619 100 0 0 0 6040 0 0"),
            ("Dark Sheep", "黒魔 (Chroma)", 4960, 233.5, "23071119 100 3 8 16 4913 12 8"),
            ("Hello (BPM) 2022", "Camellia (かめりあ)", 3406, 135.1, "22120318 100 14 28 57 3282 14 11"),
            ("He He He (Low - Effect)", "cardboard box", 4730, 110.3, "24122919 100 0 12 36 4658 22 2"),
            ("Antler", "Juggernaut", 2381, 211, "23091614 100 0 2 8 2366 4 1"),
            ("Parodia Sonatina -Grande-", "Ice", 4611, 364.1, "23081918 100 0 0 0 727 0 0"),
            ("Attractor Dimension (Nerfed)", "Laur", 3675, 150, "23100620 100 1 8 13 3648 5 0"),
            ("Little Rabbit and Deliverance", "Cinamoro", 3337, 186.6, "26100313 100 0 0 0 3336 0 0"),
            ("Static Ste//arium", "Shirai｡", 3359, 191.2, "24051916 100 3 4 10 3329 9 4, 25091520 100 0 0 4 3349 2 1, 26061108 100 0 0 0 3356 0 0"),
            ("Witch of the Hollows", "e_ku", 5242, 419.3, "23012220 100 8 21 44 5114 38 17, 23092416 100 1 8 26 5170 21 9, 25112515 100 0 0 0 5234 0 0"),
            ("M A X I M U M B L A S T E R", "seatrus", 5273, 285.3, "22123114 100 7 17 10 5215 18 6, 23031906 100 6 8 8 5241 8 1, 25110200 100 0 0 0 5266 0 0"),
            ("WYSI (When You See It)", "かめりあ (Camellia)", 5582, 194.5, "22122007 100 6 14 21 3135 12 1, 23031906 100 2 3 12 3152 13 3, 23090217 100 0 0 0 5582 0 0"),
            ("The Big Black", "The Quick Brown Fox", 2795, 138.5, "22120219 100 8 26 29 2723 5 4, 22120418 120 7 16 30 2731 9 1"),
            ("Fresh! VIP (feat. Schwank)", "Tanger", 2631, 206, "22120615 100 9 15 15 2574 13 5"),
            ("SNS my beloved", "Sot-C", 4014, 256.1, "23101508 100 4 4 12 3972 13 9, 25012317 100 0 0 0 4010 0 0"),
            ("LORELEI", "Camellia (かめりあ)", 3394, 201.2, "23032512 100 10 14 19 3327 14 10, 25113000 100 0 0 0 3384 0 0"),
            ("Secret Malware", "XH", 5115, 315.3, "23100423 100 0 4 3 5102 6 0"),
            ("CICADA3302 (Remake)", "Camellia (かめりあ)", 5326, 436.8, "23110415 100 9 18 42 5240 13 4"),
            ("Ray of Hope", "Laur", 2632, 193.6, "23121915 100 1 2 11 2599 14 5"),
            ("Ethereal Momentum", "Underscore", 2219, 142.8, "24110921 100 0 0 0 2219 0 0"),
            ("CICADA3302", "Camellia (かめりあ)", 5107, 433.7, "23031415 120 14 34 43 4987 22 7, 26010911 100 0 0 0 5093 0 0"),
            ("TremENDouS", "Camellia (かめりあ)", 5713, 429.3, "24060822 150 2 4 14 5677 11 5"),
            ("マリキュールの大地を駆けて", "hugepulse", 2195, 173.2, "26091021 100 0 0 0 2195 0 0"),
            ("Obliterate", "Ludicin", 2789, 161.8, "24050621 100 1 2 5 2775 3 3, 26091722 100 0 0 0 2788 0 0"),
            ("悪魔の御掌", "Kurokotei / 黒皇帝", 2101, 140.5, "23012112 100 4 15 21 2050 5 6"),
            ("∀nnihilation", "Riya", 2165, 137.1, "23042518 100 7 17 16 2107 12 6, 25120417 100 0 0 0 2158 0 0"),
            ("Sub-Zer0", "Tanger", 2583, 134.6, "24050621 100 0 0 2 2581 0 0"),
            ("Arche", "Camellia (かめりあ)", 4100, 307.4, "22120116 100 10 7 23 4040 18 2"),
            ("SCYTHE", "JinoBeats", 2817, 119.8, "24012017 100 1 7 10 2785 13 1"),
            ("Pure Black", "KOTDARI & RoDy.cOde & Spehs", 2299, 157, "24042722 100 1 4 3 2285 5 1"),
            ("CAT ROTATION", "かたぎり (katagiri)", 2541, 121.5, "26020601 100 1 1 1 2535 3 0, 26021222 100 0 2 0 2538 0 0"),
            ("MaRioNeTT◆TricKStaR", "TRiNiTUM", 3307, 195.2, "26092618 100 0 0 0 3307 0 0"),
            ("brainthieves", "seatrus", 2481, 159.8, "26091218 100 0 0 0 2481 0 0"),
            ("Mare Tranquillitatis", "Cinamoro", 2191, 123.5, "25110500 100 2 0 1 2181 3 4, 26011311 100 0 0 0 2189 0 0"),
            ("Mo-no/liTH", "ReeK", 3365, 281.6, "22113021 150 15 17 16 3286 24 7"),
            ("Noxious", "Dezire & Desire", 2659, 141.9, "22120313 100 4 8 16 2620 6 5"),
            ("FINAL BLENDERMAN APPEARED. (feat. RichaadEB)", "かめりあ (Camellia)", 4255, 273.1, "23020609 100 4 4 22 4203 20 2"),
            ("千樹万命を抱く翼よ", "らふむ", 1945, 144.4, "23102812 100 1 3 5 1932 2 2, 23102822 120 0 0 0 1944 0 0"),
            ("Blackmagik Blazing", "Camellia (かめりあ)", 3915, 260.6, "22120115 100 7 6 31 3856 12 3"),
            ("Quad Erat Demonstrandum (No Judgement Limit)", "takehirotei", 2083, 121.6, "22122317 100 2 5 17 2036 12 10, 23050115 120 3 19 24 2028 9 0"),
            ("GHOUL", "かめりあ (Camellia)", 4158, 257, "23100620 100 3 2 17 4110 22 4"),
            ("Grabinschrift der Götter", "ikaruga_nex & 影虎。", 7336, 307.4, "23092416 100 3 8 41 7251 27 6, 25050317 100 0 0 0 7333 0 0"),
            ("Hello", "OMFG", 2308, 223.9, "24050621 100 1 6 25 2265 7 4"),
            ("CRAUM D' HAUM", "REQUiRE & Sukii", 3562, 242.2, "24051116 100 3 5 5 3546 3 0"),
            ("Cyberfantasia", "tn-shi", 3130, 159.2, "26091323 100 0 0 0 3130 0 0"),
            ("LET THE CREATION BEGIN!!!!", "trung-nova", 2784, 141.9, "26020601 100 0 0 0 2783 1 0"),
            ("V0LKANIK ERUPXI0N", "REQUiRE", 4008, 212.7, "23040321 100 10 22 33 3925 12 6"),
            ("Rude Buster (Camellia Remix)", "Toby Fox & かめりあ (Camellia)", 4261, 342.5, "23012519 150 12 17 25 4197 7 3"),
            ("i love you more each time you die", "goreshit", 6437, 400.6, "23042518 100 8 1 4 6419 5 0"),
            ("Last Memories", "Lesitia. & MGG", 2831, 237.6, "23032612 100 0 1 11 2810 7 2"),
            ("Noisy Parade", "Laur", 3894, 223, "23020320 100 6 12 30 3820 21 5, 23080512 100 1 3 4 3872 4 5"),
            ("Speedcore Sonata", "Fvrwvrd", 4150, 173.8, "22113021 100 6 3 5 4080 37 19, 24050708 100 0 0 0 4144 0 0"),
            ("Quad Erat Demonstrandum (Nerfed)", "takehirotei", 2005, 121.6, "23042518 150 2 5 17 1968 6 7"),
            ("KillerToy (ex)", "かめりあ (Camellia)", 3766, 266.5, "23060919 100 2 22 8 3724 8 2"),
            ("スター・オブ・ザ・COME ON!!", "Frums & ああああ", 2883, 151.7, "23071408 100 1 9 8 2863 2 0"),
            ("ad:roreschach", "rN", 1500, 141.6, "23100620 100 0 2 3 1491 2 2"),
            ("Grand Xross", "TAG", 4046, 223.1, "25082419 100 0 0 1 4045 0 0"),
            ("LIGHΓ LEFΓ BEHIΠD", "BilliumMoto", 2709, 165.8, "26020601 100 0 0 1 2708 0 0, 26021222 100 0 0 0 2709 0 0"),
            ("POLYBIUS GB SPEEDRUN (Glitchless 100% WR in 0:03:57) (AWC ver)", "Camellia (かめりあ)", 3519, 197.6, "26020601 100 0 0 1 3518 0 0"),
            ("The Big Black (Nerfed)", "The Quick Brown Fox", 2635, 138.5, "23041120 100 0 0 0 2635 0 0"),
            ("RTX 20000", "Kobaryo", 2971, 126.3, "23011614 100 10 50 62 2806 34 9"),
            ("M.O.P.E.-333", "LeaF & Quree", 2713, 104, "22120419 100 2 11 13 2664 20 3, 24111012 100 0 0 0 2711 0 0"),
            ("SOLYPSIS VIP", "Tanger", 2727, 200.4, "25122600 100 0 0 0 2727 0 0"),
            ("Megantus", "BernardFrey", 8723, 518.2, "24040200 100 1 4 8 8707 3 0"),
            ("R (Nuri Remix)", "Plum", 2606, 130, "23032519 100 0 4 23 2576 1 2"),
            ("Fractured Angel (short)", "DJ Raisei", 2603, 169, "25122600 100 0 0 0 2603 0 0"),
            ("What We Lost", "MetaHumanBoi", 3059, 216, "25030309 100 0 0 0 3059 0 0"),
            ("Rule 1: We don't take ANY responsibility about overdosing magical word \"OMG\"!", "Palami", 3429, 215.8, "23010914 100 1 3 5 3414 5 1"),
            ("minefield surfing", "ルゼ", 1333, 108.3, "23040622 100 0 7 10 1303 11 2"),
            ("Icy Throne (AWC ver)", "BilliumMoto", 2763, 214.2, "25072817 100 0 0 0 2763 0 0"),
            ("CluchasE", "PLORALD", 2779, 198.3, "26012021 100 0 0 0 2779 0 0"),
            ("PP BREAKER (Nerfed)", "Tanger", 2931, 210.4, "22113021 140 11 8 9 2870 27 6, 24033119 150 0 0 0 2920 0 0"),
            ("Icyxis", "Raimukun", 2511, 103.2, "23010117 150 7 15 20 2460 9 0, 25110223 100 0 0 3 2500 1 0"),
            ("Chronoexplorers (ft. Finite Limit)", "takehirotei", 2567, 140, "24111313 100 0 0 0 2564 0 0, 25110500 100 3 1 4 2545 10 4"),
            ("for alicé", "Cinamoro", 1931, 137.1, "25110223 100 0 0 3 1919 7 2"),
            ("GHOST VS GHOUL", "Camellia (かめりあ)", 4097, 282, "25021823 100 0 0 1 4096 0 0"),
            ("Decision of Monochrome", "Shirai｡", 2777, 182.9, "26021222 100 0 0 0 2777 0 0"),
            ("Legendary Creature in Mysterious Pyramid", "Dafikun", 3456, 153.8, "23011610 100 2 3 19 3428 2 2"),
            ("Nyarlathotep's Dreamland", "Raimukun", 3076, 144.7, "25122600 100 0 0 0 3076 0 0"),
            ("Inferno", "MegaSphere", 3851, 354.7, "23011112 100 0 0 0 3851 0 0, 23110413 100 0 0 7 3841 3 0"),
            ("愛して愛して愛して", "Kikuo", 2579, 247.5, "25122600 100 0 0 0 2579 0 0"),
            ("Alteregoism", "Laur", 2168, 147.6, "25022022 100 2 0 3 2126 3 5, 25122600 100 0 0 0 2168 0 0"),
            ("Death Threats (444)", "ReeK", 2443, 160.4, "26020601 100 0 1 1 2437 4 0"),
            ("Dear Revolutional Players", "TAKIO", 1645, 140.5, "26020601 100 1 0 0 1643 1 0"),
            ("Crimson Night", "黒い犬", 2018, 171.9, "22113021 100 13 27 37 1930 6 5"),
            ("CONCLUSION OF ∀", "Connexio & CS4W", 2007, 136.9, "25122600 100 0 0 0 2007 0 0"),
            ("Rainbow Genocide", "MetaHumanBoi", 3862, 150.1, "24122316 100 0 0 0 3862 0 0"),
            ("FULLFLAVOR音頭", "ななひら(Nanahira) & Camellia (かめりあ)", 2130, 239.3, "25021622 100 0 0 1 2126 2 0, 25022022 100 0 1 1 2126 2 0, 25122600 100 0 0 0 2129 0 0"),
            ("NeruNeru-Chan travels to the Luminous Stars!", "Halv", 2709, 282, "24122514 100 4 2 8 2690 1 4"),
            ("ガラスの雨と影法師", "hugepulse", 1723, 135.7, "25122600 100 0 0 0 1723 0 0"),
            ("Get Dat", "Righten", 3008, 204.4, "26020601 100 0 0 0 3007 1 0"),
            ("Selfmade Disaster", "Plum", 1995, 118.6, "25122600 100 0 0 0 1995 0 0"),
            ("Hyper liminality", "AXiS & t404:null & trung-nova", 2487, 164.6, "25122600 100 0 0 0 2487 0 0"),
            ("Lunar Gateway", "Sydosys", 1248, 159.6, "25122600 100 0 0 0 1248 0 0"),
            ("SUGARPOT", "chitose", 1911, 141.1, "25021816 100 0 0 2 1908 1 0"),
            ("Blackmagik Blazing (AWC2025 Nerfed)", "Camellia", 2356, 165.9, "25021823 100 1 1 1 2352 1 0, 25122600 100 0 0 0 2355 0 0"),
            ("Seculo Seculorum", "Rabbit House", 1211, 136.2, "25122600 100 0 0 0 1211 0 0"),
            ("Beyond the Reaches", "takehirotei & Finite Limit", 1920, 133, "25021823 100 0 0 0 1920 0 0"),
            ("HELLO!?!? (WITH METAROOM)", "BUGCORE", 2318, 168.2, "24030300 100 0 0 0 2318 0 0"),
            ("WYSI (When You See It)", "かめりあ (Camellia)", 2912, 194.5, "25122600 100 0 0 0 2912 0 0"),
            ("Cheating House", "seatrus", 2146, 196.2, "25122600 100 0 0 0 2146 0 0"),
            ("Escalation", "Sot-C", 2819, 198.7, "25021622 100 0 0 0 2816 3 0, 25122600 100 0 0 0 2819 0 0"),
            ("《Ж》", "LYRi \"Cyanblue\" WHiTE × NIKANON", 1357, 135.4, "25021616 100 1 0 2 1354 0 0"),
            ("Spider Dance (Camelia Remix)", "Toby Fox & Camellia (かめりあ)", 2015, 196.2, "22113021 100 6 1 4 1988 13 3"),
            ("CX-ronos", "CS4W", 1421, 123.1, "25021622 100 0 1 1 1417 2 0, 25122600 100 0 0 0 1421 0 0"),
            ("Night Raid with a Dragon", "Camellia", 2661, 199, "25122600 100 0 0 0 2661 0 0"),
            ("JUST FOR A DANCE OF FIRE AND ICE", "LEC", 2022, 373.1, "23012020 100 3 9 19 1983 6 2"),
            ("Syncopation (AWC ver)", "SDMNE", 1800, 172.9, "25122600 100 0 0 0 1800 0 0"),
            ("am", "seatrus", 1806, 131.1, "24081715 100 4 2 10 1784 4 2"),
            ("TON578", "DJ Raisei", 1460, 119.8, "26012021 100 0 0 0 1460 0 0"),
            ("スター・オブ・ザ・COME ON!!", "Frums & ああああ", 2450, 151.7, "24022822 100 0 0 0 2450 0 0"),
            ("Be+Sky", "Juggernaut.", 1790, 131.5, "25112721 100 0 0 0 1790 0 0"),
            ("Giselle", "Sobrem", 1235, 135.5, "26012021 100 0 0 0 1235 0 0"),
            ("Crimson", "Cinamoro", 2013, 176.5, "25013022 100 0 0 0 2013 0 0"),
            ("24-Dimensional Non-Euclidean Deep Blue Starfall Vertigo", "Camellia (かめりあ)", 1822, 173.7, "26020601 100 0 0 4 1816 2 0"),
            ("Runaway", "Dezire", 1341, 86.1, "23011614 100 4 9 12 1304 7 5"),
            ("ReviXy", "ikaruga_nex", 2016, 155.8, "24010221 100 0 1 8 2003 4 0"),
            ("PLUM MEGAMIX 2", "Plum", 6548, 689.2, "23030115 100 3 5 22 6516 1 1, 26081512 100 0 0 0 6545 0 0"),
            ("Gravitational Revert (Changed)", "Kyutatsuki", 1534, 135.6, "23012020 200 3 11 18 1498 3 1"),
            ("Feral [ Insane ]", "meganeko", 1846, 240, "25051917 100 0 0 0 1846 0 0"),
            ("We Could Get More Machinegun Psystyle! (And More Genre Switches)", "Camellia (かめりあ)", 2744, 311, "23031521 200 18 6 11 2690 14 5"),
            ("Dustwind (ex)", "Plum", 2254, 143.4, "24060713 100 0 0 0 2254 0 0"),
            ("Alone", "Węgiel Brunatny", 1597, 171.3, "24061816 100 0 0 0 1597 0 0"),
            ("Curtain Call", "Cansol", 1646, 141.2, "25121615 100 0 0 0 1646 0 0"),
            ("PLUM MEGAMIX", "Plum", 4836, 594.7, "26081512 100 0 0 0 4836 0 0"),
            ("Hydra", "F-777", 2007, 193.3, "23100810 130 0 5 6 1995 1 0"),
            ("Tempest", "Plum", 1563, 137.3, "23011821 100 1 0 2 1551 1 0, 23031621 100 9 0 7 1541 5 1"),
            ("N", "Plum", 1832, 246, "24052517 100 0 0 0 1832 0 0"),
            ("Sinkhole", "Plum", 1258, 143.1, "23011821 100 1 0 7 1249 1 0"),
            ("Go off the Vapor", "MYUKKE.", 1402, 212.5, "24121413 100 0 0 0 1400 2 0"),
            ("『戦場』~Schlachtfeld~", "Halv", 1173, 134.6, "25051112 100 0 0 0 1173 0 0"),
            ("Hardrain", "Plum", 1219, 163.8, "23011821 100 2 0 1 1216 0 0"),
            ("deleted [Featured ver.]", "linear ring", 717, 127.2, "25051316 100 0 0 0 717 0 0"),
            ("Amulet [Featured ver.]", "OverNote'", 669, 116.7, "25051505 100 0 0 0 669 0 0"),
            ("Beautiful Lullaby", "Tido Kang", 3217, 2651.4, "26070519 100 0 0 0 3217 0 0"),
            ("Hello (BPM) 2025", "かめりあ (Camellia)", 410, 222.6, "25040618 100 0 0 1 409 0 0"),
            ("M1LLI0N PP (cut)", "Camellia (かめりあ)", 609, 36.4, "24030117 100 1 2 3 602 1 0"),
            ("Speedcore Sonata", "Fvrwvrd", 6011, 173.8, "23101508 100 2 4 14 5955 33 3"),
            ("Holy Poly 2", "U", 246, 5.4, "22122007 100 4 13 15 210 4 0"),
            ("HBday (Low-Effect)", "Becl_", 517, 8.7, "24121417 100 0 4 12 489 8 4"),
            ("Hello (BPM) 2021", "Camellia (かめりあ)", 3602, 130.6, "22113021 120 6 33 53 3465 28 6, 22120821 100 7 21 58 3452 38 16, 23010815 150 17 40 63 3432 40 10, 24051816 120 0 0 0 3585 0 0, 25091520 100 0 0 3 3572 9 1"),
            ("Camellia(かめりあ) 230+BPM 100ksub special mix [1hr]", "Camellia (かめりあ)", 35218, 3220, "25100712 100 10 24 56 35082 32 14"),
        };
        /// <summary>Names of real levels that were not: what was played of them is made up.</summary>
        private static readonly string[] Others =
        {
            "False Fairy Tale", "Angel's Salad", "Imaginary Legacy", "HAL 30000 (NO VFX)", "Minecraft: Edition Theme", "Destined for Demise", "Hello (BPM) 2023 (REMAKE)",
            "Possessed By The Blood Moon", "Awareness", "Acht Streiks", "UmbЯal", "IDPLMA EX (Phrygian)", "void *p = malloc(sizeof(int)); free(p);", "lost", "Cruel Hide and Seek", "もぺもぺ",
            "2024 BPM IS NOT ENOUGH", "Oh! Nice to Meet You, 2024", "IDPLMA 2 (Aeolian)", "IDPLMA 2 (Phrygian)", "IDPLMA 2 (Ionian)", "Won't you make a song with me?", "Ardent Will",
            "Hottest Take Machine", "THEARCHY", "QuomodocunquizE", "Boombloom Blast [ ALL HZ ]", "reality is decaying\\world-end.", "Raging Waves", "TERRAFORGE", "Legend of Jate", "1KONOS (All Beat)",
            "Flamespreader (Peacemaker)", "Toxic Forbidden Document", "霹靂神ソフトウェア", "Hello (BPM) 2025 (fix)", "哀毀", "BPM 2025...0!?", "goTe", "Singularity at 2.64e+6 BPM",
            "Parallel Universe Shifter Remake", "3, 2, 1, Let's Go! (EX of EX)", "絶え間なき鬼哭", "轗軻", "命冥加", "芥蔕", "Tetris blocks arts", "Heaven's Gateway", "FEEL_IT", "Definition",
            "Tempest [ Coal's Remix ]", "glissando", "We Want To Run (Nuri Remix Vol.2)", "DOOMSDAY THUNDERTEMPEST", "悪魔の御掌 Remake", "gur yvsr (仮) Remake", "PP BREAKER (ex of ex)", "XXTRA CLIMAXX",
            "t/a/n/a/s/i/n/n", "TremENDouS Remake", "Oyasmy", "Hello (BPM) 2021/2022/2023", "Web 33,260.8", "I haven't slept yet", "Acht Streiks [EX]", "Murder Machine", "Spadingo Gadambambo 400",
            "USB 50,176.0t", "Hypershock", "Rite Of Ascendancy (100% Judgment)", "Rite Of Ascendancy", "Absolure Estenesion", "Hoshino Night", "A Little Fast Music", "trokreskita ĝardeno",
            "Wyvern (short)", "Cursed Metamorph", "Tojita Sekai", "silly-willy-nilly (\"folly\" vip)", "MCCXVI -Key Limit-", "Echo of a Promise", "CTCD-024 Chimera Dragons", "CTCD-023 REX",
            "777 (Camellia's \"7,777cc\" Remix) EX*2", "QuomodocunquizE [EX]", "SOURCE_MISSING", "Long Lasting (uncut)", "orphᴉc ( Pop )", "orphᴉc (No Limit)", "orphᴉc", "I'm In No Mood for This",
            "The Blood Dimension (ft. Harux) REMAKE", "QuomodocunquizE [20key limit]", "MCCXVI -No Limit-", "MCCXVI", "Powerless Tyrant", "vignette", "Memories (Extreme version)", "M1LLI0N PP",
            "TKRPM", "Wavetapper", "Black Knife (nerdexample remix)", "SOFT, SPIKE", "Hello (BPM) 2026 (remake)", "SOURCE_MISSING (alt. ver)", "HELLO (BPM) SUPERMIX (zsry REMIX)",
            "Hello (BPM) 2026 (NO VFX)", "starflight", "In Place of Love (feat. B. Bond)", "The Dark Field", "Kikai No Tsubasa (feat. 重音テト)", "777 (Camellia's \"7,777cc\" Remix) 『CROWN』",
            "all of my tears, all of my hope", "0.", "ÞULE ~極北の闇淵へと~", "Chimera Dragons (No limit)", "Marguerite Inorganique ~Soulless~", "Thanks For Twitter Followers", "wish u were dead.",
            "The Ultimate Fantasy", "Spanish Fantasy", "CODE : ΔPØCRYPHA 『Phase I』", "Kaleido", "Break The Silence (Remake)", "USB 50,176.0t (start bpm 196 ver.)", "Essence", "Mariana Trench",
            "After the Demise [Insane]", "IDPLMA 1+2", "Blossom of Ashes (fix)",
            "IDPLMA 2 (Mixolydian)", "777 (Camellia's \"7,777cc\" Remix)", "Hello (BPM) 2026", "Speed Redemption", "Cosmic Diffusion", "Peace of The Universe", "Aliens from Andromeda",
            "IDPLMA 2 (Lydian)", "MTC", "EX320TR", "Meteoric Impact", "intuᴉt", "Chimera Dragons", "I Think You Wouldn't Predict My Thought", "The Sun", "WHAT IS THIS GENRE ????",
            "DOWN WITH THE DECAYED", "Lightning and Thunder", "Root of Light-Speed", "Compounds of Solar Energy", "Way to Go! (Final Round)", "Volcano's Fury", "Being or Begin", "Invader",
            "More Alarming", "The Worst Earth's Situation in 45000", "Adcar", "sink to the deep sea world", "처형박수 HZ", "THE STAR SYSTEM'S CALLING", "HAL 30000", "Play It Loud EX",
            "Candy (DJ Edit)", "Trillium (feat. Sara)", "Slash Inferno", "Heaven's Wrath", "ABOVE AND BEYOND", "The Moon", "intuᴉt (Revised)", "R", "Blossom of Ashes", "BUZZ CUTZ",
            "Great Fury of Heaven", "Thanks for 300", "Goretrance X", "EXPLORERS PROGRAM", "Spectrum", "ViLLAGE OF CHRYSANTHEMUM", "Additions To Arsenal", "Exerce", "Illegal Nervous Habits",
            "OMG!!", "Dimension Wars", ":α: (10k limit)", "After the Demise (4K)", "anybody can find love (except you.)", "君は、■■■な夜の希望。", "Illusionary Night (10K Limit)",
            "Once Forgotten, Nothing Remains", "The 1 Forums", "SPOOKTOBER VIII", "Shut Down Everything", "The Blood Dimension (ft. Harux)", "TremENDouS [ Coal's Remix ]", "1KONOS",
            "Fallen Symphony (No key limit)", "ÞULE ~極北の闇淵へと~ (no limit)", "MCCXVI （renew）", "to Another Place", "Cats", "ENERGY SYNERGY MATRIX (Challenge)", "MANIFESTATION", "HOW (Remake)",
            "LAYERS (ex)", "Hello (BPM) 2026 (SUPER HARD MOD)", "高速素粒子衝突型加速器", "interlude: mentality", "Recollection Reminiscence", "Ruin in Cascade", "IDPLMA 2 (Dorian)",
            "RoquiRa : Between Life and Death", "Blossom of Ashes (4k Limit)", "Jate Valery EX", "Seraphim", "Goretrance IX", "Necrophagiatoast", "Windows 10000", "Silver World",
            "Ultraspeed Test", "ΩΩPARTS ~Enigma~", "Pixel Pig", "Alone intelligence", "REFLECTION»«REFRACTION (HELL)", "Bismuth (Remake)", "君は、■■■な夜の希望。 (No HP bar)", "求&影",
            "The Yandere's Puppet Show", "777", "REFLECTION»«REFRACTION REVELATION", "The Yandere's Puppet Show (renewal)", "MCCXVI (6K Remake)", "IDPLMA (Aeolian)", "IDPLMA (Dorian)",
            "Ciforance MEGAMIX 3", "PIONEER PROGRAM", "Kaze no Denwa (No Judgement Limit)", "Ćblneß", "HYPERNOVA//DEBRIS", "F1N4L//Acceleration", "Cyclic Universe Theory ~Recurrence~",
            "Luminency", "2025 BPM CANNOT SAVE YOU", "IGNITION 【Remake】", "A Little Fast Music [Another]", "Иecrotopia", "Σvreka", "Legend of Jate (No Judgement Limit)",
            "Symphony Of The Lost Souls（失われた魂のシンフォニー）", "Monastery (Glitch Obsession #13 ver.)", "Fallen Symphony [ Coal's Remix ]", "Hello (BPM) 2024 (Fixed)", "Our Greatest Endroll",
            "Vibr@nt T3nsion", "Body and Blood", "Mephisto", "SEV-26", "REFLECTION»«REFRACTION No Judgement", "K.K. HAS HAD ENOUGH", "Final Act", "Chimera Dragons (Buffed)", ":α:",
            "Aegaeon", "G0NE", "Doppelganger", "Gender and a Metal Bat", "Invader (Invade ver.)", "NO MERCY", "Saviour Of Speedcore NoTwirl", "IDPLMA (Phrygian)", "ÞULE",
            "Chimera Dragons (Revamp)", "interlude: mentality (no limit)", "stop-motion", "DimensioN BreakeR EschatoN", "Cortex Charger (remake)", "ENÛMA∇ELIŠ ~Camellia Saga~ (8 Keys)",
            "Frenchcore.exe", "飃流飃零", "magical, very magical world", "Ride The Cosmos (Judgment)", "One One", "Fractured Heaven", "命日 (No Judgement Limit)",
            "HYPERNOVA//DEBRIS (No Judgement Limit)", "stεganography", "Seraphbane ~Ragnarok~", "Ruin in Cascade ~Adrift~", "Amnéhilesie", "DestructoiD", "Eternal Destruction", "Wandered",
            "CHS-0021 Ponko2 Girlish", "CTCD-019 Blackmagik Blazing", "M1LLI0N PP (Remake)", "M1LLI0N PP (10Keys Limit)", "ENÛMA∇ELIŠ ~Camellia Saga~ ~Renewal~", "M1LLI0N PP ~Renewal~",
            "Ankh-Natron Collider", "Kaze no Denwa", "Kawaii speedcore 654", "Mdrqnxtagon", "Unlimited Hyperlink", "B3611V", "IGNITION", "Operation: Zenithfall [ JUDGE LIMIT ]",
            "ENÛMA∇ELIŠ ~Camellia Saga~", "Fallen Angel's Sheet Music", "At the Crossing of Parallel Paths", "XNOR XNOR XNOR (No Key Limit)", "Operation: Zenithfall [BUFF JUDGE LIMIT]",
            "Asymmetrical Beauty", "Nameless Garden (Remake)", "PIONEER PROGRAM [EX]", "Ritual of Collapse", "戦歌「オルグラリヤ」 (Keylimit Vers.)", "am judgement & full keylimit",
            "SUBTERRANEAN DRIFT ᐸᐸSole Survivorᐳᐳ", "IGNITION (Effected)", "goTe EX (fixed)", "POWA OF DA WILDANES", "Chaos-Rybdis EX", "PIONEER-3", "Another (2024) Years", "Cortex Charger",
            "鳴神", "of Ambrosia", "Synaptic Segmentation (No Limit)", "Synaptic Segmentation", "時間戦争 [CHALLENGE]", "古藤野 詞香 - Kotono Fumika (feat. 花隈千冬)", "Prefabricated love",
            "NIGHTMARE † CITY", "VINES", "ultra-blazures (Buff)", "Outer Space", "Wanderlust [Full Album]", "The Moon [EX+]", "Welcome to the New World", "Play It Loud",
            "SHIRO ⟨⟨ Heaven ⟩⟩", "νρvdEΞ", "Tainted Notes, Fractured Verses", "OCTAGRAM ～第８８８次魔界大戦～", "Great Revolution of the King of the UK", "Illusion's End ~ Reflection's Awakening",
            "Eternal SubconsciencƎ (Judgement Limit)", "dansmuziek (Full Album)", "Knight of Cxaxukluth", "Crystallized", "Another (2026) Years", "ENERGY SYNERGY MATRIX (Normal)",
            "Bounded Universe ~The Last Hour~", "Hello (BPM) 2021 (Remake)", "Emphasized Instability (2022 Remastered)", "TremENDouS (10K)", "Villain Virus [feat. かめりあ]", "ABSTRUCT JOKER",
            "A Little Fast Music EX", "Feral", "Baryogenesis", "Breakcore WTF!?", "《wr/d.:colliders》 ~Chaos in Conclusion~", "∞bit Sequencer", "MRV Senclade dia sur [Challenge]",
            "Industrial Electric Vehicle", "Passage D", "Vicious Circle", "DOOMSDAY THUNDERTEMPEST (With AutoTile)", "2KYPHOS", "嚠喨な葉音の中で蠢く者", "OneAttempt",
            "TERRAFORGE (No Judgement Limit)", "Qrestfall", "LINK[INIT]", "MARENOL", "あかず ft. 可不", "Break The Silence", "欲", "Procyon (remake)", "I'm In No Mood for This (No Key Limit)",
            "Procyon (VIP)", "Mo-no/liTH [EX]", "Everybody", "sleepless delirium", "OVER:Acceleration", "ADOFAI Ultimate Dan - 4th Dan", "ADOFAI Ultimate Dan - 3rd Dan",
            "ADOFAI Ultimate Dan - 2nd Dan", "ADOFAI Ultimate Dan - 1st Dan", "ADOFAI Extra Dan - Extra Final", "LΛ8YRИTH EX", "With Chart", "Black Neon", "Welcome to Ghost's House",
            "EXPLORER-10", "Bloom.", "Spider Dance (Tanger Remix)", "Inferno [Easy]", "Startail (Full.ver)", "Knox 1st", "Camellia Supermix II", "Dear Diary", "TOUCH MY SOULs [Nightcore]",
            "Gender and a Metal Bat (fixed)", "Fallen Symphony EX", "HIT AND RUN IN 1920 A.D.", "Slips", "ADOFAI STAIRS MIX", "Thanks For 500 Followers [E.P]", "Polybreak",
            "Inferno (None - Effect) (DLC)", "OneAttempt -Thawing-", "Angel's Salad ('Le mythe йtendu' ver.)", "1KOSAHEDRA", "REiKO (REMɅSTERED)", "PURE SILVER", "The Black Hibiscus",
            "Vivid [EX]", "Hello (BPM) 2021 (Ver.4042)", "Ad Astra", "SOUND ARCHITECT", "White Devil", "C18H27NO3", "SEISHUN://NO_HACKING", "咎の残像", "Delete Me",
        };
        /// <summary>A frame of the most played one, from a video of it: not ours, so it lies only where this was made (see Stats.csproj); null anywhere else.</summary>
        internal static byte[] Frame()
        {
#if UNITY_EDITOR
            return Disk.ReadAll("Assets/StatsPreview/hall.jpg");
#else
            using (System.IO.Stream from = typeof(Samples).Assembly.GetManifestResourceStream("hall.jpg"))
            using (var all = new System.IO.MemoryStream())
            {
                from?.CopyTo(all);
                return from == null ? null : all.ToArray();
            }
#endif
        }

        internal static Diary Make(out Book book)
        {
            var random = new System.Random(3);
            var runs = new List<Run>();
            double Next(double from, double to) => from + (to - from) * random.NextDouble();
            var hours = new List<DateTime>();
            for (DateTime day = First; day <= DateTime.Today; day = day.AddDays(1))
            {
                if (day != First && random.Next(45) == 0) continue;
                double[] likely = Off(day) ? Free : School;
                for (int i = 0; i < likely.Length; i++)
                    if (random.NextDouble() < likely[i] * Often && day.AddHours(Morning + i + 1) < DateTime.Now) hours.Add(day.AddHours(Morning + i));
            }
            // What each hour has left.
            Dictionary<DateTime, double> left = hours.ToDictionary(h => h, _ => 3590.0);
            // More of them lately.
            DateTime When(double seconds)
            {
                DateTime hour;
                do hour = hours[hours.Count - 1 - (int)(Math.Pow(random.NextDouble(), 1.4) * hours.Count)]; while (left[hour] < seconds);
                return hour;
            }
            Run Of(int map, float speed, string difficulty, DateTime hour, bool whole = true)
            {
                var (title, artist) = map < Maps ? (Levels[map].Title, Levels[map].Artist) : (Others[map - Maps], "");
                var run = new Run("map" + map, title, artist, speed, hour.AddSeconds(random.Next(3500)), whole) { Difficulty = difficulty, Eased = difficulty != "Strict" };
                runs.Add(run);
                return run;
            }
            void Take(Run run, DateTime hour, double seconds) { run.Seconds = seconds; left[hour] -= seconds; }
            void Put(Dictionary<string, long> to, string name, long count) { if (count > 0) to[name] = (to.TryGetValue(name, out long n) ? n : 0) + count; }
            // The keys of a run: one for each judgement, and now and then one too many.
            void Type(Run run)
            {
                long hits = run.Hits.Values.Sum(), sent = 0;
                double all = Keys.Sum(k => k.Count), presses = hits * Next(1.0005, 1.002) + 1;
                // Not rounded, as the least used would be nowhere in the short runs; the first makes up for it.
                foreach (var (name, count) in Keys.Skip(1)) { long own = (long)(presses * count / all * Next(0.96, 1.04) + random.NextDouble()); Put(run.Keys, name, own); sent += own; }
                Put(run.Keys, Keys[0].Name, (long)presses - sent);
            }
            // The most perfects in a row, no more than one of its runs can have had: the more that was not perfect, the shorter.
            void Combo(Run run, double most)
            {
                long all = run.Hits.Values.Sum(), other = run.Hits.Where(h => h.Key != "XPerfect" && !h.Key.StartsWith("Perfect")).Sum(h => h.Value);
                run.Streak = (int)Math.Min(most, other == 0 ? all : (all - other) / (other + 1.0) * (1 + Math.Log(other)) * Next(0.9, 1.3));
            }
            // Shares a count out to runs by their length, so that nothing of it is lost.
            void Share(string margin, long count, IReadOnlyList<(Run Run, double Tiles)> among)
            {
                double all = among.Sum(a => a.Tiles), before = 0;
                foreach (var (run, tiles) in among)
                {
                    Put(run.Hits, margin, (long)Math.Round((before + tiles) / all * count) - (long)Math.Round(before / all * count));
                    before += tiles;
                }
            }

            double[] tiles = new double[Maps + Others.Length], length = new double[Maps + Others.Length];
            for (int m = 0; m < tiles.Length; m++)
            {
                tiles[m] = m < Maps ? Levels[m].Tiles : (int)Next(2000, 8000);
                length[m] = m < Maps ? Levels[m].Seconds : tiles[m] / 15.6 * Next(0.8, 1.25);
            }
            // Each clear in the hour it was put up in, or the ones before when that is full. Those from before the first day are on their day of its year.
            foreach (var (level, m) in Levels.Select((l, m) => (l, m)))
                foreach (string clear in level.Clears.Split(','))
                {
                    int[] of = clear.Trim().Split(' ').Select(int.Parse).ToArray();
                    DateTime hour = DateTime.ParseExact(of[0].ToString(), "yyMMddHH", null);
                    if (hour < First) hour = hour.AddYears(First.Year - hour.Year);
                    double seconds = level.Seconds * 100 / of[1];
                    while (left.TryGetValue(hour, out double rest) && rest < seconds) hour = hour.AddHours(-1);
                    if (!left.ContainsKey(hour)) { left[hour] = 3590; hours.Add(hour); }
                    Run run = Of(m, of[1] / 100f, "Strict", hour);
                    Take(run, hour, seconds);
                    long minus = of.Length > 8 ? of[8] : (long)(of[5] * 0.00985 * Next(0.5, 1.5)), plus = of.Length > 8 ? of[9] : (long)(of[5] * 0.01473 * Next(0.5, 1.5));
                    // Put up by a player whom the game shows both as one.
                    if (of.Length > 8 && plus == 0) { plus = (long)(minus * 0.6); minus -= plus; }
                    foreach (var (margin, count) in new[] { ("TooEarly", of[2]), ("VeryEarly", of[3]), ("EarlyPerfect", of[4]), ("PerfectMinus", minus), ("XPerfect", of.Length > 8 ? of[5] : of[5] - minus - plus),
                        ("PerfectPlus", plus), ("LatePerfect", of[6]), ("VeryLate", of[7]) }) Put(run.Hits, margin, count);
                    Type(run);
                    Combo(run, Streak - 1);
                    if (m == Maps - 1) run.Streak = Streak;
                    run.Clear();
                }
            hours.Sort();
            _open = hours.Count * 3560.0;

            // Of the runs at a map one after another, one stands for all of them.
            var times = new Dictionary<Run, int>();
            long judged = Judged.Sum(j => j.Count);
            // Runs at a map until so much time has gone, each as long as it got; the higher early is, the sooner most of them end. Returns the tiles hit.
            double Try(Run run, int map, DateTime hour, double seconds, double early)
            {
                double each = length[map] / run.Speed, parts = 0, best = 0;
                int n = 0;
                do
                {
                    double part = 0.105 + 0.877 * Math.Pow(random.NextDouble(), early);
                    if ((parts + part) * each > left[hour]) { if (n > 0) break; continue; }
                    parts += part; best = Math.Max(best, part); n++;
                }
                while (n == 0 || parts * each < seconds);
                Take(run, hour, parts * each);
                run.Die((float)best);
                times[run] = n;
                return parts * tiles[map];
            }
            // Half of the trials are at one map, the others at those that were cleared sped up.
            int[] sped = Enumerable.Range(0, Maps).Where(m => length[m] >= Short && Levels[m].Clears.Split(',').Any(c => c.Trim().Split(' ')[1] != "100")).ToArray();
            for (int i = 0; i < Trials; i++)
            {
                int m = i % 2 == 0 ? Maps - 2 : sped[i / 2 % sped.Length];
                float speed = 1.05f + 0.05f * random.Next(i % 5 == 0 ? 15 : 7);
                DateTime hour = When(900);
                Run run = Of(m, speed, "Strict", hour);
                double hits = Try(run, m, hour, Next(300, 1300), 3);
                foreach (var (margin, count) in Judged) Put(run.Hits, margin, (long)Math.Ceiling(count * hits / judged));
                Type(run);
                Combo(run, run.Best * tiles[m]);
            }

            // The rest of each hour of practice, which most were, went into one map, over and over. In the others some were tried one after another, the most played one for all of it.
            List<DateTime> free = hours.Where(h => left[h] > 1500).ToList(), tried = free.Where((_, i) => (free.Count - i) % Tried == 2).ToList(), practised = free.Except(tried).ToList();
            var died = new List<(Run Run, double Tiles)>();
            void Visit(int m, DateTime hour, double seconds) { Run run = Of(m, 1f, "Strict", hour); died.Add((run, Try(run, m, hour, seconds, m == 0 ? 0.8 : 4))); }
            tried = tried.OrderBy(_ => random.Next()).ToList();
            int most = (int)(Hall / (1 + Filled) * 2);
            foreach (DateTime hour in tried.Take(most)) Visit(0, hour, left[hour] * Next(Filled, 1));
            // Each at least once, and then those that were cleared, the hard ones more often.
            int[] known = Enumerable.Range(1, length.Length - 1).Where(m => length[m] >= Short).OrderBy(_ => random.Next()).ToArray();
            int turn = 0;
            foreach (DateTime hour in tried.Skip(most))
                while (left[hour] > 700)
                {
                    Visit(turn < known.Length ? known[turn] : turn % 4 == 0 ? 1 + random.Next(11) : known[random.Next(known.Length)], hour, 3590 / Visits * Next(Filled, 1));
                    turn++;
                }
            died = died.OrderBy(d => d.Run.Start).ToList();
            // Better played with the years.
            var worse = died.Select((d, i) => (d.Run, d.Tiles * (1.7 - i / (double)died.Count))).ToList();
            double lost = died.Sum(d => d.Tiles);
            foreach (var (margin, count) in Judged)
            {
                bool perfect = margin.Contains("Perfect") && margin != "EarlyPerfect" && margin != "LatePerfect";
                Share(margin, (long)(count * lost / judged * (perfect ? 1 : 1.1)), perfect ? died : worse);
            }
            foreach (var (run, _) in died) { Type(run); Combo(run, run.Best * tiles[int.Parse(run.Map.Substring(3))]); }

            float[] pitches = { 1f, 1f, 1f, 0.95f, 0.9f, 0.9f, 0.85f, 0.8f, 0.8f, 0.75f, 0.7f, 0.6f, 0.5f };
            Run drill = null;
            for (int i = 0; i < practised.Count; i++)
            {
                // The first in one go: the longest map, for its many perfects in a row.
                bool once = i == 0;
                float speed = once ? 1f : pitches[(int)(Math.Pow(random.NextDouble(), 1.2) * pitches.Length)];
                int m = once ? Maps - 1 : 0, kind = once ? 9 : random.Next(10);
                if (!once && random.NextDouble() >= Hard) do m = (int)(Math.Pow(random.NextDouble(), 1.1) * length.Length); while (length[m] < Short);
                double seconds = once ? 1100 : left[practised[i]] * Next(Filled, 1);
                drill = Of(m, speed, speed < 0.79f ? "Lenient" : speed < 0.91f || random.Next(5) == 0 ? "Normal" : "Strict", practised[i], false);
                Take(drill, practised[i], seconds);
                times[drill] = once ? 1 : Math.Max(1, (int)(seconds / Next(20, 75)));
                long hits = (long)(seconds * tiles[m] / length[m] * speed);
                double each = hits / (double)times[drill];
                foreach (var (margin, part) in new[] { ("PerfectPlus", 60), ("EarlyPerfect", 150), ("LatePerfect", 210), ("TooEarly", 700), ("VeryEarly", 300) })
                    if (kind > (margin == "TooEarly" || margin == "VeryEarly" ? 4 : 1)) { Put(drill.Hits, margin, hits / part); hits -= hits / part; }
                Put(drill.Hits, "XPerfect", hits);
                Type(drill);
                if (once) drill.Streak = Drilled; else Combo(drill, Math.Min(each, Drilled - 1));
                if (kind > 6) drill.Die(0f); else drill.Clear();
            }

            // A round number looks made up: then there was one more, that ended early.
            int Deaths() => died.Sum(d => times[d.Run]);
            while (Deaths() % 10 == 0 || (Deaths() + runs.Count(r => r.Cleared && r.Pitch == Pitch.Main)) % 10 == 0) { Run last = died[died.Count - 1].Run; times[last]++; last.Seconds += 0.105 * length[int.Parse(last.Map.Substring(3))]; }

            book = new Book();
            var diary = new Diary();
            foreach (Run run in runs.OrderBy(r => r.Start))
            {
                book.Add(run);
                diary.Add(run);
                if (!times.TryGetValue(run, out int n)) continue;
                foreach (Book of in new[] { book, diary.At(run.Start) })
                {
                    Tally all = of[run.Pitch];
                    foreach (Tally tally in run.Pitch == Pitch.Practice ? new[] { all, all.ByPitch[Pitches.Percent(run.Speed)] } : new[] { all })
                    {
                        MapTally map = tally.Maps[run.Map];
                        tally.Attempts += n - 1; tally.Difficulties[run.Difficulty] += n - 1; map.Attempts += n - 1;
                        if (run.Attempt) { tally.ClearAttempts += n - 1; map.ClearAttempts += n - 1; }
                        if (run.Deaths > 0) { tally.Deaths += n - 1; map.Deaths += n - 1; }
                        // Some of them went as well as the one that stands for them.
                        if (run.NoMiss) tally.NoMissSections += n / 4;
                        if (run.PureSection) tally.PureSections += n / 4;
                    }
                }
            }
            book.Since = First.ToString(Book.DayFormat);
            // The game was not left open for all of these years.
            book.LongestSession = 0;
            for (DateTime day = First; day <= DateTime.Today; day = day.AddDays(1)) book.LongestSession = Math.Max(book.LongestSession, diary.At(day)?.LongestSession ?? 0);

            // Something made on some of the days, today always: a level for some weeks, then the next. Not by random, which the hour of the day changes.
            var making = new System.Random(5);
            for (DateTime day = First; day <= DateTime.Today; day = day.AddDays(1))
            {
                if (making.Next(8) != 0 && day != DateTime.Today) continue;
                double seconds = 600 + 3000 * making.NextDouble();
                long Some(double each) => 1 + (long)(seconds * each * (0.4 + 1.2 * making.NextDouble()));
                var edits = new Edits { Seconds = seconds, TilesPlaced = Some(0.38), TilesDeleted = Some(0.08), EventsDeleted = Some(0.025), Decorations = Some(0.057) };
                foreach (var (kind, each) in new[] { ("MoveTrack", 0.085), ("Twirl", 0.046), ("SetSpeed", 0.02), ("MoveCamera", 0.039) }) edits.Events[kind] = Some(each);
                edits.Levels.Add("/" + Others[(day - First).Days / 45 * 7 % Others.Length].Replace('/', ' ') + "/main.adofai");
                book.Add(edits, day);
                diary.Add(edits, day);
            }
            return diary;
        }
    }
}
#endif
