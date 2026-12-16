"""North gate front. Hand-shaped outlines in a common top-down drafting plane.
Reference and view direction are documented in docs/art/VISUAL_UPGRADE.md.
"""
import bpy

# Each line is a separate painted form. Further contours subtract counters.
def inscription(geom):
    def stroke(*contours):
        curve = bpy.data.curves.new('Gate brush', 'CURVE')
        curve.dimensions = '2D'
        curve.fill_mode = 'BOTH'
        for contour in contours:
            values = list(map(float, contour.split()))
            assert len(values) % 2 == 0
            ring = list(zip(values[::2], values[1::2]))
            for _ in range(2):
                ring = [(x+(a-x)*u, y+(b-y)*u)
                        for (x,y),(a,b) in zip(ring,ring[1:]+ring[:1]) for u in (.18,.82)]
            line = curve.splines.new('POLY')
            line.use_cyclic_u = True
            line.points.add(len(ring)-1)
            for p,(x,y) in zip(line.points,ring):
                p.co = ((x-824)*.003435,(177-y)*.003435,0,1)
        # The stone face is at z=4.986. Sink the sides into the panel.
        curve.extrude=.011
        obj=bpy.data.objects.new('Carved strokes',curve)
        bpy.context.scene.collection.objects.link(obj)
        evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        mesh=evaluated.to_mesh()
        assert len(mesh.polygons)>0
        geom('cinnabar',[(v.co.x,9.12+v.co.y,4.984-v.co.z) for v in mesh.vertices],
             [tuple(p.vertices) for p in mesh.polygons],False)
        evaluated.to_mesh_clear()
        bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.curves.remove(curve)

    # 國
    stroke('1336 79 1365 94 1375 205 1382 274 1367 290 1341 266 1334 142')
    stroke('1354 71 1435 54 1500 53 1550 63 1560 91 1551 141 1540 289 1524 306 1499 298 1475 270 1380 277 1373 256 1457 240 1481 238 1512 268 1524 103 1509 91 1457 87 1383 104')
    stroke('1371 120 1431 111 1487 101 1512 126 1473 136 1384 149')
    stroke('1420 82 1451 75 1474 138 1487 194 1521 238 1510 259 1474 223 1444 156')
    stroke('1482 81 1500 80 1509 99 1499 111 1476 104')
    stroke('1370 168 1391 164 1445 148 1457 165 1434 203 1395 210 1373 192',
           '1399 180 1429 171 1417 188 1404 192')
    stroke('1366 228 1407 221 1463 205 1461 220 1437 233 1375 244')
    stroke('1501 139 1519 162 1495 212 1454 258 1426 252 1453 222 1484 172')
    # 立
    stroke('1164 85 1189 57 1207 77 1225 87 1213 121 1184 136 1169 123')
    stroke('1094 148 1114 142 1168 144 1258 125 1281 154 1270 168 1161 175 1103 179')
    stroke('1151 170 1161 170 1175 195 1196 182 1161 242 1139 240 1123 211 1144 192')
    stroke('1212 166 1245 174 1257 193 1225 247 1290 256 1299 290 1260 287 1200 277 1101 295 1078 276 1092 255 1164 251 1182 243 1213 202')
    # 中
    stroke('829 123 839 97 864 122 904 111 973 100 1040 92 1058 103 1065 136 1055 148 1025 152 995 171 1021 202 1004 211 978 206 908 217 877 232 853 215',
           '872 163 924 147 993 126 967 161 924 178 884 188')
    stroke('919 71 945 42 971 71 960 98 958 300 943 316 920 300 925 256 928 99')
    # 山
    stroke('573 215 582 184 603 201 614 236 757 224 767 191 790 176 807 201 804 224 779 284 756 291 741 262 675 264 593 278 572 265 578 237')
    stroke('665 98 692 65 723 90 711 145 707 260 669 255 676 121')
    # 大
    stroke('332 163 390 154 461 145 489 138 518 163 502 178 434 182 372 193 343 196')
    stroke('390 77 419 56 448 70 441 112 435 177 397 253 354 288 337 283 317 258 345 264 373 233 401 179 409 101')
    stroke('411 185 429 171 490 243 559 291 504 298 477 294 443 251')
    # 學
    stroke('115 79 137 73 149 91 143 157 127 158')
    stroke('150 58 158 43 178 60 172 143 157 169')
    stroke('160 68 202 89 211 100 177 150 163 138 187 101 160 90')
    stroke('171 86 206 58 197 39 223 39 226 60 192 107')
    stroke('165 125 178 110 219 132 209 150')
    stroke('210 83 233 92 258 86 257 77 234 76 225 57 288 49 297 66 272 111 248 153 228 154 244 118 217 122')
    stroke('211 130 256 116 260 129 223 153 206 152')
    stroke('89 208 113 155 134 170 166 157 242 145 287 154 306 184 296 198 262 190 238 199 258 169 200 171 148 181 126 200 115 224')
    stroke('140 201 175 188 250 179 255 196 238 223 271 222 282 244 261 249 235 246 227 285 208 309 180 312 139 286 143 275 185 289 208 264 207 249 150 258 126 252 133 233 204 223 198 211 169 212',
           '204 199 223 196 214 211')
