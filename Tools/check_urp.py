"""Validate Jinling's URP wiring and optionally compile standalone D3D11 stages. Never starts Unity."""
import argparse
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
GAME = ROOT / "Assets/JinlingKnot"
SHADERS = GAME / "Resources/Shaders"


def read(path):
    return path.read_text(encoding="utf-8-sig")


def guid(asset):
    return re.search(r"^guid: (\w+)", read(Path(str(asset) + ".meta")), re.M)[1]


def check_assets():
    manifest = json.loads(read(ROOT / "Packages/manifest.json"))["dependencies"]
    lock = json.loads(read(ROOT / "Packages/packages-lock.json"))["dependencies"]
    package = "com.unity.render-pipelines.universal"
    assert manifest[package] == lock[package]["version"] == "14.0.12", "Align URP package and lockfile"
    for name, entry in lock.items():
        assert set(entry["dependencies"]) <= lock.keys(), f"Resolve missing dependencies for {name}"
    graphics = read(ROOT / "ProjectSettings/GraphicsSettings.asset")
    quality = read(ROOT / "ProjectSettings/QualitySettings.asset")
    pipeline = GAME / "Rendering/JinlingPipeline.asset"
    renderer = GAME / "Rendering/JinlingRenderer.asset"
    settings = GAME / "Rendering/JinlingGlobalSettings.asset"
    for key, asset in [("m_CustomRenderPipeline", pipeline), ("UniversalRenderPipeline", settings)]:
        assert re.search(key + r":\s*\{[^}]*" + guid(asset), graphics), f"Assign {asset.name} in Graphics Settings"
    assert guid(renderer) in read(pipeline), "Assign JinlingRenderer in JinlingPipeline"
    # URP 14 accesses the selected texture every frame even without any LOD groups.
    textures = read(pipeline).partition("  m_Textures:\n")[2]
    for field, reference in {
        "blueNoise64LTex": "e3d24661c1e055f45a7560c033dbb837",
        "bayerMatrixTex": "f9ee4ed84c1d10c49aabb9b210b0fc44",
    }.items():
        assert f"    {field}: {{fileID: 2800000, guid: {reference}, type: 3}}" in textures, (
            f"Restore {field} in JinlingPipeline.asset to prevent a blank frame in URP")
    for override in re.findall(r"customRenderPipeline: (\{[^}]*\})", quality):
        assert override == "{fileID: 0}" or guid(pipeline) in override, "Remove incompatible Quality override"
    silk = GAME / "Resources/JinlingSilk.mat"
    assert guid(SHADERS / "Silk.shader") in read(silk), "Fix JinlingSilk shader reference"
    for mat in (GAME / "Generated/Materials").glob("*.mat"):
        expected = "Water" if mat.stem == "water" else "City"
        assert guid(SHADERS / (expected + ".shader")) in read(mat), f"Fix {mat.name} shader"
    for path in SHADERS.glob("*.shader"):
        src = read(path)
        for term in ['"UniversalPipeline"', '"SRPDefaultUnlit"', "CBUFFER_START(UnityPerMaterial)", "Core.hlsl"]:
            assert term in src, f"{path.name} requires {term}"
        assert not re.search("CGPROGRAM|UnityCG.cginc|GrabPass", src), f"Remove legacy pass from {path.name}"
    print("URP assets, quality overrides, materials and pass contracts OK")


def compile_stages(data, fxc):
    packages = data / "Resources/PackageManager/BuiltInPackages"
    urp = packages / "com.unity.render-pipelines.universal"
    assert json.loads(read(urp / "package.json"))["version"] == "14.0.12", "Select the matching Editor/Data"
    rendering = GAME / "Rendering"
    refs = {guid(rendering / "JinlingRenderer.asset")}
    for folder in ("Runtime", "Shaders", "Textures"):
        for meta in (urp / folder).rglob("*.meta"):
            if meta.name.endswith((".shader.meta", ".cs.meta", ".asset.meta", ".png.meta")):
                refs.add(guid(meta.with_suffix("")))
    for asset in rendering.glob("*.asset"):
        missing = set(re.findall(r"guid: (\w+)", read(asset))) - refs
        assert not missing, f"Missing URP references in {asset.name}: {missing}"
    print("Renderer and pipeline GUIDs resolved against local URP 14.0.12")
    with tempfile.TemporaryDirectory() as work:
        tmp = Path(work)
        for name in ("core", "universal", "universal-config"):
            key = "com.unity.render-pipelines." + name
            # Preserve the package-relative paths used by Core.hlsl.
            for src in (packages / key).rglob("*.hlsl"):
                dst = tmp / "Packages" / src.relative_to(packages)
                dst.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(src, dst)
        for path in sorted(SHADERS.glob("*.shader")):
            program = read(path).split("HLSLPROGRAM")[1].split("ENDHLSL")[0]
            src = tmp / (path.stem + ".hlsl")
            src.write_text(re.sub(r"(?m)^\s*#pragma.*$", "", program), encoding="utf-8")
            for stage, entry, profile in [("VERTEX", "Vert", "vs_5_0"), ("FRAGMENT", "Frag", "ps_5_0")]:
                subprocess.run([str(fxc), "/nologo", "/Gec", "/T", profile, "/E", entry,
                                "/I", str(SHADERS), "/I", str(tmp),
                                "/DSHADER_API_D3D11=1", "/DUNITY_COMPILER_HLSL=1",
                                "/DSHADER_TARGET=35", "/DUNITY_COLORSPACE_GAMMA=1",
                                "/DSHADER_STAGE_" + stage + "=1", "/Fo", "stage.bin", src.name],
                               cwd=tmp, check=True, stdout=subprocess.DEVNULL)
            print(path.name, "vertex + fragment OK")


if __name__ == "__main__":
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--data", type=Path, help="Path to Editor/Data for the project version")
    args.add_argument("--fxc", type=Path, default=Path("fxc.exe"))
    options = args.parse_args()
    check_assets()
    if options.data:
        compile_stages(options.data.resolve(), options.fxc)
