"""Validate delivered OBJ data and its manifest, independently of the model generator."""
import gzip
import hashlib
import argparse
import json
import math
import struct
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
FOLDER = ROOT / 'code/Assets/RealmOfInk/Art/Kangleyuan'


def verify_landmarks():
    data = ROOT / 'code/Assets/RealmOfInk/Combat/Resources/Lingnan.bytes'
    vertex = struct.Struct('<fffbbb4s')
    pending = {'College', 'Mark', 'Gate', 'Hall'}
    with gzip.open(data, 'rb') as asset:
        assert asset.read(4) == b'LY03'
        while pending:
            name = asset.read(int.from_bytes(asset.read(1), 'little')).decode()
            count, indices = struct.unpack('<II', asset.read(8))
            vertices = asset.read(count * vertex.size)
            faces = asset.read(indices * 4)
            if name not in pending:
                continue
            pending.remove(name)
            assert indices and indices % 3 == 0
            used = {i for i, in struct.iter_unpack('<I', faces)}
            assert min(used) >= 0 and max(used) < count
            points = [vertex.unpack_from(vertices, index * vertex.size) for index in used]
            assert all(math.isfinite(v) for p in points for v in p[:3])
            if name == 'Gate':
                # Only referenced red vertices count. Test the two faces separately.
                red = [(x, y, z) for x, y, z, *_, rgba in points if rgba == bytes.fromhex('ad182100')]
                for side, letters in [(-1, 6), (1, 8)]:
                    pitch = 5.55 / letters
                    for column in range(letters):
                        center = (column - (letters - 1) / 2) * pitch
                        heights = [y for x, y, z in red if abs(x - center) < pitch * .48 and
                                   abs(z - (7 + side * 2.027)) < .002]
                        assert heights and max(heights) - min(heights) > .37, (side, column)
                # Front calligraphy has an elongated vertical on 中 and a low 山.
                def relief_height(center):
                    ys = [y for x, y, z in red if abs(x-center)<.374 and abs(z-4.973)<.001]
                    assert ys, center
                    return max(ys)-min(ys)
                assert relief_height(.42) > relief_height(-.45) + .10
                assert relief_height(-2.16) > .86 and relief_height(2.14) > .78
                # No solid mesh across the central passage when the separate barrier opens.
                assert not any(abs(x) < 2.7 and y < 5 for x, y, *_ in points)
            if name == 'Mark':
                assert all(abs(x - 12.649) < .001 and 6.62 < y < 7.78 for x, y, *_ in points)
            if name == 'Hall':
                assert all(any(y > 19 and abs(x - side * 8.19) < .2 for x, y, *_ in points)
                           for side in (-1, 1))
            if name == 'College':
                assert any(y > 19 and abs(z + 36.745) < 2 for x, y, z, *_ in points)
    print('Landmark meshes and gateway lettering passed')


def verify(reproduce=None):
    verify_landmarks()
    manifest = json.loads((FOLDER / 'model-manifest.json').read_text(encoding='utf-8'))
    checks = []
    for record in manifest['models']:
        path = FOLDER / record['file']
        data = path.read_bytes()
        assert hashlib.sha256(data).hexdigest() == record['sha256'], path.name
        assert len(data) == record['bytes'], path.name
        positions, normals, uv, faces = [], [], [], []
        for line in data.decode('utf-8').splitlines():
            fields = line.split()
            if not fields:
                continue
            if fields[0] == 'v': positions.append(tuple(map(float, fields[1:])))
            elif fields[0] == 'vn': normals.append(tuple(map(float, fields[1:])))
            elif fields[0] == 'vt': uv.append(tuple(map(float, fields[1:])))
            elif fields[0] == 'f': faces.append([tuple(map(int, token.split('/'))) for token in fields[1:]])
        assert len(positions) == record['vertices']
        assert len(faces) == record['triangles']
        assert all(len(p) == 3 and all(map(math.isfinite, p)) for p in positions)
        assert all(abs(math.sqrt(sum(v*v for v in n))-1) < 2e-5 for n in normals)
        assert all(len(t) == 2 and all(map(math.isfinite, t)) for t in uv)
        for face in faces:
            assert len(face) == 3
            for vertex in face:
                assert len(vertex) == 3
                assert 1 <= vertex[0] <= len(positions)
                assert 1 <= vertex[1] <= len(uv)
                assert 1 <= vertex[2] <= len(normals)
        bounds = [[min(v[i] for v in positions) for i in range(3)], [max(v[i] for v in positions) for i in range(3)]]
        for actual, label in zip(bounds, ['min', 'max']):
            assert all(abs(a-b) < 2e-5 for a, b in zip(actual, record['bounds'][label]))
        checks.append({'file': path.name, 'vertices': len(positions), 'triangles': len(faces), 'valid': True})
    for line in (FOLDER / 'Kangleyuan.mtl').read_text(encoding='utf-8').splitlines():
        fields = line.split()
        if fields and fields[0] in ['map_Kd', 'map_d', 'map_Bump']:
            texture = FOLDER / fields[-1]
            data = texture.read_bytes()
            assert data[:8] == b'\x89PNG\r\n\x1a\n'
            assert struct.unpack_from('>II', data, 16) == (512, 512)
    if reproduce:
        for record in manifest['models']:
            assert (FOLDER / record['file']).read_bytes() == (reproduce / record['file']).read_bytes(), record['file']
        for name in ['Kangleyuan.mtl', 'model-manifest.json','Resources/Kangyuan.bytes']:
            assert (FOLDER / name).read_bytes() == (reproduce / name).read_bytes(), name
    print(json.dumps({'models': checks, 'textures': len(list((FOLDER / 'Textures').glob('*.png')))}, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--reproduce', type=Path)
    verify(parser.parse_args().reproduce)
