using System;
using System.Collections.Generic;

namespace Dollcov.Core
{
    /// <summary>등록부 공용 도구: 이름표가 같으면 그 자리를 바꾸고, 없으면 끝에 붙인다.</summary>
    public static class Registry
    {
        public static void Put<T>(List<T> list, T item, Func<T, string> idOf) where T : class
        {
            if (item == null) return;
            string id = idOf(item);
            for (int i = 0; i < list.Count; i++)
                if (idOf(list[i]) == id) { list[i] = item; return; }
            list.Add(item);
        }
    }
}
