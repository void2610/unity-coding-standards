"""Exercise the upload gate without a signing key, Apple account, or network."""
import os
from pathlib import Path
import plistlib
import subprocess
import tempfile
import unittest


HERE = Path(__file__).resolve().parent


class UploadTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory(prefix="TestFlight checks ")
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.env = dict(PATH=str(self.root) + os.pathsep + "/usr/bin:/bin",
                        TESTFLIGHT_TEMP=str(self.root), SIGNING="automatic",
                        BUNDLE_ID="com.example.app", BUILD_NUMBER="42", TEAM_ID="EXAMPLE123",
                        GITHUB_EVENT_NAME="workflow_dispatch", GITHUB_REF="refs/heads/main",
                        GITHUB_STEP_SUMMARY=str(self.root / "summary"), UPLOAD="true")
        (self.root / "verified").write_text("Verified com.example.app (42)\n")
        self.invocations = self.root / "calls"
        for name in ("xcrun", "xcodebuild"):
            tool = self.root / name
            tool.write_text('#!/bin/bash\necho "$0 $*" >> "$TESTFLIGHT_TEMP/calls"\n'
                            'echo "${RESPONSE-** EXPORT SUCCEEDED **}"\n')
            tool.chmod(0o700)

    def upload(self, **settings):
        return subprocess.run(["/bin/bash", HERE / "upload.sh"], capture_output=True, text=True,
                              env={**self.env, **settings})

    def test_rejects_non_dispatch_branch_unsigned_and_unverified(self):
        for change in (dict(GITHUB_EVENT_NAME="pull_request"), dict(GITHUB_REF="refs/heads/test"),
                       dict(UPLOAD="false"), dict(BUILD_NUMBER="43"), dict(BUNDLE_ID="other")):
            with self.subTest(change=change):
                self.assertNotEqual(self.upload(**change).returncode, 0)
        (self.root / "verified").unlink()
        self.assertNotEqual(self.upload().returncode, 0)
        self.assertFalse(self.invocations.exists())

    def test_automatic_internal_only_upload_once(self):
        self.upload().check_returncode()
        calls = self.invocations.read_text().splitlines()
        self.assertEqual(len(calls), 1)
        self.assertIn("xcodebuild -exportArchive", calls[0])
        options = plistlib.loads((self.root / "ExportOptions.plist").read_bytes())
        self.assertEqual(options["destination"], "upload")
        self.assertEqual(options["method"], "app-store-connect")
        self.assertIs(options["testFlightInternalTestingOnly"], True)
        self.assertIs(options["manageAppVersionAndBuildNumber"], False)

    def test_ambiguous_response_never_retries(self):
        self.assertNotEqual(self.upload(RESPONSE="").returncode, 0)
        self.assertEqual(len(self.invocations.read_text().splitlines()), 1)
        self.assertFalse((self.root / "summary").exists())

    def test_manual_requires_ipa_and_key(self):
        self.assertNotEqual(self.upload(SIGNING="manual", SCHEME="App", ASC_KEY_ID="").returncode, 0)
        self.assertFalse(self.invocations.exists())


if __name__ == "__main__":
    unittest.main()
