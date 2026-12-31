# -*- coding: utf-8 -*-
"""剥离 javac 25 生成的 MethodParameters 属性，避免旧版 d8 解析匿名类时崩溃。
用法：python scripts/strip_method_parameters.py <class 输出目录>
"""
import struct
import sys
from pathlib import Path


def strip_method_parameters(data: bytes):
    assert data[:4] == b"\xca\xfe\xba\xbe"
    p = 8
    cp_count = struct.unpack_from(">H", data, p)[0]
    p += 2
    utf = {}
    i = 1
    while i < cp_count:
        tag = data[p]
        p += 1
        if tag == 1:
            length = struct.unpack_from(">H", data, p)[0]
            p += 2
            utf[i] = data[p:p + length].decode("utf-8", "replace")
            p += length
        elif tag in (3, 4, 9, 10, 11, 12, 17, 18):
            p += 4
        elif tag in (5, 6):
            p += 8
            i += 1
        elif tag in (7, 8, 16, 19, 20):
            p += 2
        elif tag == 15:
            p += 3
        else:
            raise ValueError("unsupported constant pool tag: %s" % tag)
        i += 1

    target = {k for k, v in utf.items() if v == "MethodParameters"}
    out = bytearray(data[:p])

    def copy(n):
        nonlocal p
        out.extend(data[p:p + n])
        p += n

    copy(6)
    ic = struct.unpack_from(">H", data, p)[0]
    copy(2 + 2 * ic)

    removed = 0
    for _ in range(2):  # fields, methods
        count = struct.unpack_from(">H", data, p)[0]
        copy(2)
        for _ in range(count):
            copy(6)
            attr_count = struct.unpack_from(">H", data, p)[0]
            copy(2)
            kept = 0
            attrs = bytearray()
            for _ in range(attr_count):
                name_idx, length = struct.unpack_from(">HI", data, p)
                p += 6
                info = data[p:p + length]
                p += length
                if name_idx in target:
                    removed += 1
                else:
                    attrs.extend(struct.pack(">HI", name_idx, length))
                    attrs.extend(info)
                    kept += 1
            out[-2:] = struct.pack(">H", kept)
            out.extend(attrs)

    count = struct.unpack_from(">H", data, p)[0]
    copy(2)
    kept = 0
    attrs = bytearray()
    for _ in range(count):
        name_idx, length = struct.unpack_from(">HI", data, p)
        p += 6
        info = data[p:p + length]
        p += length
        if name_idx in target:
            removed += 1
        else:
            attrs.extend(struct.pack(">HI", name_idx, length))
            attrs.extend(info)
            kept += 1
    out[-2:] = struct.pack(">H", kept)
    out.extend(attrs)
    assert p == len(data)
    return bytes(out), removed


def main():
    if len(sys.argv) < 2:
        raise SystemExit("usage: strip_method_parameters.py <class_dir>")
    root = Path(sys.argv[1])
    total = 0
    for f in root.rglob("*.class"):
        new_data, removed = strip_method_parameters(f.read_bytes())
        if removed:
            f.write_bytes(new_data)
        total += removed
    print("stripped MethodParameters attributes:", total)


if __name__ == "__main__":
    main()
