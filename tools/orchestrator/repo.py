"""Operaciones Git: preservan cambios, no fuerzan nada y solo suben al destino autorizado."""
from __future__ import annotations

import fnmatch
import json
import os
import re
import shutil
import subprocess
import time
import unicodedata
from pathlib import Path

RE_SECRETOS = re.compile(
    rb"-----BEGIN [A-Z ]*PRIVATE KEY-----|\bgh[pousr]_[A-Za-z0-9]{30,}|\bgithub_pat_[A-Za-z0-9_]{30,}|"
    rb"\bsk-(?:ant-|proj-)?[A-Za-z0-9_\-]{24,}|\bAKIA[0-9A-Z]{16}\b")
NOMBRES_SECRETOS = (".env", ".env.*", "*.pem", "*.pfx", "*.key", "id_rsa*", "id_ed25519*",
                    "credentials*.json", "auth.json", "*.kdbx")
# Un agente no debe poder dejar código que ejecute después el propio gestor.
SIN_GANCHOS = ("-c", "core.hooksPath=.orchestrator/sin-ganchos", "-c", "core.fsmonitor=false")
TAMANO_MAX = 20 * 1024 * 1024


DESARROLLO = "develop"
ARCHIVOS_GESTOR = ("docs/BACKLOG.json", "docs/BACKLOG.md", "docs/HANDOFF.md", "docs/STATUS.md")
RE_TAREA_RAMA = re.compile(r"^task/(F\d{2}-(?:[A-Z]\d{2}|\d{3}))(?:-|$)")


class ErrorGit(RuntimeError):
    pass


class Detener(RuntimeError):
    """Parada segura que necesita al usuario."""


def coincide(ruta: str, patrones) -> bool:
    # Windows no distingue mayúsculas: 'claude.md' es el mismo archivo protegido.
    return any(fnmatch.fnmatchcase(ruta.lower(), p.lower()) for p in patrones)


def leer_con_paciencia(ruta: Path, intentos=50, espera=0.2):
    """Lee un archivo recién escrito por un agente. En Windows, su sandbox o el antivirus
    pueden tenerlo abierto unos instantes: se reintenta hasta ~10 s. None si sigue bloqueado."""
    for n in range(intentos):
        try:
            return Path(ruta).read_bytes()
        except PermissionError:
            if n == intentos - 1:
                return None
            time.sleep(espera)


def en_la_nube() -> bool:
    return os.environ.get("CLAUDE_CODE_REMOTE", "").strip().lower() == "true"


def slug(texto: str) -> str:
    plano = unicodedata.normalize("NFKD", texto).encode("ascii", "ignore").decode().lower()
    return re.sub(r"[^a-z0-9]+", "-", plano).strip("-")[:40].strip("-") or "tarea"


