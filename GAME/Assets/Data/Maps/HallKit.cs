using System;
using System.Collections.Generic;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using K = Dollcov.Core.Progress.PlanProp;

namespace Dollcov.Data
{
    /// <summary>
    /// 안이 휑한 큰 건물(130제곱미터 넘는 것)을 쓰임새에 맞게 꾸민다: 고치다 만 차, 임시 잠자리, 인형을 모아 둔 구석처럼 이야기가 있는 작은 무리를
    /// 먼저 놓고, 남은 벽에 어울리는 가구를 띄엄띄엄 붙인다. 설계도의 맨 끝에서 부르므로 앞서 놓은 것은 움직이지 않는다.
    /// 문에서 가운데로 난 길, 문 앞, 상자, 적과 정예의 자리는 비우고, 놓고 나서 걸어서 못 가는 구석이 생기면 그 자리는 버린다.
    /// </summary>
    static class HallKit
    {
        /// <summary>손대는 건물: 가구가 제곱미터당 이 수보다 적은 것. Want 는 채우는 목표다.</summary>
        const float Bare = 0.072f, Want = 0.09f;

        readonly struct Part
        {
            public readonly K Kind; public readonly float Yaw, X, Z;
            public Part(K kind, float yaw, float x, float z) { Kind = kind; Yaw = yaw; X = x; Z = z; }
        }

        /// <summary>작은 무리 하나. 벽에 붙는 것은 z = 0 이 벽이고 방은 -z 쪽, 아니면 (0, 0) 둘레에 놓고 사방을 비운다.</summary>
        sealed class Nook
        {
            public bool Free; public Part[] Parts; public MarkLook? Mat;
            public float X0 = 99f, Z0 = 99f, X1 = -99f, Z1 = -99f;
            /// <summary>무리 밑에 깔개를 깐다.</summary>
            public Nook On(MarkLook look) { Mat = look; return this; }
        }

        static Part T(K kind, float yaw, float x, float z) => new Part(kind, yaw, x, z);

        static Nook Make(bool free, List<Part> l)
        {
            var n = new Nook { Free = free, Parts = l.ToArray() };
            foreach (var p in l)
            {
                var (rx, rz) = Half(p.Kind, p.Yaw);
                n.X0 = Math.Min(n.X0, p.X - rx); n.X1 = Math.Max(n.X1, p.X + rx); n.Z0 = Math.Min(n.Z0, p.Z - rz); n.Z1 = Math.Max(n.Z1, p.Z + rz);
            }
            if (!free) n.Z1 = 0f;
            return n;
        }

        /// <summary>한가운데에 따로 놓는 무리.</summary>
        static Nook Isle(params Part[] parts) => Make(true, new List<Part>(parts));
        /// <summary>벽에 붙는 무리 (x 는 왼쪽 끝이 0).</summary>
        static Nook Side(params Part[] parts) => Make(false, new List<Part>(parts));
        /// <summary>등을 벽에 대고 나란히 선 한 줄.</summary>
        static Nook Line(params K[] kinds) => Ahead(kinds);
        /// <summary>벽의 한 줄과 그 앞에 놓은 것.</summary>
        static Nook Ahead(K[] kinds, params Part[] front)
        {
            var l = new List<Part>();
            float at = 0f;
            foreach (var k in kinds)
            {
                var (w, _, d) = PlanItem.SizeOf(k);
                // 침대는 길게 벽에 붙인다
                bool lie = k == K.Bed || k == K.BunkBed;
                l.Add(lie ? T(k, 90, at + d * 0.5f, -w * 0.5f - 0.02f) : T(k, 0, at + w * 0.5f, -d * 0.5f - 0.02f));
                at += (lie ? d : w) + 0.12f;
            }
            l.AddRange(front);
            return Make(false, l);
        }
        static K[] Of(params K[] kinds) => kinds;

        /// <summary>돌려 놓은 물건을 감싸는 네모의 반쪽 크기.</summary>
        static (float rx, float rz) Half(K kind, float yaw)
        {
            var (w, _, d) = PlanItem.SizeOf(kind);
            double a = yaw * Math.PI / 180.0, c = Math.Abs(Math.Cos(a)), s = Math.Abs(Math.Sin(a));
            return ((float)(w * c + d * s) * 0.5f, (float)(w * s + d * c) * 0.5f);
        }

        // ── 어디에나 어울리는 무리 ──

        static readonly Nook
            Nap = Line(K.Bed, K.Boxes, K.Television),                                                        // 쪽잠 자던 자리
            Hideout = Ahead(Of(K.BunkBed, K.Boxes), T(K.Sandbags, 0, 1.6f, -2.75f)),                          // 모래주머니 뒤의 잠자리
            Refuge = Side(T(K.Tent, 90, 1.8f, -1.4f), T(K.Boxes, 8, 4.3f, -0.75f), T(K.Mannequin, 30, 4.2f, -2.1f)).On(MarkLook.Dark),   // 집 잃은 인형의 천막
            DollCircle = Ahead(Of(K.DollRack), T(K.StoneLantern, 0, 1.2f, -2.5f), T(K.Mannequin, 270, 0.1f, -2.6f), T(K.Mannequin, 90, 2.3f, -2.6f), T(K.Mannequin, 180, 1.2f, -3.7f)),   // 등불 둘레에 모여 앉힌 인형들
            DollLine = Line(K.Mannequin, K.Mannequin, K.DollRack, K.Mannequin),                               // 줄 세워 둔 인형
            DollHeap = Side(T(K.DollPile, 0, 1.95f, -1.65f), T(K.Boxes, 12, 4.8f, -0.8f), T(K.Mannequin, 300, 4.5f, -2.3f)),             // 버리려고 쌓아 둔 인형
            Nurse = Ahead(Of(K.Bed, K.Sink), T(K.Screen, 0, 1.1f, -1.75f), T(K.Wheelchair, 200, 2.9f, -1.5f)),                           // 다친 이를 눕히던 자리
            Meal = Side(T(K.Fridge, 0, 0.42f, -0.37f), T(K.Kitchen, 0, 2.15f, -0.37f), T(K.Table, 0, 1.6f, -2.5f), T(K.Bench, 180, 1.6f, -3.6f)),   // 끼니를 때우던 자리
            Guard = Ahead(Of(K.Desk, K.Locker, K.Vending)),                                                   // 당번의 책상
            Cards = Side(T(K.Bench, 0, 1.25f, -0.32f), T(K.Table, 10, 1.25f, -1.55f), T(K.Vending, 0, 3.2f, -0.45f)),                    // 카드 치던 탁자
            Barricade = Isle(T(K.Sandbags, 0, 0, 0.9f), T(K.Sandbags, 90, -1.8f, -0.2f), T(K.Boxes, 15, 1.3f, -0.4f)),                   // 한복판의 엄폐물
            Pair = Isle(T(K.Table, 0, 0, 0), T(K.Mannequin, 270, -1.15f, 0), T(K.Mannequin, 90, 1.15f, 0)),    // 마주 앉힌 두 인형
            MiniCamp = Isle(T(K.Bed, 90, 0, 0.5f), T(K.Boxes, 10, 1.85f, 0.4f), T(K.StoneLantern, 0, -0.3f, -0.55f)).On(MarkLook.Dark);    // 등불 곁의 잠자리

