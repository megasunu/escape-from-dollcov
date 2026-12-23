using System.Collections.Generic;

namespace Dollcov.Core.Appearance
{
    /// <summary>
    /// 완성형 외형 하나 (무료 배포 모형). 육체·의상 꾸미기 대신 통째로 입는다.
    /// 모형 파일은 ETC/Tools/avatar_import.py 로 굽는다.
    /// </summary>
    public sealed class AvatarDef
    {
        public string Id, Name, Desc;
        /// <summary>Resources 안 파일 이름 (모형: Resource, 작은 그림: Resource + "_thumb").</summary>
        public string Resource;
        /// <summary>만든 곳과 사용 조건 (화면에 적는다).</summary>
        public string Credit;
    }

    /// <summary>완성형 외형 등록부. 고른 외형은 <see cref="BodyPreset.Avatar"/> 에 저장한다 (비면 자작 캐릭터).</summary>
    public static class AvatarDatabase
    {
        static readonly List<AvatarDef> s_All = new List<AvatarDef>();
        public static IReadOnlyList<AvatarDef> All => s_All;

        /// <summary>없는 이름표면 null (자작 캐릭터로 보인다).</summary>
        public static AvatarDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var a in s_All) if (a.Id == id) return a;
            return null;
        }

        public static void Register(AvatarDef a)
        {
            if (a == null || string.IsNullOrEmpty(a.Id)) return;
            Registry.Put(s_All, a, x => x.Id);
        }

        public static void Clear() => s_All.Clear();
    }
}
