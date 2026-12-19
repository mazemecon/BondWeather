"""Refresh the embedded static bond catalogue from ChinaMoney's public endpoints.

Run this before publishing a new desktop build so first launch is instant:
    python tools/refresh_seed.py
Only development builds use this helper; the app itself incrementally enriches
new bonds at runtime and keeps those records in its user cache.
"""

from __future__ import annotations

import concurrent.futures
import gzip
import json
import os
import pathlib
import random
import re
import sys
import time
import urllib.parse
import urllib.request

ROOT = pathlib.Path(__file__).resolve().parents[1]
OUT = pathlib.Path(os.environ.get("TEMP", ".")) / "bondprobe"
LIVE_URL = "https://www.chinamoney.com.cn/ags/ms/cm-u-md-bond/CbtPri"
DETAIL_URL = "https://www.chinamoney.com.cn/ags/ms/cm-u-bond-md/BondDetailInfo"


def post(url: str, data: dict[str, str], timeout: int = 40) -> dict:
    request = urllib.request.Request(
        url,
        data=urllib.parse.urlencode(data).encode(),
        headers={
            "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) BondWeather/1.0",
            "Referer": "https://www.chinamoney.com.cn/chinese/zqjc/",
            "Content-Type": "application/x-www-form-urlencoded",
        },
    )
    with urllib.request.urlopen(request, timeout=timeout) as response:
        return json.load(response)


def clean_rating(value: str) -> str:
    value = (value or "").replace("＋", "+").strip()
    if "/" in value:
        value = value.split("/")[0].strip()
    return "" if value in ("", "---", "--") else value.upper()


def clean(value: object) -> str:
    text = str(value or "").strip().replace("\ufffd", "")
    return "" if text in ("---", "--", "None", "null") else text


def main() -> int:
    OUT.mkdir(exist_ok=True)
    print("fetching live CbtPri ...", flush=True)
    live = post(LIVE_URL, {"flag": "1", "lang": "cn", "bondName": ""}, timeout=60)
    (OUT / "cbtpri_latest.json").write_text(json.dumps(live, ensure_ascii=False), encoding="utf-8")
    unique: dict[str, dict] = {}
    for record in live["records"]:
        code = clean(record.get("code", ""))
        if code and code not in unique:
            unique[code] = record
    print(f"live rows={len(live['records'])} unique={len(unique)} at {live['head'].get('tstext')}", flush=True)

    details_path = OUT / "bond_details.ndjson"
    details: dict[str, dict] = {}
    if details_path.exists():
        for line in details_path.read_text(encoding="utf-8").splitlines():
            if not line.strip():
                continue
            item = json.loads(line)
            if item.get("defined_code"):
                details[item["defined_code"]] = item
    todo = [record for code, record in unique.items() if code not in details]
    print(f"cached details={len(details)} missing={len(todo)}", flush=True)

    def fetch(item: dict) -> dict | None:
        code = item["code"]
        for attempt in range(3):
            try:
                time.sleep(0.025 + random.random() * 0.04)
                payload = post(DETAIL_URL, {"bondDefinedCode": code}, timeout=25)
                base = (payload.get("data") or {}).get("bondBaseInfo") or {}
                if not base.get("bondName"):
                    return None
                rating = ""
                for r in base.get("creditRateEntyList") or []:
                    text = clean_rating(str(r.get("creditSubjectRating") or ""))
                    if text:
                        rating = text
                        break
                return {
                    "defined_code": code,
                    "bond_code": item.get("bondcode") or "",
                    "bond_name": item.get("abdAssetEncdShrtDesc") or "",
                    "bond_type": base.get("bondType") or "",
                    "issuer": base.get("entyFullName") or "",
                    "rating": rating,
                    "maturity": base.get("mrtyDate") or "",
                    "coupon": base.get("parCouponRate") or "",
                    "coupon_type": base.get("couponType") or "",
                    "coupon_frequency": base.get("couponFrqncy") or "",
                }
            except Exception as exc:
                if attempt == 2:
                    print(f"failed {code}: {exc}", flush=True)
                    return None
                time.sleep(0.5 + attempt)
        return None

    added = 0
    if todo:
        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            for item in pool.map(fetch, todo):
                if not item:
                    continue
                with details_path.open("a", encoding="utf-8") as handle:
                    handle.write(json.dumps(item, ensure_ascii=False) + "\n")
                details[item["defined_code"]] = item
                added += 1
                if added % 150 == 0:
                    print(f"details +{added}/{len(todo)}", flush=True)
    print(f"new details={added}; total={len(details)}", flush=True)

    seed: list[dict] = []
    for code in sorted(unique):
        meta = details.get(code)
        if not meta:
            continue
        coupon = None
        try:
            coupon = float(meta["coupon"]) if meta.get("coupon") not in (None, "", "---") else None
        except (TypeError, ValueError):
            pass
        seed.append(
            {
                "defined_code": code,
                "bond_code": meta.get("bond_code") or unique[code].get("bondcode") or "",
                "bond_type": meta.get("bond_type") or "",
                "issuer": meta.get("issuer") or "",
                "rating": meta.get("rating") or "",
                "coupon_rate": coupon,
                "coupon_frequency": meta.get("coupon_frequency") or "",
            }
        )
    payload = {
        "generated_at": time.strftime("%Y-%m-%d %H:%M:%S"),
        "source": "中国货币网 CbtPri / BondDetailInfo（发布用快照）",
        "snapshot_at": live.get("head", {}).get("tstext") or "",
        "records": seed,
    }
    destination = ROOT / "src" / "BondWeather.Core" / "Data" / "bond_meta_seed.json.gz"
    destination.parent.mkdir(parents=True, exist_ok=True)
    with gzip.open(destination, "wt", encoding="utf-8", compresslevel=9) as handle:
        json.dump(payload, handle, ensure_ascii=False, separators=(",", ":"))
    print(f"seed records={len(seed)} bytes={destination.stat().st_size} -> {destination}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
