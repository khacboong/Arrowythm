#!/usr/bin/env python3
"""
Arrowythm control hub: the admin panel of server.py, shown in your browser.

The server starts it for you (type showpanel). You can also run it yourself while the server is open:

    python3 panel.py

It only listens on this computer, and only a link made by the server lets a browser in.
"""
import argparse
import hashlib
import hmac
import http.client
import http.server
import json
import os
import re
import secrets
import sys
import threading
import time
import webbrowser

HOURS = 12                           # how long a browser stays signed in
COOKIE = "arrowythm_hub"


class Hub:
    def __init__(self, folder):
        self.folder = folder
        try:
            with open(os.path.join(folder, "settings.json"), encoding="utf-8") as f:
                s = json.load(f)
            with open(os.path.join(folder, "panel-key.txt"), encoding="utf-8") as f:
                self.key = f.read().strip()
        except (OSError, ValueError):
            sys.exit("Start server.py first. Its data was not found in " + folder)
        self.port, self.server = int(s.get("panelPort", 7788)), int(s.get("adminPort", 7778))
        if len(self.key) < 20:
            sys.exit("The panel key is broken. Type lockpanel at the server's prompt.")
        self.used = {}
        self.lock = threading.Lock()

    def sign(self, body):
        return body + "." + hmac.new(self.key.encode(), body.encode(), hashlib.sha256).hexdigest()

    def good(self, text, kind):
        """The part before the signature, if this really came from the server and is not too old."""
        body, _, mac = (text or "").rpartition(".")
        if not hmac.compare_digest(self.sign(body).encode(), ((body + "." + mac)).encode("utf-8", "replace")):
            return None
        part = body.split(".")
        return body if len(part) == 3 and part[0] == kind and part[1].isdigit() and int(part[1]) > time.time() * 1000 else None

    def make(self, kind, seconds):
        return self.sign("%s.%d.%s" % (kind, (time.time() + seconds) * 1000, secrets.token_urlsafe(12)))

    def spend(self, text):
        """A link works once."""
        body = self.good(text, "link")
        with self.lock:
            self.used = {k: t for k, t in self.used.items() if t > time.time()}
            if body is None or body in self.used:
                return False
            self.used[body] = time.time() + 600
        return True

    def ask(self, body):
        c = http.client.HTTPConnection("127.0.0.1", self.server, timeout=60)
        try:
            c.request("POST", "/hub", body, {"Content-Type": "application/json", "Authorization": "Bearer " + self.key, "Connection": "close"})
            r = c.getresponse()
            return r.status, r.read()
        finally:
            c.close()


