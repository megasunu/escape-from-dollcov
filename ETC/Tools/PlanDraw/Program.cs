using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>
/// 고정 지도의 설계도를 다 그려 파일로 적는다 (넘긴 폴더에 지도마다 하나). 빌드(NavBake)가 편집기에 딸린 실행기로 돌려,
/// 코드 검사가 본 지도와 게임에 실리는 지도를 같게 한다. 편집기 안에서 그리면 실수 끝자리가 달라 뿌린 물건의 자리가 어긋난다.
/// </summary>
static class PlanDraw
{
    static void Main(string[] a)
    {
        BaseContent.Register();
        Directory.CreateDirectory(a[0]);
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToArray(); var said = new string[maps.Length];
        Parallel.For(0, maps.Length, n =>
        {
            var data = maps[n].Plan.Save();
            File.WriteAllBytes(Path.Combine(a[0], maps[n].Id + ".bytes"), data);
            said[n] = $"{maps[n].Id} {MapPlan.Seal(data)}";
        });
        foreach (var s in said) Console.WriteLine(s);
    }
}
