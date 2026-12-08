"""Проверки реального Identity API. Перед запуском нужны PostgreSQL и subscription_mock.py."""
import argparse
import json
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from uuid import uuid4

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--base-url", default="http://localhost:5001")
parser.add_argument("--skip-subscription", action="store_true")
args = parser.parse_args()
checks = 0


def call(method, path, expected, body=None, token=None):
    global checks
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    request = Request(args.base_url.rstrip("/") + path,
                      data=None if body is None else json.dumps(body).encode(),
                      headers=headers, method=method)
    try:
        response = urlopen(request, timeout=20)
    except HTTPError as error:
        response = error
    raw = response.read().decode()
    assert response.code == expected, f"{method} {path}: expected {expected}, got {response.code}: {raw}"
    checks += 1
    print(f"OK {response.code} {method} {path}")
    return json.loads(raw) if raw else None


email = f"lab-{uuid4().hex}@example.com"
password = "LabPassword123!"
new_password = "ChangedPassword456!"
user = call("POST", "/api/auth/register", 200, {"email": email, "password": password})
user_id = user["userId"]
token = call("POST", "/api/auth/login", 200, {"email": email, "password": password})["token"]
profile_path = f"/api/users/{user_id}/profile"
call("GET", profile_path, 401)
call("GET", profile_path, 404, token=token)
call("PUT", profile_path, 404, {}, token)
call("DELETE", profile_path, 404, token=token)
body = {"fullName": "  Иван Иванов  ", "avatarId": str(uuid4()), "birthDate": "2000-01-15"}
created = call("POST", profile_path, 201, body, token)
assert created["userId"] == user_id and created["fullName"] == "Иван Иванов"
assert created["birthDate"].startswith("2000-01-15")
call("POST", profile_path, 409, body, token)
call("GET", profile_path, 200, token=token)
call("PUT", profile_path, 400, {"birthDate": "2999-01-01"}, token)
call("PUT", profile_path, 400, {"fullName": "X" * 257}, token)
updated = call("PUT", profile_path, 200, {"fullName": "Новое имя", "birthDate": "2001-02-03T00:00:00+04:00"}, token)
assert updated["userId"] == user_id and updated["avatarId"] is None
assert updated["birthDate"] == "2001-02-03T00:00:00Z"
cleared = call("PUT", profile_path, 200, {}, token)
assert cleared["fullName"] is None and cleared["birthDate"] is None

other_email = f"lab-{uuid4().hex}@example.com"
call("POST", "/api/auth/register", 200, {"email": other_email, "password": password})
other_token = call("POST", "/api/auth/login", 200, {"email": other_email, "password": password})["token"]
for method in ("GET", "POST", "PUT", "DELETE"):
    call(method, profile_path, 403, {} if method in ("POST", "PUT") else None, other_token)

call("POST", "/api/auth/change-password", 400,
     {"currentPassword": "wrong", "newPassword": new_password}, token)
call("POST", "/api/auth/change-password", 400,
     {"currentPassword": password, "newPassword": ""}, token)
call("POST", "/api/auth/change-password", 400,
     {"currentPassword": password, "newPassword": "я" * 37}, token)
call("POST", "/api/auth/change-password", 200,
     {"currentPassword": password, "newPassword": new_password}, token)
call("POST", "/api/auth/login", 401, {"email": email, "password": password})
token = call("POST", "/api/auth/login", 200, {"email": email, "password": new_password})["token"]
call("DELETE", profile_path, 204, token=token)
call("GET", profile_path, 404, token=token)
call("GET", "/api/auth/profile", 200, token=token)
call("POST", profile_path, 201, body, token)
call("DELETE", profile_path, 204, token=token)

if not args.skip_subscription:
    call("GET", "/api/subscription", 401)
    call("GET", "/api/subscription", 404, token=token)
    subscription = call("PUT", "/api/subscription", 200, {"level": "Premium", "months": 2}, token)
    assert subscription["userId"] == user_id and subscription["endsAt"] is not None
    call("GET", "/api/subscription", 200, token=token)
    call("PUT", "/api/subscription", 400, {"level": "Unknown", "months": 1}, token)
    call("PUT", "/api/subscription", 400, {"level": "Premium", "months": 0}, token)
    standard = call("PUT", "/api/subscription", 200, {"level": "Standard"}, token)
    assert standard["level"] == "Standard" and standard["startsAt"]
    free = call("PUT", "/api/subscription", 200, {"level": "Free", "months": 1}, token)
    assert free["endsAt"] is None

print(f"PASS: {checks} HTTP checks; PostgreSQL persistence, ownership, password and subscription assertions passed")
