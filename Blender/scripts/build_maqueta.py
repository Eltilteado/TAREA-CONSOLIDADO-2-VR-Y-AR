# -*- coding: utf-8 -*-
"""
Banco Andino · Grupo 7 (NRC 30188) · Escenario 6 «Respuesta a incidentes»
Script de Blender que construye todas las piezas low-poly de la maqueta,
las unifica en una única paleta de textura (64x64 px, material compartido),
guarda el archivo fuente .blend y exporta un FBX por pieza.

Probado con Blender 4.5.9 LTS (Windows x64).

Ejecución (desde la carpeta del proyecto):
    blender -b --factory-startup -P Blender/scripts/build_maqueta.py

Salidas:
    Blender/BancoAndino_Maqueta.blend            fuente editable (textura empaquetada)
    Blender/FBX/<Pieza>.fbx                      un FBX por pieza (pivote al centro de la base)
    Blender/FBX/Paleta_BancoAndino.png           textura de paleta referenciada por los FBX
    Blender/preview_piezas.png                   render de control
    (copia) BancoAndino_G7_Unity/Assets/BancoAndino/Modelos/  FBX + textura para Unity

Convención de unidades: 1 unidad Blender = 1 unidad Unity. La maqueta mide
3,2 x 2,2 unidades; en AR se escala para caber en una tarjeta de 15 cm.
Las piezas miran hacia -Y en Blender (vista frontal), es decir, hacia el
jugador que observa la maqueta por el frente abierto.
"""
import bpy
import bmesh
import json
import math
import os
import shutil
import struct
import zlib
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
FUENTES = os.path.join(ROOT, "Blender", "Fuentes")
OUT_FBX = os.path.join(ROOT, "Blender", "FBX")
BLEND_PATH = os.path.join(ROOT, "Blender", "BancoAndino_Maqueta.blend")
UNITY_MODELOS = os.path.join(ROOT, "BancoAndino_G7_Unity", "Assets", "BancoAndino", "Modelos")
LAYOUT_JSON = os.path.join(ROOT, "Blender", "layout_maqueta.json")

# ---------------------------------------------------------------------------
# Paleta 4x4 (16 colores). Gris y azul para el entorno, ámbar para alertas,
# verde para acciones ejecutadas. Índice -> (nombre, RGB 0-255)
# ---------------------------------------------------------------------------
PALETA = [
    ("gris_claro",   (201, 206, 214)),  # 0 piso
    ("gris_medio",   (138, 147, 158)),  # 1
    ("gris_oscuro",  (59, 66, 75)),     # 2
    ("azul_banco",   (31, 78, 140)),    # 3
    ("azul_claro",   (91, 141, 214)),   # 4
    ("laminado",     (217, 221, 227)),  # 5 cubiertas de escritorio
    ("papel",        (244, 244, 240)),  # 6
    ("negro",        (26, 28, 31)),     # 7
    ("ambar",        (242, 169, 0)),    # 8 alertas
    ("verde",        (46, 158, 79)),    # 9 acciones ejecutadas
    ("rojo",         (192, 57, 43)),    # 10 feriado
    ("planta",       (79, 138, 60)),    # 11
    ("pantalla",     (13, 27, 42)),     # 12 pantalla apagada
    ("azul_pantalla", (44, 111, 183)),  # 13
    ("crema",        (232, 225, 208)),  # 14
    ("metal",        (165, 173, 184)),  # 15
]
C = {n: i for i, (n, _) in enumerate(PALETA)}
SW = 16  # píxeles por muestra
ATLAS = SW * 4


def write_png(path, w, h, rows):
    """PNG RGB sin dependencias externas."""
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(t, d):
        c = struct.pack(">I", len(d)) + t + d
        return c + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)


