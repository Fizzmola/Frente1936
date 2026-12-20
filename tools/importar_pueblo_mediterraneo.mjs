// Convierte la escena CC0 en mallas estáticas por material y huellas del núcleo.
// Uso: node tools/importar_pueblo_mediterraneo.mjs modelo.glb /ruta/al/modulo/sharp
import { createRequire } from "node:module";
import fs from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { gzipSync } from "node:zlib";

const require = createRequire(import.meta.url);
const sharp = require(process.argv[3] || "sharp");
const root = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const asset = path.join(root, "game/Assets");
const source = await fs.readFile(process.argv[2]);
if (source.toString("ascii", 0, 4) !== "glTF" || source.readUInt32LE(4) !== 2)
    throw new Error("Se esperaba un GLB 2.0");
const jsonEnd = 20 + source.readUInt32LE(12);
const scene = JSON.parse(source.toString("utf8", 20, jsonEnd));
const buffer = source.subarray(jsonEnd + 8);
const groups = scene.materials.map(() => ({ points: [], indices: [] }));
const footprints = [];
const footprintRects = [];
const groundOrigin = 55;

function readAccessor(index) {
    const accessor = scene.accessors[index];
    const view = scene.bufferViews[accessor.bufferView];
    const size = { SCALAR: 1, VEC2: 2, VEC3: 3 }[accessor.type];
    const format = {
        5122: [2, "readInt16LE", 32767],
        5123: [2, "readUInt16LE", 65535],
        5126: [4, "readFloatLE", 1],
    }[accessor.componentType];
    const [bytes, method, normalizer] = format;
    const initial = (view.byteOffset || 0) + (accessor.byteOffset || 0);
    const stride = view.byteStride || size * bytes;
    return Array.from({ length: accessor.count }, (_, i) =>
        Array.from({ length: size }, (_, j) => {
            const value = buffer[method](initial + i * stride + j * bytes);
            return accessor.normalized ? Math.max(-1, value / normalizer) : value;
        }));
}

function transform(vector, node, normal) {
    const [sx, sy, sz] = node.scale || [1, 1, 1];
    const [dx, dy, dz] = normal ? [0, 0, 0] : node.translation || [0, 0, 0];
    const [qx, qy, qz, qw] = node.rotation || [0, 0, 0, 1];
    const [x, y, z] = normal
        ? [vector[0] / sx, vector[1] / sy, vector[2] / sz]
        : [vector[0] * sx, vector[1] * sy, vector[2] * sz];
    const tx = 2 * (qy * z - qz * y);
    const ty = 2 * (qz * x - qx * z);
    const tz = 2 * (qx * y - qy * x);
    return [
        x + qw * tx + qy * tz - qz * ty + dx,
        y + qw * ty + qz * tx - qx * tz + dy,
        z + qw * tz + qx * ty - qy * tx + dz,
    ];
}

function bake(nodeId, parents, bounds, lift, reflected, placement = scene.nodes[nodeId], draw = true) {
    const node = placement;
    const lineage = [node, ...parents];
    if (node.mesh !== undefined) {
        for (const primitive of scene.meshes[node.mesh].primitives) {
            const group = groups[primitive.material];
            const first = group.points.length / 8;
            const positions = readAccessor(primitive.attributes.POSITION);
            const normals = readAccessor(primitive.attributes.NORMAL);
            const uv = primitive.attributes.TEXCOORD_0 === undefined
                ? null : readAccessor(primitive.attributes.TEXCOORD_0);
            for (let i = 0; i < positions.length; i++) {
                const [x, y, z] = lineage.reduce((p, n) => transform(p, n, false), positions[i]);
                const normal = lineage.reduce((p, n) => transform(p, n, true), normals[i]);
                const magnitude = Math.hypot(...normal);
                const point = [108 + (reflected ? -x : x), y + lift, z + 120 - groundOrigin];
                if (draw)
                    group.points.push(...point, (reflected ? -normal[0] : normal[0]) / magnitude,
                        normal[1] / magnitude, normal[2] / magnitude,
                        uv ? uv[i][0] : 0, uv ? 1 - uv[i][1] : 0);
                // Huella a altura peatonal, por debajo de vuelos, cubiertas y copas.
                if (point[1] >= 0.02 && point[1] <= 1.65) {
                    bounds[0] = Math.min(bounds[0], point[0]);
                    bounds[1] = Math.min(bounds[1], 120 - point[2]);
                    bounds[2] = Math.max(bounds[2], point[0]);
                    bounds[3] = Math.max(bounds[3], 120 - point[2]);
                }
            }
            const indices = draw ? readAccessor(primitive.indices) : [];
            for (let i = 0; i < indices.length; i += 3)
                group.indices.push(first + indices[i][0], first + indices[i + (reflected ? 2 : 1)][0],
                    first + indices[i + (reflected ? 1 : 2)][0]);
        }
    }
    for (const child of node.children || []) bake(child, lineage, bounds, lift, reflected, scene.nodes[child], draw);
}

