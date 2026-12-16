"""Selección determinista de proveedor, modelo y esfuerzo por perfil."""
from __future__ import annotations

from dataclasses import dataclass

from cola import PERFILES


@dataclass(frozen=True)
class Eleccion:
    proveedor: str
    modelo: str
    esfuerzo: str | None

    @property
    def clave(self) -> str:
        return f"{self.modelo}|{self.esfuerzo or '-'}"

    def __str__(self):
        return f"{self.proveedor}:{self.modelo} (esfuerzo {self.esfuerzo or 'por defecto'})"


def validar_modelos(modelos: dict) -> None:
    for perfil in PERFILES:
        entrada = modelos.get("perfiles", {}).get(perfil)
        if not entrada:
            raise ValueError(f"models.json: falta el perfil {perfil}")
        for prov, opciones in entrada.items():
            if prov not in ("claude", "codex") or not opciones:
                raise ValueError(f"models.json: {perfil}/{prov} no válido")
            for o in opciones:
                if not o.get("modelo"):
                    raise ValueError(f"models.json: {perfil}/{prov} sin modelo")


def candidatos(perfil: str, modelos: dict, proveedores) -> list:
    """Primero el modelo principal de cada proveedor y después los sustitutos."""
    entrada = modelos["perfiles"][perfil]
    listas = {p: [Eleccion(p, o["modelo"], o.get("esfuerzo")) for o in entrada.get(p, [])]
              for p in proveedores}
    largo = max((len(v) for v in listas.values()), default=0)
    return [listas[p][i] for i in range(largo) for p in proveedores if i < len(listas[p])]


def no_disponible(e: Eleccion, excluidos) -> bool:
    """excluidos contiene pares (proveedor, '*') o (proveedor, modelo/familia)."""
    return any(p == e.proveedor and (m == "*" or m.lower() in e.modelo.lower()) for p, m in excluidos)


def elegir(perfil, modelos, verificados, excluidos=(), proveedores=("claude", "codex")):
    """Devuelve la primera opción verificada en este equipo, o None."""
    for e in candidatos(perfil, modelos, proveedores):
        if no_disponible(e, excluidos):
            continue
        if verificados.get(e.proveedor, {}).get(e.clave, {}).get("ok"):
            return e
    return None


def escalar(perfil: str) -> str:
    return PERFILES[min(PERFILES.index(perfil) + 1, len(PERFILES) - 1)]


def combinaciones(modelos: dict, proveedor: str) -> list:
    vistas = []
    for perfil in PERFILES:
        for e in candidatos(perfil, modelos, (proveedor,)):
            if e not in vistas:
                vistas.append(e)
    return vistas
