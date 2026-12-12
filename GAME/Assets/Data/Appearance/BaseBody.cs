using System.Collections.Generic;
using Dollcov.Core.Appearance;

namespace Dollcov.Data
{
    /// <summary>
    /// 기본 육체 모양 목록과 손톱 꾸밈 목록. 부위마다 첫 모양이 기본 모양이다.
    /// 모양의 실제 생김새는 Systems/Actors/BodyBuilder 가 이름표를 보고 만든다.
    /// </summary>
    public static class BaseBody
    {
        static readonly List<string> Both = new List<string> { "player", "enemy" };

        static void S(string region, string id, string name, string tags = null)
        {
            var t = tags == null ? new List<string>(Both) : new List<string>(tags.Split(','));
            BodyDatabase.Register(new BodyShape { Id = id, Name = name, Region = region, Tags = t });
        }

        static void O(string table, string id, string name) => BodyDatabase.RegisterOption(table, new NamedOption { Id = id, Name = name });

        public static void Register()
        {
            // ── 머리 ─────────────────────────────
            S(BodyRegions.Skull, "skull_base", "기본");
            S(BodyRegions.Skull, "skull_small", "작은");
            S(BodyRegions.Skull, "skull_round", "뒤통수 둥근");

            S(BodyRegions.Face, "face_round", "둥근");
            S(BodyRegions.Face, "face_slim", "갸름한");
            S(BodyRegions.Face, "face_square", "각진");
            S(BodyRegions.Face, "face_child", "아이 같은");

            S(BodyRegions.Eyes, "eyes_round", "둥근 눈");
            S(BodyRegions.Eyes, "eyes_droop", "처진 눈");
            S(BodyRegions.Eyes, "eyes_sharp", "날카로운 눈");
            S(BodyRegions.Eyes, "eyes_half", "반쯤 감은 눈");
            S(BodyRegions.Eyes, "eyes_glass", "인형 유리눈");

            S(BodyRegions.Iris, "basic", "기본");
            S(BodyRegions.Iris, "star", "별");
            S(BodyRegions.Iris, "heart", "하트");
            S(BodyRegions.Iris, "ring", "두 겹 고리");
            S(BodyRegions.Iris, "glow", "빛나는");
            S(BodyRegions.Iris, "mech", "기계 눈", "enemy");

            S(BodyRegions.Lashes, "lash_short", "짧음");
            S(BodyRegions.Lashes, "lash_none", "없음");
            S(BodyRegions.Lashes, "lash_long", "긴");
            S(BodyRegions.Lashes, "lash_lower", "아래 속눈썹");

            S(BodyRegions.Brows, "brow_straight", "일자");
            S(BodyRegions.Brows, "brow_arch", "아치");
            S(BodyRegions.Brows, "brow_thick", "굵은");
            S(BodyRegions.Brows, "brow_short", "짧은");
            S(BodyRegions.Brows, "brow_up", "올라간");

            S(BodyRegions.Nose, "nose_dot", "점");
            S(BodyRegions.Nose, "nose_line", "작은 선");
            S(BodyRegions.Nose, "nose_none", "없음");
            S(BodyRegions.Nose, "nose_bridge", "콧등");

            S(BodyRegions.Mouth, "mouth_small", "작은");
            S(BodyRegions.Mouth, "mouth_wide", "넓은");
            S(BodyRegions.Mouth, "mouth_fang", "송곳니");
            S(BodyRegions.Mouth, "mouth_seam", "인형 이음선 입");

            S(BodyRegions.Ears, "ears_human", "사람 귀");
            S(BodyRegions.Ears, "ears_elf", "뾰족 귀");
            S(BodyRegions.Ears, "ears_small", "작은 귀");
            S(BodyRegions.Ears, "ears_seam", "인형 이음새 귀");

            S(BodyRegions.HairFront, "front_straight", "일자");
            S(BodyRegions.HairFront, "front_swept", "옆으로 넘긴");
            S(BodyRegions.HairFront, "front_parted", "갈라진");
            S(BodyRegions.HairFront, "front_spiky", "삐친");
            S(BodyRegions.HairFront, "front_none", "없음");
            // 무료 배포 머리 견본(VRoid, CC0)에서 가져온 모양 (ETC/Tools/hair_vroid.py). 옛 인형은 가까운 옛 모양으로 (DollVisual.LegacyFront)
            S(BodyRegions.HairFront, "front_soft", "가운데로 모인");
            S(BodyRegions.HairFront, "front_messy", "흐트러진");

            S(BodyRegions.HairSide, "side_short", "짧은");
            S(BodyRegions.HairSide, "side_none", "없음");
            S(BodyRegions.HairSide, "side_ear", "귀 덮는");
            S(BodyRegions.HairSide, "side_long", "가슴까지");
            S(BodyRegions.HairSide, "side_frame", "얼굴 감싸는");
            S(BodyRegions.HairSide, "side_messy", "흐트러진");

            // 예전 머리 모양 5개 (저장 파일 변환 순서: BodyPreset.LegacyHairBack)
            S(BodyRegions.HairBack, "twin", "트윈테일");
            S(BodyRegions.HairBack, "pony", "포니테일");
            S(BodyRegions.HairBack, "bob", "단발");
            S(BodyRegions.HairBack, "long", "롱헤어");
            S(BodyRegions.HairBack, "buns", "똥머리");
            // 새 머리 모양 (해부 모형 머리카락: ETC/Tools/hair_gen.py). 옛 인형은 가까운 옛 모양으로 그린다 (DollVisual.LegacyBack)
            S(BodyRegions.HairBack, "long_straight", "롱헤어 스트레이트");
            S(BodyRegions.HairBack, "long_wave", "롱헤어 웨이브");
            S(BodyRegions.HairBack, "hime", "히메컷");
            S(BodyRegions.HairBack, "side_pony", "사이드 포니테일");
            S(BodyRegions.HairBack, "pigtails", "양갈래머리");
            S(BodyRegions.HairBack, "braid", "땋은머리");
            S(BodyRegions.HairBack, "side_braid", "옆으로 땋은머리");
            S(BodyRegions.HairBack, "half_up", "하프업");
            S(BodyRegions.HairBack, "odango", "양쪽 똥머리");
            S(BodyRegions.HairBack, "short", "숏컷");
            S(BodyRegions.HairBack, "short_twin", "짧은 트윈테일");
            S(BodyRegions.HairBack, "shag", "층진 단발");
            S(BodyRegions.HairBack, "wolf", "울프컷");
            S(BodyRegions.HairBack, "low_tail", "낮게 묶은 머리");
            S(BodyRegions.HairBack, "bob_side", "옆가르마 단발");
            S(BodyRegions.HairBack, "medium", "중단발");

            S(BodyRegions.HairTuft, "tuft_none", "없음");
            S(BodyRegions.HairTuft, "tuft_one", "한 가닥");
            S(BodyRegions.HairTuft, "tuft_two", "두 가닥");

            S(BodyRegions.Expression, "expr_neutral", "무표정");
            S(BodyRegions.Expression, "expr_smile", "미소");
            S(BodyRegions.Expression, "expr_pout", "앙다문");
            S(BodyRegions.Expression, "expr_sleepy", "졸린");

            // ── 상체 ─────────────────────────────
            S(BodyRegions.Neck, "neck_base", "기본");
            S(BodyRegions.Neck, "neck_thin", "가는");
            S(BodyRegions.Neck, "neck_seam", "인형 이음새 목");

            S(BodyRegions.Shoulders, "shoulders_round", "둥근");
            S(BodyRegions.Shoulders, "shoulders_narrow", "좁은");
            S(BodyRegions.Shoulders, "shoulders_square", "각진");

            S(BodyRegions.Chest, "chest_base", "기본");
            S(BodyRegions.Chest, "chest_flat", "평평한");

            S(BodyRegions.Waist, "waist_base", "기본");
            S(BodyRegions.Waist, "waist_narrow", "잘록한");

            S(BodyRegions.UpperArm, "uarm_base", "기본");
            S(BodyRegions.UpperArm, "uarm_thin", "가는");
            S(BodyRegions.UpperArm, "uarm_muscle", "근육");

            S(BodyRegions.Forearm, "farm_base", "기본");
            S(BodyRegions.Forearm, "farm_thin", "가는");

            S(BodyRegions.Hands, "hands_base", "기본");
            S(BodyRegions.Hands, "hands_small", "작은");
            S(BodyRegions.Hands, "hands_doll", "인형 손");
            S(BodyRegions.Hands, "hands_mech", "기계 손");

            S(BodyRegions.Nails, "nails_short", "짧은");
            S(BodyRegions.Nails, "nails_round", "둥근");
            S(BodyRegions.Nails, "nails_long", "긴");
            S(BodyRegions.Nails, "nails_pointy", "뾰족");
            S(BodyRegions.Nails, "nails_square", "네모");

            // ── 하체 ─────────────────────────────
            S(BodyRegions.Hips, "hips_base", "기본");
            S(BodyRegions.Hips, "hips_wide", "넓은");

            S(BodyRegions.Thigh, "thigh_base", "기본");
            S(BodyRegions.Thigh, "thigh_thin", "가는");
            S(BodyRegions.Thigh, "thigh_plump", "통통한");

            S(BodyRegions.Knee, "knee_base", "기본");
            S(BodyRegions.Knee, "knee_ball", "구체 관절");
            S(BodyRegions.Knee, "knee_seam", "이음새");

            S(BodyRegions.Calf, "calf_base", "기본");
            S(BodyRegions.Calf, "calf_thin", "가는");

            S(BodyRegions.Feet, "feet_base", "기본");
            S(BodyRegions.Feet, "feet_small", "작은");
            S(BodyRegions.Feet, "feet_doll", "인형 발");

            // ── 피부·체형 ─────────────────────────────
            S(BodyRegions.Build, "build_normal", "보통");
            S(BodyRegions.Build, "build_slim", "마름");
            S(BodyRegions.Build, "build_fit", "탄탄");

            S(BodyRegions.SkinMat, "human", "사람 피부");
            S(BodyRegions.SkinMat, "porcelain", "도자기");
            S(BodyRegions.SkinMat, "plastic", "무광 플라스틱");
            S(BodyRegions.SkinMat, "cloth", "천 인형");
            S(BodyRegions.SkinMat, "wood", "나무");

            S(BodyRegions.Joints, "joints_none", "없음");
            S(BodyRegions.Joints, "ball", "구체 관절");
            S(BodyRegions.Joints, "stitch", "바느질 이음새");
            S(BodyRegions.Joints, "screw", "나사");

            S(BodyRegions.Blush, "blush_none", "없음");
            S(BodyRegions.Blush, "blush_cheek", "볼");
            S(BodyRegions.Blush, "blush_nose", "코끝과 볼");

            S(BodyRegions.Freckles, "freckles_none", "없음");
            S(BodyRegions.Freckles, "freckles", "주근깨");
            S(BodyRegions.Freckles, "mole_tear", "눈물점");
            S(BodyRegions.Freckles, "mole_mouth", "입가 점");

            S(BodyRegions.Marks, "marks_none", "없음");
            S(BodyRegions.Marks, "serial", "일련번호");
            S(BodyRegions.Marks, "tattoo", "하트 문신");
            S(BodyRegions.Marks, "scar", "흉터");
            S(BodyRegions.Marks, "crack", "금 간 자국");

            // ── 손톱 꾸밈 ─────────────────────────────
            O(BodyDatabase.NailPatterns, "solid", "단색");
            O(BodyDatabase.NailPatterns, "french", "끝만 칠하기");
            O(BodyDatabase.NailPatterns, "gradient", "그라데이션");
            O(BodyDatabase.NailPatterns, "half", "반반");
            O(BodyDatabase.NailPatterns, "dots", "물방울");
            O(BodyDatabase.NailPatterns, "stripe", "줄무늬");
            O(BodyDatabase.NailPatterns, "heart", "하트");
            O(BodyDatabase.NailPatterns, "star", "별");

            O(BodyDatabase.NailFinishes, "gloss", "유광");
            O(BodyDatabase.NailFinishes, "matte", "무광");
            O(BodyDatabase.NailFinishes, "glitter", "반짝이 가루");
            O(BodyDatabase.NailFinishes, "metal", "금속 광택");

            O(BodyDatabase.NailCharms, "", "없음");
            O(BodyDatabase.NailCharms, "gem", "보석");
            O(BodyDatabase.NailCharms, "pearl", "진주");
            O(BodyDatabase.NailCharms, "ribbon", "리본");
            O(BodyDatabase.NailCharms, "star", "별");
        }
    }
}