class Repo:
    def __init__(self, raiz: Path, repositorio: str, permitir_publico=False):
        self.raiz = Path(raiz)
        self.repositorio = repositorio
        self.permitir_publico = permitir_publico
        self._remoto_ok = None
        self.ajenas = set()  # ramas remotas que otra sesión tiene en marcha: no se adoptan

    def marcar_ajenas(self, horas_reclamo, ahora=None) -> set:
        vivas = self.ramas_vivas(ahora)
        self.ajenas = {f"refs/remotes/origin/{d['rama']}" for d in vivas.values()
                       if not d["nuestra"] and d["horas"] < horas_reclamo}
        return {tid for tid, d in vivas.items() if f"refs/remotes/origin/{d['rama']}" in self.ajenas}

    # ---- básico ---------------------------------------------------------
    def git(self, *args, comprobar=True, binario=False, limite=120):
        env = dict(os.environ, GIT_TERMINAL_PROMPT="0", GCM_INTERACTIVE="never", LC_ALL="C")
        try:
            p = subprocess.run(["git", *SIN_GANCHOS, *args], cwd=self.raiz, env=env, capture_output=True, timeout=limite)
        except subprocess.TimeoutExpired as e:
            raise ErrorGit(f"git {args[0]}: sin respuesta en {limite} s") from e
        if comprobar and p.returncode:
            raise ErrorGit(f"git {args[0]}: {p.stderr.decode('utf-8', 'replace').strip()[:400]}")
        if binario:
            return p
        return p.stdout.decode("utf-8", "replace").strip()

    def ok(self, *args) -> bool:
        return self.git(*args, comprobar=False, binario=True).returncode == 0

    def rama(self) -> str:
        return self.git("symbolic-ref", "--short", "-q", "HEAD", comprobar=False)

    def head(self) -> str:
        return self.git("rev-parse", "HEAD")

    def es_ancestro(self, a, b) -> bool:
        return self.ok("merge-base", "--is-ancestor", a, b)

    def operacion_a_medias(self) -> bool:
        base = self.raiz / self.git("rev-parse", "--git-dir")
        return any((base / n).exists() for n in ("MERGE_HEAD", "rebase-merge", "rebase-apply", "CHERRY_PICK_HEAD"))

    def cambios(self) -> list:
        """Rutas modificadas, borradas o sin seguimiento (respeta .gitignore)."""
        bruto = self.git("status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames",
                         binario=True).stdout
        return [x[3:].decode("utf-8", "surrogateescape") for x in bruto.split(b"\0") if x]

    # ---- seguridad ------------------------------------------------------
    def problemas_al_subir(self, rutas) -> list:
        malos = []
        for r in rutas:
            p = self.raiz / r
            if p.is_symlink():
                malos.append(f"{r}: enlace simbólico")
            elif p.is_file():
                if coincide(p.name, NOMBRES_SECRETOS):
                    malos.append(f"{r}: nombre propio de credenciales")
                elif p.stat().st_size > TAMANO_MAX:
                    malos.append(f"{r}: supera 20 MB")
                else:
                    contenido = leer_con_paciencia(p)
                    if contenido is None:
                        malos.append(f"{r}: otro proceso lo mantiene bloqueado")
                    elif RE_SECRETOS.search(contenido):
                        malos.append(f"{r}: parece contener una credencial")
        return malos

    def apartar_protegidos(self, rutas, patrones, destino: Path) -> list:
        """Guarda una copia de los cambios en rutas protegidas y restaura HEAD."""
        afectadas = [r for r in rutas if coincide(r, patrones)]
        for r in afectadas:
            origen = self.raiz / r
            if origen.exists() or origen.is_symlink():
                copia = destino / r
                copia.parent.mkdir(parents=True, exist_ok=True)
                if origen.is_symlink():
                    origen.unlink()
                else:
                    shutil.move(str(origen), str(copia))
            if self.ok("cat-file", "-e", f"HEAD:{r}"):
                self.git("checkout", "HEAD", "--", r)
            else:
                self.git("rm", "--cached", "-q", "--ignore-unmatch", "--", r)
        return afectadas

    def confirmar(self, mensaje: str) -> str:
        rutas = self.cambios()
        if not rutas:
            return self.head()
        malos = self.problemas_al_subir(rutas)
        if malos:
            raise Detener("no se guarda el checkpoint por seguridad:\n- " + "\n- ".join(malos))
        self.git("add", "-A")
        self.git("commit", "-q", "-m", mensaje)
        return self.head()

    # ---- ramas ----------------------------------------------------------
    def ramas_tarea(self) -> dict:
        salida = self.git("for-each-ref", "--format=%(refname) %(objectname)", "refs/heads/task", "refs/remotes/origin/task")
        refs = {}
        for linea in salida.splitlines():
            ref, sha = linea.split()
            refs[ref] = sha
        return refs

    def ramas_vivas(self, ahora=None) -> dict:
        """Ramas de tarea de GitHub sin integrar en origin/develop: {id: {rama, sha, horas, nuestra}}.

        Es el bloqueo entre sesiones: quien empieza una tarea sube su rama enseguida y la va
        actualizando con checkpoints. 'nuestra' indica que este checkout ya tiene esa punta.
        """
        base = f"refs/remotes/origin/{DESARROLLO}"
        if not self.existe(base):
            return {}
        ahora = time.time() if ahora is None else ahora
        salida = self.git("for-each-ref", "--format=%(refname) %(objectname) %(committerdate:unix)",
                          "refs/remotes/origin/task")
        vivas = {}
        for linea in salida.splitlines():
            ref, sha, fecha = linea.split()
            m = RE_TAREA_RAMA.match(ref.split("refs/remotes/origin/", 1)[1])
            if not m or self.es_ancestro(sha, base):
                continue
            nombre = ref.split("refs/remotes/origin/", 1)[1]
            local = f"refs/heads/{nombre}"
            nuestra = self.existe(local) and self.es_ancestro(sha, local)
            dato = {"rama": nombre, "sha": sha, "horas": round((ahora - int(fecha)) / 3600, 2), "nuestra": nuestra}
            previa = vivas.get(m.group(1))
            if previa is None or dato["horas"] < previa["horas"]:
                vivas[m.group(1)] = dato
        return vivas

    def ocupadas(self, horas_reclamo, ahora=None) -> set:
        """Tareas que otra sesión ha movido hace menos de 'horas_reclamo' horas."""
        return self.marcar_ajenas(horas_reclamo, ahora)

    def existe(self, ref) -> bool:
        return self.ok("rev-parse", "-q", "--verify", f"{ref}^{{commit}}")

    def sha(self, ref) -> str:
        return self.git("rev-parse", f"{ref}^{{commit}}")

    def punta_unica(self, base) -> str | None:
        """Rama de tarea más avanzada que contiene 'base'. None si no hay; se detiene si divergen."""
        cabeza = self.sha(base)
        delante = {r: s for r, s in self.ramas_tarea().items()
                   if r not in self.ajenas and s != cabeza and self.es_ancestro(cabeza, s)}
        if not delante:
            return None
        shas = set(delante.values())
        puntas = [s for s in shas if all(self.es_ancestro(o, s) for o in shas)]
        if len(puntas) != 1:
            raise Detener("hay ramas de tarea divergentes: " + ", ".join(sorted(delante)))
        return min(r for r, s in delante.items() if s == puntas[0])  # local antes que remota

    def cambiar_a(self, nombre, ref=None):
        """Activa una rama, creándola desde 'ref' o avanzándola solo si es avance rápido."""
        if not self.existe(f"refs/heads/{nombre}"):
            self.git("branch", "--no-track", nombre, ref or "HEAD")
        if self.rama() != nombre:
            self.git("checkout", "-q", nombre)
        if ref and not self.es_ancestro(ref, "HEAD"):
            if not self.es_ancestro("HEAD", ref):
                raise Detener(f"{nombre} ha divergido de {ref}; hay que revisarlas a mano")
            self.git("merge", "-q", "--ff-only", ref)

    def situar_en_trabajo(self) -> str:
        """Va a la tarea sin integrar más avanzada o, si no hay, a develop."""
        if self.operacion_a_medias():
            raise Detener("hay un merge, rebase o cherry-pick a medias; resuélvelo antes")
        actual = self.rama()
        if not actual:
            raise Detener("HEAD está separado de cualquier rama")
        if actual not in ("main", DESARROLLO) and not actual.startswith("task/"):
            raise Detener(f"la rama activa es '{actual}'; cambia a {DESARROLLO}")
        remota = f"refs/remotes/origin/{DESARROLLO}"
        if not self.existe(f"refs/heads/{DESARROLLO}") and not self.existe(remota):
            # Primera vez: develop nace del trabajo apilado anterior a esta rama.
            self.git("branch", "--no-track", DESARROLLO, self.punta_unica("HEAD") or "HEAD")
        self.cambiar_a(DESARROLLO, remota if self.existe(remota) else None)
        ref = self.punta_unica("HEAD")
        if ref:
            nombre = ref.split("refs/heads/")[-1].split("refs/remotes/origin/")[-1]
            self.cambiar_a(nombre, ref)
        return self.rama()

    def rama_para(self, tarea: dict) -> str:
        """Rama de la tarea, siempre con lo último de develop incorporado."""
        nombre = tarea.get("rama") or f"task/{tarea['id']}-{slug(tarea['titulo'])}"
        if self.rama() == nombre:
            return nombre
        origen = self.sha("HEAD")
        remota = f"refs/remotes/origin/{nombre}"
        if not self.existe(f"refs/heads/{nombre}") and not self.existe(remota):
            self.cambiar_a(nombre)
            return nombre
        self.cambiar_a(nombre, remota if self.existe(remota) else None)
        if not self.es_ancestro(origen, "HEAD"):
            self.incorporar(origen, nombre)
        return nombre

    def incorporar(self, origen, nombre):
        """Fusiona develop en una tarea reabierta. Los archivos del gestor se toman de develop."""
        if self.es_ancestro("HEAD", origen):
            self.git("merge", "-q", "--ff-only", origen)
            return
        self.git("merge", "-q", "--no-commit", "--no-ff", origen, comprobar=False)
        for r in ARCHIVOS_GESTOR:
            if self.ok("cat-file", "-e", f"{origen}:{r}"):
                self.git("checkout", origen, "--", r)
        conflictos = self.git("diff", "--name-only", "--diff-filter=U")
        if conflictos:
            self.git("merge", "--abort")
            self.git("checkout", "-q", DESARROLLO)
            raise Detener(f"{nombre} tiene conflictos con {DESARROLLO}: {conflictos.replace(chr(10), ', ')}")
        self.git("commit", "-q", "--allow-empty", "-m", f"Incorporar {DESARROLLO} en {nombre}")

    def avanzar(self, destino: str) -> None:
        """Lleva 'destino' a HEAD solo si es avance rápido."""
        if self.rama() == destino:
            return
        ref = f"refs/heads/{destino}"
        anterior = self.sha(ref)
        if not self.es_ancestro(anterior, "HEAD"):
            raise Detener(f"{destino} tiene trabajo que no está en {self.rama()}")
        self.git("update-ref", ref, self.head(), anterior)

    # ---- remoto ---------------------------------------------------------
    def url_autorizada(self, url: str) -> bool:
        m = re.match(r"^(?:https://(?:[^@/]+@)?github\.com/|git@github\.com:|ssh://git@github\.com/)(.+?)(?:\.git)?/?$", url, re.I)
        if not m and en_la_nube():
            # Claude Code en la nube pasa Git por un proxy local que reenvía a GitHub.
            m = re.match(r"^https?://(?:[^@/]+@)?(?:127\.0\.0\.1|localhost)(?::\d+)?/git/(.+?)(?:\.git)?/?$", url, re.I)
        return bool(m) and m.group(1).lower() == self.repositorio.lower()

    def gh(self, *args, limite=60):
        exe = shutil.which("gh")
        if not exe:
            return None
        env = dict(os.environ, GH_PROMPT_DISABLED="1")
        try:
            return subprocess.run([exe, *args], cwd=self.raiz, env=env, capture_output=True, text=True,
                                  encoding="utf-8", errors="replace", timeout=limite)
        except subprocess.TimeoutExpired:
            return None

    def remoto_verificado(self):
        """(bool, motivo). Comprueba el destino exacto y que su visibilidad esté autorizada."""
        if self._remoto_ok is not None:
            return self._remoto_ok
        self._remoto_ok = self._verificar_remoto()
        return self._remoto_ok

    def _verificar_remoto(self):
        urls = self.git("remote", "get-url", "--push", "--all", "origin", comprobar=False).splitlines()
        if not urls:
            return False, "sin remoto 'origin'; ejecuta SETUP.bat"
        if not all(self.url_autorizada(u) for u in urls):
            return False, "'origin' no es el repositorio autorizado"
        # API REST, no 'gh repo view': en la nube GraphQL está vetado y la REST funciona en ambos entornos.
        p = self.gh("api", f"repos/{self.repositorio}")
        if p is None and en_la_nube() and self.permitir_publico:
            return True, "nube sin GitHub CLI: destino comprobado por URL, visibilidad sin comprobar"
        if p is None or p.returncode:
            return False, "no se pudo comprobar la visibilidad con GitHub CLI (gh auth login)"
        try:
            d = json.loads(p.stdout)
        except ValueError:
            return False, "GitHub CLI devolvió una respuesta ilegible; no se sube nada"
        if str(d.get("full_name", "")).lower() != self.repositorio.lower():
            return False, "el remoto no coincide con el autorizado; no se sube nada"
        if d.get("private") is not True and not self.permitir_publico:
            return False, "el remoto es público y la configuración exige que sea privado; no se sube nada"
        return True, "privado" if d.get("private") is True else "público, autorizado por el usuario"

    def _con_credencial(self, *args):
        # Credencial de gh solo para esta orden: no cambia la configuración del usuario.
        if shutil.which("gh"):
            return ("-c", "credential.helper=", "-c", "credential.helper=!gh auth git-credential", *args)
        return args

    def traer(self):
        bien, motivo = self.remoto_verificado()
        if not bien:
            return False, motivo
        try:
            self.git(*self._con_credencial("fetch", "-q", "origin"))
            return True, "actualizado"
        except ErrorGit as e:
            return False, str(e)

    def sincronizadas(self, *ramas):
        """Compara los SHA locales con los que GitHub devuelve en ese momento."""
        bien, motivo = self.remoto_verificado()
        if not bien:
            return False, motivo
        try:
            salida = self.git(*self._con_credencial("ls-remote", "--heads", "origin"))
        except ErrorGit as e:
            return False, str(e)
        remotas = {r: s for s, r in (x.split("\t") for x in salida.splitlines())}
        malas = [r for r in ramas if remotas.get(f"refs/heads/{r}") != self.sha(f"refs/heads/{r}")]
        return not malas, "difieren: " + ", ".join(malas) if malas else f"{len(ramas)} ramas con el mismo SHA"

    def subir(self, *ramas):
        bien, motivo = self.remoto_verificado()
        if not bien:
            return False, motivo
        try:
            self.git(*self._con_credencial("push", "-q", "origin", *[f"refs/heads/{r}:refs/heads/{r}" for r in ramas]),
                     limite=600)
            return True, "subido " + time.strftime("%Y-%m-%d %H:%M")
        except ErrorGit as e:
            return False, str(e)
