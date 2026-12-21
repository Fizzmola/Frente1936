"""Cliente LSP mínimo: pregunta a csharp-ls la definición y referencias de un símbolo.
Uso: py -3 tools/lsp_sonda.py <raiz> <archivo_relativo> <linea_1based> <texto_del_simbolo> [solucion]
"""
import json, os, subprocess, sys, threading, time, queue, pathlib
sys.stdout.reconfigure(encoding="utf-8")

root, rel, line1, symbol = sys.argv[1], sys.argv[2], int(sys.argv[3]), sys.argv[4]
sln = sys.argv[5] if len(sys.argv) > 5 else None
root_uri = pathlib.Path(root).resolve().as_uri()
path = pathlib.Path(root, rel).resolve()
text = path.read_text(encoding="utf-8-sig")
line_text = text.splitlines()[line1 - 1]
col = line_text.index(symbol) + 1  # dentro del nombre
exe = os.path.expanduser("~/.dotnet/tools/csharp-ls.exe")
args = [exe] + (["--solution", sln] if sln else [])
p = subprocess.Popen(args, cwd=root, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
inbox = queue.Queue()

def reader():
    while True:
        headers = {}
        while True:
            l = p.stdout.readline()
            if not l:
                return
            l = l.decode().strip()
            if not l:
                break
            k, v = l.split(":", 1); headers[k.lower()] = v.strip()
        inbox.put(json.loads(p.stdout.read(int(headers["content-length"]))))
threading.Thread(target=reader, daemon=True).start()

nid = 0
def send(method, params, notify=False):
    global nid
    msg = {"jsonrpc": "2.0", "method": method, "params": params}
    if not notify:
        nid += 1; msg["id"] = nid
    b = json.dumps(msg).encode()
    p.stdin.write(b"Content-Length: %d\r\n\r\n" % len(b) + b); p.stdin.flush()
    return None if notify else nid

def wait(rid, timeout=240):
    end = time.time() + timeout
    while time.time() < end:
        try: m = inbox.get(timeout=1)
        except queue.Empty: continue
        if m.get("id") == rid and "method" not in m: return m
        if "method" in m and "id" in m:  # petición del servidor: responder vacío
            r = json.dumps({"jsonrpc": "2.0", "id": m["id"], "result": None}).encode()
            p.stdin.write(b"Content-Length: %d\r\n\r\n" % len(r) + r); p.stdin.flush()
        if m.get("method") == "window/logMessage" and "error" in m["params"]["message"].lower():
            print("LOG:", m["params"]["message"][:200])
    raise TimeoutError(rid)

t0 = time.time()
wait(send("initialize", {"processId": os.getpid(), "rootUri": root_uri, "capabilities": {
    "textDocument": {"definition": {}, "references": {}}}, "workspaceFolders": [{"uri": root_uri, "name": "repo"}]}))
send("initialized", {}, notify=True)
uri = path.as_uri()
send("textDocument/didOpen", {"textDocument": {"uri": uri, "languageId": "csharp", "version": 1, "text": text}}, notify=True)
pos = {"line": line1 - 1, "character": col}
result = None
for attempt in range(40):  # la carga del proyecto tarda; reintentar hasta tener respuesta
    result = wait(send("textDocument/definition", {"textDocument": {"uri": uri}, "position": pos})).get("result")
    if result: break
    time.sleep(3)
print(f"Consulta: {rel}:{line1}:{col + 1} símbolo '{symbol}'  ({time.time() - t0:.1f} s)")
def show(locs):
    for l in (locs if isinstance(locs, list) else [locs] if locs else []):
        u = l.get("uri") or l.get("targetUri"); r = l.get("range") or l.get("targetSelectionRange")
        f = pathlib.Path(u.replace("file:///", "").replace("%3A", ":"))
        try: f = f.relative_to(pathlib.Path(root).resolve())
        except ValueError: pass
        ln = r["start"]["line"]
        src = pathlib.Path(root, f).read_text(encoding="utf-8-sig").splitlines()[ln].strip() if not f.is_absolute() else ""
        print(f"  -> {f}:{ln + 1}:{r['start']['character'] + 1}  {src[:100]}")
print("definition:"); show(result)
refs = wait(send("textDocument/references", {"textDocument": {"uri": uri}, "position": pos, "context": {"includeDeclaration": False}})).get("result") or []
print(f"references: {len(refs)}"); show(refs[:5])
wait(send("shutdown", None)); send("exit", None, notify=True)
p.wait(timeout=20)