class Page(http.server.BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    server_version, sys_version = "Arrowythm", ""
    timeout = 30
    hub = None

    def log_message(self, *a):
        pass

    def send(self, status, body, kind="application/json", nonce=None, **head):
        body = body.encode("utf-8") if isinstance(body, str) else body
        self.send_response(status)
        self.send_header("Content-Type", kind + "; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("X-Frame-Options", "DENY")
        self.send_header("Referrer-Policy", "no-referrer")
        self.send_header("Cross-Origin-Opener-Policy", "same-origin")
        self.send_header("Cross-Origin-Resource-Policy", "same-origin")
        self.send_header("Content-Security-Policy", "default-src 'none'; connect-src 'self'; img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'"
                         + ("; style-src 'nonce-%s'; script-src 'nonce-%s'" % (nonce, nonce) if nonce else ""))
        for k, v in head.items():
            self.send_header(k.replace("_", "-"), v)
        self.end_headers()
        self.wfile.write(body)

    def page(self, status, html, **head):
        nonce = secrets.token_urlsafe(16)
        self.send(status, html.replace("%NONCE%", nonce), "text/html", nonce, **head)

    def here(self):
        """Only pages asked for by this computer's own name. Stops other sites that point their name at this computer."""
        ok = self.headers.get("Host") in ("127.0.0.1:%d" % self.hub.port, "localhost:%d" % self.hub.port)
        if not ok:
            self.close_connection = True
            self.send(403, '{"error":"host","message":"Open this page at 127.0.0.1."}')
        return ok

    def signed_in(self):
        m = re.search(r"(?:^|;\s*)" + COOKIE + r"=([\w.\-]+)", self.headers.get("Cookie") or "")
        return bool(m and self.hub.good(m.group(1), "browser"))

    def do_GET(self):
        if not self.here():
            return
        path, _, q = self.path.partition("?")
        if path == "/enter":
            if self.hub.spend(q):
                cookie = "%s=%s; Path=/; HttpOnly; SameSite=Strict; Max-Age=%d" % (COOKIE, self.hub.make("browser", HOURS * 3600), HOURS * 3600)
                return self.page(200, MOVE, Set_Cookie=cookie)
            return self.page(200, MOVE) if self.signed_in() else self.page(403, LOCKED)
        if path == "/":
            return self.page(200, APP) if self.signed_in() else self.page(403, LOCKED)
        self.send(404, '{"error":"not_found","message":"Nothing here."}')

    def do_POST(self):
        if not self.here():
            return
        size = self.headers.get("Content-Length") or ""
        if not size.isdigit() or int(size) > 65536 or self.headers.get("Transfer-Encoding"):
            self.close_connection = True
            return self.send(413, '{"error":"too_big","message":"Too large."}')
        body = self.rfile.read(int(size))
        origin = self.headers.get("Origin")
        if origin not in (None, "http://" + self.headers["Host"]) or self.headers.get("X-Hub") != "1" or not (self.headers.get("Content-Type") or "").startswith("application/json"):
            return self.send(403, '{"error":"origin","message":"Not from there."}')
        if not self.signed_in():
            return self.send(401, '{"error":"sign_in","message":"Signed out."}')
        if self.path == "/leave":
            return self.send(200, "{}", Set_Cookie=COOKIE + "=; Path=/; HttpOnly; SameSite=Strict; Max-Age=0")
        if self.path != "/api":
            return self.send(404, '{"error":"not_found","message":"Nothing here."}')
        try:
            status, answer = self.hub.ask(body)
        except (OSError, http.client.HTTPException):
            status, answer = 502, '{"error":"offline","message":"The server is not answering."}'
        self.send(status, answer)


def main():
    p = argparse.ArgumentParser(description="Arrowythm control hub")
    p.add_argument("--data", default=os.path.join(os.path.expanduser("~"), "ArrowythmServerData"), metavar="FOLDER")
    p.add_argument("--child", action="store_true", help=argparse.SUPPRESS)
    args = p.parse_args()
    hub = Page.hub = Hub(os.path.abspath(os.path.expanduser(args.data)))
    link = "http://127.0.0.1:%d/enter?%s" % (hub.port, hub.make("link", 120))
    web = None
    for n in range(20 if args.child else 1):         # after a restart the old one may still be leaving
        try:
            http.server.ThreadingHTTPServer.daemon_threads = True
            web = http.server.ThreadingHTTPServer(("127.0.0.1", hub.port), Page)
            break
        except OSError:
            time.sleep(0.2)
    if args.child:
        if web is None:
            sys.exit(1)
        print("ready", flush=True)

        def watch():
            sys.stdin.buffer.read()                  # ends when the server closes, however that happens
            os._exit(0)
        threading.Thread(target=watch, daemon=True).start()
    else:
        print("Opening the control hub. If your browser stays closed, open this link within 2 minutes:\n  " + link)
        webbrowser.open(link)
        if web is None:
            return print("(It was already running.)")
        print("Press Ctrl+C to close it.")
    try:
        web.serve_forever()
    except KeyboardInterrupt:
        pass


STYLE = """<style nonce="%NONCE%">
:root{color-scheme:dark;--bg:#110f0e;--side:#161413;--card:#1c1918;--lift:#262220;--line:#322d2a;--ink:#f4efea;--soft:#b3a89f;--faint:#8d8279;
--fire:#ff8a3c;--fire-deep:#e76624;--blue:#338ced;--aqua:#00a888;--good:#3ecf5a;--warn:#fbb315;--bad:#ff6b68;--bad-deep:#dc3c3d;--r:12px;
--mono:ui-monospace,SFMono-Regular,Menlo,Consolas,monospace}
*{box-sizing:border-box}
html,body{height:100%}
body{margin:0;background:var(--bg);color:var(--ink);font:14px/1.5 -apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;-webkit-font-smoothing:antialiased}
h1,h2,h3,p{margin:0}
button,input,select,textarea{font:inherit;color:inherit}
button{cursor:pointer}
:focus-visible{outline:2px solid var(--fire);outline-offset:2px}
.logo{display:block;image-rendering:pixelated}
.gate{min-height:100%;display:grid;place-content:center;justify-items:center;text-align:center;gap:14px;padding:24px}
.gate h1{font-size:24px}.gate p{color:var(--soft);max-width:38ch}
kbd{font:600 13px var(--mono);background:var(--lift);border:1px solid var(--line);border-radius:6px;padding:2px 8px;color:var(--fire)}
"""

FLAME = """<svg class="logo" width="%d" height="%d" viewBox="0 0 12 14" shape-rendering="crispEdges" aria-hidden="true"><path fill="#e76624" d="M5 0h2v1h1v2h1v1h1v2h1v5h-1v1h-1v1H3v-1H2v-1H1V7h1V5h1v1h1V3h1z"/><path fill="#fbb315" d="M6 4h1v2h1v1h1v4H8v1H4v-1H3V8h1V7h1V5h1z"/><path fill="#fff3d6" d="M5 8h2v1h1v2H7v1H5v-1H4V9h1z"/></svg>"""

LOCKED = """<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Control hub</title>""" + STYLE + """</style></head>
<body><main class="gate">""" + FLAME % (60, 70) + """<h1>The control hub is locked</h1><p>Go to the server's window and type <kbd>showpanel</kbd>. It opens a fresh link that lets this browser in.</p></main></body></html>"""

MOVE = """<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Control hub</title><meta http-equiv="refresh" content="0;url=/"></head><body></body></html>"""

APP = """<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Arrowythm control hub</title>""" + STYLE + r"""
.app{display:grid;grid-template-columns:216px minmax(0,1fr);min-height:100%}
.side{background:var(--side);border-right:1px solid var(--line);padding:20px 12px;display:flex;flex-direction:column;gap:2px;position:sticky;top:0;height:100vh}
.brand{display:flex;align-items:center;gap:12px;padding:0 8px 20px}
.brand b{font-size:15px;display:block;line-height:1.2}.brand span{color:var(--faint);font-size:12px}
.nav{display:flex;align-items:center;gap:11px;width:100%;border:0;background:none;color:var(--soft);padding:8px 10px;border-radius:8px;text-align:left;font-weight:500}
.nav:hover{background:var(--card);color:var(--ink)}
.nav[aria-current=page]{background:var(--lift);color:var(--ink)}
.nav[aria-current=page] svg{color:var(--fire)}
.nav svg,.ico{width:17px;height:17px;flex:none;stroke:currentColor;fill:none;stroke-width:1.8;stroke-linecap:round;stroke-linejoin:round}
.grow{flex:1}
.main{padding:26px 32px 60px;max-width:1240px;width:100%}
.top{display:flex;align-items:flex-start;gap:12px;margin-bottom:22px;flex-wrap:wrap}
.top h1{font-size:24px;line-height:1.25;letter-spacing:-.01em}.top p{color:var(--soft)}
.row{display:flex;align-items:center;gap:10px;flex-wrap:wrap}
.btn{border:1px solid var(--line);background:var(--card);border-radius:8px;padding:7px 13px;font-weight:550;white-space:nowrap}
.btn:hover{background:var(--lift)}
.btn.fire{background:var(--fire);border-color:var(--fire);color:#241003}.btn.fire:hover{background:#ffa261}
.btn.bad{color:var(--bad)}.btn.bad.solid{background:var(--bad-deep);border-color:var(--bad-deep);color:#fff}
.btn.small{padding:4px 10px;font-size:13px}
.btn:disabled{opacity:.5;cursor:default}
.x{border:0;background:none;color:var(--soft);width:32px;height:32px;border-radius:8px;display:grid;place-items:center;flex:none}.x:hover{background:var(--lift);color:var(--ink)}
.card{background:var(--card);border:1px solid var(--line);border-radius:var(--r);padding:18px 20px}
.card h2{font-size:15px;margin-bottom:2px}.card h2+p{color:var(--soft);font-size:13px;margin-bottom:14px}
.grid{display:grid;gap:14px;margin-bottom:14px}.g2{grid-template-columns:repeat(2,minmax(0,1fr))}.g4{grid-template-columns:repeat(4,minmax(0,1fr))}
.tile .k{color:var(--soft);font-size:13px}.tile .v{font-size:29px;font-weight:650;line-height:1.25;letter-spacing:-.02em}.tile .s{color:var(--faint);font-size:12.5px}
.meter{height:6px;border-radius:3px;background:var(--lift);overflow:hidden;margin:8px 0 6px}.meter i{display:block;height:100%;background:var(--fire-deep);border-radius:3px}
.todo{display:flex;gap:10px;align-items:flex-start;padding:10px 14px;border-radius:10px;background:#2a2113;border:1px solid #4a3916;margin-bottom:8px}
.todo svg{color:var(--warn);margin-top:2px}
table{width:100%;border-collapse:collapse}
th{color:var(--faint);font-size:12px;font-weight:550;text-align:left;padding:9px 12px;border-bottom:1px solid var(--line);white-space:nowrap}
td{padding:10px 12px;border-bottom:1px solid var(--line);vertical-align:middle}
tr:last-child td{border-bottom:0}
tbody tr.go{cursor:pointer}tbody tr.go:hover{background:#231f1d}
.n{text-align:right;font-variant-numeric:tabular-nums}
.box{padding:0;overflow-x:auto}
.name{font-weight:600;border:0;background:none;padding:0;text-align:left}.go .name:hover,.link{text-align:left;text-decoration:underline;text-underline-offset:3px;text-decoration-color:var(--faint)}
.link{border:0;background:none;padding:0;font-weight:550}
.sub{color:var(--faint);font-size:12.5px}
.chip{display:inline-flex;align-items:center;gap:5px;font-size:12px;font-weight:550;padding:1px 8px;border-radius:99px;background:var(--lift);color:var(--soft);white-space:nowrap}
.chip:before{content:"";width:6px;height:6px;border-radius:50%;background:var(--faint)}
.chip.good:before{background:var(--good)}.chip.warn:before{background:var(--warn)}.chip.bad{color:#ffc9c7;background:#3a1b1b}.chip.bad:before{background:var(--bad)}.chip.fire:before{background:var(--fire)}.chip.blue:before{background:var(--blue)}
.chips{display:inline-flex;gap:5px;flex-wrap:wrap}
.field{background:var(--bg);border:1px solid var(--line);border-radius:8px;padding:7px 11px;min-width:0}
.field::placeholder{color:var(--faint)}
select.field{appearance:none;padding-right:30px;background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='10' height='6'%3E%3Cpath d='M1 1l4 4 4-4' stroke='%23b3a89f' fill='none' stroke-width='1.6'/%3E%3C/svg%3E");background-repeat:no-repeat;background-position:right 11px center}
.search{width:320px}
.bar{display:flex;gap:10px;margin-bottom:14px;flex-wrap:wrap;align-items:center}
.pager{display:flex;gap:10px;align-items:center;justify-content:flex-end;margin-top:12px;color:var(--soft);font-size:13px}
.empty{padding:44px 20px;text-align:center;color:var(--soft)}
.list{display:grid;gap:0}.item{display:flex;gap:12px;align-items:center;padding:10px 0;border-bottom:1px solid var(--line)}.item:last-child{border:0;padding-bottom:0}.item>div:first-child{min-width:0;flex:1;overflow-wrap:anywhere}
.log{font:12.5px/1.65 var(--mono);color:var(--soft);white-space:pre-wrap;overflow-wrap:anywhere;max-height:62vh;overflow:auto;margin:0}
.switch{position:relative;width:38px;height:22px;flex:none;border:0;border-radius:99px;background:#4a423d;padding:0;transition:background .15s}
.switch:after{content:"";position:absolute;left:3px;top:3px;width:16px;height:16px;border-radius:50%;background:#fff;transition:transform .15s}
.switch[aria-checked=true]{background:var(--fire-deep)}.switch[aria-checked=true]:after{transform:translateX(16px)}
.set{display:flex;align-items:center;gap:18px;padding:13px 0;border-bottom:1px solid var(--line)}.set:last-child{border:0;padding-bottom:0}.set>label,.set>div:first-child{flex:1;min-width:0}.set small{display:block;color:var(--faint);font-size:12.5px;font-weight:400}
.set .field{width:250px}.set .field[type=number]{width:120px}
.shade{position:fixed;inset:0;background:#0009;z-index:20;animation:fade .15s}
.drawer{position:fixed;inset:0 0 0 auto;width:min(540px,100vw);background:var(--side);border-left:1px solid var(--line);z-index:21;overflow:auto;padding:22px 24px 40px;animation:slide .2s ease-out}
.drawer h2{font-size:21px;line-height:1.25;overflow-wrap:anywhere}.drawer h3{font-size:14px;margin:24px 0 8px}
.facts{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:14px 12px;margin:18px 0;padding:16px 18px;background:var(--card);border:1px solid var(--line);border-radius:var(--r)}
.facts dt{color:var(--faint);font-size:12.5px}.facts dd{margin:0;font-weight:600;overflow-wrap:anywhere}
.acts{display:flex;gap:8px;flex-wrap:wrap}
dialog{border:1px solid var(--line);border-radius:16px;background:var(--card);color:var(--ink);padding:24px;width:min(430px,calc(100vw - 32px))}
dialog::backdrop{background:#000a}
dialog h2{font-size:18px}dialog p{color:var(--soft);margin-top:4px}
dialog label{display:block;margin-top:14px;font-weight:550}dialog label .field{display:block;width:100%;margin-top:5px;font-weight:400}
dialog .row{justify-content:flex-end;margin-top:22px}
.toasts{position:fixed;right:20px;bottom:20px;display:grid;gap:8px;z-index:40;max-width:min(380px,calc(100vw - 40px))}
.toast{background:var(--lift);border:1px solid var(--line);border-left:3px solid var(--good);border-radius:10px;padding:10px 14px;box-shadow:0 8px 30px #0008}.toast.bad{border-left-color:var(--bad)}
.off{position:fixed;inset:0;background:#110f0ef2;z-index:50}
.chart{position:relative}.chart svg{display:block;width:100%;height:auto;overflow:visible}
.chart text{fill:var(--faint);font-size:11px;font-variant-numeric:tabular-nums}
.tip{position:absolute;pointer-events:none;background:var(--bg);border:1px solid var(--line);border-radius:8px;padding:5px 10px;font-size:12.5px;white-space:nowrap;transform:translate(-50%,-100%);z-index:3}.tip b{display:block}
details summary{color:var(--soft);font-size:13px;cursor:pointer;margin-top:12px}details table{margin-top:6px}details th,details td{padding:4px 8px}
[hidden]{display:none!important}
@keyframes fade{from{opacity:0}}@keyframes slide{from{transform:translateX(40px);opacity:0}}
@media (prefers-reduced-motion:reduce){*{animation:none!important;transition:none!important}}
@media (max-width:900px){.app{grid-template-columns:minmax(0,1fr)}.side{position:static;height:auto;flex-direction:row;overflow-x:auto;padding:10px;border-right:0;border-bottom:1px solid var(--line)}.brand,.side .grow{display:none}.nav{width:auto;white-space:nowrap}
.main{padding:18px 16px 50px}.g4{grid-template-columns:repeat(2,minmax(0,1fr))}.g2{grid-template-columns:minmax(0,1fr)}.search{width:100%}.set{flex-wrap:wrap;gap:8px}.facts{grid-template-columns:repeat(2,minmax(0,1fr))}}
</style></head><body>
<div class="app"><nav class="side" id="side" aria-label="Pages"><div class="brand">""" + FLAME % (30, 35) + r"""<div><b>Arrowythm</b><span>Control hub</span></div></div></nav><main class="main" id="main"></main></div>
<div id="layer"></div><div class="toasts" id="toasts" role="status"></div>
<div class="off gate" id="off" hidden><h1>The server is not answering</h1><p>It may be restarting. This page comes back by itself. If it was stopped, start <b>server.py</b> again.</p></div>
<script nonce="%NONCE%">
"use strict";
// Everything players wrote is shown with textContent only, so it can never run as code.
const $=id=>document.getElementById(id);
function h(tag,props,...kids){
  const svg=["svg","path","line","rect","circle","text","g"].includes(tag),e=svg?document.createElementNS("http://www.w3.org/2000/svg",tag):document.createElement(tag);
  for(const [k,v] of Object.entries(props||{})){
    if(v==null||v===false)continue;
    if(k.startsWith("on"))e.addEventListener(k.slice(2),v);
    else if(k==="css")for(const [a,b] of Object.entries(v))e.style.setProperty(a,b);
    else if(k==="value"||k==="checked")e[k]=v;
    else e.setAttribute(k==="cls"?"class":k,v===true?"":v);
  }
  for(const x of kids.flat(3))if(x!=null&&x!==false)e.append(x instanceof Node?x:String(x));
  return e;
}
const ICONS={overview:"M3 13h7V3H3zM14 21h7V11h-7zM3 21h7v-4H3zM14 7h7V3h-7z",live:"M3 12h4l3-8 4 16 3-8h4",players:"M16 20v-1a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v1M9.500 11a3.500 3.500 0 1 0 0-7 3.500 3.500 0 0 0 0 7M21 20v-1a4 4 0 0 0-3-3.800M16 4.200a3.500 3.500 0 0 1 0 6.600",
levels:"M4 6h11M4 12h16M4 18h8M19 4v4M16 16v4",songs:"M9 18V5l11-2v13M9 18a3 3 0 1 1-6 0 3 3 0 0 1 6 0M20 16a3 3 0 1 1-6 0 3 3 0 0 1 6 0",comments:"M21 12a8 8 0 0 1-8 8H4l2-3a8 8 0 1 1 15-5",safety:"M12 3l8 3v6c0 5-3.500 8-8 9-4.500-1-8-4-8-9V6z",backups:"M4 7h16v13H4zM4 7l2-4h12l2 4M9 12h6",logs:"M5 4h14v16H5zM9 9h6M9 13h6M9 17h3",
settings:"M4 7h9M17 7h3M4 17h3M11 17h9M15 9.500a2.500 2.500 0 1 0 0-5 2.500 2.500 0 0 0 0 5M9 19.500a2.500 2.500 0 1 0 0-5 2.500 2.500 0 0 0 0 5",close:"M6 6l12 12M18 6L6 18",warn:"M12 4l9 16H3zM12 10v4M12 17v.1",out:"M14 4h5v16h-5M10 8l-4 4 4 4M6 12h9"};
const icon=n=>h("svg",{cls:"ico",viewBox:"0 0 24 24","aria-hidden":"true"},h("path",{d:ICONS[n]}));
const FACES=["Easy","Normal","Hard","Harder","Insane","Demon"];
const num=n=>Number(n).toLocaleString("en-US");
const size=n=>{for(const u of ["B","KB","MB","GB"]){if(n<1024||u==="GB")return (u==="B"||n>=100?Math.round(n):n.toFixed(1))+" "+u;n/=1024}};
const FAR=3650*864e5;
const when=t=>!t?"never":t>Date.now()+FAR?"forever":new Date(t).toLocaleString([],{dateStyle:"medium",timeStyle:"short"});
const span=ms=>{const m=Math.floor(ms/6e4),d=Math.floor(m/1440);return d?d+" d "+Math.floor(m%1440/60)+" h":m>=60?Math.floor(m/60)+" h "+m%60+" min":m+" min"};
const ago=t=>{if(!t)return "never";const d=Date.now()-t;return d<6e4?"just now":d<864e5*2?span(d).split(" ").slice(0,2).join(" ")+" ago":new Date(t).toLocaleDateString([],{dateStyle:"medium"})};
const clock=s=>Math.floor(s/60)+":"+String(s%60).padStart(2,"0");
const plural=(n,w)=>num(n)+" "+w+(n===1?"":"s");
const nice=s=>/[a-z]/.test(s)?s:s.charAt(0)+s.slice(1).toLowerCase();

function toast(text,bad){const t=h("div",{cls:"toast"+(bad?" bad":"")},text);$("toasts").append(t);setTimeout(()=>t.remove(),bad?7000:3500)}

let wasOff=false;
async function ask(what,more={},quiet){
  let r,o;
  try{r=await fetch("/api",{method:"POST",headers:{"Content-Type":"application/json","X-Hub":"1"},body:JSON.stringify({...more,do:what})});o=await r.json()}
  catch{off(true);throw null}
  if(r.status===401)return location.reload(),new Promise(()=>{});
  if(o.error==="offline"){off(true);throw null}
  off(false);
  if(!r.ok){if(!quiet)toast(nice(o.message||"That did not work."),true);throw null}
  return o;
}
let retry;
function off(is){
  $("off").hidden=!is;
  if(is&&!retry)retry=setInterval(()=>ask("security",{},true).catch(()=>{}),1500);
  if(!is){clearInterval(retry);retry=null;if(wasOff)go(page)}
  wasOff=is;
}
const quietly=p=>p.catch(e=>{if(e)console.error(e)});
const btn=(text,run,cls="")=>h("button",{type:"button",cls:"btn "+cls,onclick:async e=>{e.stopPropagation();const b=e.currentTarget;b.disabled=true;try{await run()}catch(x){if(x)console.error(x)}finally{b.disabled=false}}},text);

// A question with optional fields. Gives the answers, or never returns if it was called off.
function question({title,text,yes="OK",bad,fields=[]}){
  return new Promise(done=>{
    const inputs={};
    const d=h("dialog",{"aria-label":title,onclose:()=>d.remove()},h("form",{method:"dialog",onsubmit:e=>{e.preventDefault();const o={};for(const k in inputs)o[k]=inputs[k].value;d.close();done(o)}},
      h("h2",{},title),text&&h("p",{},text),
      fields.map(f=>h("label",{},f.label,inputs[f.key]=f.options?h("select",{cls:"field"},f.options.map(([v,t])=>h("option",{value:v,selected:v===f.value},t))):h("input",{cls:"field",type:f.type||"text",value:f.value??"",maxlength:f.max||60,min:f.min,placeholder:f.hint||"",required:f.need}))),
      h("div",{cls:"row"},h("button",{type:"button",cls:"btn",onclick:()=>d.close()},"Cancel"),h("button",{cls:"btn "+(bad?"bad solid":"fire")},yes))));
    document.body.append(d);d.showModal();
  });
}
const TIMES=[["1","1 hour"],["24","1 day"],["72","3 days"],["168","1 week"],["720","30 days"],["876000","Forever"]];

// ---------------------------------------------------------------- pieces
const chip=(t,c="")=>h("span",{cls:"chip "+c},t);
function marks(a){return h("span",{cls:"chips"},a.online&&chip("Online","good"),a.role==="owner"&&chip("Owner","fire"),a.role==="moderator"&&chip("Moderator","blue"),a.verified&&chip("Verified","blue"),a.banned&&chip("Banned","bad"),a.muted&&chip("Muted","warn"))}
function levelMarks(l){return h("span",{cls:"chips"},l.featured&&chip("Featured","fire"),l.rated&&chip("Rated by owner","blue"),l.hidden&&chip("Hidden","warn"))}
const face=l=>l.face>=0?FACES[l.face]:l.suggest>=0?h("span",{},FACES[l.suggest],h("span",{cls:"sub"}," suggested")):h("span",{cls:"sub"},"No votes");
const playerLink=n=>h("button",{cls:"link",type:"button",onclick:e=>{e.stopPropagation();showPlayer(n)}},n);
const levelLink=(id,n)=>h("button",{cls:"link",type:"button",onclick:e=>{e.stopPropagation();showLevel(id)}},n);
const empty=(t)=>h("div",{cls:"empty"},t);
function table(heads,rows){return h("table",{},h("thead",{},h("tr",{},heads.map(x=>h("th",{cls:x[1]||""},x[0])))),h("tbody",{},rows))}
function head(title,text,...right){return h("header",{cls:"top"},h("div",{cls:"grow"},h("h1",{},title),h("p",{},text)),h("div",{cls:"row"},right))}
function toggle(label,on,run){const b=h("button",{type:"button",role:"switch",cls:"switch","aria-checked":String(on),"aria-label":label,onclick:async()=>{const v=b.getAttribute("aria-checked")!=="true";try{await run(v);b.setAttribute("aria-checked",String(v))}catch{}}});return b}

// One series. kind: "line" for the last hour, "bars" for days.
function chart(points,{kind,color,label,name}){
  const W=520,H=170,L=30,B=22,T=10,R=8,w=W-L-R,ht=H-T-B,top=Math.max(4,...points.map(p=>p.v)),step=[1,2,5,10,20,25,50,100,200,250,500,1000,2500,5000,10000,50000,1e5].find(s=>top/s<=4)||top,max=Math.ceil(top/step)*step;
  const y=v=>T+ht-v/max*ht,n=points.length,x=i=>kind==="bars"?L+(i+.5)*w/n:L+(n<2?w:i*w/(n-1));
  const box=h("div",{cls:"chart"}),s=h("svg",{viewBox:`0 0 ${W} ${H}`,role:"img","aria-label":name});
  for(let v=0;v<=max;v+=step)s.append(h("line",{x1:L,x2:W-R,y1:y(v),y2:y(v),stroke:v?"#2b2624":"#4a423d"}),h("text",{x:L-7,y:y(v)+4,"text-anchor":"end"},num(v)));
  const every=kind==="bars"?3:Math.max(1,Math.ceil(n/5));
  points.forEach((p,i)=>{if((n-1-i)%every===0)s.append(h("text",{x:x(i),y:H-4,"text-anchor":kind==="line"&&i===n-1?"end":kind==="line"&&i===0?"start":"middle"},p.t))});
  const cross=h("line",{y1:T,y2:T+ht,stroke:"#8d8279",visibility:"hidden"}),dot=h("circle",{r:4.5,fill:color,stroke:"#1c1918","stroke-width":2,visibility:"hidden"});
  const bars=[];
  if(kind==="bars")points.forEach((p,i)=>{const bw=Math.min(24,w/n-6),y0=y(p.v),r=Math.min(4,T+ht-y0);if(p.v)s.append(bars[i]=h("path",{fill:color,d:`M${x(i)-bw/2} ${T+ht}V${y0+r}q0 ${-r} ${r} ${-r}h${bw-2*r}q${r} 0 ${r} ${r}V${T+ht}z`}))});
  else if(n){const d=points.map((p,i)=>(i?"L":"M")+x(i).toFixed(1)+" "+y(p.v).toFixed(1)).join("");s.append(h("path",{d:d+`L${x(n-1)} ${T+ht}L${x(0)} ${T+ht}z`,fill:color,opacity:.1}),h("path",{d,fill:"none",stroke:color,"stroke-width":2,"stroke-linejoin":"round","stroke-linecap":"round"}),cross,dot)}
  const tip=h("div",{cls:"tip",hidden:true});
  const move=e=>{const b=s.getBoundingClientRect(),px=(e.clientX-b.left)/b.width*W,i=Math.max(0,Math.min(n-1,kind==="bars"?Math.floor((px-L)/w*n):Math.round((px-L)/w*(n-1))));if(!n)return;
    const p=points[i];tip.hidden=false;tip.replaceChildren(h("b",{},label(p.v)),p.full||p.t);tip.style.left=Math.max(60,Math.min(b.width-60,x(i)/W*b.width))+"px";tip.style.top=(y(p.v)/H*b.height-10)+"px";
    if(kind==="line"){for(const m of [cross,dot])m.setAttribute("visibility","visible");cross.setAttribute("x1",x(i));cross.setAttribute("x2",x(i));dot.setAttribute("cx",x(i));dot.setAttribute("cy",y(p.v))}
    bars.forEach((m,k)=>m.setAttribute("opacity",k===i?1:.55))};
  s.addEventListener("pointermove",move);s.addEventListener("pointerleave",()=>{tip.hidden=true;cross.setAttribute("visibility","hidden");dot.setAttribute("visibility","hidden");bars.forEach(m=>m.setAttribute("opacity",1))});
  box.append(s,tip);return box;
}

// ---------------------------------------------------------------- pages
const PAGES={overview:["Overview",overview],live:["Live",live],players:["Players",players],levels:["Levels",levels],songs:["Songs",songs],comments:["Comments",comments],safety:["Safety",safety],backups:["Backups",backups],logs:["Logs",logs],settings:["Settings",settings]};
let page="overview",timer,turn=0;
function go(p){
  page=PAGES[p]?p:"overview";clearInterval(timer);turn++;
  if(location.hash!=="#"+page)history.replaceState(null,"","#"+page);
  for(const b of document.querySelectorAll(".nav[data-p]"))b.dataset.p===page?b.setAttribute("aria-current","page"):b.removeAttribute("aria-current");
  document.title=PAGES[page][0]+" · Arrowythm control hub";
  quietly(PAGES[page][1]());
}
const again=()=>go(page);
function draw(mine,...kids){if(mine===turn)$("main").replaceChildren(...kids.flat().filter(Boolean))}
function every(ms,run){clearInterval(timer);timer=setInterval(()=>{if(!document.hidden&&$("off").hidden)quietly(run())},ms)}

async function overview(){
  const mine=turn;let last=-1;
  const tiles=h("div",{cls:"grid g4"}),hour=h("div",{cls:"card"}),days=h("div",{cls:"grid g2"}),todo=h("div",{css:{"margin-bottom":"14px"}}),staff=h("div",{cls:"card"}),quick=h("div",{cls:"card"}),top=h("div");
  const tile=(k,v,s,extra)=>h("div",{cls:"card tile"},h("div",{cls:"k"},k),h("div",{cls:"v"},v),extra,h("div",{cls:"s"},s));
  async function fill(first){
    const o=await ask("overview");if(mine!==turn)return;
    top.replaceChildren(head(o.name,(o.internet?"Open to the internet":"This computer only")+", port "+o.port+". Running for "+span(o.at-o.started)+".",o.maintenance?chip("Maintenance","warn"):chip("Open","good"),
      btn("Restart",async()=>{await question({title:"Restart the server?",text:"Everything is saved first. Players are away for a few seconds, and duels in progress end.",yes:"Restart"});await ask("restart");off(true)}),
      btn("Stop",async()=>{await question({title:"Stop the server?",text:"Everything is saved and the server closes. To open it again, start server.py.",yes:"Stop the server",bad:true});await ask("stop");off(true)},"bad")));
    todo.replaceChildren(...o.todo.map(t=>h("div",{cls:"todo"},icon("warn"),h("span",{},t))));
    tiles.replaceChildren(tile("Online now",num(o.online),plural(o.duels,"duel")+" running"),tile("Accounts",num(o.players),o.banned?num(o.banned)+" banned":"Nobody is banned"),tile("Levels",num(o.levels),plural(o.comments,"comment")),
      tile("Storage",size(o.used),"of "+size(o.room),h("div",{cls:"meter"},h("i",{css:{width:Math.min(100,o.used/o.room*100)+"%"}}))));
    const at=o.history.length?o.history[o.history.length-1].at:0;
    if(at!==last){last=at;
      const t=x=>new Date(x).toLocaleTimeString([],{hour:"2-digit",minute:"2-digit"});
      hour.replaceChildren(h("h2",{},"Players online, last hour"),h("p",{},"One point every 10 seconds"),o.history.length>1?chart(o.history.map(p=>({v:p.online,t:t(p.at),full:new Date(p.at).toLocaleTimeString()})),{kind:"line",color:"#e76624",name:"Players online in the last hour",label:v=>plural(v,"player")}):empty("The first points appear about 20 seconds after the start."));}
    if(first){
      const f=(k,name,color,word)=>h("div",{cls:"card"},h("h2",{},name),h("p",{},plural(o.days.reduce((a,d)=>a+d[k],0),word)+" in the last 14 days"),chart(o.days.map(d=>({v:d[k],t:new Date(d.day+"T12:00").toLocaleDateString([],{month:"short",day:"numeric"})})),{kind:"bars",color,name,label:v=>plural(v,word)}),
        h("details",{},h("summary",{},"Show as a table"),table([["Day"],[name,"n"]],o.days.slice().reverse().map(d=>h("tr",{},h("td",{},d.day),h("td",{cls:"n"},num(d[k])))))));
      days.replaceChildren(f("players","New accounts","#338ced","account"),f("levels","New levels","#00a888","level"));
      const sw=(label,about,key)=>h("div",{cls:"set"},h("div",{},label,h("small",{},about)),toggle(label,o[key],async v=>{await ask("set",{values:{[key]:v}});toast(label+" is "+(v?"on":"off"));fill()}));
      quick.replaceChildren(h("h2",{},"Quick switches"),sw("New accounts","Let new players sign up","signUps"),sw("New levels","Let players publish","uploads"),sw("Maintenance","Only staff can play online","maintenance"));
    }
    staff.replaceChildren(h("h2",{},"Latest staff actions"),o.staff.length?h("div",{cls:"list"},o.staff.map(s=>{const m=s.match(/^(\S+)  (\S+)  (.*)$/);return h("div",{cls:"item"},h("div",{},m?m[3].charAt(0).toUpperCase()+m[3].slice(1):s,m&&h("div",{cls:"sub"},m[2]+", "+ago(Date.parse(m[1])))))})):empty("Nothing yet. Bans, deletions and changed settings show up here."));
  }
  await fill(true);
  draw(mine,top,todo,tiles,h("div",{cls:"grid g2"},hour,quick),days,staff);
  if(mine===turn)every(4000,()=>fill());
}

async function live(){
  const mine=turn;
  async function fill(){
    const o=await ask("live");if(mine!==turn)return;
    draw(mine,head("Live",plural(o.total,"player")+" online, "+(o.seeking.length?o.seeking.length+" looking for a duel":"nobody looking for a duel")+". Updates by itself."),
      h("h2",{css:{"font-size":"16px",margin:"0 0 10px"}},"Duels"),
      h("div",{cls:"card box",css:{"margin-bottom":"24px"}},o.duels.length?table([["Players"],["State"],["Flame"],["Score"],["Level"],["Since"],[""]],o.duels.map(d=>h("tr",{},h("td",{},playerLink(d.a)," against ",d.b?playerLink(d.b):h("span",{cls:"sub"},"(waiting, code "+d.code+")")),
        h("td",{},chip(d.phase==="over"?(d.winner?"Won by "+d.winner:"Ended"):nice(d.phase.toUpperCase())+(d.rated?", rated":""),d.phase==="playing"?"good":"")),h("td",{},d.b?d.hpA+"% / "+d.hpB+"%":""),h("td",{},d.b?num(d.scoreA)+" / "+num(d.scoreB):""),h("td",{},d.level||"Main map"),h("td",{},ago(d.since)),
        h("td",{cls:"n"},d.phase!=="over"&&btn("End",async()=>{await question({title:"End this duel?",text:"Nobody wins and no rating changes.",yes:"End it",bad:true});await ask("end_duel",{id:d.id});fill()},"small bad"))))):empty("No duels right now.")),
      h("h2",{css:{"font-size":"16px",margin:"0 0 10px"}},"Online"),
      h("div",{cls:"card box"},o.online.length?table([["Player"],["Where"],["Address"],["Last heard"],[""]],o.online.map(p=>h("tr",{},h("td",{},p.name?playerLink(p.name):h("span",{cls:"sub"},"Guest")),h("td",{},p.where||"Menus"),h("td",{},h("span",{cls:"sub"},p.address)),h("td",{},ago(p.at)),
        h("td",{cls:"n"},p.address!=="127.0.0.1"&&btn("Block address",()=>block(p.address).then(fill),"small bad"))))):empty("Nobody is online. Players show up here while their game is open and connected.")));
  }
  await fill();every(3000,fill);
}

function lister(state,what,placeholder,filters,sorts,heads,row,none){
  const mine=turn,box=h("div",{cls:"card box"}),foot=h("div",{cls:"pager"});let wait,asked=0;
  const pick=(key,label,list)=>h("select",{cls:"field","aria-label":label,onchange:e=>{state[key]=e.target.value;state.page=0;quietly(fill())}},list.map(([v,t])=>h("option",{value:v,selected:state[key]===v},t)));
  async function fill(){
    const a=++asked,o=await ask(what,state);if(mine!==turn||a!==asked)return;
    box.replaceChildren(o.rows.length?table(heads,o.rows.map(row)):empty(state.q||state.filter?"Nothing matches.":none));
    const last=Math.max(0,Math.ceil(o.total/o.size)-1);
    foot.replaceChildren(plural(o.total,"result"),last>0&&h("span",{},"Page "+(state.page+1)+" of "+(last+1)),last>0&&btn("Back",()=>{state.page=Math.max(0,state.page-1);return fill()},"small"),last>0&&btn("Next",()=>{state.page=Math.min(last,state.page+1);return fill()},"small"));
    foot.querySelectorAll("button").forEach((b,i)=>b.disabled=i?state.page>=last:state.page<=0);
    for(const n of [...foot.childNodes])if(n.textContent==="false")n.remove();
  }
  refresh=fill;
  return [fill,h("div",{cls:"bar"},h("input",{cls:"field search",type:"search",placeholder,"aria-label":placeholder,value:state.q,oninput:e=>{state.q=e.target.value;state.page=0;clearTimeout(wait);wait=setTimeout(()=>quietly(fill()),200)}}),filters.length>0&&pick("filter","Show",filters),sorts.length>0&&pick("sort","Order",sorts)),box,foot];
}
let refresh=()=>Promise.resolve();
const seen={players:{q:"",filter:"",sort:"seen",page:0},levels:{q:"",filter:"",sort:"recent",page:0},comments:{q:"",page:0},songs:{q:"",sort:"points",page:0}};

async function players(){
  const mine=turn,[fill,...parts]=lister(seen.players,"players","Search by name",[["","Everyone"],["online","Online"],["staff","Staff"],["verified","Verified"],["banned","Banned"],["muted","Muted"]],[["seen","Last seen"],["new","Newest"],["name","Name"],["stars","Most stars"],["rating","Best rating"],["storage","Most storage"]],
    [["Player"],["Stars","n"],["Rating","n"],["Storage","n"],["Last sign-in"]],a=>h("tr",{cls:"go",onclick:()=>showPlayer(a.name)},h("td",{},h("div",{cls:"row"},h("button",{cls:"name",type:"button"},a.name),marks(a))),h("td",{cls:"n"},num(a.stars)),h("td",{cls:"n"},num(a.rating)),h("td",{cls:"n"},size(a.used)),h("td",{},ago(a.seen))),"No accounts yet. They appear here when players sign up in the game.");
  await fill();draw(mine,head("Players","Pick a player to see everything about them and what you can do."),...parts);
}
async function levels(){
  const mine=turn,[fill,...parts]=lister(seen.levels,"levels","Search by name, maker, song or id",[["","All levels"],["featured","Featured"],["unrated","Not rated by owner"],["rated","Rated by owner"],["hidden","Hidden"]],[["recent","Newest"],["downloads","Most plays"],["likes","Most liked"],["disliked","Most disliked"],["size","Largest"],["name","Name"]],
    [["Level"],["Maker"],["Difficulty"],["Plays","n"],["Likes","n"],["Version"],["Published"]],l=>h("tr",{cls:"go",onclick:()=>showLevel(l.id)},h("td",{},h("div",{cls:"row"},h("button",{cls:"name",type:"button"},l.name),levelMarks(l))),h("td",{},playerLink(l.by)),h("td",{},face(l)),h("td",{cls:"n"},num(l.downloads)),h("td",{cls:"n"},"+"+l.up+" / -"+l.down),h("td",{},l.version),h("td",{},ago(l.made))),"No levels yet. They appear here when players publish from the editor.");
  await fill();draw(mine,head("Levels","Pick a level to feature, rate, hide or delete it."),...parts);
}
const RIGHTS={publisher:"Confirmed by publishing",artist:"The artist said yes",licence:"The licence allows it",own:"Their own song"};
const ngLink=n=>h("a",{cls:"link",href:"https://www.newgrounds.com/audio/listen/"+Number(n),target:"_blank",rel:"noopener noreferrer"},"Newgrounds "+n);
const after=s=>s.levels.length?(s.levels.length>1?s.levels.length+" levels use it and lose their song. ":"One level uses it and loses its song. ")+"Without a Newgrounds song to fall back on, a level cannot be played until its creator picks another one.":"No level uses it.";
const minutes=s=>Math.floor(s/60)+":"+String(Math.floor(s%60)).padStart(2,"0");
async function songs(){
  const mine=turn,extra=h("div");
  async function more(){
    const o=await ask("songs");if(mine!==turn)return;
    extra.replaceChildren(h("h2",{css:{"font-size":"16px",margin:"24px 0 10px"}},"Blocked songs"),h("div",{cls:"card box"},o.blocks.length?table([["Song"],["Reason"],["Blocked"],[""]],o.blocks.map(b=>h("tr",{},h("td",{},b.title||"Unknown",h("div",{cls:"sub"},b.artist," ",b.song>0&&ngLink(b.song))),h("td",{},b.why?nice(b.why):""),h("td",{},ago(b.at)),h("td",{cls:"n"},btn("Unblock",async()=>{await ask("unblock_song",{id:b.id});toast("Unblocked");more()},"small"))))):empty("No song is blocked. If an artist complains, choose Remove and block.")));
    return o;
  }
  const o=await more();if(!o)return;
  const [fill,...parts]=lister(seen.songs,"songs","Search title, artist or player",[],[["points","Most points"],["recent","Newest"]],[["Song"],["Points","n"],["Permission"],["Shared by"],["Used in"],["Size","n"],[""]],
    s=>h("tr",{},h("td",{},h("b",{},s.title||"Unknown"),h("div",{cls:"sub"},s.artist,", ",minutes(s.seconds)," ",s.song>0&&ngLink(s.song))),h("td",{cls:"n"},num(s.points)),h("td",{css:{"overflow-wrap":"anywhere","max-width":"190px"}},RIGHTS[s.rights]||"Not said",s.note&&h("div",{cls:"sub"},s.note)),h("td",{},s.by?playerLink(s.by):"Deleted player",h("div",{cls:"sub"},ago(s.at))),
      h("td",{},!s.levels.length&&h("span",{cls:"sub"},"No level yet"),s.levels.slice(0,2).map(l=>h("div",{},levelLink(l.id,l.name))),s.levels.length>2&&h("div",{cls:"sub"},"and "+(s.levels.length-2)+" more"),!s.listed&&h("div",{cls:"sub"},"Not in the browser")),h("td",{cls:"n",css:{"white-space":"nowrap"}},size(s.bytes)),
      h("td",{},h("div",{cls:"row",css:{"justify-content":"flex-end","flex-wrap":"nowrap"}},btn("Remove",async()=>{await question({title:"Remove "+(s.title||"this song")+"?",text:after(s),yes:"Remove",bad:true});await ask("act_song",{sha:s.sha});toast("Song removed");await fill()},"small"),
        btn("Remove and block",async()=>{const q=await question({title:"Remove and block "+(s.title||"this song")+"?",text:"Nobody can upload this song here again. "+after(s),yes:"Remove and block",bad:true,fields:[{key:"why",label:"Reason, for your own records (optional)",max:100}]});await ask("act_song",{sha:s.sha,block:true,why:q.why});toast("Song removed and blocked");await fill();await more()},"small bad"))))
    ,"No songs yet. They appear here when a player uploads one.");
  await fill();draw(mine,head("Songs","Every song that players uploaded. A song gets one point for every player who uses it. Together they take "+size(o.stored)+". "+(o.on?"":"New songs are turned off."),h("span",{cls:"sub"},"Allow new songs"),toggle("Allow new songs",o.on,async v=>{await ask("set",{values:{songs:v}});toast("New songs are "+(v?"on":"off"))})),...parts,extra);
}
async function comments(){
  const mine=turn,[fill,...parts]=lister(seen.comments,"comments","Search words, a player or a level",[],[],[["Comment"],["By"],["Level"],["When"],[""]],
    c=>h("tr",{},h("td",{css:{"overflow-wrap":"anywhere","min-width":"200px"}},c.text,c.likes>0&&h("div",{cls:"sub"},plural(c.likes,"like"))),h("td",{},playerLink(c.by)),h("td",{},levelLink(c.level,c.levelName)),h("td",{},ago(c.at)),h("td",{cls:"n"},h("div",{cls:"row",css:{"justify-content":"flex-end","flex-wrap":"nowrap"}},!c.muted&&btn("Mute",()=>mute(c.by).then(fill),"small"),btn("Delete",()=>uncomment(c).then(fill),"small bad")))),"No comments yet.");
  await fill();draw(mine,head("Comments","Every comment on every level, newest first."),...parts);
}
async function uncomment(c){await ask("act_level",{id:c.level,act:"uncomment",comment:c.id});toast("Comment deleted")}

async function block(address=""){
  const a=await question({title:"Block an address",text:"Nobody at this address can reach the server. People in one home or school often share an address.",yes:"Block",bad:true,fields:[{key:"address",label:"Address",value:address,hint:"203.0.113.7",need:true},{key:"hours",label:"For how long",options:TIMES,value:"168"},{key:"why",label:"Note for yourself (optional)"}]});
  await ask("block",{...a,hours:+a.hours});toast("Blocked");
}
async function safety(){
  const mine=turn;
  async function fill(){
    const o=await ask("security");
    const words=h("textarea",{cls:"field",rows:4,css:{width:"100%",resize:"vertical"},"aria-label":"Blocked words",placeholder:"One word per line"});words.value=o.words.join("\n");
    draw(mine,head("Safety","Who is kept out, and what tried to get in.",btn("Block an address",()=>block().then(fill),"fire")),
      h("div",{cls:"grid g4"},[["Requests answered",num(o.answered),"since the start"],["Requests refused",num(o.refused),"too many, or blocked"],["Open connections",num(o.open),"at most 600"],["Connection",o.internet?"Encrypted":"Private",o.internet?"key "+o.fingerprint.slice(0,16):"only this computer can connect"]].map(([k,v,s])=>h("div",{cls:"card tile"},h("div",{cls:"k"},k),h("div",{cls:"v"},v),h("div",{cls:"s"},s)))),
      h("div",{cls:"grid g2"},h("div",{cls:"card"},h("h2",{},"Blocked addresses"),h("p",{},"Addresses shut out for a minute by the server itself are listed too."),o.blocks.length+o.shut.length?h("div",{cls:"list"},[...o.blocks,...o.shut.map(s=>({...s,why:"too many requests"}))].map(b=>h("div",{cls:"item"},h("div",{},b.address,h("div",{cls:"sub"},(b.until>Date.now()+FAR?"Forever":"Until "+when(b.until))+(b.why?". "+nice(b.why):""))),btn("Unblock",async()=>{await ask("unblock",{address:b.address});toast("Unblocked");fill()},"small")))):empty("No address is blocked.")),
        h("div",{cls:"card"},h("h2",{},"Blocked words"),h("p",{},"Whole words, not allowed in names, statuses, levels and comments. One per line."),words,h("div",{cls:"row",css:{"margin-top":"12px"}},btn("Save words",async()=>{await ask("set",{values:{words:words.value.split("\n")}});toast("Words saved");fill()},"fire")))),
      h("div",{cls:"card box"},o.events.length?table([["What happened"],["Name or detail"],["Address"],["Times","n"],["Last"]],o.events.map(e=>h("tr",{},h("td",{},nice(e.kind.toUpperCase())),h("td",{css:{"overflow-wrap":"anywhere"}},e.what),h("td",{},h("span",{cls:"sub"},e.address)),h("td",{cls:"n"},e.times),h("td",{},ago(e.at))))):empty("Wrong passwords, new accounts and shut-out visitors show up here. They are forgotten when the server restarts.")));
  }
  await fill();
}
async function backups(){
  const mine=turn;
  async function fill(){
    const o=await ask("backups");
    const kind=n=>n.startsWith("auto")?"Daily":n.startsWith("before")?"Before a big change":"Made by you";
    draw(mine,head("Backups","A backup holds every account and level, but not the song files. Keep the files private.",btn("Back up now",async()=>{await ask("backup");toast("Backup saved");fill()},"fire")),
      h("div",{cls:"card",css:{"margin-bottom":"14px"}},h("div",{cls:"set"},h("div",{},"Daily backup",h("small",{},"Keeps the last 7 days")),toggle("Daily backup",o.auto,async v=>{await ask("set",{values:{autoBackup:v}});toast("Daily backup is "+(v?"on":"off"))}))),
      h("div",{cls:"card box",css:{"margin-bottom":"24px"}},o.backups.length?table([["Made"],["Kind"],["Size","n"],[""]],o.backups.map(b=>h("tr",{},h("td",{},when(b.at),h("div",{cls:"sub"},b.name)),h("td",{},kind(b.name)),h("td",{cls:"n"},size(b.bytes)),h("td",{},h("div",{cls:"row",css:{"justify-content":"flex-end"}},
        btn("Restore",async()=>{await question({title:"Go back to this backup?",text:"Accounts and levels from after "+when(b.at)+" disappear, and settings stay as they are. A copy of now is saved first, and the server restarts.",yes:"Restore",bad:true});await ask("restore",{name:b.name});off(true)},"small"),
        btn("Delete",async()=>{await question({title:"Delete this backup?",text:"This cannot be undone.",yes:"Delete",bad:true});await ask("delete_backup",{name:b.name});fill()},"small bad")))))):empty("No backups yet. Make one before big changes.")),
      h("h2",{css:{"font-size":"16px",margin:"0 0 10px"}},"Deleted levels"),
      h("div",{cls:"card box"},o.trash.length?table([["Level"],["Maker"],["Deleted by"],["When"],[""]],o.trash.map(t=>h("tr",{},h("td",{},t.name,h("div",{cls:"sub"},t.id)),h("td",{},t.by||"Account gone"),h("td",{},nice(t.deletedBy)),h("td",{},ago(t.at)),h("td",{cls:"n"},t.can&&btn("Bring back",async()=>{await ask("undelete",{id:t.id});toast(t.name+" is back");fill()},"small"))))):empty("Levels that staff delete wait here for 30 days.")));
  }
  await fill();
}
async function logs(){
  const mine=turn;let which="staff";
  async function fill(){
    const o=await ask("log"),b=(k,t)=>h("button",{type:"button",cls:"btn"+(which===k?" fire":""),"aria-pressed":String(which===k),onclick:()=>{which=k;quietly(fill())}},t);
    draw(mine,head("Logs",which==="staff"?"Everything staff did, newest first. Times are UTC.":"What the server said, newest first.",b("staff","Staff"),b("server","Server")),h("div",{cls:"card"},o[which].length?h("pre",{cls:"log",tabindex:0},o[which].join("\n")):empty("Nothing yet.")));
  }
  await fill();
}
async function settings(){
  const mine=turn,o=await ask("settings"),inputs={};
  const row=(key,label,about,type)=>{
    if(type==="switch")return h("div",{cls:"set"},h("div",{},label,h("small",{},about)),inputs[key]=toggle(label,o[key],async()=>{}));
    const i=inputs[key]=h("input",{cls:"field",id:"s-"+key,type:type||"text",value:o[key],maxlength:100,min:0});
    return h("div",{cls:"set"},h("label",{for:"s-"+key},label,h("small",{},about)),i)};
  const read=k=>inputs[k].tagName==="BUTTON"?inputs[k].getAttribute("aria-checked")==="true":typeof o[k]==="number"?Math.floor(+inputs[k].value):inputs[k].value;
  const save=btn("Save changes",async()=>{
    const values={};for(const k in inputs)if(read(k)!==o[k])values[k]=read(k);
    if(!Object.keys(values).length)return toast("Nothing was changed");
    if(values.openToInternet)await question({title:"Open the server to the internet?",text:"Anyone who knows your address can then reach it. The connection is encrypted. Your router may also need to let port "+read("port")+" through.",yes:"Open it"});
    const r=await ask("set",{values});toast("Saved");
    if(r.restart){await question({title:"Restart now?",text:"Some of these settings start working after a restart. Players are away for a few seconds.",yes:"Restart now"});await ask("restart");off(true);if(values.panelPort)setTimeout(()=>{location.href="http://"+location.hostname+":"+values.panelPort+"/#settings"},4000)}
    else go("settings")},"fire");
  draw(mine,head("Settings","The server keeps its data in "+o.folder,save),
    h("div",{cls:"grid"},
      h("div",{cls:"card"},h("h2",{},"In the game"),row("name","Server name","Shown in the server list"),row("message","Message","Shown under the name"),row("signUps","New accounts","Let new players sign up","switch"),row("uploads","New levels","Let players publish levels","switch"),row("songs","New songs","Let players upload songs they may share","switch"),row("maintenance","Maintenance","Only staff can play online","switch")),
      h("div",{cls:"card"},h("h2",{},"Limits"),row("playerMb","Storage per player (MB)","Levels and songs together. You can give one player more on their page","number"),row("serverMb","Storage for the whole server (MB)","Now used: "+size(o.used),"number"),row("maxAccounts","Most accounts","New sign-ups stop at this number","number")),
      h("div",{cls:"card"},h("h2",{},"Security"),row("ownerNeeds2fa","Staff need 2FA","Staff tools in the game stay shut until 2FA is on","switch"),row("openPanel","Open this hub at the start","When the server starts, open this page","switch")),
      h("div",{cls:"card"},h("h2",{},"Network"),h("p",{},"These start working after a restart."),row("openToInternet","Open to the internet","Leave this off if you use a tunnel such as Cloudflare Tunnel","switch"),row("trustProxy","Behind a tunnel","Reads each player's real address from the tunnel. Turn it on only when you use one","switch"),row("port","Game port","The game looks for 7777","number"),row("panelPort","Control hub port","","number"),row("adminPort","Inner port","Used between the hub and the server","number"))));
}

// ---------------------------------------------------------------- one player, one level
let back;
function drawer(label,...kids){
  const first=!$("layer").firstChild;if(first)back=document.activeElement;
  const old=$("layer").querySelector(".drawer"),top=old&&old.dataset.label===label?old.scrollTop:0;
  const d=h("aside",{cls:"drawer",role:"dialog","aria-modal":"true","aria-label":label,"data-label":label,tabindex:-1},kids);
  if(!first){d.style.animation="none"}
  $("layer").replaceChildren(h("div",{cls:"shade",onclick:shut}),d);d.scrollTop=top;if(first)d.focus();
}
function shut(){$("layer").replaceChildren();if(back&&back.isConnected)back.focus();quietly(refresh())}
document.addEventListener("keydown",e=>{if(e.key==="Escape"&&$("layer").firstChild&&!document.querySelector("dialog[open]"))shut()});
const title=(name,marks,sub)=>h("div",{cls:"row",css:{"align-items":"flex-start","flex-wrap":"nowrap"}},h("div",{cls:"grow"},h("h2",{},name),h("div",{cls:"row",css:{margin:"6px 0 0"}},marks),sub&&h("p",{css:{color:"var(--soft)","margin-top":"8px"}},sub)),h("button",{type:"button",cls:"x","aria-label":"Close",onclick:shut},icon("close")));
const facts=rows=>h("dl",{cls:"facts"},rows.map(([k,v])=>h("div",{},h("dt",{},k),h("dd",{},v))));

async function mute(name){const a=await question({title:"Mute "+name+"?",text:"They can still play, but cannot write comments or a status.",yes:"Mute",fields:[{key:"hours",label:"For how long",options:TIMES,value:"24"}]});await ask("act_player",{name,act:"mute",hours:+a.hours});toast(name+" is muted")}
async function showPlayer(name){
  const a=await ask("player",{name});
  const act=(what,said,more)=>async()=>{await ask("act_player",{name:a.name,act:what,...more});toast(said);await showPlayer(a.name)};
  const sure=(q,run)=>async()=>{await question(q);await run()};
  const normal=a.role!=="owner";
  drawer(a.name,title(a.name,marks(a),a.status&&"“"+a.status+"”"),
    a.banned&&h("div",{cls:"todo",css:{"margin-top":"14px"}},icon("warn"),h("span",{},"Banned "+(a.banUntil>Date.now()+FAR?"forever":"until "+when(a.banUntil))+(a.banWhy?". Reason: "+a.banWhy:"."))),
    facts([["Joined",new Date(a.made).toLocaleDateString([],{dateStyle:"medium"})],["Last sign-in",ago(a.seen)],["2FA",a.twoStep?"On":"Off"],["Stars",num(a.stars)],["Duel rating",num(a.rating)],["Won / lost",a.wins+" / "+a.losses],["Storage",size(a.used)+" of "+size(a.limit)],["Devices",a.devices],["Address now",a.address||"Not online"]]),
    h("h3",{},"Moderation"),h("div",{cls:"acts"},
      normal&&(a.banned?btn("Lift the ban",act("unban",a.name+" is not banned any more")):btn("Ban",async()=>{const q=await question({title:"Ban "+a.name+"?",text:"They are signed out at once and cannot come back until the ban ends.",yes:"Ban",bad:true,fields:[{key:"hours",label:"For how long",options:TIMES,value:"24"},{key:"why",label:"Reason, shown to the player (optional)"}]});await act("ban",a.name+" is banned",{hours:+q.hours,why:q.why})()},"bad")),
      normal&&(a.muted?btn("Unmute",act("unmute",a.name+" can write again")):btn("Mute",async()=>{await mute(a.name);await showPlayer(a.name)})),btn("Sign out everywhere",act("kick",a.name+" is signed out")),
      a.status&&btn("Clear status",act("clearstatus","Status cleared")),a.comments.length>0&&btn("Delete all comments",sure({title:"Delete every comment by "+a.name+"?",text:"This cannot be undone.",yes:"Delete all",bad:true},act("clearcomments","Comments deleted")),"bad"),
      a.address&&a.address!=="127.0.0.1"&&btn("Block address",()=>block(a.address),"bad")),
    h("h3",{},"Trust and limits"),h("div",{cls:"acts"},a.verified?btn("Remove verified mark",act("unverify","Verified mark removed")):btn("Verify",act("verify",a.name+" is verified")),
      a.role==="player"&&btn("Make moderator",act("moderator",a.name+" is a moderator")),a.role!=="player"&&btn("Make normal player",sure({title:"Make "+a.name+" a normal player?",text:"They lose the staff tools in the game.",yes:"Yes"},act("player",a.name+" is a normal player"))),
      a.role!=="owner"&&btn("Make owner",sure({title:"Make "+a.name+" an owner?",text:"Owners control everything from inside the game: settings, bans and staff.",yes:"Make owner",bad:true},act("owner",a.name+" is an owner"))),
      btn("Storage limit",async()=>{const q=await question({title:"Storage for "+a.name,text:"Leave it empty for the server's usual limit.",yes:"Save",fields:[{key:"mb",label:"MB",type:"number",min:0,value:a.ownLimit?Math.round(a.limit/1048576):""}]});await act("limit","Limit saved",{mb:q.mb===""?-1:Math.floor(+q.mb)})()})),
    h("h3",{},"Account"),h("div",{cls:"acts"},btn("Rename",async()=>{const q=await question({title:"Rename "+a.name,yes:"Rename",fields:[{key:"to",label:"New name",value:a.name,max:15,need:true}]});const r=await ask("rename",{name:a.name,to:q.to});toast("Renamed to "+r.name);await showPlayer(r.name)}),
      btn("Reset password",async()=>{await question({title:"Reset the password of "+a.name+"?",text:"The old password stops working and they are signed out.",yes:"Reset"});const r=await ask("reset_password",{name:a.name});await showPlayer(a.name);await question({title:"The new password is "+r.password,text:"Write it down now, it is not shown again. Give it to "+a.name+" privately. They can change it in the game.",yes:"I have it"})}),
      a.twoStep&&btn("Turn off 2FA",sure({title:"Turn off 2FA for "+a.name+"?",text:"Do this only if you are sure it is really them, for example when they lost their phone.",yes:"Turn off",bad:true},act("off2fa","2FA is off"))),
      btn("Reset duel rating",sure({title:"Reset the duel rating of "+a.name+"?",text:"Rating goes back to 1000, and wins and losses to 0.",yes:"Reset"},act("resetrating","Rating reset"))),
      normal&&btn("Delete account",async()=>{const q=await question({title:"Delete "+a.name+" for good?",text:"The account, "+plural(a.levels.length,"level")+" and all comments disappear. Type the name to go ahead.",yes:"Delete for good",bad:true,fields:[{key:"n",label:"Name",need:true}]});if(q.n.trim().toUpperCase()!==a.name)return toast("The name did not match, so nothing was deleted.",true);await ask("act_player",{name:a.name,act:"delete"});toast(a.name+" is deleted");shut()},"bad")),
    a.levels.length>0&&[h("h3",{},"Levels"),h("div",{cls:"list"},a.levels.map(l=>h("div",{cls:"item"},h("div",{},levelLink(l.id,l.name)," ",levelMarks(l)),h("span",{cls:"sub"},plural(l.downloads,"play")))))],
    a.comments.length>0&&[h("h3",{},"Latest comments"),h("div",{cls:"list"},a.comments.map(c=>h("div",{cls:"item"},h("div",{},c.text,h("div",{cls:"sub"},"on ",levelLink(c.level,c.levelName),", "+ago(c.at))),btn("Delete",()=>uncomment(c).then(()=>showPlayer(a.name)),"small bad"))))]);
}
async function showLevel(id){
  const l=await ask("level",{id});
  const act=(what,said,more)=>async()=>{await ask("act_level",{id:l.id,act:what,...more});toast(said);await showLevel(l.id)};
  const sure=(q,run)=>async()=>{await question(q);await run()};
  const most=Math.max(1,...l.shape),pick=h("select",{cls:"field","aria-label":"Difficulty",onchange:e=>quietly(act("rate","Difficulty saved",{face:+e.target.value})())},h("option",{value:-1,selected:l.ratedFace<0},"Players' votes decide"),FACES.map((f,i)=>h("option",{value:i,selected:l.ratedFace===i},f+", "+[2,3,4,6,8,10][i]+" stars")));
  drawer(l.name,title(l.name,levelMarks(l),h("span",{},"by ",playerLink(l.by),l.about&&". "+l.about)),
    h("div",{css:{"margin-top":"18px"}},h("div",{cls:"sub"},"Arrows through the level"),h("svg",{viewBox:"0 0 480 60",role:"img","aria-label":"How many arrows come in each part of the level",css:{width:"100%",height:"auto",display:"block","margin-top":"6px"}},h("line",{x1:0,x2:480,y1:59.5,y2:59.5,stroke:"#4a423d"}),l.shape.map((v,i)=>v>0&&h("rect",{x:i*8+1,width:6,y:59-v/most*56,height:v/most*56,fill:"#e76624"})))),
    facts([["Difficulty",l.face<0?"No votes":FACES[l.face]],["Creator suggests",l.suggest<0?"Nothing":FACES[l.suggest]],["Arrows",num(l.notes)+(l.dual?", Dual":"")],["Length",clock(l.length)],["Song",l.songName?l.songName+(l.artist?" by "+l.artist:""):l.tune==="battle"?"Built-in: Battle":"Built-in: Lament"],["Song file",l.file?size(l.file.bytes)+", "+(RIGHTS[l.songRights]||"").toLowerCase()+(l.songNote?": "+l.songNote:""):l.tune?"Built in":l.song?"From its page":"Removed, so the level cannot be played"],["Speed",Math.round(l.bpm)+" BPM"+(l.rate!==100?", "+l.rate+"%":"")],["Plays",num(l.downloads)],["Likes / dislikes",l.up+" / "+l.down],["Size",size(l.bytes)],["Game version",l.version],["Id",l.id]]),
    h("h3",{},"Difficulty and stars"),h("div",{cls:"acts"},pick,l.suggest>=0&&l.ratedFace!==l.suggest&&btn("Accept suggestion: "+FACES[l.suggest]+", "+[2,3,4,6,8,10][l.suggest]+" stars",act("rate","Rated "+FACES[l.suggest],{face:l.suggest}),"fire")),
    h("h3",{},"Moderation"),h("div",{cls:"acts"},l.featured?btn("Remove from featured",act("unfeature","Not featured any more")):btn("Feature",act("feature",l.name+" is featured"),"fire"),l.hidden?btn("Show again",act("show",l.name+" is shown again")):btn("Hide",act("hide",l.name+" is hidden")),
      l.up+l.down>0&&btn("Clear likes and votes",sure({title:"Clear all likes and difficulty votes?",yes:"Clear",bad:true},act("clearvotes","Likes and votes cleared"))),l.board.length>0&&btn("Reset leaderboard",sure({title:"Reset the leaderboard of "+l.name+"?",text:"Every score is erased, and stars earned here are taken back.",yes:"Reset",bad:true},act("resetboard","Leaderboard reset"))),
      btn("Delete",async()=>{await question({title:"Delete "+l.name+"?",text:"It leaves the game at once. You can bring it back for 30 days on the Backups page.",yes:"Delete",bad:true});await ask("act_level",{id:l.id,act:"delete"});toast(l.name+" is deleted");shut()},"bad")),
    l.board.length>0&&[h("h3",{},"Leaderboard"),h("div",{cls:"list"},l.board.map(b=>h("div",{cls:"item"},h("div",{},b.rank+". ",playerLink(b.name),h("span",{cls:"sub"},"  "+b.percent+"%, "+(b.hitsLeft>=0?b.hitsLeft+(b.hitsLeft===1?" hit left, ":" hits left, "):"")+num(b.score)+" points")),btn("Remove",act("removerun","Score removed",{player:b.name}),"small bad"))))],
    h("h3",{},"Comments"),l.talk.length?h("div",{cls:"list"},l.talk.map(c=>h("div",{cls:"item"},h("div",{},c.text,h("div",{cls:"sub"},playerLink(c.by),", "+ago(c.at)+(c.percent>=0?", best "+c.percent+"%":""))),btn("Delete",()=>uncomment(c).then(()=>showLevel(l.id)),"small bad")))):h("p",{cls:"sub"},"No comments."));
}

// ---------------------------------------------------------------- start
for(const [k,[t]] of Object.entries(PAGES))$("side").append(h("button",{type:"button",cls:"nav","data-p":k,onclick:()=>go(k)},icon(k),t));
$("side").append(h("div",{cls:"grow"}),h("button",{type:"button",cls:"nav",onclick:async()=>{await fetch("/leave",{method:"POST",headers:{"Content-Type":"application/json","X-Hub":"1"},body:"{}"});location.reload()}},icon("out"),"Sign out"));
addEventListener("hashchange",()=>go(location.hash.slice(1)));
go(location.hash.slice(1)||"overview");
</script></body></html>"""


if __name__ == "__main__":
    main()