        // ── 차고와 정비소 ──

        static readonly Nook
            FixCar = Isle(T(K.Car, 96, 0, 0), T(K.Workbench, 0, -0.5f, 1.95f), T(K.Boxes, 12, 1.5f, 2f), T(K.PalletStack, 8, 3.2f, 0.3f), T(K.CableReel, 70, -3.1f, 0.5f)),   // 고치다 만 차
            Stripped = Side(T(K.Car, 90, 2.3f, -1.2f), T(K.PalletStack, 5, 5.3f, -0.8f), T(K.PalletStack, 340, 5.4f, -2.4f), T(K.Mannequin, 200, 2f, -2.7f)),              // 뜯긴 차와 떼어 낸 바퀴
            CarHome = Side(T(K.Car, 90, 2.3f, -1.1f), T(K.Bed, 0, 5.2f, -1.15f), T(K.StoneLantern, 0, 3.4f, -2.6f), T(K.Bench, 180, 1.5f, -2.5f)).On(MarkLook.Dark),        // 차에 살림을 차린 자리
            Tools = Line(K.Workbench, K.Locker, K.CableReel),
            Tyres = Ahead(Of(K.PalletStack, K.PalletStack, K.Boxes)),
            Lift = Isle(T(K.Forklift, 12, 0, 0), T(K.PalletStack, 12, -0.3f, 2.3f), T(K.PalletStack, 0, 1.7f, 1.6f), T(K.Boxes, 30, -1.9f, 1.5f)),                       // 짐을 들다 선 지게차
            Engine = Isle(T(K.Generator, 0, 0, 0), T(K.Workbench, 90, 1.85f, 0), T(K.CableReel, 30, -1.9f, 0.3f), T(K.Mannequin, 0, 0.2f, 1.1f)),                          // 뜯어 놓은 기관
            Charge = Line(K.PowerBox, K.Generator, K.CableReel);

        static readonly Nook
            Hoses = Line(K.CableReel, K.CableReel, K.Locker, K.Bench),                                        // 말아 둔 소방 호스
            Suits = Line(K.Locker, K.Mannequin, K.Mannequin, K.Mannequin, K.Locker),                          // 방화복을 입혀 둔 인형들
            OnCall = Line(K.BunkBed, K.BunkBed, K.GrandClock, K.Locker),                                      // 대기조의 침상
            Lost = Ahead(Of(K.DollRack, K.Boxes, K.Desk)),                                                    // 두고 내린 물건
            Waiting = Side(T(K.Bench, 0, 1.25f, -0.32f), T(K.Bench, 0, 3.8f, -0.32f), T(K.LuggageCart, 90, 1.7f, -2.7f), T(K.Mannequin, 0, 4f, -1.3f), T(K.Mannequin, 20, 3.1f, -1.3f)),   // 오지 않을 차를 기다리는 인형들
            SledBay = Side(T(K.Snowmobile, 0, 0.6f, -1.4f), T(K.Snowmobile, 352, 2.2f, -1.5f), T(K.Workbench, 0, 4.1f, -0.45f), T(K.Boxes, 10, 4.2f, -1.8f)),
            Salt = Side(T(K.Boxes, 0, 0.65f, -0.65f), T(K.PalletStack, 0, 2.1f, -0.7f), T(K.PalletStack, 0, 3.55f, -0.7f), T(K.Wheelchair, 150, 1.4f, -2.2f)),
            Ammo = Line(K.PalletStack, K.PalletStack, K.Boxes, K.Locker),
            Briefing = Side(T(K.Screen, 0, 1.3f, -0.25f), T(K.Desk, 180, 1.3f, -1.5f), T(K.Bench, 180, 1.3f, -2.9f), T(K.Mannequin, 0, 3.2f, -0.6f)),                         // 작전을 설명하던 자리
            Wing = Isle(T(K.Workbench, 0, -1.3f, 0.9f), T(K.PipeStack, 90, 0, -1.2f), T(K.CableReel, 15, 1.1f, 1.1f), T(K.Mannequin, 60, 2.4f, 1)),                          // 부품을 펼쳐 놓은 자리
            Cargo = Isle(T(K.LuggageCart, 90, -1.7f, 0), T(K.LuggageCart, 84, 1.7f, 0.1f), T(K.Boxes, 15, 0.1f, 1.7f), T(K.Boxes, 40, 4.3f, 0.6f));

        // ── 창고와 헛간 ──