def build_palette_png(path):
    rows = []
    for y in range(ATLAS):
        r = []
        for x in range(ATLAS):
            i = (y // SW) * 4 + (x // SW)
            r += list(PALETA[i][1])
        rows.append(r)
    write_png(path, ATLAS, ATLAS, rows)


def uv_of(idx):
    col, row = idx % 4, idx // 4
    return ((col + 0.5) / 4.0, 1.0 - (row + 0.5) / 4.0)


# ---------------------------------------------------------------------------
# Utilidades de malla
# ---------------------------------------------------------------------------
class MeshBuilder:
    """Acumula cajas, prismas y cilindros con un color de paleta por cara."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def _color_face(self, f, idx):
        u, v = uv_of(idx)
        for l in f.loops:
            l[self.uv].uv = (u, v)

    def box(self, cx, cy, cz0, sx, sy, sz, color, top=None, front=None):
        """Caja con base en z=cz0. top/front permiten otro color en esas caras."""
        x0, x1 = cx - sx / 2, cx + sx / 2
        y0, y1 = cy - sy / 2, cy + sy / 2
        z0, z1 = cz0, cz0 + sz
        v = [self.bm.verts.new(p) for p in [
            (x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
        faces = {
            "bottom": (v[0], v[3], v[2], v[1]),
            "top": (v[4], v[5], v[6], v[7]),
            "front": (v[0], v[1], v[5], v[4]),   # -Y
            "back": (v[2], v[3], v[7], v[6]),
            "left": (v[3], v[0], v[4], v[7]),
            "right": (v[1], v[2], v[6], v[5]),
        }
        for k, vs in faces.items():
            f = self.bm.faces.new(vs)
            c = color
            if k == "top" and top is not None:
                c = top
            if k == "front" and front is not None:
                c = front
            self._color_face(f, c)
        return v

    def poly_prism_x(self, profile_yz, x0, x1, color, cap=None):
        """Extruye un perfil (lista de (y,z) en sentido antihorario visto desde +X) a lo largo de X."""
        a = [self.bm.verts.new((x0, y, z)) for y, z in profile_yz]
        b = [self.bm.verts.new((x1, y, z)) for y, z in profile_yz]
        n = len(profile_yz)
        f = self.bm.faces.new(list(reversed(a)))
        self._color_face(f, cap if cap is not None else color)
        f = self.bm.faces.new(b)
        self._color_face(f, cap if cap is not None else color)
        for i in range(n):
            j = (i + 1) % n
            f = self.bm.faces.new((a[i], a[j], b[j], b[i]))
            self._color_face(f, color)

    def cylinder(self, cx, cy, z0, r, h, color, seg=8, top=None):
        bot = [self.bm.verts.new((cx + r * math.cos(2 * math.pi * i / seg),
                                  cy + r * math.sin(2 * math.pi * i / seg), z0)) for i in range(seg)]
        tp = [self.bm.verts.new((v.co.x, v.co.y, z0 + h)) for v in bot]
        f = self.bm.faces.new(list(reversed(bot)))
        self._color_face(f, color)
        f = self.bm.faces.new(tp)
        self._color_face(f, top if top is not None else color)
        for i in range(seg):
            j = (i + 1) % seg
            f = self.bm.faces.new((bot[i], bot[j], tp[j], tp[i]))
            self._color_face(f, color)

    def quad_front(self, cx, y, z0, sx, sz, color):
        """Cara plana mirando a -Y (pantallas, etiquetas)."""
        x0, x1 = cx - sx / 2, cx + sx / 2
        v = [self.bm.verts.new(p) for p in [(x0, y, z0), (x1, y, z0), (x1, y, z0 + sz), (x0, y, z0 + sz)]]
        f = self.bm.faces.new(v)
        self._color_face(f, color)

    def quad_up(self, cx, cy, z, sx, sy, color):
        x0, x1, y0, y1 = cx - sx / 2, cx + sx / 2, cy - sy / 2, cy + sy / 2
        v = [self.bm.verts.new(p) for p in [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]]
        f = self.bm.faces.new(v)
        self._color_face(f, color)

    def to_object(self, name, collection):
        me = bpy.data.meshes.new(name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces[:])
        self.bm.to_mesh(me)
        self.bm.free()
        ob = bpy.data.objects.new(name, me)
        collection.objects.link(ob)
        return ob


def set_material(ob, mat):
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.material_index = 0
        p.use_smooth = False


def repivot_base_center(ob):
    """Pivote al centro de la base (X/Y centrados, Z mínimo)."""
    me = ob.data
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    off = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, min(zs)))
    me.transform(Matrix.Translation(-off))
    ob.location = (0, 0, 0)


# ---------------------------------------------------------------------------
# Importación de modelos externos
# ---------------------------------------------------------------------------
KENNEY_MAT = {
    "wood": C["laminado"], "woodDark": C["gris_oscuro"], "metal": C["metal"],
    "metalDark": C["negro"], "metalMedium": C["gris_medio"], "carpet": C["azul_banco"],
    "carpetDarker": C["azul_banco"], "carpetWhite": C["papel"], "plant": C["planta"],
    "lamp": C["papel"], "_defaultMat": C["gris_medio"],
}


def import_glb_joined(path, name, collection):
    before = set(o.name for o in bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o.name not in before]
    new_names = [o.name for o in new]
    meshes = [o for o in new if o.type == "MESH"]
    # aplicar transformaciones del árbol importado
    for o in meshes:
        o.data = o.data.copy()
        o.data.transform(o.matrix_world)
    base = meshes[0]
    for o in meshes:
        o.parent = None
        o.matrix_world = Matrix.Identity(4)
    with bpy.context.temp_override(active_object=base, selected_editable_objects=meshes, selected_objects=meshes):
        bpy.ops.object.join()
    base_name = base.name
    for n in new_names:
        o = bpy.data.objects.get(n)
        if o is not None and n != base_name:
            bpy.data.objects.remove(o, do_unlink=True)
    for c in base.users_collection:
        c.objects.unlink(base)
    collection.objects.link(base)
    base.name = name
    base.data.name = name
    return base


def color_by_material_name(ob, mapping, default):
    me = ob.data
    uvl = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        m = me.materials[p.material_index] if p.material_index < len(me.materials) else None
        key = m.name.split(".")[0] if m else "_defaultMat"
        u, v = uv_of(mapping.get(key, default))
        for li in p.loop_indices:
            uvl.data[li].uv = (u, v)


def color_by_texture_sample(ob, candidates):
    """Muestrea la textura original en el centro UV de cada cara y la asigna
    al color de paleta más cercano entre 'candidates'. Devuelve índices de paleta por cara."""
    me = ob.data
    mat = me.materials[0]
    img = None
    for n in mat.node_tree.nodes:
        if n.type == "TEX_IMAGE":
            img = n.image
    px = list(img.pixels)
    W, H = img.size
    uvl = me.uv_layers.active
    result = []
    for p in me.polygons:
        u = sum(uvl.data[li].uv.x for li in p.loop_indices) / len(p.loop_indices)
        v = sum(uvl.data[li].uv.y for li in p.loop_indices) / len(p.loop_indices)
        x = min(W - 1, max(0, int((u % 1.0) * W)))
        y = min(H - 1, max(0, int((v % 1.0) * H)))
        k = (y * W + x) * 4
        rgb = [px[k] ** (1 / 2.2) * 255, px[k + 1] ** (1 / 2.2) * 255, px[k + 2] ** (1 / 2.2) * 255]
        best = min(candidates, key=lambda c: sum((a - b) ** 2 for a, b in zip(rgb, PALETA[c][1])))
        result.append(best)
    for p, idx in zip(me.polygons, result):
        uu, vv = uv_of(idx)
        for li in p.loop_indices:
            uvl.data[li].uv = (uu, vv)
    return result


def split_faces(ob, predicate, new_name, collection):
    """Separa en un objeto nuevo las caras que cumplen predicate(poly)."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.faces.ensure_lookup_table()
    sel = [f for f in bm.faces if predicate(ob.data.polygons[f.index])]
    bm2 = bm.copy()
    # objeto nuevo: borrar las no seleccionadas
    bm2.faces.ensure_lookup_table()
    keep = {f.index for f in sel}
    bmesh.ops.delete(bm2, geom=[f for f in bm2.faces if f.index not in keep], context="FACES")
    bmesh.ops.delete(bm, geom=sel, context="FACES")
    me2 = bpy.data.meshes.new(new_name)
    bm2.to_mesh(me2)
    bm.to_mesh(ob.data)
    bm.free(); bm2.free()
    ob2 = bpy.data.objects.new(new_name, me2)
    collection.objects.link(ob2)
    ob2.matrix_world = ob.matrix_world.copy()
    return ob2


# ---------------------------------------------------------------------------
# Construcción de piezas
# ---------------------------------------------------------------------------
def build_all(col_piezas, mat):
    piezas = {}

    def reg(ob, desc):
        set_material(ob, mat)
        piezas[ob.name] = (ob, desc)
        return ob

    # --- Base, paredes y letreros ------------------------------------------
    mb = MeshBuilder()
    W, D, T = 3.2, 2.2, 0.06
    mb.box(0, 0, 0, W, D, T, C["gris_oscuro"], top=C["gris_oscuro"])
    nx, ny = 8, 6
    tx, ty = (W - 0.08) / nx, (D - 0.08) / ny
    for i in range(nx):
        for j in range(ny):
            c = C["gris_claro"] if (i + j) % 2 == 0 else C["metal"]
            mb.quad_up(-W / 2 + 0.04 + tx * (i + 0.5), -D / 2 + 0.04 + ty * (j + 0.5), T + 0.0005, tx, ty, c)
    # franja azul frontal (borde del tablero)
    mb.quad_front(0, -D / 2 - 0.0005, 0.015, W, 0.03, C["azul_banco"])
    reg(mb.to_object("Base_Piso", col_piezas), "Base rectangular con piso de baldosas (3,2 x 2,2)")

    mb = MeshBuilder()
    mb.box(0, 0, 0, W, 0.06, 0.55, C["gris_claro"], top=C["azul_banco"])
    mb.quad_front(0, -0.0305, 0.40, W, 0.06, C["azul_banco"])  # franja corporativa
    reg(mb.to_object("Pared_Fondo", col_piezas), "Pared baja del fondo")

    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.06, D - 0.06, 0.55, C["gris_claro"], top=C["azul_banco"])
    reg(mb.to_object("Pared_Lateral", col_piezas), "Pared baja lateral izquierda (fondo)")

    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.62, 0.02, 0.14, C["azul_banco"])
    reg(mb.to_object("Letrero", col_piezas), "Letrero azul (el texto se agrega en Unity)")

    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.03, 0.03, 0.42, C["gris_medio"])
    mb.box(0, 0, 0.0, 0.2, 0.12, 0.02, C["gris_oscuro"])
    mb.box(0, 0.0, 0.42, 0.62, 0.025, 0.36, C["azul_banco"], front=C["papel"])
    reg(mb.to_object("Panel_Plan_Tablero", col_piezas), "Tablero del plan de respuesta (anclaje Panel_Plan)")

    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.26, 0.16, 0.05, C["gris_oscuro"])
    mb.box(0, 0, 0.05, 0.05, 0.05, 0.12, C["metal"])
    mb.box(0, 0, 0.17, 0.42, 0.05, 0.16, C["negro"], front=C["pantalla"])
    reg(mb.to_object("Base_Cronometro", col_piezas), "Pedestal del cronómetro 3D (anclaje Cronometro_3D)")

    # Anillo de foco (marca del objeto a inspeccionar)
    mb = MeshBuilder()
    seg, r0, r1 = 16, 0.20, 0.24
    inner = [mb.bm.verts.new((r0 * math.cos(2 * math.pi * i / seg), r0 * math.sin(2 * math.pi * i / seg), 0.0)) for i in range(seg)]
    outer = [mb.bm.verts.new((r1 * math.cos(2 * math.pi * i / seg), r1 * math.sin(2 * math.pi * i / seg), 0.0)) for i in range(seg)]
    for i in range(seg):
        j = (i + 1) % seg
        f = mb.bm.faces.new((inner[i], outer[i], outer[j], inner[j]))
        mb._color_face(f, C["ambar"])
    reg(mb.to_object("Anillo_Foco", col_piezas), "Anillo ámbar que marca el objeto a inspeccionar")

    # --- Teléfono de escritorio (no se halló uno CC0 de oficina 2016) -------
    mb = MeshBuilder()
    mb.poly_prism_x([(-0.05, 0.0), (0.045, 0.0), (0.045, 0.028), (-0.05, 0.045)], -0.06, 0.06, C["negro"])
    mb.box(0.012, -0.004, 0.0, 0.07, 0.06, 0.0005, C["negro"])
    # teclado sobre el plano inclinado (placa)
    mb.quad_up(0.02, 0.005, 0.0375, 0.05, 0.05, C["gris_medio"])
    for i in range(3):
        for j in range(4):
            mb.box(0.003 + i * 0.017, -0.012 + j * 0.012, 0.038 - j * 0.0018, 0.011, 0.008, 0.004, C["papel"])
    # auricular sobre la horquilla izquierda
    mb.box(-0.035, 0.0, 0.047, 0.04, 0.115, 0.018, C["negro"])
    mb.box(-0.035, -0.05, 0.040, 0.045, 0.03, 0.025, C["gris_oscuro"])
    mb.box(-0.035, 0.05, 0.040, 0.045, 0.03, 0.025, C["gris_oscuro"])
    reg(mb.to_object("Telefono", col_piezas), "Teléfono de escritorio (modelado con primitivas)")

    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.012, 0.006, 0.006, C["gris_oscuro"])
    reg(mb.to_object("Telefono_Luz", col_piezas), "LED de llamada del teléfono (estado)")

    # --- Documentos ---------------------------------------------------------
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.10, 0.14, 0.004, C["papel"])
    mb.quad_up(0, 0.05, 0.0045, 0.09, 0.025, C["azul_banco"])
    for k in range(5):
        mb.quad_up(-0.01, 0.02 - k * 0.018, 0.0045, 0.07, 0.006, C["gris_medio"])
    reg(mb.to_object("Documento_Solicitud", col_piezas), "Documento de solicitud de congelamiento")

    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.10, 0.14, 0.004, C["papel"])
    mb.quad_up(0, 0.05, 0.0045, 0.09, 0.022, C["rojo"])
    for k in range(4):
        mb.quad_up(-0.01, 0.022 - k * 0.018, 0.0045, 0.07, 0.006, C["gris_medio"])
    reg(mb.to_object("Orden_Congelamiento", col_piezas), "Orden de congelamiento de fondos (objeto táctil)")

    mb = MeshBuilder()
    mb.quad_up(0, 0, 0, 0.06, 0.035, C["ambar"])
    reg(mb.to_object("Orden_Sello", col_piezas), "Sello sobre la orden: ámbar (leída 9:11) / verde (confirmada)")

    # --- Calendario de escritorio (prisma triangular) -----------------------
    mb = MeshBuilder()
    mb.poly_prism_x([(-0.035, 0.0), (0.035, 0.0), (0.0, 0.085)], -0.055, 0.055, C["gris_oscuro"])
    reg(mb.to_object("Calendario", col_piezas), "Calendario de escritorio")
    mb = MeshBuilder()
    # hoja frontal inclinada (se exporta como pieza aparte para cambiar estado)
    bmv = [mb.bm.verts.new(p) for p in [(-0.05, -0.037, 0.004), (0.05, -0.037, 0.004), (0.05, -0.003, 0.08), (-0.05, -0.003, 0.08)]]
    f = mb.bm.faces.new(bmv); mb._color_face(f, C["papel"])
    bmv = [mb.bm.verts.new(p) for p in [(-0.05, -0.0045, 0.066), (0.05, -0.0045, 0.066), (0.05, -0.0015, 0.081), (-0.05, -0.0015, 0.081)]]
    f = mb.bm.faces.new(bmv); mb._color_face(f, C["rojo"])
    reg(mb.to_object("Calendario_Hoja", col_piezas), "Hoja del calendario: feriado en Filipinas")

    # --- Monitor plano 2016 (pantalla separada) -----------------------------
    mb = MeshBuilder()
    mb.box(0, 0.02, 0, 0.14, 0.09, 0.012, C["negro"])
    mb.box(0, 0.035, 0.012, 0.03, 0.02, 0.07, C["negro"])
    mb.box(0, 0.02, 0.06, 0.32, 0.025, 0.21, C["negro"])
    reg(mb.to_object("Monitor_Plano", col_piezas), "Monitor plano de 2016 (marco)")
    mb = MeshBuilder()
    mb.quad_front(0, 0.0, 0.0, 0.29, 0.18, C["pantalla"])
    reg(mb.to_object("Monitor_Pantalla", col_piezas), "Pantalla del monitor (cambia de estado)")

    # Icono de alerta (triángulo ámbar con «!»)
    mb = MeshBuilder()
    s = 0.13
    tri = [(-s / 2, 0.0), (s / 2, 0.0), (0.0, s * 0.87)]
    a = [mb.bm.verts.new((x, -0.01, z)) for x, z in tri]
    b = [mb.bm.verts.new((x, 0.01, z)) for x, z in tri]
    f = mb.bm.faces.new(a); mb._color_face(f, C["ambar"])
    f = mb.bm.faces.new(list(reversed(b))); mb._color_face(f, C["ambar"])
    for i in range(3):
        j = (i + 1) % 3
        f = mb.bm.faces.new((a[i], b[i], b[j], a[j])); mb._color_face(f, C["negro"])
    mb.box(0, -0.0115, 0.035, 0.016, 0.003, 0.045, C["negro"])
    mb.box(0, -0.0115, 0.012, 0.016, 0.003, 0.014, C["negro"])
    reg(mb.to_object("Icono_Alerta", col_piezas), "Icono de alerta ámbar con signo de exclamación")

    # Marca de verificación verde (acción ejecutada)
    mb = MeshBuilder()
    mb.cylinder(0, 0, 0, 0.065, 0.02, C["verde"], seg=12)
    mb.box(-0.018, -0.021, 0.0, 0.02, 0.003, 0.05, C["papel"])
    mb.box(0.012, -0.021, 0.0, 0.02, 0.003, 0.08, C["papel"])
    ob = mb.to_object("Icono_OK", col_piezas)
    ob.data.transform(Matrix.Rotation(math.radians(90), 4, "X"))
    ob.data.transform(Matrix.Translation((0, 0, 0.065)))
    reg(ob, "Icono verde de acción ejecutada")

    # Consola SWIFT (terminal/servidor de mensajes)
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.11, 0.22, 0.26, C["gris_oscuro"], front=C["negro"])
    for k in range(4):
        mb.quad_front(0, -0.1105, 0.05 + k * 0.05, 0.08, 0.012, C["gris_medio"])
    reg(mb.to_object("Consola_SWIFT", col_piezas), "Consola de mensajes SWIFT")
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.06, 0.004, 0.012, C["azul_claro"])
    reg(mb.to_object("Consola_LED", col_piezas), "LED de estado de la consola")

    # Reloj / sello de hora
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.22, 0.05, 0.09, C["negro"])
    mb.box(0, 0.01, 0, 0.18, 0.06, 0.006, C["gris_oscuro"])
    reg(mb.to_object("Reloj_Sello", col_piezas), "Reloj digital / sello de hora de recepción")
    mb = MeshBuilder()
    mb.quad_front(0, 0, 0, 0.19, 0.065, C["pantalla"])
    reg(mb.to_object("Reloj_Pantalla", col_piezas), "Pantalla del reloj (estado)")

    # Sello de goma «Fondos retenidos»
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.12, 0.07, 0.02, C["gris_oscuro"])
    mb.box(0, 0, 0.02, 0.10, 0.05, 0.015, C["verde"])
    mb.cylinder(0, 0, 0.035, 0.012, 0.05, C["metal"], seg=8)
    mb.cylinder(0, 0, 0.085, 0.03, 0.035, C["verde"], seg=10)
    reg(mb.to_object("Sello_Goma", col_piezas), "Sello de goma (Fondos retenidos)")
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.36, 0.14, 0.003, C["papel"])
    mb.quad_up(0, 0, 0.0035, 0.34, 0.12, C["verde"])
    mb.quad_up(0, 0, 0.004, 0.31, 0.09, C["papel"])
    reg(mb.to_object("Sello_Marca", col_piezas), "Marca verde del sello «Fondos retenidos»")

    # Pila de reportes impresos (modo Defensa)
    mb = MeshBuilder()
    for k in range(6):
        mb.box(0.002 * (k % 2), 0, k * 0.004, 0.1, 0.14, 0.004, C["papel"])
    mb.quad_up(0.03, 0.05, 0.0245, 0.03, 0.03, C["verde"])
    reg(mb.to_object("Reportes_Impresos", col_piezas), "Reportes de confirmación impresos y conciliados")

    # --- Kenney Furniture Kit ----------------------------------------------
    K = os.path.join(FUENTES, "Kenney_FurnitureKit")
    kenney = [
        ("desk", "Escritorio", "Escritorio (Kenney desk)"),
        ("table", "Mesa_Coordinacion", "Mesa de coordinación (Kenney table)"),
        ("chairDesk", "Silla", "Silla de oficina (Kenney chairDesk)"),
        ("computerScreen", "Monitor_Generico", "Monitor genérico (Kenney computerScreen)"),
        ("computerKeyboard", "Teclado", "Teclado (Kenney computerKeyboard)"),
        ("computerMouse", "Mouse", "Mouse (Kenney computerMouse)"),
        ("bookcaseClosedDoors", "Archivador_Alto", "Archivador alto (Kenney bookcaseClosedDoors)"),
        ("sideTableDrawers", "Archivador_Bajo", "Archivador bajo / mueble de impresora (Kenney sideTableDrawers)"),
        ("trashcan", "Papelera", "Papelera (Kenney trashcan)"),
        ("pottedPlant", "Planta", "Planta (Kenney pottedPlant)"),
        ("books", "Carpetas", "Carpetas (Kenney books)"),
        ("cardboardBoxClosed", "Caja_Archivo", "Caja de archivo (Kenney cardboardBoxClosed)"),
        ("lampSquareTable", "Lampara", "Lámpara de escritorio (Kenney lampSquareTable)"),
    ]
    for src, name, desc in kenney:
        ob = import_glb_joined(os.path.join(K, src + ".glb"), name, col_piezas)
        color_by_material_name(ob, KENNEY_MAT, C["gris_medio"])
        repivot_base_center(ob)
        reg(ob, desc)

    # --- Impresora CreativeTrio (CC0) --------------------------------------
    ob = import_glb_joined(os.path.join(FUENTES, "CreativeTrio_Printer", "Printer_CreativeTrio.glb"), "Impresora", col_piezas)
    idx = color_by_texture_sample(ob, [C["negro"], C["gris_oscuro"], C["papel"], C["gris_medio"]])
    repivot_base_center(ob)
    # separar el papel de la bandeja de salida (caras claras y bajas) -> estado
    me = ob.data
    zs = [v.co.z for v in me.vertices]
    zmax = max(zs)
    def is_tray_paper(p):
        cz = sum(me.vertices[v].co.z for v in p.vertices) / len(p.vertices)
        return idx[p.index] == C["papel"] and cz < zmax * 0.55
    paper = split_faces(ob, is_tray_paper, "Impresora_Papel", col_piezas)
    reg(ob, "Impresora (CreativeTrio, CC0) sin papel de salida")
    reg(paper, "Papel de la bandeja de salida (estado)")
    # indicador de encendido
    mb = MeshBuilder()
    mb.box(0, 0, 0, 0.018, 0.006, 0.018, C["gris_oscuro"])
    reg(mb.to_object("Impresora_Indicador", col_piezas), "Indicador de encendido de la impresora (estado)")

    return piezas


