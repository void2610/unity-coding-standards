"""Synthetic profiles only; no signing key, network, or account is needed."""
import datetime as dt
import hashlib
import os
from pathlib import Path
import plistlib
import subprocess
import tempfile
import runpy
import unittest

DIRECTORY = Path(__file__).resolve().parent
signing = runpy.run_path(DIRECTORY / "signing.py")
BUNDLES = ("com.example.app", "com.example.app.widget")
TEAM = "EXAMPLE123"
CERT_BYTES = b"fixture-only"
CERT = hashlib.sha1(CERT_BYTES).hexdigest().upper()
UUIDS = ["00000000-0000-4000-8000-000000000001", "00000000-0000-4000-8000-000000000002"]
NOW = dt.datetime(2026, 12, 17)


def profile(bundle, uuid):
    return {
        "UUID": uuid,
        "Platform": ["iOS", "xrOS", "visionOS"],
        "TeamIdentifier": [TEAM],
        "ApplicationIdentifierPrefix": [TEAM],
        "ExpirationDate": NOW + dt.timedelta(days=1),
        "DeveloperCertificates": [CERT_BYTES],
        "Entitlements": {
            "application-identifier": f"{TEAM}.{bundle}",
            "com.apple.developer.team-identifier": TEAM,
            "get-task-allow": False,
            "beta-reports-active": True,
        },
    }


class TestSigning(unittest.TestCase):
    def test_manual_internal_only_export_is_exact(self):
        ids = [
            signing["validate_profile"](profile(bundle, uuid), bundle, TEAM, CERT, NOW)
            for bundle, uuid in zip(BUNDLES, UUIDS)
        ]
        options = signing["export_options"](TEAM, CERT, BUNDLES, ids)
        self.assertEqual(options["provisioningProfiles"], dict(zip(BUNDLES, UUIDS)))
        self.assertEqual(options["signingStyle"], "manual")
        self.assertEqual(options["signingCertificate"], CERT)
        self.assertEqual(options["destination"], "export")
        self.assertIs(options["testFlightInternalTestingOnly"], True)
        self.assertIs(options["manageAppVersionAndBuildNumber"], False)

    def test_cli_exports_app_only_and_app_with_widget(self):
        for count in (1, 2):
            with self.subTest(count=count), tempfile.TemporaryDirectory() as tmp:
                paths = []
                for bundle, uuid in zip(BUNDLES[:count], UUIDS):
                    fixture = profile(bundle, uuid)
                    fixture["ExpirationDate"] = dt.datetime(2099, 1, 1)
                    path = Path(tmp, bundle)
                    path.write_bytes(plistlib.dumps(fixture))
                    paths.append(path)
                output = Path(tmp, "ExportOptions.plist")
                result = subprocess.run(
                    ["python3", DIRECTORY / "signing.py", TEAM, CERT, output, *paths],
                    check=True, capture_output=True, text=True,
                    env=dict(os.environ, BUNDLE_ID=BUNDLES[0], WIDGET_BUNDLE_ID=BUNDLES[1] if count == 2 else ""),
                )
                self.assertEqual(result.stdout.splitlines(), UUIDS[:count])
                self.assertEqual(plistlib.loads(output.read_bytes())["provisioningProfiles"],
                                 dict(zip(BUNDLES[:count], UUIDS)))

    def test_missing_or_extra_profile(self):
        for bundles, uuids in ((BUNDLES, UUIDS[:1]), (BUNDLES[:1], UUIDS)):
            with self.assertRaisesRegex(ValueError, "one profile"):
                signing["export_options"](TEAM, CERT, bundles, uuids)

    def test_rejects_swapped_profiles(self):
        with self.assertRaisesRegex(ValueError, "application identifier"):
            signing["validate_profile"](profile(BUNDLES[0], UUIDS[0]), BUNDLES[1], TEAM, CERT, NOW)

    def test_rejects_wrong_cert_expired_uuid_platform_and_team(self):
        for key, value, reason in [
            ("DeveloperCertificates", [b"wrong"], "certificate"),
            ("ExpirationDate", NOW, "expired"),
            ("UUID", "../../bad", "UUID"),
            ("Platform", ["OSX"], "iOS"),
            ("TeamIdentifier", ["OTHER"], "team"),
        ]:
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, reason):
                source = profile(BUNDLES[0], UUIDS[0])
                source[key] = value
                signing["validate_profile"](source, BUNDLES[0], TEAM, CERT, NOW)

    def test_rejects_debug_wildcard_ad_hoc_and_enterprise(self):
        for key, value in [("get-task-allow", True), ("application-identifier", f"{TEAM}.*"),
                           ("ProvisionedDevices", []), ("ProvisionsAllDevices", True)]:
            with self.subTest(key=key), self.assertRaises(ValueError):
                source = profile(BUNDLES[0], UUIDS[0])
                container = source["Entitlements"] if key in source["Entitlements"] else source
                container[key] = value
                signing["validate_profile"](source, BUNDLES[0], TEAM, CERT, NOW)

    def test_rejects_duplicate_uuid(self):
        with self.assertRaisesRegex(ValueError, "distinct"):
            signing["export_options"](TEAM, CERT, BUNDLES, [UUIDS[0], UUIDS[0].upper()])


class TestArchive(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.app = Path(temp.name, "Example.app")
        self.app.mkdir()
        self.widget = {
            "WIDGET_BUNDLE_ID": BUNDLES[1], "WIDGET_PATH": "PlugIns/Widget.appex",
            "APP_PROFILE_SETTING": "APP_PROFILE", "WIDGET_PROFILE_SETTING": "WIDGET_PROFILE",
        }

    def verify(self, **settings):
        return subprocess.run(
            ["bash", "-euc", 'fail() { echo "$*" >&2; exit 1; }; '
                             'source "$GITHUB_ACTION_PATH/signing.sh"; verify_signing "$1"', "test", self.app],
            env=dict(PATH=os.environ["PATH"], UPLOAD="false", GITHUB_ACTION_PATH=str(DIRECTORY),
                     BUNDLE_ID=BUNDLES[0], BUILD_NUMBER="12.2", **settings),
            text=True, capture_output=True,
        )

    def test_app_only(self):
        self.verify().check_returncode()

    def test_rejects_invalid_configuration(self):
        for setting, value in [
            ("APP_PROFILE_SETTING", "APP=bad"), ("WIDGET_PROFILE_SETTING", "APP_PROFILE"),
            ("WIDGET_PATH", "../other.appex"), ("WIDGET_BUNDLE_ID", "com.other.widget"),
        ]:
            with self.subTest(setting=setting):
                self.assertNotEqual(self.verify(**{**self.widget, setting: value}).returncode, 0)
        self.assertIn("Missing widget", self.verify(**self.widget).stderr)

    @unittest.skipUnless(Path("/usr/libexec/PlistBuddy").exists(), "requires macOS")
    def test_widget_bundle_and_version(self):
        plist = self.app / self.widget["WIDGET_PATH"] / "Info.plist"
        plist.parent.mkdir(parents=True)
        info = {"CFBundleIdentifier": BUNDLES[1], "CFBundleVersion": "12.2"}
        plist.write_bytes(plistlib.dumps(info))
        self.verify(**self.widget).check_returncode()
        for key in info:
            with self.subTest(key=key):
                plist.write_bytes(plistlib.dumps({**info, key: "mismatch"}))
                self.assertNotEqual(self.verify(**self.widget).returncode, 0)


if __name__ == "__main__":
    unittest.main()
