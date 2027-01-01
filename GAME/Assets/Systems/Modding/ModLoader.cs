using System;
using System.Collections.Generic;
using System.IO;
using Dollcov.Core;
using Dollcov.Data;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 게임 자료를 불러온다: 기본 자료(Data) → 모드 폴더 순서대로 덮어쓰기.
    ///
    /// 모드 폴더 위치 (둘 다 읽음):
    ///   1) 게임 실행 파일 옆의 Mods 폴더 (편집기에서는 GAME/Mods)
    ///   2) 저장 파일 폴더 안의 Mods 폴더
    /// 모드 하나 = Mods 안의 폴더 하나.
    ///   mod.json      — 이름, 만든 이, 판, 설명, 순서(order: 작을수록 먼저)
    ///   그 밖의 *.json — 자료 바꾸기 목록 (파일 이름 순서로 적용)
    ///   art/          — 그림·소리 바꾸기 (FindArt 로 찾음, 나중에 실제 자료를 넣으면 쓰임)
    /// 자세한 형식은 ETC/Docs/Tech/modding.md 참고.
    /// </summary>
    public static class ModLoader
    {
        [Serializable]
        public class ModInfo
        {
            public string id;
            public string name;
            public string author;
            public string version;
            public string description;
            public int order;
        }

#pragma warning disable 0649 // JsonUtility 가 채운다
        [Serializable]
        class PatchLine
        {
            public string op;
            public string table;
            public string id;
            public string from;
            public string field;
            public string value;
        }

        [Serializable]
        class PatchFile
        {
            public PatchLine[] patches;
        }
#pragma warning restore 0649

        public sealed class LoadedMod
        {
            public ModInfo Info;
            public string Folder;
            public int Applied;
            public readonly List<string> Errors = new List<string>();
        }

        static readonly List<LoadedMod> s_Mods = new List<LoadedMod>();

        /// <summary>적용된 모드 목록 (적용 순서).</summary>
        public static IReadOnlyList<LoadedMod> Mods => s_Mods;

        public static int ErrorCount
        {
            get { int n = 0; foreach (var m in s_Mods) n += m.Errors.Count; return n; }
        }

        public static IEnumerable<string> SearchFolders()
        {
            // 브라우저판은 내 컴퓨터의 폴더를 읽을 수 없으므로 모드를 쓰지 않는다
            if (WebBridge.IsBrowser) yield break;
            var game = Directory.GetParent(Application.dataPath);
            if (game != null) yield return Path.Combine(game.FullName, "Mods");
            yield return Path.Combine(Application.persistentDataPath, "Mods");
        }

        /// <summary>기본 자료를 등록하고 모드를 적용한다. 게임 시작 때 한 번 부른다.</summary>
        public static void LoadAll()
        {
            BaseContent.Register();
            s_Mods.Clear();

            var found = new List<LoadedMod>();
            foreach (var root in SearchFolders())
            {
                if (!Directory.Exists(root)) continue;
                foreach (var dir in Directory.GetDirectories(root))
                {
                    var mod = new LoadedMod { Folder = dir, Info = ReadInfo(dir) };
                    found.Add(mod);
                }
            }
            found.Sort((a, b) =>
            {
                int c = a.Info.order.CompareTo(b.Info.order);
                return c != 0 ? c : string.Compare(Path.GetFileName(a.Folder), Path.GetFileName(b.Folder), StringComparison.OrdinalIgnoreCase);
            });

            foreach (var mod in found)
            {
                ApplyMod(mod);
                s_Mods.Add(mod);
                Debug.Log($"[돌코프] 모드 적용: {mod.Info.name} ({mod.Applied}줄" + (mod.Errors.Count > 0 ? $", 문제 {mod.Errors.Count}줄)" : ")"));
                foreach (var e in mod.Errors) Debug.LogWarning($"[돌코프] 모드 '{mod.Info.name}': {e}");
            }
            foreach (var note in ContentRegistry.Tidy()) Debug.Log("[돌코프] 모드 뒤 정리: " + note);
        }

        static ModInfo ReadInfo(string dir)
        {
            ModInfo info = null;
            string path = Path.Combine(dir, "mod.json");
            if (File.Exists(path))
            {
                try { info = JsonUtility.FromJson<ModInfo>(File.ReadAllText(path)); }
                catch (Exception e) { Debug.LogWarning($"[돌코프] {path} 읽기 실패: {e.Message}"); }
            }
            info ??= new ModInfo();
            if (string.IsNullOrEmpty(info.name)) info.name = Path.GetFileName(dir);
            if (string.IsNullOrEmpty(info.id)) info.id = Path.GetFileName(dir);
            return info;
        }

        static void ApplyMod(LoadedMod mod)
        {
            var files = new List<string>(Directory.GetFiles(mod.Folder, "*.json"));
            files.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                if (string.Equals(Path.GetFileName(file), "mod.json", StringComparison.OrdinalIgnoreCase)) continue;
                PatchFile pf;
                try { pf = JsonUtility.FromJson<PatchFile>(File.ReadAllText(file)); }
                catch (Exception e) { mod.Errors.Add($"{Path.GetFileName(file)}: 읽기 실패 ({e.Message})"); continue; }
                if (pf?.patches == null) continue;
                for (int i = 0; i < pf.patches.Length; i++)
                {
                    var l = pf.patches[i];
                    string err = DataPatcher.Apply(new ModPatch { Op = l.op, Table = l.table, Id = l.id, From = l.from, Field = l.field, Value = l.value });
                    if (err == null) mod.Applied++;
                    else mod.Errors.Add($"{Path.GetFileName(file)} {i + 1}번째 줄: {err}");
                }
            }
        }

        /// <summary>
        /// 모드가 바꿔 넣은 그림·소리 파일을 찾는다 (나중에 적용된 모드가 우선).
        /// 예) FindArt("textures/doll_face.png") → 마지막으로 그 파일을 가진 모드의 전체 경로, 없으면 null.
        /// </summary>
        public static string FindArt(string relativePath)
        {
            for (int i = s_Mods.Count - 1; i >= 0; i--)
            {
                string p = Path.Combine(s_Mods[i].Folder, "art", relativePath);
                if (File.Exists(p)) return p;
            }
            return null;
        }
    }
}