# ---------------------------------------------------------------------------
# Escena de referencia (maqueta ensamblada) desde layout_maqueta.json
# ---------------------------------------------------------------------------
def unity_to_blender(p):
    # Unity (x, y-arriba, z-fondo) -> Blender (x, y-fondo, z-arriba).
    # El cambio de mano (Y<->Z) es el mismo que aplica el par exportador FBX /
    # importador de Unity, por eso la vista frontal coincide en ambos programas.
    return Vector((p[0], p[2], p[1]))


def build_reference(piezas, layout):
    root_col = bpy.data.collections.new("Maqueta_Referencia")
    bpy.context.scene.collection.children.link(root_col)
    for mod in layout["modulos"]:
        mc = bpy.data.collections.new("Modulo_" + mod["nombre"])
        root_col.children.link(mc)
        ox = mod["offset_vista"]
        for e in layout["elementos"]:
            if e["pieza"] not in piezas:
                continue
            src = piezas[e["pieza"]][0]
            inst = bpy.data.objects.new(e["nombre"], src.data)
            mc.objects.link(inst)
            loc = unity_to_blender(e["pos"])
            inst.location = loc + Vector((ox, 0, 0))
            inst.rotation_euler = (0, 0, math.radians(-e.get("rotY", 0)))
            s = e.get("escala", 1.0)
            inst.scale = (s, s, s)
        mc.hide_render = False


