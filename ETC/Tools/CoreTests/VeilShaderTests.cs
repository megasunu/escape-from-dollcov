using System;
using System.IO;
using System.Linq;

/// <summary>점무늬로 비는 셰이더(76번): 갈래의 이름이 재질이 켜는 것과 같고 빌드에서 빠지지 않는 꼴인지, 색을 비우는 셰이더가 깊이 그림도 함께 비우는지.</summary>
static class VeilShaderTests
{
    public static void Run(Action<bool, string> check)
    {
        const string Assets = "GAME/Assets";
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, Assets))) dir = dir.Parent;
        if (dir == null) { Console.WriteLine("셰이더 폴더를 찾지 못해 비침 검사를 건너뜀"); return; }
        string root = Path.Combine(dir.FullName, Assets);
        int seen = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Art/Shaders/Resources"), "*.shader"))
        {
            string text = File.ReadAllText(f), name = Path.GetFileName(f);
            if (!text.Contains("DollcovVeil.cginc")) continue;
            // 더해 그리는 빛(Dollcov/Glow)은 깊이를 쓰지 않아, 점무늬로 비우는 대신 비치는 만큼 빛을 줄인다
            if (name == "DollcovGlow.shader") { check(text.Contains("1.0 - VeilCut(") && text.Contains("ZWrite Off"), name + ": 가리는 자리에서 빛을 줄이지 않음"); continue; }
            seen++;
            bool turned = text.Contains("#pragma multi_compile_local _ _VEIL");   // 건물 안의 빛은 갈래 없이 늘 비운다
            check(!text.Contains("shader_feature"), name + ": 재질이 실행 중에 켜는 갈래라 빌드에서 빠지면 안 됨");
            foreach (var pass in text.Split("CGPROGRAM").Skip(1).Select(p => p.Split("ENDCG")[0]))
                check((!turned || pass.Contains("#pragma multi_compile_local _ _VEIL")) && pass.Contains("VeilClip("), name + ": 비우지 않는 단계가 있음 (" + (pass.Contains("shadowcaster") ? "깊이" : "색") + ")");
        }
        check(seen >= 4, "비침을 쓰는 셰이더 " + seen);
        foreach (var f in new[] { "Systems/World/Veils.cs", "Systems/World/RaidOverhead.cs" }) check(File.ReadAllText(Path.Combine(root, f)).Contains("\"_VEIL\""), f + ": 켜는 갈래의 이름이 셰이더와 다름");
    }
}
