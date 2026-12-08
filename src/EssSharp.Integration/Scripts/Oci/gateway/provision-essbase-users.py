#!/usr/bin/env python3
"""Gives the stack's users their Essbase roles (the "essbase" entry of each user in users.json), and on an Essbase that
keeps its own users, creates them first, so that the same users exist however Essbase keeps them.

In Identity Cloud mode Essbase has no users of its own: it looks them up in the identity service and only keeps the
roles. Otherwise Essbase keeps its users itself, and a user of users.json that it does not have is created with the
user's password and service role; a user marked "identityOnly" is left alone there, for whoever creates it. Essbase is
asked which way it keeps its users, so nothing has to say. This runs on every start of the gateway and again every
PROVISION_INTERVAL seconds, so that a user added to users.json, a user that was deleted, or an application rebuilt by
the import watcher (which loses its permissions), is provisioned within a few minutes. Every call is idempotent; only
changes are logged.

Settings: ESSBASE_URL, ESSBASE_USER, ESSBASE_PASSWORD (the administrator), OCI_USERS_FILE, PROVISION_INTERVAL.
"""
import base64
import json
import os
import time
import urllib.error
import urllib.parse
import urllib.request

ESSBASE_URL = (os.environ.get("ESSBASE_URL") or "http://essbase:9000").rstrip("/") + "/essbase/rest/v1/"
USERS_FILE = os.environ.get("OCI_USERS_FILE", os.path.join(os.path.dirname(os.path.abspath(__file__)), "users.json"))
INTERVAL = int(os.environ.get("PROVISION_INTERVAL", "120"))
AUTHORIZATION = "Basic " + base64.b64encode(("%s:%s" % (os.environ.get("ESSBASE_USER") or "admin",
                                                        os.environ.get("ESSBASE_PASSWORD") or "")).encode()).decode()


def log(message):
    print(time.strftime("%H:%M:%S"), "provision:", message, flush=True)


def rest(method, path, body=None):
    request = urllib.request.Request(ESSBASE_URL + path, data=json.dumps(body).encode() if body is not None else None,
                                     method=method, headers={"Authorization": AUTHORIZATION, "Accept": "application/json",
                                                             "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=60) as response:
            text = response.read().decode()
            return response.status, (json.loads(text) if text.strip().startswith(("{", "[")) else text)
    except urllib.error.HTTPError as error:
        text = error.read().decode(errors="replace")
        return error.code, (json.loads(text) if text.strip().startswith("{") else text)
    except (urllib.error.URLError, OSError, ValueError) as error:
        return 0, repr(error)


# The service roles as users.json names them, and as Essbase names them on a user it keeps itself.
ROLE_NAMES = {"user": "User", "poweruser": "Power User", "serviceadministrator": "Service Administrator"}
ADMINISTRATOR = (os.environ.get("ESSBASE_USER") or "admin").lower()


def same_role(one, other):
    """Whether two service role names name the same role: Essbase reports "Power User", "PowerUser" and "power_user"."""
    plain = lambda role: (role or "").replace(" ", "").replace("_", "").lower()
    return plain(one) == plain(other)


def provisioned_users():
    with open(USERS_FILE, encoding="utf-8") as source:
        users = json.load(source).get("users") or []
    return [user for user in users if user.get("essbase")]


def wanted_roles():
    return [(user["userName"], user["essbase"]) for user in provisioned_users()]


def identity_cloud():
    """Whether Essbase looks its users up in the identity service, as Essbase says; None when it does not answer."""
    status, body = rest("GET", "about/instance")
    return bool(body.get("idcs")) if status == 200 and isinstance(body, dict) else None


def create_missing_users(failed):
    """On an Essbase that keeps its own users: creates each user of users.json that it does not have. Returns the
    failures, to log each once."""
    failures = set()
    for user in provisioned_users():
        name = user["userName"]
        if user.get("identityOnly") or name.lower() == ADMINISTRATOR:
            continue
        if rest("GET", "users/" + urllib.parse.quote(name))[0] == 200:
            continue
        role = (user["essbase"].get("role") or "user").replace(" ", "").replace("_", "").lower()
        status, body = rest("POST", "users", {"id": name, "password": user.get("password") or "",
                                              "name": ("%s %s" % (user.get("givenName", ""), user.get("familyName", ""))).strip() or name,
                                              "email": user.get("email") or "", "role": ROLE_NAMES.get(role, "User")})
        if status in (200, 201):
            log("%s: created with the service role %s" % (name, ROLE_NAMES.get(role, "User")))
        else:
            failure = "%s: could not be created (HTTP %d: %s)" % (name, status, body)
            failures.add(failure)
            if failure not in failed:
                log(failure)
    return failures


def current_role(user):
    status, body = rest("GET", "permissions/" + urllib.parse.quote(user))
    return body.get("role") if status == 200 and isinstance(body, dict) else None


def current_application_role(application, user):
    status, body = rest("GET", "applications/%s/permissions/%s" % (urllib.parse.quote(application), urllib.parse.quote(user)))
    return body.get("role") if status == 200 and isinstance(body, dict) else None


def provision(known_missing, own_users=False):
    """One pass over users.json. Returns the applications still missing, to log each once. An Essbase that keeps its own
    users keeps each one's service role with the user, so only the application roles are applied there."""
    missing = set()
    for user, wanted in wanted_roles():
        role = wanted.get("role")
        if role and not own_users and not same_role(current_role(user), role):
            status, body = rest("PUT", "permissions/" + urllib.parse.quote(user), {"id": user, "role": role, "group": False})
            log("%s: service role %s%s" % (user, role, "" if status in (200, 204) else " FAILED (HTTP %d: %s)" % (status, body)))
        for application, app_role in (wanted.get("applications") or {}).items():
            if rest("GET", "applications/" + urllib.parse.quote(application))[0] != 200:
                missing.add(application)
                if application not in known_missing:
                    log("%s: application %s does not exist yet; its role waits" % (user, application))
                continue
            if (current_application_role(application, user) or "").lower() == app_role.lower():
                continue
            status, body = rest("PUT", "applications/%s/permissions/%s" % (urllib.parse.quote(application), urllib.parse.quote(user)),
                                {"id": user, "role": app_role, "group": False})
            log("%s: %s on %s%s" % (user, app_role, application, "" if status in (200, 204) else " FAILED (HTTP %d: %s)" % (status, body)))
    return missing


def main():
    log("Essbase at %s, users from %s" % (ESSBASE_URL, USERS_FILE))
    while rest("GET", "about")[0] != 200:
        time.sleep(30)
    known_missing = set()
    failed = set()
    mode = None
    while True:
        try:
            cloud = identity_cloud()
            if cloud is not None and cloud != mode:
                log("Essbase %s" % ("looks its users up in the identity service" if cloud else "keeps its own users; those it lacks are created"))
                mode = cloud
            if cloud is False:
                failed = create_missing_users(failed)
            if cloud is not None:
                known_missing = provision(known_missing, own_users=not cloud)
        except Exception as error:  # a broken pass is reported and tried again at the next interval
            log("pass failed: %r" % (error,))
        time.sleep(INTERVAL)


if __name__ == "__main__":
    main()
