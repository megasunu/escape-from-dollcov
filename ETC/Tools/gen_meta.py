#!/usr/bin/env python3
"""GAME/Assets 아래 파일·폴더 중 .meta 파일이 없는 것에 고정 식별자를 가진 .meta 파일을 만든다.
식별자는 경로에서 계산하므로 몇 번을 실행해도 같다."""
import hashlib, os, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "GAME")
ASSETS = os.path.join(ROOT, "Assets")

def guid(rel):
    return hashlib.md5(("dollcov:" + rel).encode()).hexdigest()

def meta_for(rel, is_dir):
    g = guid(rel)
    if is_dir:
        return f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    ext = os.path.splitext(rel)[1].lower()
    if ext == ".cs":
        return (f"fileFormatVersion: 2\nguid: {g}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n"
                "  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n"
                "  assetBundleName: \n  assetBundleVariant: \n")
    if ext == ".asmdef":
        return f"fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext in (".md", ".txt", ".json"):
        return f"fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == ".shader":
        return (f"fileFormatVersion: 2\nguid: {g}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n"
                "  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    if ext == ".cginc":
        return f"fileFormatVersion: 2\nguid: {g}\nShaderIncludeImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    return None  # 그 밖의 파일은 유니티가 만들게 둔다

made = 0
for dirpath, dirnames, filenames in os.walk(ASSETS):
    dirnames[:] = [d for d in dirnames if not d.startswith(".")]
    for name in dirnames + filenames:
        if name.endswith(".meta") or name.startswith("."):
            continue
        full = os.path.join(dirpath, name)
        meta = full + ".meta"
        if os.path.exists(meta):
            continue
        rel = os.path.relpath(full, ROOT).replace(os.sep, "/")
        text = meta_for(rel, os.path.isdir(full))
        if text is None:
            continue
        with open(meta, "w", newline="\n") as f:
            f.write(text)
        made += 1
print(f".meta 파일 {made}개 생성")
