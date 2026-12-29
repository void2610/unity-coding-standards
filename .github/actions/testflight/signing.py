"""Validate iOS App Store profiles and generate manual Xcode export settings."""
import datetime as dt
import hashlib
import os
import plistlib
import re
import sys

UUID = re.compile(r"[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}")


def validate_profile(profile, bundle, team, certificate, now):
    def require(condition, reason):
        if not condition:
            raise ValueError(f"{bundle}: {reason}")

    uuid = profile.get("UUID")
    require(isinstance(uuid, str) and UUID.fullmatch(uuid), "invalid profile UUID")
    platforms = profile.get("Platform", [])
    require(isinstance(platforms, list) and "iOS" in platforms, "expected an iOS profile")
    require(profile.get("TeamIdentifier") == [team], "wrong profile team")
    expires = profile.get("ExpirationDate")
    require(isinstance(expires, dt.datetime) and expires > now, "profile expired")
    ent = profile.get("Entitlements", {})
    prefixes = profile.get("ApplicationIdentifierPrefix", [])
    require(isinstance(prefixes, list) and len(prefixes) == 1
            and isinstance(prefixes[0], str) and re.fullmatch(r"[A-Z0-9]{10}", prefixes[0])
            and ent.get("application-identifier") == f"{prefixes[0]}.{bundle}",
            "wrong or wildcard application identifier")
    require(ent.get("com.apple.developer.team-identifier") == team, "wrong entitlement team")
    require(ent.get("get-task-allow") is False and ent.get("beta-reports-active") is True
            and "ProvisionedDevices" not in profile and "ProvisionsAllDevices" not in profile,
            "expected App Store Connect distribution, not development/ad hoc/enterprise")
    require(any(isinstance(der, bytes) and hashlib.sha1(der).hexdigest().upper() == certificate
                for der in profile.get("DeveloperCertificates", [])),
            "profile does not include the imported distribution certificate")
    return uuid


def export_options(team, certificate, bundles, uuids):
    if len(bundles) not in (1, 2) or len(uuids) != len(bundles):
        raise ValueError("expected exactly one profile for each target")
    if len(set(uuid.lower() for uuid in uuids)) != len(bundles):
        raise ValueError("app and widget need distinct provisioning profiles")
    return {
        "method": "app-store-connect",
        "destination": "export",
        "signingStyle": "manual",
        "teamID": team,
        "signingCertificate": certificate,
        "provisioningProfiles": dict(zip(bundles, uuids)),
        "testFlightInternalTestingOnly": True,
        "manageAppVersionAndBuildNumber": False,
    }


def main(args):
    team, certificate, target, *paths = args
    if not re.fullmatch(r"[A-Z0-9]{10}", team) or not re.fullmatch(r"[A-F0-9]{40}", certificate):
        raise ValueError("invalid team or distribution identity")
    bundles = [os.environ.get("BUNDLE_ID", "")]
    widget = os.environ.get("WIDGET_BUNDLE_ID")
    if widget:
        bundles.append(widget)
    if any(not re.fullmatch(r"[a-zA-Z0-9-]+(?:\.[a-zA-Z0-9-]+)*", bundle) for bundle in bundles):
        raise ValueError("invalid bundle ID")
    if widget and not widget.startswith(bundles[0] + "."):
        raise ValueError("widget bundle ID must extend the app ID")
    uuids = []
    now = dt.datetime.now(dt.timezone.utc).replace(tzinfo=None)
    if len(paths) != len(bundles):
        raise ValueError("expected exactly one profile for each target")
    for bundle, path in zip(bundles, paths):
        with open(path, "rb") as source:
            uuids.append(validate_profile(plistlib.load(source), bundle, team, certificate, now))
    settings = export_options(team, certificate, bundles, uuids)
    with open(target, "wb") as options:
        plistlib.dump(settings, options)
    print(*uuids, sep="\n")


if __name__ == "__main__":
    try:
        main(sys.argv[1:])
    except (ValueError, OSError, TypeError, AttributeError, plistlib.InvalidFileException) as error:
        sys.exit(f"TestFlight signing preflight failed: {error}")
