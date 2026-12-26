#!/bin/bash
# 컴파일 검사에 쓰는 유니티 라이브러리를 ~/unity 에 받는다 (한 번만, 1~2분). 판 번호는 check.yml 과 같아야 한다.
set -eo pipefail
[ -d ~/unity/Editor/Data/Managed ] && [ -d ~/unity/Editor/Data/NetStandard ] && { echo "이미 있음"; exit 0; }
cd "$(dirname "$0")/../../.."
V=$(sed -n 's/^ *UNITY_VERSION: *//p' .github/workflows/check.yml); C=$(sed -n 's/^ *UNITY_CHANGESET: *//p' .github/workflows/check.yml)
mkdir -p ~/unity; cd ~/unity
curl -sSfL "https://download.unity3d.com/download_unity/$C/LinuxEditorInstaller/Unity-$V.tar.xz" \
  | tar -xJ --wildcards 'Editor/Data/Managed/*' 'Editor/Data/NetCoreRuntime/*' 'Editor/Data/DotNetSdkRoslyn/*' 'Editor/Data/NetStandard/*'
echo "받음"
