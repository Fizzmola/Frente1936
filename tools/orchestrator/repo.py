"""Operaciones Git: preservan cambios, no fuerzan nada y solo suben a un privado."""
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


class ErrorGit(RuntimeError):
    pass


class Detener(RuntimeError):
    """Parada segura que necesita al usuario."""


def coincide(ruta: str, patrones) -> bool:
    # Windows no distingue mayúsculas: 'claude.md' es el mismo archivo protegido.
    return any(fnmatch.fnmatchcase(ruta.lower(), p.lower()) for p in patrones)


def slug(texto: str) -> str:
    plano = unicodedata.normalize("NFKD", texto).encode("ascii", "ignore").decode().lower()
    return re.sub(r"[^a-z0-9]+", "-", plano).strip("-")[:40].strip("-") or "tarea"


class Repo:
    def __init__(self, raiz: Path, repositorio: str):
        self.raiz = Path(raiz)
        self.repositorio = repositorio
        self._remoto_ok = None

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
                elif RE_SECRETOS.search(p.read_bytes()):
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

    def situar_en_trabajo(self) -> str:
        """Coloca el checkout en la punta de trabajo más avanzada, solo con avance rápido."""
        if self.operacion_a_medias():
            raise Detener("hay un merge, rebase o cherry-pick a medias; resuélvelo antes")
        actual = self.rama()
        if not actual:
            raise Detener("HEAD está separado de cualquier rama")
        if actual != "main" and not actual.startswith("task/"):
            raise Detener(f"la rama activa es '{actual}'; cambia a main o a una rama task/")
        cabeza = self.head()
        delante = {r: s for r, s in self.ramas_tarea().items() if s != cabeza and self.es_ancestro(cabeza, s)}
        if not delante:
            remota = f"refs/remotes/origin/{actual}"
            if self.ok("rev-parse", "-q", "--verify", remota) and not self.es_ancestro(remota, "HEAD"):
                raise Detener(f"{actual} local y remota han divergido; hay que revisarlas a mano")
            return actual
        puntas = [s for s in set(delante.values())
                  if all(self.es_ancestro(o, s) for o in set(delante.values()))]
        if len(puntas) != 1:
            raise Detener("hay ramas de tarea divergentes: " + ", ".join(sorted(delante)))
        ref = min(r for r, s in delante.items() if s == puntas[0])
        nombre = ref.split("refs/heads/")[-1].split("refs/remotes/origin/")[-1]
        if self.ok("show-ref", "--verify", "-q", f"refs/heads/{nombre}"):
            if nombre != actual:
                self.git("checkout", "-q", nombre)
            self.git("merge", "-q", "--ff-only", puntas[0])
        else:
            self.git("checkout", "-q", "-b", nombre, puntas[0])
        return nombre

    def rama_para(self, tarea: dict) -> str:
        """Ramas apiladas: cada tarea nace del último trabajo verificado; main no se toca."""
        nombre = tarea.get("rama") or f"task/{tarea['id']}-{slug(tarea['titulo'])}"
        if self.rama() == nombre:
            return nombre
        if self.ok("show-ref", "--verify", "-q", f"refs/heads/{nombre}"):
            if not self.es_ancestro("HEAD", nombre):
                raise Detener(f"{nombre} no contiene el último trabajo; requiere revisión manual")
            self.git("checkout", "-q", nombre)
        else:
            self.git("checkout", "-q", "-b", nombre)
        return nombre

    # ---- remoto ---------------------------------------------------------
    def url_autorizada(self, url: str) -> bool:
        m = re.match(r"^(?:https://(?:[^@/]+@)?github\.com/|git@github\.com:|ssh://git@github\.com/)(.+?)(?:\.git)?/?$", url, re.I)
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
        """(bool, motivo). Comprueba destino exacto y visibilidad privada."""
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
        p = self.gh("repo", "view", self.repositorio, "--json", "isPrivate,nameWithOwner")
        if p is None or p.returncode:
            return False, "no se pudo comprobar la visibilidad con GitHub CLI (gh auth login)"
        d = json.loads(p.stdout)
        if not d.get("isPrivate") or d.get("nameWithOwner", "").lower() != self.repositorio.lower():
            return False, "el remoto no es privado o no coincide; no se sube nada"
        return True, "privado comprobado"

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
