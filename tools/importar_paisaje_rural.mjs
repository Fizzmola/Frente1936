// Convierte una selección CC0 de Nature & Countryside en mallas para Pueblo Mediterráneo.
// Uso: node tools/importar_paisaje_rural.mjs <directorio del repositorio de Kayque Rotondo>
import fs from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { gzipSync } from "node:zlib";

const root = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const asset = path.join(root, "game/Assets");
const source = path.join(process.argv[2], "models");
const textures = [];
const groups = [];
const rectangles = [];

// X e Y del núcleo. El giro va en grados en el plano y la última columna indica la huella jugable.
const locations = {
    small_farmhouse: [[0, 0, 180, 0.94, [57.48, 61.53, 5.05, 4.49]], [0, 0, 0, 0.93, [153.48, 61.53, 5.05, 4.49]]],
    old_wooden_house: [[0, 0, 270, 0.76, [60.98, 47.53, 4.05, 4.49]], [0, 0, 90, 0.76, [150.98, 47.53, 4.05, 4.49]]],
    old_general_store: [[0, 0, 0, 0.72, [76.98, 77.48, 4.49, 5.05]], [0, 0, 90, 0.72, [134.53, 77.48, 4.49, 5.05]]],
    country_cabin: [[43, -9, 180, 1.05], [161, 130, 0, 1]],
    weathered_barn: [[65, -12, 0, 1], [147, 132, 180, 0.95]],
    stone_shelter: [[86, -7, 270, 0.95], [114, 125, 90, 0.92]],
    stone_ruin: [[113, -9, 90, 0.64], [96, 129, 270, 0.64]],
    stone_retaining_wall: [[0, 0, 0, 0.66, [35, 28, 1.4, 8]], [0, 0, 180, 0.66, [179.6, 25, 1.4, 8]]],
    farm_gate: [[56, -6, 0, 0.75], [144, 125, 0, 0.75]],
    wooden_utility_pole: [[16, -5, 90, 0.86], [38, -5, 90, 0.86], [176, 125, 66, 0.86], [202, 125, 66, 0.86]],
    broadleaf_tree: [[30, -5, 30, 0.7], [47, -6, 130, 0.7], [164, -6, 20, 0.7], [172, -7, 210, 0.7], [56, 125, 22, 0.74], [162, 125, 196, 0.68]],
    broadleaf_tree_large: [[61, -8, 63, 0.88], [155, -9, 138, 0.88], [36, 127, 10, 0.86], [183, 127, 170, 0.86]],
    dead_tree: [[61, 124, 75, 0.68], [154, 126, 280, 0.69], [92, 125, 130, 0.73]],
    rock: [[47, -4, 30, 0.66], [167, -4, 55, 0.69], [65, 125, 18, 0.69], [146, 125, 82, 0.70]],
    rock_large: [[74, -7, 45, 0.68], [145, -8, 115, 0.70]],
    bush_green: [[44, 16, 61, 0.61], [169, 19, 153, 0.69], [73, 82, 34, 0.57], [140, 82, 240, 0.65], [47, 97, 45, 0.54], [171, 99, 137, 0.61]],
    bush_dry: [[51, 61, 44, 0.57], [166, 60, 36, 0.64], [68, 76, 80, 0.56], [148, 79, 10, 0.49], [68, 108, 56, 0.55], [146, 108, 16, 0.59]],
    reeds: [[72, 86.8, 0, 0.65], [77, 89.3, 35, 0.68], [88, 86.2, 60, 0.57], [94, 89.2, 130, 0.62], [102, 86.6, 25, 0.61], [114, 89.2, 285, 0.54], [120, 86.5, 65, 0.59], [126, 89.2, 160, 0.61], [141, 86.7, 220, 0.57], [147, 89.1, 150, 0.56]],
};