        static readonly Nook
            Ledger = Ahead(Of(K.Desk, K.Bookshelf, K.Boxes)),                                                 // 장부 적던 자리
            Spill = Side(T(K.Shelf, 0, 1.25f, -0.35f), T(K.Boxes, 25, 3.9f, -0.95f), T(K.Boxes, 65, 2.5f, -1.8f), T(K.PalletStack, 0, 0.8f, -1.75f)),                      // 무너진 짐
            Sorting = Isle(T(K.Table, 0, -0.8f, 0), T(K.Table, 0, 0.75f, 0), T(K.Boxes, 10, -2.2f, 0.2f), T(K.Mannequin, 0, 0, 1.15f), T(K.DollRack, 90, 2.1f, 0)),      // 인형을 고르던 탁자
            Burrow = Side(T(K.Boxes, 0, 0.65f, -0.65f), T(K.Bed, 0, 1.9f, -1.1f), T(K.Shelf, 90, 2.9f, -1.3f), T(K.StoneLantern, 0, 0.6f, -1.9f)).On(MarkLook.Dark),       // 짐 뒤에 숨긴 잠자리
            Hay = Side(T(K.HayBale, 0, 0.85f, -0.75f), T(K.HayBale, 0, 2.55f, -0.75f), T(K.HayBale, 14, 1.5f, -2.5f)),
            HayPile = Isle(T(K.HayBale, 0, -1.3f, 0.1f), T(K.HayBale, 82, 0.4f, 0), T(K.Mannequin, 60, 1.7f, 0)),
            HayBed = Side(T(K.HayBale, 0, 0.85f, -0.75f), T(K.HayBale, 90, 3.4f, -0.85f), T(K.Bed, 90, 1.2f, -2.1f), T(K.Mannequin, 200, 3.3f, -2.2f)).On(MarkLook.Dark), // 건초 사이의 잠자리
            Tack = Line(K.Workbench, K.Locker, K.Boxes, K.DollRack),
            Milk = Side(T(K.Table, 0, 0.75f, -0.75f), T(K.Sink, 0, 2.3f, -0.32f), T(K.Fridge, 0, 3.5f, -0.4f), T(K.Bench, 270, 0.5f, -2.9f)),
            Tanner = Side(T(K.SewingTable, 0, 0.75f, -0.42f), T(K.ClothesLine, 0, 2.1f, -1.9f), T(K.Workbench, 0, 2.7f, -0.47f), T(K.Mannequin, 0, 4.2f, -0.5f)),          // 가죽을 널어 말리던 자리
            TractorFix = Isle(T(K.Tractor, 82, 0, 0), T(K.Workbench, 0, 0.1f, 1.75f), T(K.PalletStack, 0, 2.8f, 0.3f), T(K.HayBale, 20, -3, 0.7f)),                         // 고치다 만 경운기
            Logs = Side(T(K.LogPile, 0, 2.05f, -0.95f), T(K.Workbench, 0, 5.3f, -0.47f), T(K.Boxes, 20, 5, -1.9f));

        // ── 공장과 기계실 ──

        static readonly Nook
            Reject = Isle(T(K.DollPile, 20, 0, 0), T(K.Screen, 90, 2.6f, 0), T(K.Boxes, 15, -3.1f, 0.5f), T(K.Mannequin, 120, -2.7f, -1.1f)),                               // 퇴짜 맞은 인형 더미
            Inspect = Side(T(K.Table, 0, 0.75f, -0.75f), T(K.Desk, 0, 2.4f, -0.45f), T(K.Mannequin, 0, 3.7f, -0.5f), T(K.Mannequin, 0, 4.5f, -0.5f), T(K.Mannequin, 10, 5.3f, -0.5f)),   // 검수를 기다리는 인형들
            Broken = Isle(T(K.Machine, 14, 0, 0), T(K.Workbench, 0, 0.3f, 1.75f), T(K.Boxes, 30, -2, 0.7f), T(K.CableReel, 0, 2.1f, 0.2f)),                                // 멈춘 기계를 고치던 자리
            Break = Side(T(K.Vending, 0, 0.6f, -0.45f), T(K.Bench, 0, 2.5f, -0.32f), T(K.Table, 0, 2.5f, -1.6f), T(K.Planter, 0, 4.2f, -0.4f)),                             // 쉬는 자리
            Packing = Side(T(K.Workbench, 0, 1.15f, -0.47f), T(K.Boxes, 0, 3, -0.65f), T(K.PalletStack, 0, 4.4f, -0.7f), T(K.Mannequin, 190, 1.4f, -1.5f)),                 // 짐을 꾸리던 자리
            Panel = Line(K.ServerRack, K.Desk, K.ServerRack, K.PowerBox),                                     // 계기판 앞의 당번
            Pipes = Side(T(K.PipeStack, 90, 3.05f, -1.65f), T(K.CableReel, 0, 7, -0.55f), T(K.Boxes, 15, 6.9f, -2)),
            Pump = Isle(T(K.Tank, 0, -1.5f, 0), T(K.Machine, 0, 1, 0.3f), T(K.Workbench, 90, 2.7f, 0), T(K.CableReel, 0, 1, -1.1f)),                                       // 통과 물 퍼 올리는 기계
            Fuel = Side(T(K.DollPile, 0, 1.95f, -1.65f), T(K.Machine, 0, 5.1f, -0.75f), T(K.Mannequin, 250, 4.7f, -2.3f)),                                                 // 땔감으로 쌓아 둔 인형
            Saw = Isle(T(K.LogPile, 0, 0, 0.9f), T(K.Workbench, 0, -1.2f, -0.8f), T(K.PalletStack, 0, 0.9f, -0.9f), T(K.Boxes, 10, 2.9f, 0.2f)),
            Clay = Side(T(K.Workbench, 0, 1.15f, -0.47f), T(K.DollRack, 0, 3.6f, -0.35f), T(K.Mannequin, 180, 1, -1.5f), T(K.PalletStack, 0, 3.4f, -1.9f));                // 굽기를 기다리는 인형들

        // ── 성당, 전시관, 온실, 시장, 역 ──

