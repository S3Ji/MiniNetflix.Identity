"""Учебный mock контракта Subscription. Python 3, без сторонних пакетов."""
import argparse
import calendar
import json
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse
from uuid import UUID

subscriptions = {}


class Handler(BaseHTTPRequestHandler):
    def read_body(self):
        # HttpClient.PutAsJsonAsync может отправлять JSON через chunked transfer.
        if self.headers.get("Transfer-Encoding", "").lower() == "chunked":
            chunks = []
            while True:
                size = int(self.rfile.readline().strip().split(b";", 1)[0], 16)
                if size == 0:
                    while self.rfile.readline().strip():
                        pass
                    return b"".join(chunks)
                chunks.append(self.rfile.read(size))
                if self.rfile.read(2) != b"\r\n":
                    raise ValueError("Invalid chunk")
        return self.rfile.read(int(self.headers.get("Content-Length", "0")))

    def send_json(self, status, data):
        payload = json.dumps(data, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)

    def user_id(self):
        parts = urlparse(self.path).path.strip("/").split("/")
        if len(parts) != 3 or parts[:2] != ["api", "subscriptions"]:
            return None
        try:
            return str(UUID(parts[2]))
        except ValueError:
            return None

    def do_GET(self):
        user_id = self.user_id()
        if user_id is None or user_id not in subscriptions:
            self.send_json(404, {"message": "Subscription not found"})
            return
        self.send_json(200, subscriptions[user_id])

    def do_PUT(self):
        user_id = self.user_id()
        if user_id is None:
            self.send_json(404, {"message": "Unknown route"})
            return
        try:
            data = json.loads(self.read_body())
        except (ValueError, UnicodeDecodeError):
            self.send_json(400, {"message": "Invalid JSON"})
            return
        if not isinstance(data, dict):
            self.send_json(400, {"message": "Expected an object"})
            return
        level, months = data.get("level"), data.get("months", 1)
        if level not in ("Free", "Standard", "Premium") or type(months) is not int or not 1 <= months <= 12:
            self.send_json(400, {"message": "Invalid level or months"})
            return

        start = datetime.now(timezone.utc)
        # Календарные месяцы: 31 января + месяц = последний день февраля.
        month_index = start.year * 12 + start.month - 1 + months
        year, month = divmod(month_index, 12)
        month += 1
        end = start.replace(year=year, month=month,
                            day=min(start.day, calendar.monthrange(year, month)[1]))
        subscription = {
            "userId": user_id,
            "level": level,
            "isActive": True,
            "startsAt": start.isoformat(),
            "endsAt": None if level == "Free" else end.isoformat(),
        }
        subscriptions[user_id] = subscription
        self.send_json(200, subscription)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=5003)
    args = parser.parse_args()
    print(f"Subscription mock: http://127.0.0.1:{args.port}", flush=True)
    ThreadingHTTPServer(("127.0.0.1", args.port), Handler).serve_forever()