function decode(file) {
    if (file.toString("ascii", 0, 4) !== "glTF") throw new Error("Se esperaba un GLB");
    const end = 20 + file.readUInt32LE(12);
    const data = JSON.parse(file.toString("utf8", 20, end));
    const binary = file.subarray(end + 8);
    const meshes = [];
    function accessor(id) {
        const a = data.accessors[id], view = data.bufferViews[a.bufferView];
        const count = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 }[a.type];
        const method = { 5123: "readUInt16LE", 5125: "readUInt32LE", 5126: "readFloatLE" }[a.componentType];
        const bytes = a.componentType === 5123 ? 2 : 4;
        const stride = view.byteStride || count * bytes;
        const start = (view.byteOffset || 0) + (a.byteOffset || 0);
        return Array.from({ length: a.count }, (_, i) =>
            Array.from({ length: count }, (_, j) => binary[method](start + i * stride + j * bytes)));
    }
    for (const node of data.nodes) {
        if (node.matrix || node.translation || node.rotation || node.scale)
            throw new Error("La malla de este catálogo debe venir con las transformaciones aplicadas: " + node.name);
        if (node.mesh === undefined) continue;
        for (const mesh of data.meshes[node.mesh].primitives) {
            const material = data.materials[mesh.material].pbrMetallicRoughness;
            let texture = -1;
            if (material.baseColorTexture) {
                const image = data.images[data.textures[material.baseColorTexture.index].source];
                const view = data.bufferViews[image.bufferView], start = view.byteOffset || 0;
                const png = binary.subarray(start, start + view.byteLength);
                texture = textures.findIndex(t => t.equals(png));
                if (texture < 0) texture = textures.push(png) - 1;
            }
            const positions = accessor(mesh.attributes.POSITION);
            meshes.push({
                positions, normals: accessor(mesh.attributes.NORMAL), colors: accessor(mesh.attributes.COLOR_0),
                uv: accessor(mesh.attributes.TEXCOORD_0), texture,
                indices: mesh.indices === undefined ? positions.map((_, i) => i) : accessor(mesh.indices).flat(),
            });
        }
    }
    return meshes;
}

for (const [name, instances] of Object.entries(locations)) {
    const meshes = decode(await fs.readFile(path.join(source, name + ".glb")));
    for (const [designX, designY, degrees, scale, footprint] of instances) {
        const px = footprint ? footprint[0] + footprint[2] / 2 : designX;
        const py = footprint ? footprint[1] + footprint[3] / 2 : designY;
        const angle = degrees * Math.PI / 180, cos = Math.cos(angle), sin = Math.sin(angle);
        const rotated = (x, z) => [x * cos + z * sin, z * cos - x * sin];
        const points = meshes.flatMap(mesh => mesh.positions.map(([x, , z]) => rotated(x, z)));
        const x0 = Math.min(...points.map(p => p[0])), x1 = Math.max(...points.map(p => p[0]));
        const z0 = Math.min(...points.map(p => p[1])), z1 = Math.max(...points.map(p => p[1]));
        const sx = footprint ? footprint[2] / (x1 - x0) : scale;
        const sz = footprint ? footprint[3] / (z1 - z0) : scale;
        const sy = name === "stone_retaining_wall" ? 0.64 : scale;
        for (const mesh of meshes) {
            let group = groups.find(g => g.texture === mesh.texture);
            if (!group) {
                group = { texture: mesh.texture, points: [], indices: [] };
                groups.push(group);
            }
            const start = group.points.length / 13;
            mesh.positions.forEach(([x, y, z], i) => {
                const [rx, rz] = rotated(x, z);
                const wx = px + (rx - (x0 + x1) / 2) * sx, wz = (rz - (z0 + z1) / 2) * sz;
                const [nx, ny, nz] = mesh.normals[i];
                const [rnx, rnz] = rotated(nx, nz);
                const normalLength = Math.hypot(rnx / sx, ny / sy, rnz / sz);
                const [u, v] = mesh.uv[i];
                const color = mesh.colors[i].slice(0, 3).map(c => c <= 0.0031308 ? 12.92 * c : 1.055 * c ** (1 / 2.4) - 0.055);
                group.points.push(wx, y * sy, 120 - py + wz, rnx / sx / normalLength,
                    ny / sy / normalLength, rnz / sz / normalLength, u, 1 - v, ...color, px, py);
            });
            for (const index of mesh.indices) group.indices.push(start + index);
        }
        if (footprint) rectangles.push(footprint.map(n => Math.round(n * 100)));
    }
}

function words(values, floats = false) {
    const result = Buffer.alloc(values.length * 4);
    values.forEach((value, i) => floats ? result.writeFloatLE(value, i * 4) : result.writeInt32LE(value, i * 4));
    return result;
}
const header = Buffer.concat([Buffer.from("PR01"), words([rectangles.length, textures.length, groups.length, ...rectangles.flat()])]);
const meshes = groups.flatMap(g => [words([g.texture, g.points.length / 13, g.indices.length]), words(g.points, true), words(g.indices)]);
for (let i = 0; i < textures.length; i++)
    await fs.writeFile(path.join(asset, `Resources/PuebloMediterraneo/paisaje_rural_${i}.png`), textures[i]);
await fs.writeFile(path.join(asset, "Resources/PuebloMediterraneo/paisaje_rural.bytes"),
    gzipSync(Buffer.concat([header, ...meshes]), { level: 9 }));
console.log(`${Object.keys(locations).length} modelos, ${Object.values(locations).flat().length} colocaciones, ${rectangles.length} huellas.`);