        static readonly Nook
            Vigil = Side(T(K.StoneLantern, 0, 0.6f, -0.5f), T(K.StoneLantern, 0, 1.9f, -0.5f), T(K.StoneLantern, 0, 3.2f, -0.5f), T(K.Mannequin, 180, 1.2f, -1.7f), T(K.Mannequin, 180, 2.6f, -1.7f)).On(MarkLook.Dark),   // 등불 앞에서 비는 인형들
            Ward = Line(K.Bed, K.Screen, K.Bed),                                                              // 피란민의 잠자리
            Confess = Line(K.Wardrobe, K.Screen, K.Wardrobe),                                                 // 고해소
            Choir = Side(T(K.Piano, 0, 0.85f, -0.4f), T(K.Bench, 0, 3, -0.32f), T(K.Mannequin, 0, 2.3f, -1.1f), T(K.Mannequin, 0, 3.6f, -1.1f)),                           // 노래하던 인형들
            Alms = Ahead(Of(K.Desk, K.Boxes, K.Boxes, K.Bookshelf)),                                          // 나눠 주던 옷과 먹을 것
            Crated = Isle(T(K.Statue, 0, 0, 0), T(K.Boxes, 8, 1.9f, 0.5f), T(K.Boxes, 30, -1.9f, -0.3f), T(K.PalletStack, 0, 0, 1.9f)),                                     // 빼돌리려고 싸던 석상
            Tour = Side(T(K.Aquarium, 0, 0.85f, -0.32f), T(K.Aquarium, 0, 2.6f, -0.32f), T(K.Mannequin, 180, 0.6f, -1.8f), T(K.Mannequin, 175, 1.6f, -2), T(K.Mannequin, 190, 2.7f, -1.8f)),   // 구경 온 인형들
            Easel = Side(T(K.Screen, 0, 1.05f, -0.2f), T(K.Mannequin, 180, 1, -1.5f), T(K.Table, 0, 2.9f, -0.8f), T(K.Bench, 0, 4.9f, -0.35f)),                             // 그림을 베끼던 자리
            Gifts = Ahead(Of(K.CashDesk, K.DollRack, K.Bookshelf)),
            Scholar = Side(T(K.Bookshelf, 0, 0.92f, -0.25f), T(K.Bookshelf, 0, 2.8f, -0.25f), T(K.Desk, 180, 1.9f, -1.9f), T(K.GrandClock, 0, 4.1f, -0.25f)),             // 밤새 연구하던 자리
            Potting = Side(T(K.Workbench, 0, 1.15f, -0.47f), T(K.Planter, 0, 2.7f, -0.4f), T(K.Planter, 0, 3.5f, -0.4f), T(K.Sink, 0, 4.7f, -0.32f)),
            Tea = Isle(T(K.Table, 0, 0, 0), T(K.Bench, 0, 0, 1.15f), T(K.Mannequin, 270, -1.2f, 0), T(K.Planter, 0, 1.2f, 0)),                                              // 꽃 사이의 찻자리
            Sprout = Ahead(Of(K.GardenBed, K.Planter, K.Planter)),
            Snack = Side(T(K.Stall, 0, 1.55f, -0.95f), T(K.Fridge, 0, 3.6f, -0.4f), T(K.Boxes, 15, 4.9f, -0.8f), T(K.Bench, 180, 1.5f, -2.9f)),
            Peddler = Isle(T(K.Table, 0, 0, 0), T(K.DollRack, 0, 0, 1.1f), T(K.Boxes, 12, 1.6f, 0), T(K.Mannequin, 270, -1.3f, 0)),
            Stock = Line(K.Boxes, K.Boxes, K.Shelf, K.Fridge),
            Stranded = Side(T(K.Bench, 0, 1.25f, -0.32f), T(K.Bed, 90, 3.7f, -0.55f), T(K.Boxes, 10, 5.5f, -0.75f), T(K.Mannequin, 0, 1, -1.1f)),                          // 비행기를 놓친 이들
            Baggage = Isle(T(K.LuggageCart, 90, 0, 0), T(K.Boxes, 10, 2.3f, 0.1f), T(K.Boxes, 35, -2.4f, 0.2f), T(K.Mannequin, 0, 0.5f, 1.2f));

        // ── 사람이 살던 곳과 병원 ──

        static readonly Nook
            Reading = Side(T(K.Bookshelf, 0, 0.92f, -0.25f), T(K.Sofa, 0, 3.05f, -0.48f), T(K.Planter, 0, 4.6f, -0.4f)),
            Parlor = Line(K.Sofa, K.GrandClock, K.Piano),
            Office = Ahead(Of(K.Desk, K.Bookshelf, K.Locker)),
            Filing = Line(K.Bookshelf, K.Locker, K.Boxes),
            Medic = Line(K.Shelf, K.Fridge, K.Sink, K.Desk),
            Beds = Side(T(K.Bed, 0, 0.55f, -1.1f), T(K.Screen, 90, 1.25f, -1.1f), T(K.Bed, 0, 1.95f, -1.1f), T(K.Wheelchair, 10, 3.1f, -0.7f)),
            Wash = Line(K.Washer, K.Washer, K.Sink, K.Boxes),
            Nursery = Side(T(K.Crib, 0, 0.7f, -0.45f), T(K.Crib, 0, 2.15f, -0.45f), T(K.DollRack, 0, 4.1f, -0.35f), T(K.Mannequin, 180, 1.4f, -1.7f)),                       // 아기 인형을 재우던 구석
            Dine = Line(K.Kitchen, K.Fridge, K.Kitchen),
            Supper = Isle(T(K.Table, 0, 0, 0), T(K.Bench, 0, 0, 1.15f), T(K.Bench, 180, 0, -1.15f)),
            Stage = Side(T(K.Television, 0, 0.85f, -0.3f), T(K.Mannequin, 0, 2.1f, -0.5f), T(K.Mannequin, 0, 2.9f, -0.5f), T(K.Piano, 0, 4.2f, -0.4f));

        /// <summary>쓰임새 하나: 건물 이름에 든 말, 어울리는 무리, 벽에 붙일 가구.</summary>
        sealed class Theme
        {
            public string[] Names; public Nook[] Nooks; public K[] Kit;
            public Theme(string names, Nook[] nooks, params K[] kit) { Names = names.Split(' '); Nooks = nooks; Kit = kit; }
        }

