"""Assemble the Windows selector with the two verified SpireAdvisor builds."""
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

HERE = Path(__file__).resolve().parent
BETA = "SpireAdvisor-v1.9.0-STS2-v0.115.0/mod/SpireAdvisor/"
STABLE = "SpireAdvisor/"
INPUTS = {
    "beta": "535f0d13cb6ba81ae1c970c23f01cdf7ad34c0d748e78d99faf06423a000e9c9",
    "stable": "fa694426371d2737410d8837871dfe72ac6833c790834634822a472d375e7c4e",
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def add_branch(files, archive, stable):
    src = STABLE if stable else BETA
    dest = "SpireAdvisor/Stable/" if stable else "SpireAdvisor/"
    branch = "Stable" if stable else "Beta"
    with ZipFile(archive) as z:
        files[dest + "SpireAdvisor." + branch + ".dll"] = z.read(src + "SpireAdvisor.dll")
        if stable:
            files["SpireAdvisor/SpireAdvisor-LICENSE.txt"] = z.read(src + "SpireAdvisor-LICENSE.txt")
        for name in z.namelist():
            if not name.startswith(src) or name.endswith("/"):
                continue
            rel = name[len(src):]
            if not rel.startswith(("server/", "vocab/")) or rel == "server/start_server.sh":
                continue
            data = z.read(name)
            if rel == "server/start_server.ps1":
                # The shared manifest lists the minimum game version. Each server
                # is already branch-specific, so use its actual build in the log.
                start = data.index(b"$verLabel = ")
                end = data.index(b"$modeDesc = switch", start)
                version = b"0.111.1" if stable else b"0.115.0"
                data = data[:start] + b'$verLabel = "v1.9.0 / STS2 v' + version + b'"\r\n\r\n' + data[end:]
            if not stable:
                # Avoid parsing rating tables as mod manifests in either game.
                if rel.endswith("/removal-ratings.json"):
                    rel = rel.removesuffix(".json") + ".dat"
                if rel == "server/infer.py":
                    anchor = b'        candidates.append(vd / "removal-ratings.json")'
                    if data.count(anchor) != 1:
                        raise ValueError("Unexpected upstream rating reader")
                    data = data.replace(anchor,
                        b'        candidates.append(vd / "removal-ratings.dat")\r\n'
                        b'        candidates.append(vd / "v01131" / "removal-ratings.dat")\r\n' + anchor)
            files[dest + rel] = data


def write_zip(path, files):
    with ZipFile(path, "w") as z:
        for name, data in sorted(files.items()):
            item = ZipInfo(name, date_time=(2026, 1, 1, 0, 0, 0))
            item.create_system = 0
            item.external_attr = 32
            z.writestr(item, data, compress_type=ZIP_DEFLATED)
    with ZipFile(path) as z:
        if z.testzip() or any(z.read(k) != v for k, v in files.items()):
            raise ValueError(f"Invalid package {path}")
    print(digest(path), path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in [*INPUTS, "link", "out"]:
        parser.add_argument("--" + name, required=True, type=Path)
    args = parser.parse_args()
    for name, expected in INPUTS.items():
        if digest(getattr(args, name)) != expected:
            raise ValueError(f"Unexpected {name} archive, check the release and its assembly IDs")
    files = {
        "SpireAdvisor/SpireAdvisor.dll": (HERE / "bin/Release/net9.0/SpireAdvisor.Selector.dll").read_bytes(),
        "SpireAdvisor/SpireAdvisor.json": (HERE / "SpireAdvisor.json").read_bytes(),
        "SpireAdvisor/安装说明.txt": (HERE / "安装说明.txt").read_bytes(),
    }
    add_branch(files, args.beta, False)
    add_branch(files, args.stable, True)
    for path, data in files.items():
        if path.endswith(".json") and path != "SpireAdvisor/SpireAdvisor.json":
            obj = json.loads(data)
            if "id" in obj or "version" in obj:
                raise ValueError(f"Possible second mod manifest at {path}")
    args.out.mkdir(parents=True, exist_ok=True)
    write_zip(args.out / "SpireAdvisor-1.9.0-Universal-Windows.zip", files)
    manifest = json.loads((args.link / "AdvisorLink.json").read_bytes())
    if manifest["id"] != "AdvisorLink" or manifest.get("extra_dlls") != ["AdvisorLink.Beta.dll"]:
        raise ValueError("Expected the universal build with the beta DLL declared in the manifest")
    name = "AdvisorLink-" + manifest["version"]
    link = {"AdvisorLink/" + p: (args.link / p).read_bytes()
            for p in ("AdvisorLink.json", "AdvisorLink.dll", "AdvisorLink.Beta.dll")}
    write_zip(args.out / (name + ".zip"), link)
    write_zip(args.out / (name + "-Universal-Windows.zip"), {**files, **link})


if __name__ == "__main__":
    main()
