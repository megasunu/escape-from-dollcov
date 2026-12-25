using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Data
{
    /// <summary>기본 상인과 판매 목록. 물건 목록이 먼저 등록되어 있어야 한다.</summary>
    public static class BaseTraders
    {
        public static void Register()
        {
            TraderDatabase.Register(Mira());
            TraderDatabase.Register(Kasha());
        }

        /// <summary>보급상: 의료품, 음식, 방어구, 가방, 재료.</summary>
        static Trader Mira()
        {
            var t = new Trader
            {
                Id = "mira", Name = "보급상 미라", Specialty = "의료품 · 음식 · 방어구 · 가방 · 재료",
                Greeting = "살아서 돌아왔네? 필요한 거 있으면 말해.", BuyRate = 0.55f,
            };
            t.CategoryRates[ItemCategory.Medical] = 0.6f;
            t.CategoryRates[ItemCategory.Food] = 0.6f;
            t.CategoryRates[ItemCategory.Weapon] = 0.45f;
            t.CategoryRates[ItemCategory.Attachment] = 0.45f;
            t.CategoryRates[ItemCategory.Melee] = 0.45f;
            t.Offer("wpn_hg_t1");
            t.Offer("mel_kitchen", 1, 1.2f);
            t.Offer("mel_bat", 1, 1.3f, 2);
            t.Offer("ammo_9", 30);
            t.Offer("food_bar", 1, 1.3f);
            t.Offer("drink_water", 1, 1.3f);
            t.Offer("drink_soda", 1, 1.3f);
            t.Offer("food_can", 1, 1.3f, 2);
            t.Offer("med_bandage");
            t.Offer("med_tourniquet");
            t.Offer("med_splint");
            t.Offer("med_kit");
            t.Offer("med_painkiller", 1, 1.25f, 2);
            t.Offer("med_surgery", 1, 1.4f, 5, 2);
            t.Offer("arm_head_t1", 1, 1.25f, 2);
            t.Offer("arm_head_t2", 1, 1.3f, 3);
            t.Offer("arm_head_t3", 1, 1.4f, 5, 2);
            t.Offer("arm_body_t1");
            t.Offer("arm_body_t2", 1, 1.4f, 4, 2);
            t.Offer("arm_body_t3", 1, 1.55f, 7, 3);
            t.Offer("arm_feet_t1", 1, 1.25f);
            t.Offer("arm_feet_t2", 1, 1.3f, 3);
            t.Offer("arm_feet_t3", 1, 1.4f, 5, 2);
            t.Offer("bag_small");
            t.Offer("bag_tactical", 1, 1.25f, 2);
            t.Offer("mat_powder", 1, 1.4f, 2);
            // 천을 사서 붕대로 지어 되파는 것만으로 돈을 벌지 못하게 하는 웃돈 (재봉실 붕대 3개 값보다 비쌈)
            t.Offer("mat_cloth", 2, 1.8f);
            t.Offer("mat_chem", 1, 1.5f, 3, 2);
            t.Offer("mat_battery", 1, 1.5f, 4, 3);
            t.Offer("key_cache", 1, 1.6f, 3, 2);
            return t;
        }

        /// <summary>총포상: 무기, 근접 무기, 탄, 부착물, 수류탄.</summary>
        static Trader Kasha()
        {
            var t = new Trader
            {
                Id = "kasha", Name = "총포상 카샤", Specialty = "무기 · 근접 무기 · 탄 · 부착물 · 수류탄",
                Greeting = "총은 거짓말을 안 해. 돈만 제대로 내면 나도 안 하지.", BuyRate = 0.4f,
            };
            t.CategoryRates[ItemCategory.Weapon] = 0.62f;
            t.CategoryRates[ItemCategory.Ammo] = 0.6f;
            t.CategoryRates[ItemCategory.Attachment] = 0.62f;
            t.CategoryRates[ItemCategory.Throwable] = 0.6f;
            t.CategoryRates[ItemCategory.Valuable] = 0.5f;
            t.CategoryRates[ItemCategory.Melee] = 0.6f;
            t.Offer("wpn_hg_t1", 1, 1.2f);
            t.Offer("wpn_smg_t2");
            t.Offer("wpn_hg_t2", 1, 1.25f, 2);
            t.Offer("wpn_ar_t1", 1, 1.35f, 3, 2);
            t.Offer("wpn_sr_t2", 1, 1.45f, 5, 2);
            t.Offer("wpn_mg_t2", 1, 1.6f, 8, 3);
            t.Offer("wpn_sg_t2", 1, 1.25f, 2);
            t.Offer("wpn_ar_t2", 1, 1.4f, 3, 2);
            t.Offer("wpn_dmr_t2", 1, 1.5f, 6, 3);
            t.Offer("ammo_9", 30, 1.2f);
            t.Offer("ammo_12g", 10, 1.25f, 2);
            t.Offer("ammo_556", 30, 1.25f, 3);
            t.Offer("ammo_762", 10, 1.3f, 5, 2);
            t.Offer("ammo_12g_slug", 10, 1.3f, 2, 2);
            t.Offer("ammo_9_ap", 30, 1.35f, 3, 2);
            t.Offer("ammo_556_ap", 30, 1.4f, 5, 3);
            t.Offer("ammo_762_ap", 10, 1.5f, 7, 3);
            // 고철탄은 싸게 많이, 특수탄(관통·예광·작열·냉각)은 일반탄과 철갑탄 사이에 연다
            t.Offer("ammo_9_scrap", 30, 1.1f);
            t.Offer("ammo_556_scrap", 30, 1.1f, 2);
            t.Offer("ammo_762_scrap", 10, 1.15f, 3);
            foreach (var (cal, lv, ll) in new[] { ("9", 2, 1), ("556", 4, 2), ("762", 5, 2) })
            {
                int cnt = cal == "762" ? 10 : 30;
                t.Offer("ammo_" + cal + "_tracer", cnt, 1.3f, lv, ll);
                t.Offer("ammo_" + cal + "_pierce", cnt, 1.35f, lv + 1, ll);
                t.Offer("ammo_" + cal + "_cold", cnt, 1.35f, lv + 1, ll + 1);
                t.Offer("ammo_" + cal + "_hot", cnt, 1.4f, lv + 2, ll + 1);
            }
            t.Offer("thr_frag", 1, 1.3f, 2);
            t.Offer("thr_smoke", 1, 1.3f, 2);
            t.Offer("thr_flash", 1, 1.3f, 3);
            t.Offer("att_comp", 1, 1.3f, 2);
            t.Offer("att_flash", 1, 1.3f, 2);
            t.Offer("att_choke", 1, 1.3f, 2);
            t.Offer("att_duckbill", 1, 1.3f, 3);
            t.Offer("att_iron", 1, 1.25f);
            t.Offer("att_dot", 1, 1.3f, 2);
            t.Offer("att_holo", 1, 1.3f, 3);
            t.Offer("att_scope2", 1, 1.35f, 4, 2);
            t.Offer("att_suppressor", 1, 1.4f, 4, 2);
            t.Offer("att_mag", 1, 1.35f, 4, 2);
            t.Offer("att_scope", 1, 1.4f, 5, 2);
            t.Offer("att_scope8", 1, 1.5f, 7, 3);
            t.Offer("att_scope16", 1, 1.6f, 9, 3);
            // 부착물에는 등급이 없어 값과 해금 단계는 쓰임새로만 나눈다
            t.Offer("att_stock_fold", 1, 1.3f, 2);
            t.Offer("att_stock_fixed", 1, 1.3f, 2);
            t.Offer("att_stock_cheek", 1, 1.35f, 4, 2);
            t.Offer("att_mag_quick", 1, 1.3f, 3);
            t.Offer("att_mag_drum", 1, 1.45f, 6, 3);
            t.Offer("att_grip_rubber", 1, 1.25f);
            t.Offer("att_grip_slim", 1, 1.25f);
            t.Offer("att_barrel_short", 1, 1.3f, 3);
            t.Offer("att_barrel_long", 1, 1.35f, 4, 2);
            t.Offer("att_hg_short", 1, 1.25f, 2);
            t.Offer("att_hg_std", 1, 1.3f, 3);
            t.Offer("att_hg_long", 1, 1.35f, 4, 2);
            t.Offer("att_fg_vert", 1, 1.3f, 2);
            t.Offer("att_fg_angle", 1, 1.3f, 2);
            t.Offer("att_laser", 1, 1.3f, 3);
            t.Offer("att_light", 1, 1.3f, 2);
            t.Offer("att_bipod", 1, 1.35f, 4, 2);
            t.Offer("att_ushotgun", 1, 1.45f, 6, 3);
            t.Offer("att_ugl", 1, 1.5f, 8, 3);
            t.Offer("ammo_40", 2, 1.5f, 8, 3);
            // 근접 무기 (투핸디드소드는 팔지 않는다: 인형사에게서만 얻는다)
            t.Offer("mel_dagger", 1, 1.3f, 2);
            t.Offer("mel_knuckle", 1, 1.3f, 2);
            t.Offer("mel_combat", 1, 1.35f, 3);
            t.Offer("mel_rose", 1, 1.5f, 6, 3);
            t.Offer("mel_katana", 1, 1.5f, 7, 3);
            return t;
        }
    }
}
