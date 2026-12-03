"""Regenerate the UPI payment QR shown on /support.

Reads the UPI address from appsettings.json so the image can never drift from the
configured payment link, then writes Trendverse.Web/wwwroot/img/upi-qr.png.

Usage (from the repository root):
    python tools/generate-upi-qr.py
"""

import json
import pathlib
import urllib.parse

import qrcode
from qrcode.constants import ERROR_CORRECT_M

ROOT = pathlib.Path(__file__).resolve().parent.parent
SETTINGS = ROOT / "Trendverse.Web" / "appsettings.json"
TARGET = ROOT / "Trendverse.Web" / "wwwroot" / "img" / "upi-qr.png"

contact = json.loads(SETTINGS.read_text(encoding="utf-8-sig"))["Contact"]
upi_id = (contact.get("UpiId") or "").strip()
payee = (contact.get("UpiPayeeName") or "TRENDVERSE").strip()

if not upi_id:
    raise SystemExit("Contact:UpiId is empty in appsettings.json - nothing to encode.")

uri = "upi://pay?" + urllib.parse.urlencode(
    {"pa": upi_id, "pn": payee, "cu": "INR", "tn": "Support TRENDVERSE"},
    quote_via=urllib.parse.quote,
)

qr = qrcode.QRCode(error_correction=ERROR_CORRECT_M, box_size=10, border=2)
qr.add_data(uri)
qr.make(fit=True)

TARGET.parent.mkdir(parents=True, exist_ok=True)
qr.make_image(fill_color="#0b0b1a", back_color="white").save(TARGET)

print(f"Wrote {TARGET.relative_to(ROOT)}")
print(f"Encoded: {uri}")