function exportPlacement(nodeId, node, lift, reflected, draw = true) {
    const bounds = [Infinity, Infinity, -Infinity, -Infinity];
    bake(nodeId, [], bounds, lift, reflected, node, draw);
    const solid = /cube-house|taverna-front|barrel-vault|domed-chapel|windmill-tower|bell-wall|whitewashed-wall|cistern-dome|village-bread-oven/.test(node.name);
    const cover = /wellhead|stone-planter|donkey-trough|stone-bench|serving-counter|taverna-table|wine-barrel-table/.test(node.name);
    if (/olive-tree|fig-tree/.test(node.name)) {
        const [x, , z] = node.translation;
        const center = 108 + (reflected ? -x : x);
        bounds.splice(0, 4, center - 0.24, groundOrigin - z - 0.24, center + 0.24, groundOrigin - z + 0.24);
    } else if (!solid && !cover) {
        return;
    }
    if (!bounds.every(Number.isFinite) || bounds[2] - bounds[0] < 0.15 || bounds[3] - bounds[1] < 0.15)
        throw new Error("Huella inválida: " + node.name);
    const [x0, y0, x1, y1] = bounds;
    const rect = [x0, y0, x1 - x0, y1 - y0].map(value => value.toFixed(2));
    footprintRects.push(rect.map(value => Math.round(Number(value) * 100)));
    footprints.push(`# ${node.name}${reflected ? " reflejado" : ""}\n${solid ? "wall" : "cover"} ${rect.join(" ")}`);
}

const [assembly] = scene.scenes[0].nodes;
for (const nodeId of scene.nodes[assembly].children) {
    const node = scene.nodes[nodeId];
    const number = Number(node.name.slice(0, 3));
    // Conserva solamente el pavimento de la plaza, sin los paños rectos del muelle.
    if (/cobbled-square/.test(node.name) || (number < 56 && node.translation?.[2] <= -6 && number !== 14)) {
        exportPlacement(nodeId, node, 0.045, false);
    } else if (number === 108) {
        exportPlacement(nodeId, { ...node, translation: [0, 0, -13.5] }, 0, false);
    } else if (number === 119 || number === 120) {
        const [x, y, z] = node.translation;
        exportPlacement(nodeId, { ...node, translation: [x + 21, y, z + 44] }, -0.59, false);
    } else if (number === 126 || number === 127 || number === 145) {
        const [x, y, z] = node.translation;
        // Puesto del mercado al pie de la capilla, junto al pozo.
        exportPlacement(nodeId, { ...node, translation: [x + 3, y, z + 1.5] }, 0, false);
    } else if (number >= 96 && number < 177 && node.translation?.[0] < -1.5
        && ![98, 118, 121, 122, 123, 124, 125, 164, 165, 166, 175].includes(number)) {
        // Misma anchura, coberturas y accesos en ambos lados del pueblo.
        const lift = number >= 119 && number <= 125 ? -0.59 : 0;
        exportPlacement(nodeId, node, lift, false);
        if (number !== 148) exportPlacement(nodeId, node, lift, true);
    }

    // Caseríos a los lados de los tres recorridos: prolongan el pueblo hasta el campo.
    const rows = {
        96: [[-37, 45], [-48, 64]],
        97: [[-34, 48], [-45, 50], [-48, 70]],
        103: [[-20, 34], [-29, 80]],
        104: [[-13, 17], [-16, 97]],
        151: [[-44, 23], [-38, 29], [-33, 25], [-34, 35], [-42, 94], [-46, 100], [-37, 104], [-30, 101]],
        153: [[-8, 95], [-14, 102]],
    }[number] || [];
    for (const [x, y] of rows) {
        const placed = { ...node, translation: [x, 0, groundOrigin - y] };
        const replaced = (number === 96 && x === -48) || (number === 97 && x === -45) || (number === 103 && y === 80);
        exportPlacement(nodeId, placed, 0, false, !replaced);
        exportPlacement(nodeId, placed, 0, true, !replaced);
    }
}

const resource = path.join(asset, "Resources/PuebloMediterraneo");
await fs.mkdir(resource, { recursive: true });
for (let i = 0; i < scene.images.length; i++) {
    const view = scene.bufferViews[scene.images[i].bufferView];
    const texture = buffer.subarray(view.byteOffset, view.byteOffset + view.byteLength);
    await sharp(texture).png().toFile(path.join(resource, "superficie" + i + ".png"));
}

const pieces = [];
for (let i = 0; i < groups.length; i++) {
    const { points, indices } = groups[i];
    if (indices.length === 0) continue;
    const sourceMaterial = scene.materials[i].pbrMetallicRoughness;
    const texture = sourceMaterial.baseColorTexture;
    const imageIndex = texture === undefined ? -1 : scene.textures[texture.index].extensions.EXT_texture_webp.source;
    const piece = Buffer.alloc(24 + (points.length + indices.length) * 4);
    piece.writeInt32LE(points.length / 8, 0);
    piece.writeInt32LE(indices.length, 4);
    piece.writeInt32LE(imageIndex, 8);
    for (let channel = 0; channel < 3; channel++) {
        const value = sourceMaterial.baseColorFactor[channel];
        piece.writeFloatLE(value <= 0.0031308 ? 12.92 * value : 1.055 * value ** (1 / 2.4) - 0.055, 12 + 4 * channel);
    }
    points.forEach((value, j) => piece.writeFloatLE(value, 24 + j * 4));
    indices.forEach((value, j) => piece.writeInt32LE(value, 24 + (points.length + j) * 4));
    pieces.push(piece);
}
const header = Buffer.alloc(12 + footprintRects.length * 16);
header.write("PM02");
header.writeInt32LE(pieces.length, 4);
header.writeInt32LE(footprintRects.length, 8);
footprintRects.flat().forEach((value, i) => header.writeInt32LE(value, 12 + i * 4));
await fs.writeFile(path.join(resource, "casco.bytes"), gzipSync(Buffer.concat([header, ...pieces]), { level: 9 }));
await fs.writeFile(path.join(asset, "StreamingAssets/Scenarios/pueblo_mediterraneo_casco.inc"),
    "# Huellas CC0 del casco. Generado por tools/importar_pueblo_mediterraneo.mjs.\n" + footprints.join("\n") + "\n");
