#!/usr/bin/env python3
"""블렌더(.blend) 파일에서 물체 곡면(정점·면)만 꺼내는 작은 읽개. 참고 모형 비교용 (ETC/Tools/body_import.py).

옛 형식(MVert·MFace/MPoly)과 새 형식(이름 붙은 속성 층: position, .corner_vert, 면 시작 번호)을 모두 읽는다.
압축(gzip, zstd 는 제외)된 파일도 읽는다.
"""
import gzip, struct, sys
import numpy as np


class Blend:
    def __init__(self, path):
        raw = open(path, "rb").read()
        if raw[:2] == b"\x1f\x8b": raw = gzip.decompress(raw)
        assert raw[:7] == b"BLENDER", "블렌더 파일이 아님"
        self.ptr = 8 if raw[7:8] == b"-" else 4
        self.le = raw[8:9] == b"v"
        self.e = "<" if self.le else ">"
        self.ver = int(raw[9:12])
        off = 12
        self.blocks = []
        P = "Q" if self.ptr == 8 else "I"
        hdr = struct.Struct(self.e + "4si" + P + "ii")
        while off < len(raw):
            code, size, old, sdna, count = hdr.unpack_from(raw, off)
            off += hdr.size
            self.blocks.append((code.rstrip(b"\0"), size, old, sdna, count, off))
            if code == b"ENDB": break
            off += size
        self.raw = raw
        self.addr = {b[2]: b for b in self.blocks}
        self._dna()

    def _dna(self):
        blk = [b for b in self.blocks if b[0] == b"DNA1"][0]
        r, o = self.raw, blk[5]
        def align(x): return (x + 3) & ~3
        assert r[o:o + 4] == b"SDNA"; o += 8
        n = struct.unpack_from(self.e + "i", r, o)[0]; o += 4
        names = []
        for _ in range(n):
            j = r.index(b"\0", o); names.append(r[o:j].decode()); o = j + 1
        o = align(o); assert r[o:o + 4] == b"TYPE"; o += 4
        n = struct.unpack_from(self.e + "i", r, o)[0]; o += 4
        types = []
        for _ in range(n):
            j = r.index(b"\0", o); types.append(r[o:j].decode()); o = j + 1
        o = align(o); assert r[o:o + 4] == b"TLEN"; o += 4
        tlen = struct.unpack_from(self.e + "%dh" % n, r, o); o = align(o + 2 * n)
        assert r[o:o + 4] == b"STRC"; o += 4
        n = struct.unpack_from(self.e + "i", r, o)[0]; o += 4
        structs = []
        for _ in range(n):
            t, nf = struct.unpack_from(self.e + "hh", r, o); o += 4
            fields = []
            for _ in range(nf):
                ft, fn = struct.unpack_from(self.e + "hh", r, o); o += 4
                fields.append((types[ft], names[fn]))
            structs.append((types[t], fields))
        self.names, self.types, self.tlen, self.structs = names, types, tlen, structs
        self.sidx = {s[0]: i for i, s in enumerate(structs)}

    def _fsize(self, t, name):
        if name.startswith("*") or name.startswith("(*"): base = self.ptr
        else: base = self.tlen[self.types.index(t)]
        cnt = 1
        for part in name.split("[")[1:]: cnt *= int(part.rstrip("]"))
        return base * cnt

    def layout(self, sname):
        """구조 이름 → {필드 이름: (형, 이름 원문, 위치)}."""
        out, o = {}, 0
        for t, n in self.structs[self.sidx[sname]][1]:
            key = n.lstrip("*").split("[")[0].replace("(", "").replace(")", "")
            out[key] = (t, n, o); o += self._fsize(t, n)
        return out

    def get(self, off, sname, field):
        t, n, fo = self.layout(sname)[field]
        r = self.raw; e = self.e
        if n.startswith("*") or n.startswith("(*"):
            return struct.unpack_from(e + ("Q" if self.ptr == 8 else "I"), r, off + fo)[0]
        fmt = {"int": "i", "short": "h", "char": "b", "float": "f", "uchar": "B", "int64_t": "q", "uint64_t": "Q"}.get(t)
        if fmt and "[" not in n: return struct.unpack_from(e + fmt, r, off + fo)[0]
        if t == "char": return r[off + fo: off + fo + self._fsize(t, n)].split(b"\0")[0].decode(errors="ignore")
        return off + fo

    def block_at(self, ptr):
        return self.addr.get(ptr)

    def meshes(self):
        """[(이름, 정점 (n,3), 면 목록)]."""
        out = []
        for b in self.blocks:
            if b[0] != b"ME": continue
            st = self.structs[b[3]][0]
            off = b[5]
            name = self.get(off, st, "id")
            name = self.get(self.get(off, st, "id"), "ID", "name") if isinstance(name, int) else name
            V, F = self._mesh(off, st)
            if V is not None: out.append((name, V, F))
        return out

    def _arr(self, ptr, dtype, cols):
        b = self.block_at(ptr)
        if b is None: return None
        return np.frombuffer(self.raw, dtype, b[1] // np.dtype(dtype).itemsize, b[5]).reshape(-1, cols) if cols > 1 else \
            np.frombuffer(self.raw, dtype, b[1] // np.dtype(dtype).itemsize, b[5])

    def _layers(self, off, st, field):
        """CustomData 의 층들: [(이름, 자료 포인터)]."""
        cd = self.get(off, st, field)
        lay_ptr = self.get(cd, "CustomData", "layers")
        tot = self.get(cd, "CustomData", "totlayer")
        b = self.block_at(lay_ptr)
        if b is None: return []
        L = self.layout("CustomDataLayer"); size = sum(self._fsize(t, n) for t, n in self.structs[self.sidx["CustomDataLayer"]][1])
        out = []
        for i in range(tot):
            o = b[5] + i * size
            out.append((self.get(o, "CustomDataLayer", "name"), self.get(o, "CustomDataLayer", "type"), self.get(o, "CustomDataLayer", "data")))
        return out

    def _mesh(self, off, st):
        L = self.layout(st)
        f32, i32 = self.e + "f4", self.e + "i4"
        nv = self.get(off, st, "totvert") if "totvert" in L else self.get(off, st, "verts_num")
        # 새 형식: 이름 붙은 위치 층
        if "vert_data" in L or "vdata" in L:
            vfield = "vert_data" if "vert_data" in L else "vdata"
            pos = None
            for nm, tp, dp in self._layers(off, st, vfield):
                if nm == "position": pos = self._arr(dp, f32, 3)
            if pos is None and "mvert" in L:
                mv = self.block_at(self.get(off, st, "mvert"))
                if mv:
                    msz = mv[1] // max(1, nv)
                    pos = np.array([struct.unpack_from(self.e + "3f", self.raw, mv[5] + i * msz) for i in range(nv)])
            if pos is None:
                for nm, tp, dp in self._layers(off, st, vfield):
                    if tp == 0:  # 옛 MVert 층
                        mv = self.block_at(dp); msz = mv[1] // max(1, nv)
                        pos = np.array([struct.unpack_from(self.e + "3f", self.raw, mv[5] + i * msz) for i in range(nv)])
            faces = []
            if "face_offset_indices" in L:
                offs = self._arr(self.get(off, st, "face_offset_indices"), i32, 1)
                cv = None
                for nm, tp, dp in self._layers(off, st, "corner_data"):
                    if nm == ".corner_vert": cv = self._arr(dp, i32, 1)
                if offs is not None and cv is not None:
                    faces = [list(cv[offs[i]:offs[i + 1]]) for i in range(len(offs) - 1)]
            elif "mface" in L and self.block_at(self.get(off, st, "mface")):
                mf = self.block_at(self.get(off, st, "mface")); nf = mf[4]; sz = mf[1] // nf
                for i in range(nf):
                    v = struct.unpack_from(self.e + "4I", self.raw, mf[5] + i * sz)
                    faces.append([x for x in v if x] if v[3] == 0 and v[2] != 0 else list(v[:4] if v[3] else v[:3]))
                    if v[3] == 0: faces[-1] = list(v[:3])
            elif "mpoly" in L and self.block_at(self.get(off, st, "mpoly")):
                mp = self.block_at(self.get(off, st, "mpoly")); ml = self.block_at(self.get(off, st, "mloop"))
                psz = mp[1] // mp[4]; lsz = ml[1] // ml[4]
                loops = [struct.unpack_from(self.e + "I", self.raw, ml[5] + i * lsz)[0] for i in range(ml[4])]
                for i in range(mp[4]):
                    ls, tl = struct.unpack_from(self.e + "ii", self.raw, mp[5] + i * psz)
                    faces.append(loops[ls:ls + tl])
            return (np.asarray(pos, float) if pos is not None else None), faces
        return None, []


def triangles(faces):
    T = []
    for f in faces:
        for k in range(1, len(f) - 1): T.append([f[0], f[k], f[k + 1]])
    return np.array(T, np.int64)


if __name__ == "__main__":
    for name, V, F in Blend(sys.argv[1]).meshes():
        print(name, None if V is None else V.shape, len(F), None if V is None else (V.min(0).round(3), V.max(0).round(3)))
