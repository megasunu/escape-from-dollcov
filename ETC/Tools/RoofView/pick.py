# 지붕을 짓는 데 쓰는 토막만 게임 코드에서 그대로 뽑아 한 파일로 모은다. 실행: pick.py <저장소> <만들 파일>
import re, sys, os, glob
repo, out = sys.argv[1:3]
W = os.path.join(repo, 'GAME/Assets/Systems/World')
src = {os.path.basename(p): open(p, encoding='utf8').read() for p in glob.glob(W + '/*.cs')}

def block(text, at):
    """at 에서 시작하는 선언 하나 (중괄호 짝까지, 한 줄짜리는 쌍반점까지)."""
    i, deep = at, 0
    while True:
        c = text[i]
        if c == '/' and text[i + 1] == '/': i = text.index('\n', i); continue
        if c == '"':
            i += 1
            while text[i] != '"': i += 2 if text[i] == '\\' else 1
        elif c == '{': deep += 1
        elif c == '}':
            deep -= 1
            if deep == 0: return text[at:i + 1]
        elif c == ';' and deep == 0: return text[at:i + 1]
        i += 1

def take(file, head):
    m = re.search(r'^ *' + head, src[file], re.M)
    if not m: sys.exit(f'{file} 에서 찾지 못함: {head}')
    return block(src[file], m.start())

body = [take('RaidWorld.cs', h) for h in (r'(?:struct|sealed class|class) WallStyle', r'(?:struct|sealed class|class) RoofStyle', r'struct HouseLook', r'static void Skylight\(', r'GameObject MakeRoof\(')]
body += [take('RaidFacade.cs', h) for h in (r'Mold DressOf\(', r'void DressRoof\(')]
body += [take('RaidPlan.cs', r'HouseLook PlanLookOf\('), take('RaidPlan.Molds.cs', r'sealed class Mold')]
body += [take('RaidRoofs.cs', h) for h in (r'void WeatherRoof\(', r'sealed class RoofAge')]
body += [take('RaidHouses.cs', h) for h in (r'sealed class HouseJob', r'HouseJob m_House;', r'Action m_HouseFine;', r'static Color Ink\(', r'static Surf SurfOf\(', r'void StyleHouse\(')]
# 지붕의 갈래(66번)가 있는 판이면 그것도
if 'RaidRoofTops.cs' in src: body += [block(src['RaidRoofTops.cs'], m.start()) for m in re.finditer(r'^        (?:static |sealed )*(?:void|class|Color|Mesh) \w+', src['RaidRoofTops.cs'], re.M)]
# 쓰인 빛깔 이름을 찾아 선언을 모두 따라 들인다
have, text = set(), '\n'.join(body)
while True:
    want = [n for n in sorted(set(re.findall(r'\bs_\w+', text))) if n not in have]
    if not want: break
    for n in want:
        if n in have: continue   # 앞의 줄에서 함께 들어왔다
        have.add(n)
        for t in src.values():
            m = re.search(r'^        (?:public |internal )?static (?:readonly )?[^\n=;(]*[^;\n]*\b' + n + r'\s*=[^;]*;', t, re.M)
            if m:
                line = m.group(0)
                for k in re.findall(r'\b(s_\w+)\s*=(?!=)', line): have.add(k)
                text += '\n' + line; break
mesh = []
for t in src.values():
    for m in re.finditer(r'^    public sealed partial class SurfMesh', t, re.M): mesh.append(block(t, m.start()))
open(out, 'w', encoding='utf8').write('using System;\nusing System.Collections.Generic;\nusing Dollcov.Core.Progress;\nusing UnityEngine;\nusing HouseSort = Dollcov.Core.Progress.HouseStyle;\nnamespace Dollcov.Game\n{\n'
    + take('Surfaces.cs', r'public enum Surf') + '\n' + '\n'.join(mesh) + '\n    public partial class RaidWorld\n    {\n' + text + '\n    }\n}\n')
