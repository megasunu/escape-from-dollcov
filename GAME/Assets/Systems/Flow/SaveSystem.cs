using System;
using System.Collections.Generic;
using System.IO;
using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 프로필을 내 컴퓨터에 저장한다. (스팀 클라우드 연동은 6단계)
    /// 쓰기는 임시 파일에 다 쓰고 확인한 뒤 바꿔 넣고, 바로 앞 저장은 예비본(.bak)으로 남긴다.
    /// 읽을 때 본 파일이 비었거나 잘렸거나 망가졌으면 임시 파일 → 예비본 순서로 되살린다.
    /// </summary>
    public static class SaveSystem
    {
        static string PathOf => Path.Combine(Application.persistentDataPath, "profile.json");
        static string TmpPath => PathOf + ".tmp";
        static string BakPath => PathOf + ".bak";

        /// <summary>본 파일이 온전한가 (이번에 본 파일에서 읽었거나 내가 저장했음). 아니면 저장할 때 예비본을 덮어쓰지 않는다.</summary>
        static bool s_MainGood;

        /// <summary>불러올 때 예비본에서 되살렸거나 새로 시작했으면 그 까닭 (시작 화면에 한 번 보인다). 문제없으면 null.</summary>
        public static string LoadNote { get; private set; }

        static string ReadOrNull(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (Exception ex) { Debug.LogWarning("저장 파일을 열지 못했습니다 (" + Path.GetFileName(path) + "): " + ex.Message); return ""; }
        }

        static ProfileSave Parse(string json) => JsonUtility.FromJson<ProfileSave>(json);

        public static PlayerProfile LoadOrCreate()
        {
            LoadNote = null;
            s_MainGood = false;
            string main = ReadOrNull(PathOf);
            var texts = new[] { main, ReadOrNull(TmpPath), ReadOrNull(BakPath) };
            var problems = new List<string>();
            var p = SaveGuard.LoadFirst(texts, Parse, out int used, problems);
            if (used == 0) { s_MainGood = true; return p; }

            if (main != null)
            {
                // 망가진 본 파일은 따로 남겨 둔다 (다음 저장이 덮어쓰기 전에)
                try { File.Copy(PathOf, PathOf + ".broken", true); } catch { /* 무시 */ }
            }
            if (problems.Count > 0) Debug.LogWarning("저장 파일 문제: " + string.Join(" / ", problems));
            if (p != null)
            {
                LoadNote = used == 1 ? "저장 파일이 덜 쓰여 있어 마지막으로 쓰던 저장에서 되살렸습니다" : "저장 파일이 망가져 바로 앞 저장(예비본)에서 되살렸습니다";
                Debug.LogWarning(LoadNote);
                return p;
            }
            if (main != null || texts[2] != null)
            {
                LoadNote = "저장 파일을 읽지 못해 새로 시작합니다 (망가진 파일은 profile.json.broken 으로 남겼습니다)";
                Debug.LogWarning(LoadNote);
            }
            return PlayerProfile.CreateNew();
        }

        public static void Save(PlayerProfile p)
        {
            try
            {
                var json = JsonUtility.ToJson(ProfileSerializer.ToSave(p), true);
                // 1) 임시 파일에 다 쓰고 제대로 쓰였는지 다시 읽어 확인한다
                File.WriteAllText(TmpPath, json);
                if (!SaveGuard.LooksComplete(File.ReadAllText(TmpPath)))
                {
                    Debug.LogError("저장 실패: 임시 파일이 제대로 쓰이지 않았습니다");
                    return;
                }
                // 2) 지금 본 파일이 온전하면 예비본으로 옮겨 둔다 (망가진 본 파일로 좋은 예비본을 덮지 않는다)
                if (File.Exists(PathOf))
                {
                    if (s_MainGood) File.Copy(PathOf, BakPath, true);
                    File.Delete(PathOf);
                }
                // 3) 임시 파일을 본 파일로 (여기서 꺼져도 다음에 임시 파일에서 되살린다)
                File.Move(TmpPath, PathOf);
                s_MainGood = true;
                WebBridge.SyncFiles();
            }
            catch (Exception ex)
            {
                Debug.LogError("저장 실패: " + ex.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                foreach (var f in new[] { PathOf, TmpPath, BakPath })
                    if (File.Exists(f)) File.Delete(f);
                s_MainGood = false;
                WebBridge.SyncFiles();
            }
            catch { /* 무시 */ }
        }
    }
}
