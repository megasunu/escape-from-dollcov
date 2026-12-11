#!/usr/bin/env bash
# 몸 만들기 도구(bone_import.py, body_import.py)가 쓰는 원자료를 내려받아 풀어 둔다.
# 사용: bash ETC/Tools/fetch_body_data.sh <작업 폴더>   (저장소 밖 임시 폴더 권장)
# 필요한 호스트: dbarchive.biosciencedbc.jp, opengameart.org, download.tuxfamily.org
set -euo pipefail
B=${1:?작업 폴더}
mkdir -p "$B"/{bp3d,bp3d_isa,ref,mh}
cd "$B"
L=https://dbarchive.biosciencedbc.jp/data/bodyparts3d/LATEST
# BodyParts3D (CC BY 4.0): 뼈(부분 관계)·근육(종류 관계)
[ -f bp3d/partof.zip ] || curl -fL -o bp3d/partof.zip $L/partof_BP3D_4.0_obj_99.zip
[ -f bp3d/partof_elem.txt ] || curl -fL -o bp3d/partof_elem.txt $L/partof_element_parts.txt
[ -d bp3d/objs ] || (mkdir -p bp3d/objs && unzip -q bp3d/partof.zip -d bp3d/objs)
[ -f bp3d_isa/isa.zip ] || curl -fL -o bp3d_isa/isa.zip $L/isa_BP3D_4.0_obj_99.zip
[ -f bp3d_isa/isa_elem.txt ] || curl -fL -o bp3d_isa/isa_elem.txt $L/isa_element_parts.txt
[ -d bp3d_isa/isa_BP3D_4.0_obj_99 ] || unzip -q bp3d_isa/isa.zip -d bp3d_isa
# VRoid 기본 여성 (CC0, OpenGameArt "VRoid Studio CC0 models")
[ -f ref/base_female.zip ] || curl -fL -o ref/base_female.zip https://opengameart.org/sites/default/files/base_female.zip
[ -d ref/x/base_female ] || (mkdir -p ref/x/base_female && unzip -q ref/base_female.zip -d ref/x/base_female)
# VRoid 견본 머리카락 (CC0, 같은 페이지) → python3 ETC/Tools/hair_vroid.py "$B/ref/x" 로 data/vroid_hair_*.npz 를 다시 뽑을 때만
for h in hairsample_female hairsample_male avatarsample_d_0 avatarsample_e avatarsample_f avatarsample_g sakurada_fumiriya sendagaya_shino; do
  [ -f ref/$h.zip ] || curl -fL -o ref/$h.zip https://opengameart.org/sites/default/files/$h.zip
  [ -d ref/x/$h ] || (mkdir -p ref/x/$h && unzip -q ref/$h.zip -d ref/x/$h)
done
# MakeHuman 기본 몸·변형 (CC0, MPFB 2.0.0-a2 안의 data 폴더)
[ -f mh/mpfb.zip ] || curl -fL -o mh/mpfb.zip https://download.tuxfamily.org/makehuman/releases/mpfb-2.0.0-a2.zip
[ -d mh/x ] || (mkdir -p mh/x && unzip -q mh/mpfb.zip -d mh/x)
echo "BodyParts3D 뼈 OBJ 폴더: $(dirname "$(find "$B/bp3d/objs" -name '*.obj' | head -1)")"
echo "BodyParts3D 근육 OBJ 폴더: $(dirname "$(find "$B/bp3d_isa" -name '*.obj' | head -1)")"
echo "VRoid VRM: $(find "$B/ref/x/base_female" -name '*.vrm' | head -1)"
echo "VRoid 견본 폴더 (hair_vroid.py 에 줄 것): $B/ref/x"
echo "MPFB data: $(find "$B/mh/x" -type d -name data -path '*mpfb*' | head -1)"