        /// <summary>앞에서부터 이름을 맞춰 본다.</summary>
        static readonly Theme[] s_Themes =
        {
            new Theme("소방", new[] { Suits, Hoses, OnCall, Cards, Nap, Tools, Charge, Meal, Nurse, Pair }, K.Locker, K.CableReel, K.Bench, K.Mannequin, K.PowerBox, K.Boxes, K.Television),
            new Theme("버스", new[] { Waiting, FixCar, Engine, Lost, Tyres, Tools, Nap, CarHome, DollCircle, Lift }, K.Locker, K.Bench, K.PalletStack, K.Vending, K.Workbench, K.CableReel, K.Boxes),
            new Theme("전차 무기고 요새", new[] { Briefing, Ammo, Hideout, Engine, Tools, Barricade, Nurse, OnCall, Meal, DollLine, Lift, Pair, MiniCamp }, K.Locker, K.Boxes, K.PalletStack, K.Workbench, K.CableReel, K.Generator),
            new Theme("제설", new[] { SledBay, Salt, Engine, Tools, OnCall, Meal, Lift, DollCircle }, K.Boxes, K.Locker, K.PalletStack, K.Workbench, K.CableReel, K.Generator),
            new Theme("격납고", new[] { Wing, Cargo, Engine, Tools, Briefing, OnCall, Refuge, DollCircle, Lift, Charge, Meal, Barricade }, K.Workbench, K.Locker, K.PalletStack, K.CableReel, K.Boxes, K.Generator, K.Bench, K.ServerRack),
            new Theme("정비창 가마실 공장 제련소 선광장 조선소 수리소 인쇄소 쇄석장 고철 압착장", new[] { Inspect, Broken, Reject, Break, Packing, Panel, Clay, Tools, Hideout, Lift, DollCircle, Pipes, Nap, Pair }, K.Workbench, K.Locker, K.PalletStack, K.Boxes, K.CableReel, K.ServerRack, K.PowerBox, K.DollRack),
            new Theme("제재소 목공소", new[] { Saw, Logs, Broken, Inspect, Break, Packing, Tools, DollCircle, Nap, Lift }, K.Workbench, K.PalletStack, K.Locker, K.Boxes, K.CableReel, K.PowerBox, K.DollRack),
            new Theme("차고 정비 주차장", new[] { FixCar, Stripped, CarHome, Tools, Tyres, Engine, Cards, Nap, DollCircle, Lift, Charge, Pair, MiniCamp }, K.Workbench, K.Locker, K.PalletStack, K.CableReel, K.Boxes, K.PowerBox, K.Vending),
            new Theme("보일러 발전 양수장 펌프장 정수장", new[] { Pump, Fuel, Panel, Pipes, Engine, Charge, Tools, Nap, Cards, DollCircle, Broken, Pair, MiniCamp }, K.PowerBox, K.ServerRack, K.Generator, K.CableReel, K.Locker, K.Workbench, K.Boxes, K.Machine),
            new Theme("헛간 마구간 곳간 가죽 곡물 농기구", new[] { Hay, HayPile, HayBed, MiniCamp, TractorFix, Tack, Milk, Tanner, DollCircle, Ledger, Logs }, K.Boxes, K.HayBale, K.Workbench, K.Shelf, K.PalletStack, K.Locker, K.DollRack),
            new Theme("온실", new[] { Potting, Tea, Sprout, Scholar, DollCircle, Nap, Pair, MiniCamp }, K.Planter, K.Workbench, K.Sink, K.Planter, K.Boxes, K.Bench),
            new Theme("창고", new[] { Spill, Burrow, Lift, Sorting, Ledger, Hideout, DollHeap, DollLine, Cards, Charge, Refuge }, K.PalletStack, K.Shelf, K.Boxes, K.DollRack, K.Locker, K.CableReel, K.Fridge),
            new Theme("성당 교회 예배당", new[] { Vigil, Ward, Confess, Choir, Alms, Nurse, DollCircle, Scholar }, K.Planter, K.Bookshelf, K.Bench, K.Wardrobe, K.GrandClock, K.Boxes, K.StoneLantern),
            new Theme("미술관 박물관 전시장 동물원 전망대 천문대", new[] { Tour, Crated, Easel, Gifts, Scholar, DollCircle, Guard, Hideout, Pair, MiniCamp }, K.Planter, K.Bookshelf, K.Aquarium, K.Bench, K.DollRack, K.GrandClock, K.Screen, K.Boxes),
            new Theme("시장 매점 잡화점 상가", new[] { Snack, Peddler, Stock, Nap, Gifts, DollCircle, Lost, Cards }, K.Shelf, K.Boxes, K.Fridge, K.DollRack, K.Vending, K.Mannequin, K.CashDesk),
            new Theme("청사", new[] { Stranded, Baggage, Lost, Cards, Refuge, Nurse, Guard, Barricade }, K.Vending, K.Planter, K.Bench, K.PhoneBooth, K.Boxes, K.Television, K.LuggageCart),
            new Theme("병원 기숙사 세탁동 연구소", new[] { Beds, Medic, Nurse, Wash, Scholar, Filing, Nursery, DollLine }, K.Shelf, K.Locker, K.Wheelchair, K.Sink, K.Planter, K.Boxes, K.Bookshelf, K.Bench),
            new Theme("유치원", new[] { Nursery, Stage, Reading, DollCircle, Wash }, K.DollRack, K.Crib, K.Bookshelf, K.Table, K.Planter, K.Television),
            new Theme("강당 회관 체육관 유희장 극장", new[] { Stage, Choir, Ward, Alms, Cards, Supper, DollCircle, Nurse }, K.Bench, K.Planter, K.Bookshelf, K.Television, K.Vending, K.GrandClock, K.Boxes),
            new Theme("식당 취사장", new[] { Dine, Supper, Meal, Stock, Cards, Nap }, K.Fridge, K.Shelf, K.Boxes, K.Sink, K.Planter, K.Bench),
            new Theme("관리동 관제동 은행 기지", new[] { Office, Filing, Panel, Guard, Nap, Cards, DollLine }, K.Bookshelf, K.Locker, K.Planter, K.Desk, K.Television, K.Boxes, K.Vending),
            new Theme("", new[] { Reading, Parlor, Office, Dine, Supper, Nap, Nursery, DollCircle }, K.Bookshelf, K.Planter, K.Wardrobe, K.Sofa, K.Television, K.GrandClock, K.Boxes, K.Bench),
        };

