"""Biblioteca de modelagem low-poly do Project Vanguard (Blender 4.x/5.x, headless).

Todos os modelos são montados com bmesh a partir de primitivas (caixa, cilindro/cone, esfera), com **Vertex Colors**
por face (cor chapada, sem UV nem textura), sombreamento chapado (flat) e triangulação final, para que a contagem de
triângulos seja exata e o orçamento possa ser verificado no próprio script.

Convenções (iguais para todos os modelos):
  * unidades em metros, origem no CHÃO, no centro da base do modelo;
  * o modelo "olha" para +Y no Blender (vira +Z no Unity, a frente do jogo);
  * +Z é para cima no Blender (vira +Y no Unity).
"""

import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector


# --------------------------------------------------------------------------------------------------------------------
# Cores
# --------------------------------------------------------------------------------------------------------------------

def srgb_hex_to_linear(hex_color):
    """'#RRGGBB' (sRGB) -> (r, g, b, 1) linear, que é o que a API de color attributes do Blender espera.

    O Blender guarda BYTE_COLOR em sRGB e o exportador FBX (colors_type='SRGB') grava de volta o valor sRGB original,
    então o Unity recebe exatamente o hex que está na paleta.
    """
    h = hex_color.lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (out[0], out[1], out[2], 1.0)


# --------------------------------------------------------------------------------------------------------------------
# Construtor de modelos
# --------------------------------------------------------------------------------------------------------------------

class Model:
    """Um modelo = um mesh único com vertex colors por face."""

    def __init__(self, name, triangle_budget):
        self.name = name
        self.budget = triangle_budget
        self.bm = bmesh.new()
        self.palette = []          # lista de '#RRGGBB'; o índice fica em face.material_index

    # -- ajuda interna ---------------------------------------------------------------------------------------------
    def _color_index(self, color):
        if color not in self.palette:
            self.palette.append(color)
        return self.palette.index(color)

    def _finish(self, verts, color, location, rotation, scale):
        """Aplica escala, rotação (graus, XYZ) e posição; pinta as faces criadas."""
        sx, sy, sz = scale
        rx, ry, rz = (math.radians(a) for a in rotation)
        matrix = (Matrix.Translation(Vector(location))
                  @ Matrix.Rotation(rz, 4, "Z") @ Matrix.Rotation(ry, 4, "Y") @ Matrix.Rotation(rx, 4, "X")
                  @ Matrix.Diagonal((sx, sy, sz, 1.0)))
        bmesh.ops.transform(self.bm, matrix=matrix, verts=verts)

        index = self._color_index(color)
        faces = {f for v in verts for f in v.link_faces}
        for f in faces:
            f.material_index = index

    # -- primitivas ------------------------------------------------------------------------------------------------
    def box(self, color, location=(0, 0, 0), size=(1, 1, 1), rotation=(0, 0, 0)):
        """Caixa centrada em `location`. 12 triângulos."""
        result = bmesh.ops.create_cube(self.bm, size=1.0)
        self._finish(result["verts"], color, location, rotation, size)

    def cylinder(self, color, location=(0, 0, 0), radius=0.5, height=1.0, segments=8, rotation=(0, 0, 0),
                 radius_top=None, caps=True):
        """Cilindro/cone truncado com eixo em Z, centrado em `location`. 4*segments triângulos (com tampas)."""
        top = radius if radius_top is None else radius_top
        result = bmesh.ops.create_cone(self.bm, cap_ends=caps, cap_tris=False, segments=segments,
                                       radius1=radius, radius2=top, depth=height)
        self._finish(result["verts"], color, location, rotation, (1, 1, 1))

    def cone(self, color, location=(0, 0, 0), radius=0.5, height=1.0, segments=8, rotation=(0, 0, 0)):
        """Cone (ponta em +Z). 2*segments triângulos."""
        self.cylinder(color, location, radius, height, segments, rotation, radius_top=0.0, caps=True)

    def sphere(self, color, location=(0, 0, 0), radius=0.5, u=6, v=4, scale=(1, 1, 1), rotation=(0, 0, 0)):
        """Esfera low-poly (flat). Triângulos = 2*u*(v-1)."""
        result = bmesh.ops.create_uvsphere(self.bm, u_segments=u, v_segments=v, radius=radius)
        self._finish(result["verts"], color, location, rotation, scale)

    # -- saída -----------------------------------------------------------------------------------------------------
    def build(self):
        """Triangula, pinta e devolve o objeto Blender. Falha se estourar o orçamento de triângulos."""
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces[:])
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()

        if hasattr(mesh, "shade_flat"):
            mesh.shade_flat()
        else:  # Blender antigo
            for p in mesh.polygons:
                p.use_smooth = False

        attribute = mesh.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
        linear = [srgb_hex_to_linear(c) for c in self.palette]
        for polygon in mesh.polygons:
            color = linear[polygon.material_index]
            for loop in polygon.loop_indices:
                attribute.data[loop].color = color
            polygon.material_index = 0
        mesh.color_attributes.active_color = attribute
        mesh.color_attributes.render_color_index = 0

        triangles = len(mesh.polygons)
        if triangles > self.budget:
            raise RuntimeError(f"{self.name}: {triangles} triângulos excede o orçamento de {self.budget}")

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj["triangles"] = triangles
        return obj


# --------------------------------------------------------------------------------------------------------------------
# Exportação
# --------------------------------------------------------------------------------------------------------------------

def reset_scene():
    """Limpa objetos e meshes entre um modelo e outro (sem resetar o Blender, para manter o exportador FBX ativo)."""
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)


def export_fbx(obj, directory):
    """Exporta só `obj` como FBX para o Unity (metros, Y para cima, frente +Z, origem preservada)."""
    os.makedirs(directory, exist_ok=True)
    path = os.path.join(directory, obj.name + ".fbx")

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_NONE",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        colors_type="SRGB",
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        bake_anim=False,
    )
    return path
