using System;
using System.IO;
using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>프로필을 내 컴퓨터에 저장한다. (스팀 클라우드 연동은 6단계)</summary>
    public static class SaveSystem
    {
        static string PathOf => System.IO.Path.Combine(Application.persistentDataPath, "profile.json");

        public static PlayerProfile LoadOrCreate()
        {
            try
            {
                if (File.Exists(PathOf))
                {
                    var json = File.ReadAllText(PathOf);
                    var save = JsonUtility.FromJson<ProfileSave>(json);
                    if (save != null) return ProfileSerializer.FromSave(save);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("저장 파일을 읽지 못해 새로 시작합니다: " + ex.Message);
                try { File.Copy(PathOf, PathOf + ".broken", true); } catch { /* 무시 */ }
            }
            return PlayerProfile.CreateNew();
        }

        public static void Save(PlayerProfile p)
        {
            try
            {
                var json = JsonUtility.ToJson(ProfileSerializer.ToSave(p), true);
                var tmp = PathOf + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(PathOf)) File.Delete(PathOf);
                File.Move(tmp, PathOf);
                WebBridge.SyncFiles();
            }
            catch (Exception ex)
            {
                Debug.LogError("저장 실패: " + ex.Message);
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(PathOf)) File.Delete(PathOf); WebBridge.SyncFiles(); } catch { /* 무시 */ }
        }
    }
}