        /// <summary>안이 성긴 큰 건물을 모두 꾸민다. 이름이 펌프장인 것은 작아도 넣는다 (작은 집 채우기에서 빠진 하나).</summary>
        internal static void DressHalls(MapPlan m, int seed)
        {
            var used = new Dictionary<Nook, int>();
            int count = m.Buildings.Count;
            for (int index = 0; index < count; index++)
            {
                var b = m.Buildings[index];
                float area = (b.X1 - b.X0) * (b.Z1 - b.Z0);
                if (area <= 130f && b.Name != "펌프장") continue;
                var room = new Room(m, b);
                if (room.Have >= area * Bare) continue;
                var theme = Array.Find(s_Themes, t => Array.Exists(t.Names, n => b.Name.Contains(n)));
                Dress(room, theme, new Random(seed + index * 37), area, used);
            }
        }

        static void Dress(Room room, Theme theme, Random rng, float area, Dictionary<Nook, int> used)
        {
            int most = (int)Math.Ceiling(area * Want);
            int Times(Nook n) => used.TryGetValue(n, out int k) ? k : 0;
            // 무리: 지도에서 덜 쓴 것부터. 한 건물에 같은 것은 1500제곱미터를 넘을 때만 두 번
            var here = new Dictionary<Nook, int>();
            int groups = 2 + (int)(area / 130f), again = 1 + (int)(area / 1500f);
            for (int round = 0; round < again && groups > 0; round++)
            {
                var order = new List<(int key, Nook nook)>();
                foreach (var n in theme.Nooks) order.Add((Times(n) * 100 + rng.Next(100), n));
                order.Sort((p, q) => p.key.CompareTo(q.key));
                foreach (var (_, n) in order)
                {
                    if (groups <= 0 || room.Have + n.Parts.Length > most + 2) continue;
                    if (!room.Place(n, rng)) continue;
                    used[n] = Times(n) + 1;
                    groups--;
                }
            }
            // 남은 벽: 한 가지가 너무 많아지지 않게 섞어 가며 띄엄띄엄
            room.Walls(theme.Kit, rng, most, 2 + (int)(area / 220f));
        }

        /// <summary>꾸미는 동안의 건물 하나: 비워 둘 자리와, 걸어 다닐 수 있는 칸.</summary>
        sealed class Room
        {
            const float Step = 0.25f, Agent = 0.45f;
            readonly MapPlan m_Plan; readonly PlanBuilding m_Box;
            readonly List<(float x0, float z0, float x1, float z1)> m_Keep = new List<(float, float, float, float)>();
            readonly List<(Nook nook, float x, float z)> m_Groups = new List<(Nook, float, float)>();
            readonly List<PlanItem> m_Inside = new List<PlanItem>();
            readonly int m_W, m_D, m_X, m_Z;
            bool[] m_Open;
            /// <summary>막는 가구의 수.</summary>
            public int Have;

            public Room(MapPlan m, PlanBuilding b)
            {
                m_Plan = m; m_Box = b;
                bool In(float x, float z) => x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1;
                foreach (var i in m.Items) if (In(i.X, i.Z) && PlanItem.SizeOf(i.Kind).h > 0f) Tally(i);
                void Hold(float x, float z, float r) { if (In(x, z)) m_Keep.Add((x - r, z - r, x + r, z + r)); }
                foreach (var p in m.EnemySpots) Hold(p.X, p.Z, 0.95f);
                foreach (var p in m.EliteSpots) Hold(p.X, p.Z, 1.3f);
                foreach (var p in m.CacheSpots) Hold(p.X, p.Z, 1.4f);
                foreach (var p in m.RescueSpots) Hold(p.X, p.Z, 1.4f);
                foreach (var c in m.Crates) Hold(c.X, c.Z, 1.5f);
                foreach (var p in m.NightLamps) Hold(p.X, p.Z, 0.4f);
                foreach (var p in m.Lamps) Hold(p.X, p.Z, 0.6f);
                float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f;
                foreach (var w in b.Walls)
                    foreach (var d in w.Doors)
                    {
                        float h = d.Width * 0.5f + 0.25f, near = w.Line - 1.8f, far = w.Line + 1.8f;
                        if (w.Outer)
                        {
                            // 바깥문에서 건물 가운데까지의 길. 칸막이를 만나면 거기서 끊는다
                            float mid = w.AlongX ? cz : cx, end = mid;
                            foreach (var q in b.Walls)
                                if (!q.Outer && q.AlongX == w.AlongX && q.From < d.At && q.To > d.At && (q.Line - w.Line) * (mid - w.Line) > 0f && Math.Abs(q.Line - w.Line) < Math.Abs(end - w.Line)) end = q.Line;
                            near = Math.Min(near, end); far = Math.Max(far, end);
                            if (w.Line < mid) near = w.Line; else far = w.Line;
                        }
                        m_Keep.Add(w.AlongX ? (d.At - h, near, d.At + h, far) : (near, d.At - h, far, d.At + h));
                    }
                // 규칙 검사와 같은 격자에 맞춘다
                m_X = (int)Math.Floor((b.X0 + m.Half) / Step); m_Z = (int)Math.Floor((b.Z0 + m.Half) / Step);
                m_W = (int)Math.Ceiling((b.X1 + m.Half) / Step) - m_X; m_D = (int)Math.Ceiling((b.Z1 + m.Half) / Step) - m_Z;
                m_Open = new bool[m_W * m_D];
                for (int x = 0; x < m_W; x++) for (int z = 0; z < m_D; z++) m_Open[x * m_D + z] = !m.Hits(Xs(x), Zs(z), Agent);
            }

            float Xs(int i) => -m_Plan.Half + (m_X + i + 0.5f) * Step;
            float Zs(int i) => -m_Plan.Half + (m_Z + i + 0.5f) * Step;
            void Tally(PlanItem i) { Have++; m_Inside.Add(i); }