# El par exportador FBX de Blender / importador de Unity hace que el frente de
# Blender (-Y) quede mirando a +Z en Unity. Para que cada FBX mire a -Z (hacia el
# jugador, frente abierto de la maqueta) se gira la malla 180° en Z solo durante
# la exportación; el .blend conserva las piezas mirando a -Y.
GIRO_EXPORT = Matrix.Rotation(math.pi, 4, "Z")


def export_fbx(ob, path):
    ob.data.transform(GIRO_EXPORT)
    try:
        _export_fbx(ob, path)
    finally:
        ob.data.transform(GIRO_EXPORT.inverted())


def _export_fbx(ob, path):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", use_mesh_modifiers=True,
        path_mode="RELATIVE", embed_textures=False, add_leaf_bones=False)


def render_preview(piezas, path):
    scn = bpy.context.scene
    scn.render.engine = "BLENDER_WORKBENCH"
    scn.display.shading.light = "STUDIO"
    scn.display.shading.color_type = "TEXTURE"
    scn.render.resolution_x, scn.render.resolution_y = 1600, 900
    cam_data = bpy.data.cameras.new("CamPreview")
    cam = bpy.data.objects.new("CamPreview", cam_data)
    scn.collection.objects.link(cam)
    # encuadra el módulo Viernes de la maqueta de referencia (en el origen)
    cam.location = (0.0, -3.9, 3.3)
    cam.rotation_euler = (math.radians(52), 0, 0)
    cam_data.lens = 32
    scn.camera = cam
    scn.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scn = bpy.context.scene
    scn.unit_settings.system = "METRIC"
    scn.unit_settings.scale_length = 1.0
    os.makedirs(OUT_FBX, exist_ok=True)

    pal_path = os.path.join(OUT_FBX, "Paleta_BancoAndino.png")
    build_palette_png(pal_path)
    img = bpy.data.images.load(pal_path)
    img.name = "Paleta_BancoAndino.png"

    mat = bpy.data.materials.new("M_Paleta")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8

    col_piezas = bpy.data.collections.new("Piezas")
    scn.collection.children.link(col_piezas)
    piezas = build_all(col_piezas, mat)

    # Ordenar piezas en una cuadrícula para que el .blend sea fácil de recorrer
    names = sorted(piezas)
    for i, n in enumerate(names):
        ob = piezas[n][0]
        ob.location = ((i % 8) * 1.0 - 3.5, -6.0 - (i // 8) * 1.0, 0)

    # Exportar FBX por pieza (con la pieza en el origen)
    stats = []
    for n in names:
        ob, desc = piezas[n]
        loc = ob.location.copy()
        ob.location = (0, 0, 0)
        export_fbx(ob, os.path.join(OUT_FBX, n + ".fbx"))
        ob.location = loc
        tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
        d = ob.dimensions
        stats.append({"pieza": n, "descripcion": desc, "triangulos": tris,
                      "dimensiones": [round(d.x, 3), round(d.z, 3), round(d.y, 3)]})
    with open(os.path.join(OUT_FBX, "piezas.json"), "w", encoding="utf-8") as f:
        json.dump(stats, f, ensure_ascii=False, indent=2)

    if os.path.exists(LAYOUT_JSON):
        with open(LAYOUT_JSON, encoding="utf-8") as f:
            layout = json.load(f)
        build_reference(piezas, layout)

    render_preview(piezas, os.path.join(ROOT, "Blender", "preview_maqueta.png"))

    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, compress=True)

    # Copiar a Unity
    if os.path.isdir(os.path.dirname(UNITY_MODELOS)):
        dst_fbx = os.path.join(UNITY_MODELOS, "FBX")
        dst_tex = os.path.join(UNITY_MODELOS, "Texturas")
        os.makedirs(dst_fbx, exist_ok=True)
        os.makedirs(dst_tex, exist_ok=True)
        for n in names:
            shutil.copy2(os.path.join(OUT_FBX, n + ".fbx"), dst_fbx)
        shutil.copy2(pal_path, dst_tex)
    print("BUILD_OK", len(names), "piezas", sum(s["triangulos"] for s in stats), "triangulos")


main()
