#!/usr/bin/env python3
"""Export images, text and static models from local Unity player data."""

import argparse
from pathlib import Path
import re

import UnityPy
from UnityPy.export.MeshExporter import export_mesh_obj


def export_images(data, output):
    output.mkdir(parents=True, exist_ok=True)
    exported = 0
    empty = 0
    errors = []
    sources = sorted([*data.glob("*.assets"), *data.glob("level[0-9]*")])
    for source in sources:
        if not source.is_file() or source.suffix == ".resS":
            continue
        for obj in UnityPy.load(str(source)).objects:
            kind = obj.type.name
            if kind not in ("Texture2D", "TextAsset"):
                continue
            try:
                asset = obj.read()
                if kind == "TextAsset":
                    if asset.m_Name == "English":
                        raw = asset.m_Script
                        if isinstance(raw, str):
                            raw = raw.encode("utf-8", "surrogateescape")
                        (output / "English.json").write_bytes(raw)
                    continue
                if not asset.m_Width or not asset.m_Height:
                    empty += 1
                    continue
                name = re.sub(r"[^a-zA-Z0-9._-]+", "_", asset.m_Name)[:90]
                asset.image.save(output / f"{source.name}-{obj.path_id}-{name}.png")
                exported += 1
            except Exception as error:
                errors.append(f"{source.name}:{obj.path_id} {kind}: {error}")
    print(f"{exported} PNGs, {empty} empty Texture2D records, {len(errors)} errors")
    for error in errors:
        print(error)
    if errors or not sources:
        raise SystemExit(1)


def component(game_object, type_name):
    for entry in game_object.m_Component:
        if entry.component.deref().type.name == type_name:
            return entry.component.read()
    raise ValueError(f"{game_object.m_Name} has no {type_name}")


def export_model(source, object_id, output):
    environment = UnityPy.load(str(source))
    obj = next((obj for obj in environment.objects if obj.path_id == object_id), None)
    if obj is None or obj.type.name != "GameObject":
        raise ValueError(f"GameObject {object_id} was not found in {source.name}")
    game_object = obj.read()
    mesh = component(game_object, "MeshFilter").m_Mesh.read()
    renderer = component(game_object, "MeshRenderer")
    transform = component(game_object, "Transform")
    if len(mesh.m_SubMeshes) != len(renderer.m_Materials):
        raise ValueError("Expected one renderer material per mesh submesh")

    materials = []
    textures = {}
    for slot, reference in enumerate(renderer.m_Materials):
        material = reference.read()
        material_name = f"material_{slot}"
        properties = material.m_SavedProperties
        color = dict(properties.m_Colors)
        base_color = color.get("_BaseColor", color.get("_Color"))
        rgb = (base_color.r, base_color.g, base_color.b) if base_color else (1, 1, 1)
        lines = [f"newmtl {material_name}", "Kd {:.6g} {:.6g} {:.6g}".format(*rgb)]
        maps = dict(properties.m_TexEnvs)
        for key in ("_BaseMap", "_MainTex"):
            if key not in maps or maps[key].m_Texture.path_id == 0:
                continue
            texture = maps[key].m_Texture.read()
            texture_name = f"{material_name}.png"
            textures[texture_name] = texture.image
            lines.append(f"map_Kd {texture_name}")
            print(f"{material_name} {material.m_Name}: {key} -> {texture.m_Name}")
            break
        materials.append((material_name, "\n".join(lines)))

    obj_text = export_mesh_obj(mesh, [name for name, _ in materials])
    if not obj_text:
        raise ValueError(f"Mesh {mesh.m_Name} has no exportable geometry")
    # UnityPy uses the mesh's source name for mtllib. Use a fixed sibling filename.
    obj_text = obj_text.replace(f"mtllib {mesh.m_Name}.mtl\n", "mtllib model.mtl\n", 1)
    output.mkdir(parents=True, exist_ok=True)
    for name, image in textures.items():
        image.save(output / name)
    (output / "model.mtl").write_text("\n\n".join(lines for _, lines in materials) + "\n", encoding="utf-8")
    (output / "model.obj").write_text(obj_text, encoding="utf-8")
    print(f"{game_object.m_Name}: mesh-local OBJ units, source local scale {transform.m_LocalScale}")
    print(f"{mesh.m_Name}: source bounds extents {mesh.m_LocalAABB.m_Extent}")



def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)

    images = commands.add_parser("images", help="export Texture2D PNGs and English.json")
    images.add_argument("data", type=Path, help="Unity data directory containing level1 and the game assets")
    images.add_argument("output", type=Path, help="private output directory")

    model = commands.add_parser("model", help="export a static mesh with base-color materials")
    model.add_argument("source", type=Path, help="serialized game file, e.g. level1")
    model.add_argument("object_id", type=int, help="GameObject path ID in that file")
    model.add_argument("output", type=Path, help="private output directory for OBJ, MTL and PNG files")

    args = parser.parse_args()
    if args.command == "images":
        export_images(args.data, args.output)
    else:
        export_model(args.source, args.object_id, args.output)


if __name__ == "__main__":
    main()