            /// <summary>무리 하나를 놓는다. 맞는 자리를 몇 군데 찾아, 먼저 놓은 무리에서 가장 먼 곳에 둔다.</summary>
            public bool Place(Nook n, Random rng)
            {
                var spots = new List<(float far, float x, float z, int turns, bool flip)>();
                int Look(float x, float z, int turns)
                {
                    bool flip = rng.Next(2) == 0;
                    if (!Fits(n, x, z, turns, flip)) return 0;
                    float far = 60f;
                    foreach (var g in m_Groups)
                    {
                        float away = Math.Abs(g.x - x) + Math.Abs(g.z - z);
                        if (g.nook == n && away < 24f) return 0;   // 같은 무리를 한눈에 둘 보이지 않는다
                        far = Math.Min(far, away);
                    }
                    spots.Add((far + rng.Next(40) * 0.1f, x, z, turns, flip));
                    return 1;
                }
                if (n.Free)
                    for (int tries = 0, got = 0; tries < 260 && got < 8; tries++)
                        got += Look((float)Math.Round(m_Box.X0 + rng.NextDouble() * (m_Box.X1 - m_Box.X0), 1), (float)Math.Round(m_Box.Z0 + rng.NextDouble() * (m_Box.Z1 - m_Box.Z0), 1), rng.Next(4));
                else
                    foreach (var (w, side) in Faces())
                        for (float at = w.From + 0.3f + rng.Next(5) * 0.1f; at < w.To; at += 0.5f)
                        {
                            // 등이 벽에 닿게: 북벽 0, 동벽 1, 남벽 2, 서벽 3
                            int turns = w.AlongX ? (side < 0f ? 0 : 2) : side < 0f ? 1 : 3;
                            float line = w.Line + side * 0.2f;
                            Look(w.AlongX ? at : line, w.AlongX ? line : at, turns);
                        }
                spots.Sort((p, q) => q.far.CompareTo(p.far));
                for (int i = 0; i < spots.Count && i < 8; i++)
                {
                    var s = spots[i];
                    var items = new List<PlanItem>();
                    foreach (var p in n.Parts) items.Add(Turn(p, n, s.x, s.z, s.turns, s.flip));
                    if (!Commit(items)) continue;
                    var q = Box(n, s.x, s.z, s.turns, s.flip, 0f);
                    if (n.Mat != null) Mark(m_Plan, n.Mat.Value, q.x0, q.z0, q.x1, q.z1);
                    m_Groups.Add((n, (q.x0 + q.x1) * 0.5f, (q.z0 + q.z1) * 0.5f));
                    return true;
                }
                return false;
            }

            /// <summary>방을 보는 벽의 면들. side 는 방이 있는 쪽이다.</summary>
            IEnumerable<(PlanWall w, float side)> Faces()
            {
                foreach (var w in m_Box.Walls)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float mid = w.AlongX ? (m_Box.Z0 + m_Box.Z1) * 0.5f : (m_Box.X0 + m_Box.X1) * 0.5f;
                        if (w.Outer && (w.Line < mid) != (side > 0f)) continue;
                        yield return (w, side);
                    }
            }

            static (float x, float z) Spin(float x, float z, int turns)
            {
                for (int i = 0; i < turns; i++) (x, z) = (z, -x);
                return (x, z);
            }

            static PlanItem Turn(Part p, Nook n, float x, float z, int turns, bool flip)
            {
                float mid = n.Free ? 0f : (n.X0 + n.X1) * 0.5f;
                var (dx, dz) = Spin(flip ? mid - p.X : p.X - mid, p.Z, turns);
                return new PlanItem(p.Kind, x + dx, z + dz, ((flip ? -p.Yaw : p.Yaw) + turns * 90f + 360f) % 360f);
            }

            /// <summary>무리가 차지하는 네모. front 만큼 앞을 (따로 선 무리는 사방을) 넓힌다.</summary>
            static (float x0, float z0, float x1, float z1) Box(Nook n, float x, float z, int turns, bool flip, float front)
            {
                float mid = n.Free ? 0f : (n.X0 + n.X1) * 0.5f, a = n.X0 - mid, b = n.X1 - mid, side = n.Free ? front : Math.Min(front, 0.12f);
                if (flip) (a, b) = (-b, -a);
                var (px, pz) = Spin(a - side, n.Z0 - front, turns);
                var (qx, qz) = Spin(b + side, n.Z1 + (n.Free ? front : 0f), turns);
                return (x + Math.Min(px, qx), z + Math.Min(pz, qz), x + Math.Max(px, qx), z + Math.Max(pz, qz));
            }

            bool Fits(Nook n, float x, float z, int turns, bool flip)
            {
                var q = Box(n, x, z, turns, flip, 0f);
                if (!Spare(q.x0, q.z0, q.x1, q.z1)) return false;
                q = Box(n, x, z, turns, flip, 1f);
                return Bare(q.x0, q.z0, q.x1, q.z1);
            }

            /// <summary>비워 둘 자리에 걸리지 않는 네모인지.</summary>
            bool Spare(float x0, float z0, float x1, float z1)
            {
                foreach (var k in m_Keep) if (k.x0 < x1 && k.x1 > x0 && k.z0 < z1 && k.z1 > z0) return false;
                return true;
            }

            /// <summary>네모 안에 벽도 물건도 없는지.</summary>
            bool Bare(float x0, float z0, float x1, float z1)
            {
                if (x0 < m_Box.X0 + 0.16f || z0 < m_Box.Z0 + 0.16f || x1 > m_Box.X1 - 0.16f || z1 > m_Box.Z1 - 0.16f) return false;
                foreach (var w in m_Box.Walls)
                    if (!w.Outer && (w.AlongX ? w.Line > z0 - 0.16f && w.Line < z1 + 0.16f && w.To > x0 && w.From < x1 : w.Line > x0 - 0.16f && w.Line < x1 + 0.16f && w.To > z0 && w.From < z1)) return false;
                int nx = Math.Max(1, (int)Math.Ceiling((x1 - x0) / 0.24f)), nz = Math.Max(1, (int)Math.Ceiling((z1 - z0) / 0.24f));
                for (int i = 0; i <= nx; i++)
                    for (int k = 0; k <= nz; k++)
                        if (m_Plan.HitsItem(x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * k / nz, 0.13f)) return false;
                return true;
            }

