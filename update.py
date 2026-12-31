"""update.py FOLDER   writes FOLDER/<game>/<plugin>.xml, the lists that Pulsar reads, from plugins.toml. Run by .github/workflows/update.yml.

Each entry is the plugin's own descriptor with RepoId and Commit filled in. Any fault ends the script, so the published lists stay as they were.
"""
import pathlib
import subprocess
import sys
import tempfile
import tomllib
import xml.etree.ElementTree as ET

XSI = "http://www.w3.org/2001/XMLSchema-instance"
ET.register_namespace("xsi", XSI)


def entry(repo, descriptor, clone):
    def git(*args):
        return subprocess.run(["git", *args], cwd=clone, check=True, stdout=subprocess.PIPE).stdout

    # history and folders only; git fetches the one file that is read
    subprocess.run(["git", "clone", "-q", "--filter=blob:none", "--no-checkout", f"https://github.com/{repo}.git", str(clone)], check=True)
    root = ET.fromstring(git("show", "HEAD:" + descriptor))
    if root.tag != "PluginData" or root.get(f"{{{XSI}}}type") != "GitHubPlugin" or not root.findtext("Id", "").strip():
        sys.exit(f"{repo}: {descriptor} is no GitHubPlugin descriptor with an Id")

    # Pulsar compiles the plugin again for a new commit, so name the last one that changed the plugin and not just the repository
    sources = [d.text.strip() for d in root.findall("SourceDirectories/Directory")]
    assets = [a.get("Path").strip("/") for a in root.findall("Asset") if a.get("Path")]
    paths = [descriptor, *sources, *assets] if sources else ["."]
    for path in paths:
        if path != "." and not git("ls-tree", "HEAD", "--", path.rstrip("/")):
            sys.exit(f"{repo}: {descriptor} names {path}, which is not there")
    commit = git("log", "-1", "--format=%H", "HEAD", "--", *paths).decode().strip()

    for name, value in ("RepoId", repo), ("Commit", commit):
        element = root.find(name)
        if element is None:
            element = ET.SubElement(root, name)
        element.text = value
    ET.indent(root)
    return root.findtext("Id").strip(), commit, ET.tostring(root, encoding="unicode") + "\n"


def main():
    out = pathlib.Path(sys.argv[1])
    games = tomllib.loads((pathlib.Path(__file__).parent / "plugins.toml").read_text(encoding="utf-8"))
    for game, plugins in games.items():
        entries, ids = {}, set()
        for repo, descriptor in plugins.items():
            with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
                plugin, commit, text = entry(repo, descriptor, pathlib.Path(folder) / "clone")
            if plugin in ids:
                sys.exit(f"{repo}: another plugin of {game} has the Id {plugin} too")
            ids.add(plugin)
            entries[pathlib.PurePosixPath(descriptor).name] = text
            print(game, repo, commit)
        if not plugins or len(entries) != len(plugins):
            sys.exit(f"{game}: no plugins, or two descriptors with the same file name")
        (out / game).mkdir(parents=True, exist_ok=True)
        for name, text in entries.items():
            (out / game / name).write_text(text, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
