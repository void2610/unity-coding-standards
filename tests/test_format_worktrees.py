"""Exercise the same root-level symlinks as init-unity-project.sh with sibling checkouts."""

import json
import shutil
import subprocess
import tempfile
import unittest
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path


CONFIG = Path(__file__).resolve().parents[1] / "config"


class FormatWorktreeTests(unittest.TestCase):
    def test_siblings_do_not_share_restore_or_build_outputs(self):
        with tempfile.TemporaryDirectory(prefix="parallel projects ") as folder:
            root = Path(folder).resolve()
            projects = [root / "first", root / "second"]
            for project in projects:
                config = project / "unity-coding-standards" / "config"
                config.mkdir(parents=True)
                for name in ("FormatCheck.csproj", "Directory.Build.props", "Directory.Build.targets"):
                    shutil.copyfile(CONFIG / name, config / name)
                    (project / name).symlink_to((config / name).relative_to(project))

            # Inspect the resolved paths before building so a bad setup never
            # writes into another checkout, even during a regression test.
            for project in projects:
                result = subprocess.check_output(
                    ["dotnet", "msbuild", "FormatCheck.csproj", "-nologo",
                     "-getProperty:BaseIntermediateOutputPath,BaseOutputPath,MSBuildProjectExtensionsPath"],
                    cwd=project, text=True,
                )
                paths = json.loads(result)["Properties"]
                for name, subdir in [
                    ("BaseIntermediateOutputPath", "obj"),
                    ("MSBuildProjectExtensionsPath", "obj"),
                    ("BaseOutputPath", "bin"),
                ]:
                    self.assertEqual(Path(paths[name]).resolve(), project / "Temp" / subdir / "FormatCheck", name)

            with ThreadPoolExecutor(max_workers=len(projects)) as pool:
                list(pool.map(self.build, projects))
            for project in projects:
                assets = project / "Temp/obj/FormatCheck/project.assets.json"
                source = json.loads(assets.read_text(encoding="utf-8-sig"))["project"]["restore"]["projectPath"]
                self.assertEqual(Path(source), project / "FormatCheck.csproj")
                self.assertTrue((project / "Temp/bin/FormatCheck/Debug/netstandard2.1/FormatCheck.dll").is_file())
            self.assertFalse((root / "Temp").exists())

    @staticmethod
    def build(project):
        # The project only needs the reference pack that ships with the SDK.
        subprocess.run(
            ["dotnet", "build", "FormatCheck.csproj", "--nologo", "--source", str(project),
             "-p:NuGetAudit=false", "-p:UseSharedCompilation=false"],
            cwd=project, check=True,
        )


if __name__ == "__main__":
    unittest.main()