            /// <summary>놓아 보고, 걸어서 못 가게 되는 구석이 생기면 물린다.</summary>
            bool Commit(List<PlanItem> items)
            {
                var open = (bool[])m_Open.Clone();
                foreach (var i in items)
                {
                    var (w, _, d) = PlanItem.SizeOf(i.Kind);
                    var (rx, rz) = Half(i.Kind, i.Yaw);
                    double a = i.Yaw * Math.PI / 180.0, cos = Math.Cos(a), sin = Math.Sin(a);
                    for (int x = Math.Max(0, Cell(i.X - rx - 0.7f, m_X)); x <= Math.Min(m_W - 1, Cell(i.X + rx + 0.7f, m_X)); x++)
                        for (int z = Math.Max(0, Cell(i.Z - rz - 0.7f, m_Z)); z <= Math.Min(m_D - 1, Cell(i.Z + rz + 0.7f, m_Z)); z++)
                        {
                            double dx = Xs(x) - i.X, dz = Zs(z) - i.Z;
                            if (Math.Abs(dx * cos - dz * sin) < w * 0.5f + Agent && Math.Abs(dx * sin + dz * cos) < d * 0.5f + Agent) open[x * m_D + z] = false;
                        }
                }
                if (Cuts(m_Open, open)) return false;
                m_Open = open;
                foreach (var i in items) { m_Plan.Items.Add(i); Tally(i); }
                return true;
            }

            int Cell(float v, int from) => (int)Math.Floor((v + m_Plan.Half) / Step) - from;

            /// <summary>before 에서 이어져 있던 바닥이 after 에서 갈라지는지 (반 제곱미터까지는 봐준다).</summary>
            bool Cuts(bool[] before, bool[] after)
            {
                int[] was = Parts(before), now = Parts(after);
                var sizes = new Dictionary<(int, int), int>();
                var total = new Dictionary<int, int>();
                var best = new Dictionary<int, int>();
                for (int i = 0; i < now.Length; i++)
                {
                    if (now[i] == 0) continue;
                    var key = (was[i], now[i]);
                    sizes.TryGetValue(key, out int s); sizes[key] = s + 1;
                    total.TryGetValue(was[i], out int t); total[was[i]] = t + 1;
                    best.TryGetValue(was[i], out int top); best[was[i]] = Math.Max(top, s + 1);
                }
                foreach (var t in total) if (t.Value - best[t.Key] > 8) return true;
                return false;
            }

            int[] Parts(bool[] open)
            {
                var label = new int[open.Length];
                var todo = new Stack<int>();
                int n = 0;
                for (int s = 0; s < open.Length; s++)
                {
                    if (!open[s] || label[s] != 0) continue;
                    label[s] = ++n; todo.Push(s);
                    while (todo.Count > 0)
                    {
                        int c = todo.Pop(), z = c % m_D;
                        void Go(int q) { if (open[q] && label[q] == 0) { label[q] = n; todo.Push(q); } }
                        if (c >= m_D) Go(c - m_D);
                        if (c + m_D < open.Length) Go(c + m_D);
                        if (z > 0) Go(c - 1);
                        if (z < m_D - 1) Go(c + 1);
                    }
                }
                return label;
            }

            /// <summary>빈 벽에 가구를 붙인다. most 는 건물 전체의 가구 수, same 은 새로 놓는 한 가지의 수.</summary>
            public void Walls(K[] kit, Random rng, int most, int same)
            {
                var put = new Dictionary<K, int>();
                int n = rng.Next(kit.Length);
                // 두 바퀴: 처음에는 띄엄띄엄, 그래도 모자라면 사이를 메운다
                for (int pass = 0; pass < 2; pass++)
                    foreach (var (w, side) in Faces())
                        for (float at = w.From + 0.3f + rng.Next(8) * 0.25f; at < w.To - 0.6f && Have < most;)
                        {
                            float next = at + 0.5f;
                            for (int tries = 0; tries < kit.Length; tries++)
                            {
                                var k = kit[(n + tries) % kit.Length];
                                put.TryGetValue(k, out int had);
                                var (iw, _, id) = PlanItem.SizeOf(k);
                                if (had >= (k == K.GrandClock || k == K.Television || k == K.StoneLantern ? 2 : same) || at + iw > w.To - 0.25f) continue;
                                float along = at + iw * 0.5f, line = w.Line + side * (0.25f + id * 0.5f), x = w.AlongX ? along : line, z = w.AlongX ? line : along;
                                float rx = (w.AlongX ? iw : id) * 0.5f, rz = (w.AlongX ? id : iw) * 0.5f;
                                if (!Spare(x - rx, z - rz, x + rx, z + rz) ) continue;
                                // 앞은 반 걸음 넘게 비우고, 같은 가구를 나란히 두지 않는다
                                float px = w.AlongX ? 0f : side * 0.6f, pz = w.AlongX ? side * 0.6f : 0f, apart = pass == 0 ? 5f : 3f;
                                if (!Bare(x - rx + Math.Min(px, 0f), z - rz + Math.Min(pz, 0f), x + rx + Math.Max(px, 0f), z + rz + Math.Max(pz, 0f))) continue;
                                if (m_Inside.Exists(i => i.Kind == k && Math.Abs(i.X - x) + Math.Abs(i.Z - z) < apart)) continue;
                                if (!Commit(new List<PlanItem> { new PlanItem(k, x, z, w.AlongX ? (side < 0f ? 0 : 180) : side > 0f ? 270 : 90) })) continue;
                                put[k] = had + 1;
                                n += tries + 1;
                                next = at + iw + (pass == 0 ? 0.3f + rng.Next(5) * 0.6f : 0.25f);
                                break;
                            }
                            at = next;
                        }
            }
        }
    }
}
