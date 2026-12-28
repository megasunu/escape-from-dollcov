using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>도심지 중앙 공원의 이름난 자리들. 숲(<see cref="MapPlan.Groves"/>)을 더하기 전에 부른다: 줄지은 가로수가 먼저 자리를 잡아야 한다.</summary>
    static class ParkKit
    {
        static void Name(MapPlan m, string t, float x, float z) => m.Labels.Add(new PlanLabel(t, x, z));
        static void Lamp(MapPlan m, params float[] xz) { for (int i = 0; i + 1 < xz.Length; i += 2) m.Lamps.Add(new PlanPoint(xz[i], xz[i + 1])); }
        /// <summary>정해진 자리에 나무 한 그루.</summary>
        static void Tree(MapPlan m, float x, float z) => m.Groves.Add(new PlanGrove(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.2f, 1));

        /// <summary>가로수 산책로: 큰 나무 두 줄 사이로 난 넓은 길 (10 × 59m). 가운데 줄에 시인의 조각상과 꽃밭이 번갈아 선다. (x, z) 는 남쪽 끝의 가운데.</summary>
        internal static void ElmWalk(MapPlan m, float x, float z)
        {
            Pad(m, x - 5, z, x + 5, z + 59);
            Mark(m, MarkLook.Tile, x - 1.8f, z + 1, x + 1.8f, z + 58);
            foreach (float s in new[] { -1f, 1f }) Mark(m, MarkLook.Dark, x + s * 4.6f - 0.12f, z + 0.4f, x + s * 4.6f + 0.12f, z + 58.6f);
            for (int i = 0; i < 6; i++)
            {
                float at = z + 5 + i * 9;
                Put(m, PlanProp.Bench, 270, x - 6.2f, at); Put(m, PlanProp.Bench, 90, x + 6.2f, at);   // 양쪽 모두 길을 바라본다
                if (i % 2 == 0) Put(m, PlanProp.Statue, i == 2 ? 180 : 0, x, at); else Put(m, PlanProp.GardenBed, 90, x, at);
                if (i < 5) Lamp(m, x + (i % 2 == 0 ? -6 : 6), at + 4.5f);
            }
            for (int i = 0; i < 9; i++) { Tree(m, x - 9.6f, z + 4 + i * 6.4f); Tree(m, x + 9.6f, z + 4 + i * 6.4f); }
            // 초상화 그리던 자리, 장기 두는 인형들, 헌책 수레. 남쪽 들머리에는 막다 만 모래주머니
            Put(m, PlanProp.Stall, 90, x + 3.6f, z + 19); Put(m, PlanProp.Screen, 90, x + 4.2f, z + 22.4f); Put(m, PlanProp.Mannequin, 250, x + 3, z + 24.4f);
            Put(m, PlanProp.Table, 0, x - 3.4f, z + 28); Put(m, PlanProp.Mannequin, 180, x - 3.4f, z + 29.3f); Put(m, PlanProp.Mannequin, 0, x - 3.4f, z + 26.7f);
            Put(m, PlanProp.Bookshelf, 90, x + 4.1f, z + 37); Put(m, PlanProp.Boxes, 15, x + 3.8f, z + 39.4f); Put(m, PlanProp.Barrier, 65, x - 3, z + 45);
            Put(m, PlanProp.Sandbags, 0, x - 3.4f, z + 1.6f, x + 3.4f, z + 1.6f);
            Loot(m, ContainerKind.Junk, x + 3.8f, z + 34.8f, 0.7f); Loot(m, ContainerKind.Medical, x - 3.8f, z + 13.4f, 0.5f); Foe(m, x - 2.6f, z + 36, x + 2.8f, z + 11);
            Name(m, "가로수 산책로", x, z + 26);
        }

        /// <summary>분수 광장: 소원 비는 분수와 양옆의 둥근 꽃밭, 호수로 내려서는 물가 자리 (38 × 13m, 물가 쪽으로 4m 더). (x, z) 는 분수.</summary>
        internal static void FountainPlaza(MapPlan m, float x, float z)
        {
            Pad(m, x - 19, z - 6.5f, x + 19, z + 6.5f); Pad(m, x - 11, z + 6.5f, x + 11, z + 10.3f);
            Mark(m, MarkLook.Tile, x - 6.8f, z - 6, x + 6.8f, z + 6); Outline(m, MarkLook.Dark, x - 6.8f, z - 6, x + 6.8f, z + 6, 0.16f);
            Put(m, PlanProp.Fountain, 0, x, z);
            foreach (float s in new[] { -1f, 1f })
            {
                float c = x + s * 12.5f;
                Mark(m, MarkLook.Turf, c - 4.4f, z - 4.4f, c + 4.4f, z + 4.4f);
                Put(m, PlanProp.Statue, s < 0f ? 90 : 270, c, z); Put(m, PlanProp.GardenBed, 0, c, z - 2.6f, c, z + 2.6f);
                Put(m, PlanProp.Pillar, 0, x + s * 17.6f, z - 5, x + s * 17.6f, z + 5); Lamp(m, x + s * 18.2f, z);
                Put(m, PlanProp.Bench, s < 0f ? 270 : 90, x + s * 5.8f, z - 2.4f, x + s * 5.8f, z + 2.4f);
                Put(m, PlanProp.StoneLantern, 0, x + s * 6, z - 5.2f, x + s * 6, z + 5.2f);
                Put(m, PlanProp.GardenWall, 0, x + s * 8.6f, z + 9.9f, x + s * 4.5f, z + 9.9f);   // 물가의 돌난간: 가운데는 트여 있다
            }
            // 소원을 비는 인형들: 저마다 분수를 바라본다
            Put(m, PlanProp.Mannequin, 60, x - 2.6f, z - 1.6f); Put(m, PlanProp.Mannequin, 115, x - 2.7f, z + 1.2f); Put(m, PlanProp.Mannequin, 300, x + 2.6f, z - 1.4f); Put(m, PlanProp.Mannequin, 200, x + 0.8f, z + 2.7f);
            Put(m, PlanProp.Stall, 90, x - 9.6f, z + 7.6f); Put(m, PlanProp.PicnicTable, 0, x + 8.6f, z + 8); Put(m, PlanProp.Sandbags, 0, x + 1.4f, z + 8);
            Loot(m, ContainerKind.Junk, x + 5.6f, z + 8.4f, 0.7f); Loot(m, ContainerKind.Weapons, x - 5.8f, z + 8, 0.5f); Foe(m, x - 8, z - 4.6f, x - 3, z + 7);
            Name(m, "분수 광장", x, z);
        }

        /// <summary>모형 배 연못: 둥근 못과 북쪽의 배 빌려주던 자리. 24 × 25m, (x, z) 는 못의 가운데.</summary>
        internal static void ModelPond(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 12, z - 11, x + 12, z + 13)); Lake(m, x, z, 20, 15, 198);
            Pad(m, x - 9, z + 8, x + 9, z + 12.4f); Pad(m, x + 9, z + 9, x + 15, z + 11.8f); Mark(m, MarkLook.Tile, x - 8.6f, z + 8.4f, x + 8.6f, z + 12);
            Put(m, PlanProp.Stall, 0, x - 6.4f, z + 11); Put(m, PlanProp.Shelf, 0, x - 2.8f, z + 11.6f); Put(m, PlanProp.Bench, 0, x + 5.4f, z + 11.6f);
            Put(m, PlanProp.Mannequin, 0, x + 1.6f, z + 8.8f, x + 2.6f, z + 8.7f); Put(m, PlanProp.Crib, 0, x + 4.2f, z + 8.9f);   // 유모차를 세워 두고 못을 보는 인형들
            Put(m, PlanProp.Bench, 180, x - 3, z - 9.4f, x + 3, z - 9.4f); Put(m, PlanProp.Statue, 30, x - 9.6f, z - 8.4f); Put(m, PlanProp.Planter, 0, x, z - 9.4f);
            foreach (float s in new[] { -1f, 1f }) Put(m, PlanProp.StoneLantern, 0, x + s * 9.8f, z + 7);
            Lamp(m, x + 8.4f, z + 9); Loot(m, ContainerKind.Junk, x - 0.4f, z + 11.6f, 0.7f); Foe(m, x - 4, z + 9);
            Name(m, "모형 배 연못", x, z + 10);
        }

        /// <summary>북쪽 정원 (동쪽 순환로와 이어진다): 생울타리를 두른 분수 뜰. 서쪽은 조각상을 둘러싼 꽃밭, 동쪽은 찻자리 정자. 46 × 28m, (x, z) 는 분수.</summary>
        internal static void WalledGarden(MapPlan m, float x, float z)
        {
            Pad(m, x - 23, z - 14, x + 23, z + 14); Pad(m, x + 23, z - 2.4f, x + 27, z + 2.4f); Put(m, PlanProp.Fountain, 0, x, z);
            foreach (float t in new[] { -10f, 10f }) Put(m, PlanProp.Hedge, 0, x - 17, z + t, x - 11, z + t, x + 11, z + t, x + 17, z + t);
            Put(m, PlanProp.Hedge, 90, x - 20, z - 5, x - 20, z + 5, x + 20, z - 5, x + 20, z + 5);
            Mark(m, MarkLook.Tile, x - 5.4f, z - 5.4f, x + 5.4f, z + 5.4f); Outline(m, MarkLook.Dark, x - 5.4f, z - 5.4f, x + 5.4f, z + 5.4f, 0.14f);
            foreach (float s in new[] { -1f, 1f })
            {
                Mark(m, MarkLook.Turf, x + s * 12.5f - 5.6f, z - 7, x + s * 12.5f + 5.6f, z + 7);
                Put(m, PlanProp.Bench, s < 0f ? 270 : 90, x + s * 4.6f, z); Put(m, PlanProp.StoneLantern, 0, x + s * 4.8f, z - 4.8f, x + s * 4.8f, z + 4.8f);
                Lamp(m, x + s * 21.8f, z + s * 12.6f);
            }
            float w = x - 12.5f, e = x + 12.5f;
            Put(m, PlanProp.Statue, 90, w, z); Put(m, PlanProp.GardenBed, 0, w, z - 3, w, z + 3, w, z - 5.4f, w, z + 5.4f); Put(m, PlanProp.GardenBed, 90, w - 3.6f, z, w + 3.6f, z);
            Put(m, PlanProp.Gazebo, 0, e, z); for (int i = 0; i < 6; i++) { double a = Math.PI * (i / 3.0 + 1 / 6.0); Put(m, PlanProp.CanopyPost, 0, e + 3.1f * (float)Math.Cos(a), z + 3.1f * (float)Math.Sin(a)); }
            Put(m, PlanProp.Table, 0, e, z); Put(m, PlanProp.Mannequin, 90, e - 1.3f, z); Put(m, PlanProp.Mannequin, 270, e + 1.3f, z); Put(m, PlanProp.GardenBed, 0, e, z - 5.6f, e, z + 5.6f);
            Loot(m, ContainerKind.Medical, e, z + 1.6f, 0.7f); Loot(m, ContainerKind.Junk, w - 4.6f, z - 4.6f, 0.6f); Foe(m, x, z - 7.4f, e - 4.6f, z + 3.6f);
            Name(m, "정원", x, z + 7);
        }

        /// <summary>서남 원형 광장: 조각상을 도는 둥근 잔디와 손님 기다리던 자리. 20 × 16m, (x, z) 는 조각상.</summary>
        internal static void CirclePlaza(MapPlan m, float x, float z)
        {
            Pad(m, x - 11, z - 8, x + 9, z + 8); Mark(m, MarkLook.Turf, x - 4.4f, z - 4.4f, x + 4.4f, z + 4.4f);
            Put(m, PlanProp.Statue, 0, x, z); Put(m, PlanProp.GardenBed, 0, x, z - 2.6f, x, z + 2.6f);
            Put(m, PlanProp.Bench, 180, x, z - 6); Put(m, PlanProp.Bench, 0, x, z + 6); Put(m, PlanProp.Bench, 270, x - 6, z); Put(m, PlanProp.Bench, 90, x + 6, z);
            Put(m, PlanProp.BikeRack, 0, x - 8.6f, z + 6); Put(m, PlanProp.Stall, 0, x + 6, z + 6.4f); Put(m, PlanProp.PhoneBooth, 0, x + 8, z - 6.8f); Put(m, PlanProp.Barrier, 20, x - 5.6f, z - 5.6f);
            Lamp(m, x - 10, z - 7, x + 8.2f, z + 3.6f); Loot(m, ContainerKind.Junk, x + 3.2f, z + 6.8f, 0.6f); Foe(m, x + 5.4f, z - 4.4f);
        }
    }
}
